using AutoMapper;
using ServicioDeDatos;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Utilidades;
using ServicioDeDatos.Logistica;
using ModeloDeDto.Logistica;
using System.Linq;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Gestor.Errores;
using ServicioDeDatos.Seguridad;

namespace GestoresDeNegocio.Logistica
{
    public class GestorDeLineasDeUnaSalidaDeObra : GestorDeElementos<ContextoSe, LineaDeUnaSalidaDeObraDtm, LineaDeUnaSalidaDeObraDto>
    {
        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public class MapearLineasDeUnaSalidaDeObra : Profile
        {
            public MapearLineasDeUnaSalidaDeObra()
            {
                CreateMap<LineaDeUnaSalidaDeObraDtm, LineaDeUnaSalidaDeObraDto>()
                .ForMember(dto => dto.Unitario, x => x.MapFrom(dtm => dtm.Unitario.Expresion))
                .ForMember(dto => dto.Importe, x => x.MapFrom(dtm => dtm.Importe))
                .ForMember(dto => dto.Devuelto, x => x.Ignore())
                .ForMember(dto => dto.DevueltoEl, x => x.Ignore())
                .ForMember(dto => dto.SalidaDeObra, x => x.Ignore())
                .ForMember(dto => dto.Almacen, x => x.Ignore())
                .ForMember(dto => dto.IdExpediente, x => x.Ignore())
                .ForMember(dto => dto.Stock, x => x.Ignore())
                .ForMember(dto => dto.Servida, x => x.Ignore())
                .ForMember(dto => dto.ServidaEl, x => x.Ignore())
                .ForMember(dto => dto.EnObra, x => x.Ignore())
                .ForMember(dto => dto.ImporteEnObra, x => x.Ignore())
                .ForMember(dto => dto.DarPorSolicitado, x => x.Ignore())
                .ForMember(dto => dto.DarPorServido, x => x.Ignore())
                .ForMember(dto => dto.CerrarDocumento, x => x.Ignore());
                CreateMap<LineaDeUnaSalidaDeObraDto, LineaDeUnaSalidaDeObraDtm>()
                .ForMember(dtm => dtm.Unitario, dto => dto.Ignore())
                .ForMember(dtm => dtm.Precio, dto => dto.Ignore())
                .ForMember(dtm => dtm.IdMovimientoDeAlmacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.MovimientoDeAlmacen, dto => dto.Ignore());
            }
        }

        public GestorDeLineasDeUnaSalidaDeObra(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeLineasDeUnaSalidaDeObra Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeLineasDeUnaSalidaDeObra(contexto, mapeador);
        }

        protected override IQueryable<LineaDeUnaSalidaDeObraDtm> AplicarJoins(IQueryable<LineaDeUnaSalidaDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            return consulta.Include(x => x.Unitario);
        }

        // ServidaEl es calculada (la fecha de servida es la RealizadoEl del movimiento de almacén de la línea): se ordena por ella
        protected override IQueryable<LineaDeUnaSalidaDeObraDtm> AplicarOrden(IQueryable<LineaDeUnaSalidaDeObraDtm> consulta, List<ClausulaDeOrdenacion> ordenacion)
        {
            var orden = ordenacion.Select(o => o.OrdenarPor.Equals(nameof(LineaDeUnaSalidaDeObraDto.ServidaEl), System.StringComparison.OrdinalIgnoreCase)
                ? new ClausulaDeOrdenacion($"{nameof(LineaDeUnaSalidaDeObraDtm.MovimientoDeAlmacen)}.{nameof(MovimientoDeAlmacenDtm.RealizadoEl)}", o.Modo)
                : o).ToList();
            return base.AplicarOrden(consulta, orden);
        }

        protected override IQueryable<LineaDeUnaSalidaDeObraDtm> AplicarFiltros(IQueryable<LineaDeUnaSalidaDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarFiltros(consulta, filtros, parametros);
            consulta = consulta.FiltroPorExpediente(Contexto, filtros, parametros);
            return consulta;
        }

