using AutoMapper;
using System;
using Gestor.Errores;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using ModeloDeDto.Logistica;
using ServicioDeDatos;
using ServicioDeDatos.Contabilidad;
using ServicioDeDatos.Logistica;
using ServicioDeDatos.Negocio;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Utilidades;

namespace GestoresDeNegocio.Logistica
{
    public class GestorDeMovimientosDeAlmacen : GestorDeElementos<ContextoSe, MovimientoDeAlmacenDtm, MovimientoDeAlmacenDto>, IGeneradorDePreasiento
    {

        public class MapearMovimientosDeAlmacen : Profile
        {
            public MapearMovimientosDeAlmacen()
            {
                CreateMap<MovimientoDeAlmacenDtm, MovimientoDeAlmacenDto>()
                .ForMember(dto => dto.TipoMovimiento, x => x.MapFrom(dtm => dtm.TipoMovimiento.Nombre))
                .ForMember(dto => dto.Unitario, x => x.MapFrom(dtm => dtm.Unitario.Expresion));

                CreateMap<MovimientoDeAlmacenDto, MovimientoDeAlmacenDtm>()
                .ForMember(dtm => dtm.Almacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.Unitario, dto => dto.Ignore())
                .ForMember(dtm => dtm.TipoMovimiento, dto => dto.Ignore())
                .ForMember(dtm => dtm.Preasiento, dto => dto.Ignore());
            }
        }

        public override enumNegocio Negocio => enumNegocio.No_Definido;

        // Fecha del último cierre contable por almacén, para pintar el candado de cada movimiento sin consultarla en cada fila. El gestor vive lo
        // que la petición, así que lo cacheado no sobrevive a un cierre posterior
        private readonly Dictionary<int, DateTime?> _ultimosCierresPorAlmacen = new();

        public GestorDeMovimientosDeAlmacen(ContextoSe contexto, IMapper mapeador) : base(contexto, mapeador)
        {
        }

        public static GestorDeMovimientosDeAlmacen Gestor(ContextoSe contexto, IMapper mapeador) => new GestorDeMovimientosDeAlmacen(contexto, mapeador);

        // Regenera el preasiento de los movimientos (ver GestorDePreasientos al regenerar): cancela el actual y lo vuelve a generar sin
        // recalcular el inventario ni barrer, por eso se guarda con EstoyBarriendo; el preasiento nuevo lo engancha Preasentar
        public void GenerarPreasiento(List<int> ids)
        {
            var trans = Contexto.IniciarTransaccion();
            try
            {
                foreach (int id in ids)
                {
                    var movimiento = Contexto.SeleccionarPorId<MovimientoDeAlmacenDtm>(id, usarLaCache: false);

                    if (!movimiento.Almacen(Contexto).Sociedad(Contexto).UsaPreasientos(Contexto, enumNegocio.Almacen))
                        GestorDeErrores.Emitir($"La sociedad del movimiento de almacén '{movimiento.Referencia(Contexto)}' no usa preasientos de almacén, configúrela en '{enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Almacen}'");

                    movimiento.CancelarPreasiento(Contexto);
                    movimiento.Preasentar(Contexto);
                    movimiento.ModificarComoAdministrador(Contexto, parametros: new Dictionary<string, object> { { ltrDeUnMovimientoDeAlmacen.EstoyBarriendo, true } });
                }
                Contexto.Commit(trans);
            }
            catch
            {
                Contexto.Rollback(trans);
                throw;
            }
        }

        protected override IQueryable<MovimientoDeAlmacenDtm> AplicarJoins(IQueryable<MovimientoDeAlmacenDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            consulta = consulta.Include(x => x.Almacen);
            consulta = consulta.Include(x => x.Unitario);
            consulta = consulta.Include(x => x.TipoMovimiento);
            return consulta;
        }

        protected override IQueryable<MovimientoDeAlmacenDtm> AplicarFiltros(IQueryable<MovimientoDeAlmacenDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarFiltros(consulta, filtros, parametros);
            consulta = consulta.FiltroPorAlmacen(filtros);
            consulta = consulta.FiltroPorTipoMovimiento(filtros);
            consulta = consulta.FiltroPorUnitario(filtros);
            consulta = consulta.FiltroPorRealizadoEl(filtros);
            return consulta;
        }

        protected override IQueryable<MovimientoDeAlmacenDtm> AplicarOrden(IQueryable<MovimientoDeAlmacenDtm> consulta, List<ClausulaDeOrdenacion> ordenacion)
            => base.AplicarOrden(consulta, ordenacion);

