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
    public class GestorDeLineasDeUnaDevolucionDeObra : GestorDeElementos<ContextoSe, LineaDeUnaDevolucionDeObraDtm, LineaDeUnaDevolucionDeObraDto>
    {
        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public class MapearLineasDeUnaDevolucionDeObra : Profile
        {
            public MapearLineasDeUnaDevolucionDeObra()
            {
                CreateMap<LineaDeUnaDevolucionDeObraDtm, LineaDeUnaDevolucionDeObraDto>()
                .ForMember(dto => dto.Unitario, x => x.MapFrom(dtm => dtm.Unitario.Expresion))
                .ForMember(dto => dto.Importe, x => x.MapFrom(dtm => dtm.Importe))
                .ForMember(dto => dto.Recibida, x => x.MapFrom(dtm => dtm.IdMovimientoDeAlmacen != null))
                .ForMember(dto => dto.RecibidaEl, x => x.Ignore())
                .ForMember(dto => dto.EnObra, x => x.Ignore())
                .ForMember(dto => dto.DevolucionDeObra, x => x.Ignore())
                .ForMember(dto => dto.Almacen, x => x.Ignore())
                .ForMember(dto => dto.IdExpediente, x => x.Ignore())
                .ForMember(dto => dto.Enviado, x => x.Ignore())
                .ForMember(dto => dto.Recibido, x => x.Ignore())
                .ForMember(dto => dto.CerrarDocumento, x => x.Ignore())
                .ForMember(dto => dto.DevueltaEl, x => x.Ignore());
                CreateMap<LineaDeUnaDevolucionDeObraDto, LineaDeUnaDevolucionDeObraDtm>()
                .ForMember(dtm => dtm.Unitario, dto => dto.Ignore())
                .ForMember(dtm => dtm.Precio, dto => dto.Ignore())
                .ForMember(dtm => dtm.IdMovimientoDeAlmacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.MovimientoDeAlmacen, dto => dto.Ignore());
            }
        }

        public GestorDeLineasDeUnaDevolucionDeObra(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeLineasDeUnaDevolucionDeObra Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeLineasDeUnaDevolucionDeObra(contexto, mapeador);
        }

        protected override IQueryable<LineaDeUnaDevolucionDeObraDtm> AplicarJoins(IQueryable<LineaDeUnaDevolucionDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            return consulta.Include(x => x.Unitario);
        }

        // RecibidaEl es calculada (la fecha de recepción es la RealizadoEl del movimiento de almacén de la línea): se ordena por ella
        protected override IQueryable<LineaDeUnaDevolucionDeObraDtm> AplicarOrden(IQueryable<LineaDeUnaDevolucionDeObraDtm> consulta, List<ClausulaDeOrdenacion> ordenacion)
        {
            var orden = ordenacion.Select(o => o.OrdenarPor.Equals(nameof(LineaDeUnaDevolucionDeObraDto.RecibidaEl), System.StringComparison.OrdinalIgnoreCase)
                ? new ClausulaDeOrdenacion($"{nameof(LineaDeUnaDevolucionDeObraDtm.MovimientoDeAlmacen)}.{nameof(MovimientoDeAlmacenDtm.RealizadoEl)}", o.Modo)
                : o).ToList();
            return base.AplicarOrden(consulta, orden);
        }

        protected override IQueryable<LineaDeUnaDevolucionDeObraDtm> AplicarFiltros(IQueryable<LineaDeUnaDevolucionDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarFiltros(consulta, filtros, parametros);
            consulta = consulta.FiltroPorExpediente(Contexto, filtros, parametros);
            return consulta;
        }

        // Checks "Dar por enviado", "Dar por devuelto" y "Cerrar documento" de la modal de crear: se guardan en los parámetros para validarlos antes
        // de grabar la línea y aplicarlos después
        protected override void DespuesDeMapearElRegistro(LineaDeUnaDevolucionDeObraDto elemento, LineaDeUnaDevolucionDeObraDtm registro, ParametrosDeNegocio opciones)
        {
            base.DespuesDeMapearElRegistro(elemento, registro, opciones);
            if (opciones.Operacion != enumTipoOperacion.Insertar)
                return;
            opciones.Parametros[ltrDeUnaDevolucionDeObra.RecibirAlCrear] = elemento.Recibido;
            opciones.Parametros[ltrDeUnaDevolucionDeObra.EnviarAlCrear] = elemento.Enviado;
            opciones.Parametros[ltrDeUnaDevolucionDeObra.CerrarAlCrear] = elemento.CerrarDocumento;
        }

        // Tras crear la línea con los checks marcados: si la devolución está en cumplimentación se envía (DDO_Etapa_Cumplimentacion -->
        // DDO_Etapa_Enviado) y, con "Dar por devuelto", pasa a recibiéndose (DDO_Etapa_Enviado --> DDO_Etapa_Recibiendo) y la línea entra en el
        // almacén (ver ExtensorDeDevolucionesDeObra.RecibirLinea); con "Cerrar documento" se recibe todo lo pendiente, esta línea incluida, y la
        // devolución se cierra (ver ExtensorDeDevolucionesDeObra.RecibirTodo). Todo en la misma transacción que la línea
        protected override void DespuesDePersistir(LineaDeUnaDevolucionDeObraDtm linea, ParametrosDeNegocio parametros)
        {
            base.DespuesDePersistir(linea, parametros);
            if (!parametros.Insertando || parametros.EstaEjecutandoUnaAccion)
                return;

            if (parametros.Parametros.LeerValor(ltrDeUnaDevolucionDeObra.EnviarAlCrear, false))
            {
                var devolucion = Contexto.SeleccionarPorId<DevolucionDeObraDtm>(linea.IdElemento, usarLaCache: false);
                if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion))
                    devolucion.TransitarALaEtapa(Contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado.EstadosDeLaEtapa());
            }

            if (parametros.Parametros.LeerValor(ltrDeUnaDevolucionDeObra.CerrarAlCrear, false))
                ExtensorDeDevolucionesDeObra.RecibirTodo(Contexto, Contexto.SeleccionarPorId<DevolucionDeObraDtm>(linea.IdElemento, usarLaCache: false));
            else if (parametros.Parametros.LeerValor(ltrDeUnaDevolucionDeObra.RecibirAlCrear, false))
                ExtensorDeDevolucionesDeObra.RecibirLinea(Contexto, linea.Id);
        }

        // Las líneas pendientes se añaden, modifican o borran en cumplimentación y, una vez enviada la devolución o mientras se recibe, sólo
        // el almacenero (ver ExtensorDeDevolucionesDeObra.ValidarQueSePuedenCambiarLasLineas); una línea recibida no se toca (se anula su
        // recepción desde sus acciones). El precio y la fecha de recepción los pone el sistema al recibir. Como mucho se devuelve lo que hay
        // del material en la obra a la fecha de recepción (se vuelve a validar al recibir)
        protected override void AntesDePersistir(LineaDeUnaDevolucionDeObraDtm linea, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(linea, parametros);
            if (parametros.EsUnaTransicion || parametros.EstaEjecutandoUnaAccion)
                return;

            var devolucion = Contexto.SeleccionarPorId<DevolucionDeObraDtm>(linea.IdElemento, usarLaCache: false);
            var operacion = parametros.Eliminando ? "borrar" : parametros.Insertando ? "añadir" : "modificar";
            devolucion.ValidarQueSePuedenCambiarLasLineas(Contexto, operacion);
            // "Cerrar documento" exige recibirla
            if (parametros.Insertando && parametros.Parametros.LeerValor(ltrDeUnaDevolucionDeObra.CerrarAlCrear, false)
                && !parametros.Parametros.LeerValor(ltrDeUnaDevolucionDeObra.RecibirAlCrear, false))
                GestorDeErrores.Emitir($"No se puede cerrar la {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' sin recibirla: marque también 'Dar por devuelto'");
            // con "Dar por devuelto" marcado, antes de grabar nada: en cumplimentación no se recibe sin enviarla, y ha de ser almacenero y
            // gestionar la devolución recibiéndose
            if (parametros.Insertando && parametros.Parametros.LeerValor(ltrDeUnaDevolucionDeObra.RecibirAlCrear, false))
            {
                if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion) && !parametros.Parametros.LeerValor(ltrDeUnaDevolucionDeObra.EnviarAlCrear, false))
                    GestorDeErrores.Emitir($"No se puede dar por devuelta la {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' sin enviarla: está en cumplimentación, marque también 'Dar por enviado'");
                devolucion.ValidarQuePuedeDarLaRecepcion(Contexto);
            }

            if (parametros.Insertando)
            {
                linea.Precio = 0;
                linea.IdMovimientoDeAlmacen = null;
            }
            else
            {
                var enBd = (LineaDeUnaDevolucionDeObraDtm)parametros.registroEnBd;
                if (enBd.Recibida)
                    GestorDeErrores.Emitir($"La línea {enBd.Orden} ya se ha recibido, no se puede {operacion}: anule su recepción");
                linea.Precio = enBd.Precio;
                linea.IdMovimientoDeAlmacen = enBd.IdMovimientoDeAlmacen;
            }

            if (parametros.Eliminando)
                return;

            if (linea.Cantidad <= 0)
                GestorDeErrores.Emitir("La cantidad devuelta ha de ser mayor que 0");
            linea.ValidarQueEsUnMaterial(Contexto);
            // como mucho se devuelve lo que hay en la obra a la fecha de la devolución
            linea.ValidarCantidadDevuelta(Contexto, devolucion, devolucion.FechaDeRecepcion());
        }

        protected override void DespuesDeMapearElElemento(LineaDeUnaDevolucionDeObraDtm linea, LineaDeUnaDevolucionDeObraDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(linea, elemento, parametros);
            var devolucion = linea.DevolucionDeObra(Contexto);
            // la devolución de obra en la fila 0 de la modal (si no, al editar sale en blanco)
            elemento.Elemento = devolucion.Expresion;
            elemento.DevolucionDeObra = devolucion.Referencia;
            elemento.Almacen = devolucion.Almacen(Contexto).Expresion;
            elemento.IdExpediente = devolucion.IdExpediente ?? 0;
            // informativa: la fecha de devolución es la de la cabecera
            elemento.DevueltaEl = devolucion.DevueltoEl;
            // la de recepción es la de su entrada en el almacén (ver IMovimientoDeAlmacen); pendiente, en blanco
            elemento.RecibidaEl = linea.FechaDelMovimiento(Contexto);
            // de una pendiente, lo que hay en la obra y el precio al que entraría a la fecha de recepción
            elemento.EnObra = linea.EnObra(Contexto, devolucion);
            if (!linea.Recibida)
            {
                elemento.Precio = linea.PrecioPrevisto(Contexto, devolucion) ?? 0;
                elemento.Importe = elemento.Precio * linea.Cantidad;
            }

            // una línea recibida se consulta; una pendiente sólo se edita en cumplimentación o, enviada o recibiéndose, por el almacenero
            if (parametros.LeerPorId && elemento.ModoDeAcceso.HayPermisosDe(enumModoDeAccesoDeDatos.Gestor)
                && (linea.Recibida || !devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion) && (!Contexto.EsAlmacenero()
                    || !devolucion.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeDevolucionDeObra> { enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado, enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo }))))
                elemento.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor;
        }
    }
}