        // Checks "Dar por solicitado", "Dar por servido" y "Cerrar documento" de la modal de crear: se guardan en los parámetros para validarlos antes de grabar la
        // línea y aplicarlos después
        protected override void DespuesDeMapearElRegistro(LineaDeUnaSalidaDeObraDto elemento, LineaDeUnaSalidaDeObraDtm registro, ParametrosDeNegocio opciones)
        {
            base.DespuesDeMapearElRegistro(elemento, registro, opciones);
            if (opciones.Operacion != enumTipoOperacion.Insertar)
                return;
            opciones.Parametros[ltrDeUnaSalidaDeObra.SolicitarAlCrear] = elemento.DarPorSolicitado;
            opciones.Parametros[ltrDeUnaSalidaDeObra.ServirAlCrear] = elemento.DarPorServido;
            opciones.Parametros[ltrDeUnaSalidaDeObra.CerrarAlCrear] = elemento.CerrarDocumento;
        }

        // Tras crear la línea con los checks marcados, en la misma transacción que la línea: con "Dar por solicitado", si la salida está en
        // cumplimentación pasa a solicitado (DSO_Etapa_Cumplimentacion --> DSO_Etapa_Solicitado); con "Dar por servido", si está solicitada
        // pasa a sirviendo (DSO_Etapa_Solicitado --> DSO_Etapa_Sirviendo) y se sirve todo lo pendiente (ver ExtensorDeSalidasDeObra.ServirTodo),
        // y con "Cerrar documento" se cierra. Se transita por etapas, con las transiciones del sistema que las cambian
        protected override void DespuesDePersistir(LineaDeUnaSalidaDeObraDtm linea, ParametrosDeNegocio parametros)
        {
            base.DespuesDePersistir(linea, parametros);
            if (!parametros.Insertando || parametros.EstaEjecutandoUnaAccion || parametros.EsUnaTransicion)
                return;

            var salida = Contexto.SeleccionarPorId<SalidaDeObraDtm>(linea.IdElemento, usarLaCache: false);
            if (parametros.Parametros.LeerValor(ltrDeUnaSalidaDeObra.SolicitarAlCrear, false) && salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion))
                salida = salida.TransitarALaEtapa(Contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado.EstadosDeLaEtapa());