        protected override IQueryable<MovimientoDeAlmacenDtm> AplicarSeguridad(IQueryable<MovimientoDeAlmacenDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
            => base.AplicarSeguridad(consulta, filtros, parametros);

        protected override void DespuesDeMapearElRegistro(MovimientoDeAlmacenDto elemento, MovimientoDeAlmacenDtm movimiento, ParametrosDeNegocio opciones)
        {
            base.DespuesDeMapearElRegistro(elemento, movimiento, opciones);
            movimiento.Referencia(Contexto);
        }

        protected override void DespuesDeLeer(List<MovimientoDeAlmacenDtm> registros, ParametrosDeNegocio parametros)
        {
            base.DespuesDeLeer(registros, parametros);
            foreach (var movimiento in registros)
                movimiento.Referencia(Contexto);
        }

        public override MovimientoDeAlmacenDtm PersistirRegistro(MovimientoDeAlmacenDtm movimiento, ParametrosDeNegocio parametros)
        {
            // los movimientos que se insertan o barren desde los extensores no pasan por el mapeo; sin referencia no se valida el registro
            movimiento.Referencia(Contexto);

            var barriendo = parametros.Parametros.LeerValor(ltrDeUnMovimientoDeAlmacen.EstoyBarriendo, false);
            var idSemaforo = !barriendo ? PonerSemaforo(movimiento) : 0;
            try
            {
                movimiento = base.PersistirRegistro(movimiento, parametros);
            }
            finally
            {
                if (!barriendo)
                    SemaforoDeProcesoSql.QuitarSemaforo(Contexto, idSemaforo);
            }
            return movimiento;
        }

        private int PonerSemaforo(MovimientoDeAlmacenDtm movimiento)
        {
            int idSemaforo;
            var almacenABloquear = movimiento.Almacen(Contexto);

            // los movimientos que genera una regularización (stock inicial, regularización de stock y ajuste de precio) se hacen con el almacén
            // en inventario (bloqueado mientras se cuenta); el resto con el almacén activo
            var claseDeMovimiento = movimiento.TipoDeMovimiento(Contexto).ClaseMovimiento;
            var etapaNecesaria = claseDeMovimiento is enumClaseDeMovimiento.Inicial or enumClaseDeMovimiento.Regularizacion or enumClaseDeMovimiento.Ajuste
            ? enumEtapasDeAlmacen.ALM_Etapa_En_Inventario
            : enumEtapasDeAlmacen.ALM_Etapa_Activo;

            if (!almacenABloquear.EstaEnLaEtapa(etapaNecesaria))
                GestorDeErrores.Emitir($"El almacén '{almacenABloquear.Referencia}' no está en la etapa '{etapaNecesaria.Nombre()}', no se pueden generar movimientos de '{movimiento.TipoDeMovimiento(Contexto).ClaseMovimiento.Descripcion()}'");

            idSemaforo = SemaforoDeProcesoSql.PonerSemaforo(Contexto, enumNegocio.Almacen.IdNegocio(), almacenABloquear.Id, enumOpercionesDeSemaforo.PMA, almacenABloquear.Referencia + ":" + movimiento.Unitario(Contexto).Referencia).Id;
            return idSemaforo;
        }

        protected override void AntesDePersistir(MovimientoDeAlmacenDtm movimiento, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(movimiento, parametros);

            if (parametros.Parametros.LeerValor(ltrDeUnMovimientoDeAlmacen.EstoyBarriendo, false))
                return;

            // todo movimiento lo hace quien gestiona el almacén (ver ExtensorDeAlmacenes.ValidarQueEsGestor)
            var operacionDeAlmacenero = OperacionDeAlmacenero(movimiento, parametros);
            movimiento.Almacen(Contexto).ValidarQueEsGestor(Contexto, operacionDeAlmacenero ?? OperacionDelMovimiento(movimiento, parametros));

            // dar entrada a una compra en el almacén, devolverla al proveedor y regularizar el stock (stock inicial, regularización y ajuste
            // de precio de un recuento), y anularlos, es cosa del almacenero (las salidas de obra se validan en ExtensorDeSalidasDeObra)
            if (operacionDeAlmacenero is not null)
                Contexto.ValidarQueEsAlmacenero(operacionDeAlmacenero);

            // sólo se borran al cancelar la entrega de una recepción en un almacén, una devolución de compra o al devolver a solicitado un
            // documento de venta; los posteriores se barren en DespuesDePersistir. Antes de borrarlo se desengancha el registro que apunta a él
            // (línea de venta, de salida o de devolución de obra, sobrante, entrega o devolución de un pedido, ver IMovimientoDeAlmacen)
            if (parametros.Eliminando)
            {
                if (parametros.AccionQueSeEjecuta == ltrDeUnMovimientoDeAlmacen.Accion_AnularSalidaDeVenta)
                {
                    if (movimiento.IdLineaDeVenta is null)
                        GestorDeErrores.Emitir($"El movimiento de referencia '{movimiento.Referencia(Contexto)}' no es una salida por venta, no se puede anular");
                    Contexto.SeleccionarPorId<LineaDeUnaVentaDtm>((int)movimiento.IdLineaDeVenta).DesengancharMovimiento(Contexto);
                    movimiento.QuitarPreasiento(Contexto);
                    return;
                }

                // salida de una línea de una salida de obra o entrada de un sobrante de obra (ver ExtensorDeSalidasDeObra)
                if (parametros.AccionQueSeEjecuta == ltrDeUnMovimientoDeAlmacen.Accion_AnularSalidaDeObra
                    || parametros.AccionQueSeEjecuta == ltrDeUnMovimientoDeAlmacen.Accion_AnularSobranteDeObra)
                {
                    if (movimiento.IdLineaDeSalidaDeObra is null && movimiento.IdSobranteDeObra is null)
                        GestorDeErrores.Emitir($"El movimiento de referencia '{movimiento.Referencia(Contexto)}' no es de una salida de obra, no se puede anular");
                    if (movimiento.IdLineaDeSalidaDeObra is not null)
                        Contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>((int)movimiento.IdLineaDeSalidaDeObra).DesengancharMovimiento(Contexto);
                    if (movimiento.IdSobranteDeObra is not null)
                        Contexto.SeleccionarPorId<SobranteDeObraDtm>((int)movimiento.IdSobranteDeObra).DesengancharMovimiento(Contexto);
                    movimiento.QuitarPreasiento(Contexto);
                    return;
                }

                // entrada de una línea de una devolución de obra (ver ExtensorDeDevolucionesDeObra)
                if (parametros.AccionQueSeEjecuta == ltrDeUnMovimientoDeAlmacen.Accion_AnularDevolucionDeObra)
                {
                    if (movimiento.IdLineaDeDevolucionDeObra is null)
                        GestorDeErrores.Emitir($"El movimiento de referencia '{movimiento.Referencia(Contexto)}' no es de una devolución de obra, no se puede anular");
                    Contexto.SeleccionarPorId<LineaDeUnaDevolucionDeObraDtm>((int)movimiento.IdLineaDeDevolucionDeObra).DesengancharMovimiento(Contexto);
                    movimiento.QuitarPreasiento(Contexto);
                    return;
                }

                if (parametros.AccionQueSeEjecuta != ltrDeUnMovimientoDeAlmacen.Accion_AnularEntradaDeCompra
                    && parametros.AccionQueSeEjecuta != ltrDeUnMovimientoDeAlmacen.Accion_AnularDevolucionDeCompra)
                    GestorDeErrores.Emitir("No se pueden eliminar movimientos de almacén");
                // la devolución de compra lleva también la entrega devuelta, pero la que apunta a ella es la devolución
                if (movimiento.IdLineaDevolucion is not null)
                    Contexto.SeleccionarPorId<DevolucionDeEntregaDtm>((int)movimiento.IdLineaDevolucion).DesengancharMovimiento(Contexto);
                else if (movimiento.IdLineaDeRecepcion is not null)
                    Contexto.SeleccionarPorId<RecepcionDeLineaDtm>((int)movimiento.IdLineaDeRecepcion).DesengancharMovimiento(Contexto);
                movimiento.CancelarPreasientoDeRecepcion(Contexto);
                return;
            }

            movimiento.CalcularTotalesDelMovimiento(Contexto);
        }

        protected override void DespuesDePersistir(MovimientoDeAlmacenDtm movimiento, ParametrosDeNegocio parametros)
        {
            base.DespuesDePersistir(movimiento, parametros);

            // al servir una línea de una salida de obra o al anular su salida cambia si está servida
            if (movimiento.IdLineaDeSalidaDeObra is not null && (parametros.Insertando || parametros.Eliminando))
                ExtensorDeSalidasDeObra.OlvidarSiEstaServida(Contexto, (int)movimiento.IdLineaDeSalidaDeObra);

            if (parametros.Parametros.LeerValor(ltrDeUnMovimientoDeAlmacen.EstoyBarriendo, false))
                return;

            if (parametros.Insertando)
            {
                var preasiento = movimiento.Preasiento(Contexto);
                if (preasiento is not null && preasiento.IdReferenciado != movimiento.Id)
                {
                    preasiento.IdReferenciado = movimiento.Id;
                    preasiento.ModificarComoAdministrador(Contexto);
                }
            }

            movimiento.Barrer(Contexto, OperacionQueBarre(parametros));
        }

        // La operación, si es de las que sólo hace el almacenero (ver AntesDePersistir); null si no lo es
        private string OperacionDeAlmacenero(MovimientoDeAlmacenDtm movimiento, ParametrosDeNegocio parametros)
        {
            if (!parametros.Insertando && !parametros.Eliminando)
                return null;
            if (movimiento.IdLineaDeRecepcion is not null)
                return parametros.Insertando ? "dar entrada en el almacén a la compra" : "anular la entrada de la compra en el almacén";
            if (movimiento.IdLineaDevolucion is not null)
                return parametros.Insertando ? "devolver al proveedor material del almacén" : "anular la devolución al proveedor";
            var clase = movimiento.TipoDeMovimiento(Contexto).ClaseMovimiento;
            if (clase is enumClaseDeMovimiento.Inicial or enumClaseDeMovimiento.Regularizacion or enumClaseDeMovimiento.Ajuste)
                return "regularizar el stock del almacén";
            return null;
        }

        // Para el mensaje de error cuando no gestiona el almacén y no es una operación de almacenero
        private static string OperacionDelMovimiento(MovimientoDeAlmacenDtm movimiento, ParametrosDeNegocio parametros)
        {
            if (movimiento.IdLineaDeSalidaDeObra is not null)
                return parametros.Eliminando ? "anular la salida del almacén a la obra" : "servir material del almacén a la obra";
            if (movimiento.IdSobranteDeObra is not null)
                return parametros.Eliminando ? "anular el sobrante de la obra" : "devolver al almacén el sobrante de la obra";
            if (movimiento.IdLineaDeDevolucionDeObra is not null)
                return parametros.Eliminando ? "anular la recepción de la devolución de obra" : "recibir en el almacén la devolución de obra";
            if (movimiento.IdLineaDeVenta is not null)
                return parametros.Eliminando ? "anular la salida por venta" : "dar salida del almacén a la venta";
            return parametros.Insertando ? "registrar movimientos en el almacén"
                : parametros.Eliminando ? "anular movimientos del almacén"
                : "modificar movimientos del almacén";
        }

        // Qué se estaba haciendo cuando un movimiento posterior deja de poder realizarse (ver ExtensorDeAlmacenes.Barrer)
        private static string OperacionQueBarre(ParametrosDeNegocio parametros)
        {
            var accion = parametros.AccionQueSeEjecuta;
            if (accion == ltrDeUnMovimientoDeAlmacen.Accion_AnularSobranteDeObra) return "Al anular el sobrante";
            if (accion == ltrDeUnMovimientoDeAlmacen.Accion_AnularSalidaDeObra) return "Al anular la salida a obra";
            if (accion == ltrDeUnMovimientoDeAlmacen.Accion_AnularDevolucionDeObra) return "Al anular la recepción de la devolución de obra";
            if (accion == ltrDeUnMovimientoDeAlmacen.Accion_AnularEntradaDeCompra) return "Al anular la entrada de la compra";
            if (accion == ltrDeUnMovimientoDeAlmacen.Accion_AnularDevolucionDeCompra) return "Al anular la devolución de la compra";
            if (parametros.Eliminando) return "Al eliminar el movimiento";
            if (parametros.Modificando) return "Al modificar el movimiento";
            return "Al registrar el movimiento";
        }

        protected override void EliminarCaches(MovimientoDeAlmacenDtm movimiento, ParametrosDeNegocio parametros)
        {
            base.EliminarCaches(movimiento, parametros);
            if (movimiento.IdLineaDeRecepcion != null) ServicioDeCaches.EliminarElemento(CacheDe.Alm_Movimiento_Recepcion, movimiento.Id.ToString());
        }

        protected override void DespuesDeMapearElElemento(MovimientoDeAlmacenDtm movimiento, MovimientoDeAlmacenDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(movimiento, elemento, parametros);

            var claseDeMovimiento = movimiento.TipoDeMovimiento(Contexto).ClaseMovimiento;
            elemento.Proveedor = movimiento.Proveedor(Contexto, emitirErrorSiNoEsRecepcion: false)?.Referencia(Contexto) ?? string.Empty;
            elemento.Preasiento = movimiento.Preasiento(Contexto)?.Referencia ?? string.Empty;

            // candado contable: cerrado (granate) o abierto (verde), con el motivo como ayuda de la celda
            if (!_ultimosCierresPorAlmacen.TryGetValue(movimiento.IdAlmacen, out var ultimoCierre))
                _ultimosCierresPorAlmacen[movimiento.IdAlmacen] = ultimoCierre = movimiento.Almacen(Contexto).FechaDelUltimoCierreContable(Contexto);

            var motivoDelCierre = movimiento.MotivoDeCierreContable(Contexto, ultimoCierre);
            elemento.Candado = $"{ExtensorDeCss.CandadoEnGrid}{Simbolos.separadorCss}{(motivoDelCierre is null ? ExtensorDeCss.CandadoAbierto : ExtensorDeCss.CandadoCerrado)}";
            elemento.CandadoTitulo = motivoDelCierre ?? "Abierto: posterior al último cierre contable y sin preasiento contabilizado";

            // el origen es la operación que generó el movimiento, sea entrada o salida; al pulsarlo se navega a su edición
            // (ver ExtensorDeAlmacenes.UrlDelDocumento)
            elemento.Origen = ObtenerDocumentoDeOrigenODestino(movimiento, claseDeMovimiento);
        }

        private string ObtenerDocumentoDeOrigenODestino(MovimientoDeAlmacenDtm movimiento, enumClaseDeMovimiento claseDeMovimiento)
        {
            if (movimiento.IdMovimiento != null) return $"Movimiento de obra Nº {movimiento.IdMovimiento}";
            // la devolución de compra también lleva la entrega devuelta (IdLineaDeRecepcion), por eso se mira antes
            if (movimiento.IdLineaDeRecepcion != null)
            {
                var linea = ExtensorDeRecepciones.LineaDePedido(Contexto, (int)movimiento.IdLineaDeRecepcion);
                var pedido = linea.DetalleDe<PedidoDtm>(Contexto);
                return movimiento.IdLineaDevolucion != null
                    ? $"Devolución de la línea nº {linea.Orden} del pedido '{pedido.Referencia}'"
                    : $"Recepción de la línea nº {linea.Orden} del pedido '{pedido.Referencia}'";
            }
            if (movimiento.IdLineaDevolucion != null) return $"Devolución Nº {movimiento.IdLineaDevolucion}";
            if (movimiento.IdLineaDeVenta != null)
            {
                var linea = Contexto.SeleccionarPorId<LineaDeUnaVentaDtm>((int)movimiento.IdLineaDeVenta);
                return $"Venta de la línea nº {linea.Orden} del documento de venta '{linea.Venta(Contexto).Referencia}'";
            }
            if (movimiento.IdLineaDeDevolucionDeVenta != null)
            {
                var linea = Contexto.SeleccionarPorId<LineaDeUnaDevolucionDeVentaDtm>((int)movimiento.IdLineaDeDevolucionDeVenta);
                var devolucion = Contexto.SeleccionarPorId<DevolucionDeVentaDtm>(linea.IdElemento);
                return $"Devolución de la línea nº {linea.Orden} de la devolución de venta '{devolucion.Referencia}'";
            }
            var origenEnObra = movimiento.OrigenEnSalidaDeObra(Contexto);
            if (origenEnObra is not null)
            {
                var (salida, linea, esSobrante) = origenEnObra.Value;
                return esSobrante
                    ? $"Sobrante de la línea nº {linea.Orden} de la salida de obra '{salida.Referencia}'"
                    : $"Salida a obra de la línea nº {linea.Orden} de la salida de obra '{salida.Referencia}'";
            }
            var origenEnDevolucion = movimiento.OrigenEnDevolucionDeObra(Contexto);
            if (origenEnDevolucion is not null)
            {
                var (devolucion, linea) = origenEnDevolucion.Value;
                return $"Devolución de la línea nº {linea.Orden} de la devolución de obra '{devolucion.Referencia}'";
            }
            if (movimiento.IdLineaInventario != null)
            {
                var linea = Contexto.SeleccionarPorId<LineasDeUnaRegularizacionDtm>((int)movimiento.IdLineaInventario);
                var regularizacion = linea.DetalleDe<RegularizacionDtm>(Contexto);
                return $"{claseDeMovimiento.Descripcion()} '{regularizacion.Referencia}', línea nº {linea.Orden}";
            }
            return string.Empty;
        }
    }
}