            if (!parametros.Parametros.LeerValor(ltrDeUnaSalidaDeObra.ServirAlCrear, false))
                return;
            salida = Contexto.SeleccionarPorId<SalidaDeObraDtm>(linea.IdElemento, usarLaCache: false);
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado))
                salida.TransitarALaEtapa(Contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo.EstadosDeLaEtapa());
            ExtensorDeSalidasDeObra.ServirTodo(Contexto, Contexto.SeleccionarPorId<SalidaDeObraDtm>(linea.IdElemento, usarLaCache: false),
                cerrar: parametros.Parametros.LeerValor(ltrDeUnaSalidaDeObra.CerrarAlCrear, false));
        }

        // Las líneas pendientes se añaden, modifican o borran en cumplimentación y, una vez solicitada la salida o mientras se sirve, sólo el
        // almacenero (ver ExtensorDeSalidasDeObra.ValidarQueSePuedenCambiarLasLineas); una línea servida no se toca (se anula su salida o se
        // devuelve sobrante desde sus acciones). El precio y la salida del almacén (IdMovimientoDeAlmacen) los pone el sistema al servir
        protected override void AntesDePersistir(LineaDeUnaSalidaDeObraDtm linea, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(linea, parametros);
            if (parametros.EsUnaTransicion || parametros.EstaEjecutandoUnaAccion)
                return;

            var salida = Contexto.SeleccionarPorId<SalidaDeObraDtm>(linea.IdElemento, usarLaCache: false);
            var operacion = parametros.Eliminando ? "borrar" : parametros.Insertando ? "añadir" : "modificar";
            salida.ValidarQueSePuedenCambiarLasLineas(Contexto, operacion);
            // con "Cerrar documento" marcado, antes de grabar nada: no se cierra sin servirla
            if (parametros.Insertando && parametros.Parametros.LeerValor(ltrDeUnaSalidaDeObra.CerrarAlCrear, false)
                && !parametros.Parametros.LeerValor(ltrDeUnaSalidaDeObra.ServirAlCrear, false))
                GestorDeErrores.Emitir($"No se puede cerrar la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' sin servirla: marque también 'Dar por servido'");
            // con "Dar por servido" marcado, antes de grabar nada: en cumplimentación no se sirve sin solicitarla y sólo sirve el almacenero
            if (parametros.Insertando && parametros.Parametros.LeerValor(ltrDeUnaSalidaDeObra.ServirAlCrear, false))
            {
                if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion) && !parametros.Parametros.LeerValor(ltrDeUnaSalidaDeObra.SolicitarAlCrear, false))
                    GestorDeErrores.Emitir($"No se puede dar por servida la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' sin solicitarla: está en cumplimentación, marque también 'Dar por solicitado'");
                salida.ValidarQueEsAlmacenero(Contexto, "dar por servida la salida");
            }

            if (parametros.Insertando)
            {
                linea.Precio = 0;
                linea.IdMovimientoDeAlmacen = null;
            }
            else
            {
                var enBd = (LineaDeUnaSalidaDeObraDtm)parametros.registroEnBd;
                if (enBd.Servida(Contexto))
                    GestorDeErrores.Emitir($"La línea {enBd.Orden} ya se ha servido, no se puede {operacion}: anule su salida, devuelva el sobrante o haga una devolución de obra");
                linea.Precio = enBd.Precio;
                linea.IdMovimientoDeAlmacen = enBd.IdMovimientoDeAlmacen;
            }

            if (parametros.Eliminando)
                return;

            if (linea.Cantidad <= 0)
                GestorDeErrores.Emitir("La cantidad pedida ha de ser mayor que 0");
            linea.ValidarQueEsUnMaterial(Contexto);
        }

        protected override void DespuesDeMapearElElemento(LineaDeUnaSalidaDeObraDtm linea, LineaDeUnaSalidaDeObraDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(linea, elemento, parametros);
            var servida = linea.Servida(Contexto);
            elemento.Servida = servida;
            // servida, la fecha de su salida del almacén (ver IMovimientoDeAlmacen); pendiente, en blanco
            elemento.ServidaEl = linea.FechaDelMovimiento(Contexto);
            var sobrantes = linea.Sobrantes(Contexto);
            elemento.Devuelto = sobrantes.Sum(s => s.Cantidad);
            elemento.DevueltoEl = sobrantes.Max(s => (System.DateTime?)s.DevueltoEl);
            // lo que queda en la obra (span "Entregas de almacén" del expediente): una pendiente no ha salido
            elemento.EnObra = servida ? linea.Cantidad - elemento.Devuelto : 0;
            elemento.ImporteEnObra = servida ? linea.Cantidad * linea.Precio - sobrantes.Sum(s => s.Cantidad * s.Precio) : 0;

            var salida = linea.SalidaDeObra(Contexto);
            // la salida de obra en la fila 0 de la modal (si no, al editar sale en blanco)
            elemento.Elemento = salida.Expresion;
            elemento.SalidaDeObra = salida.Referencia;
            elemento.Almacen = salida.Almacen(Contexto).Expresion;
            elemento.IdExpediente = salida.IdExpediente ?? 0;
            // stock a la fecha en que sale: la de su salida del almacén o, pendiente, la "Entregarla el" de la cabecera o hoy (ver FechaDeServicio); una
            // pendiente muestra el precio al que saldría ese día (el del almacén) y su importe; una servida, el de su salida
            var (stock, precio) = salida.StockYPrecioDeSalida(Contexto, linea.IdUnitario, linea.FechaDeServicio(Contexto, salida));
            elemento.Stock = stock;
            if (!servida)
            {
                elemento.Precio = precio;
                elemento.Importe = precio * linea.Cantidad;
            }

            // una línea servida se consulta; una pendiente sólo se edita en cumplimentación o, solicitada o sirviéndose, por el almacenero
            if (parametros.LeerPorId && elemento.ModoDeAcceso.HayPermisosDe(enumModoDeAccesoDeDatos.Gestor)
                && (servida || !salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion) && (!Contexto.EsAlmacenero()
                    || !salida.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeSalidaDeObra> { enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo }))))
                elemento.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor;
        }
    }
}
