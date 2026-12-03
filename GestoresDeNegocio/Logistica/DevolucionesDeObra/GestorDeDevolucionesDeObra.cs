using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ServicioDeDatos;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Utilidades;
using System.Linq;
using System.Collections.Generic;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Logistica;
using ModeloDeDto.Logistica;
using System.IO;
using GestoresDeNegocio.Entorno;
using GestoresDeNegocio.SistemaDocumental;
using QuestPDF.Fluent;
using ServicioDeReportes.Logistica;
using Gestor.Errores;
using ServicioDeDatos.Seguridad;

namespace GestoresDeNegocio.Logistica
{

    public class GestorDeDevolucionesDeObra : GestorDeElementos<ContextoSe, DevolucionDeObraDtm, DevolucionDeObraDto>
    {
        public class MapearDevolucionDeObra : Profile
        {
            public MapearDevolucionDeObra()
            {
                CreateMap<DevolucionDeObraDtm, DevolucionDeObraDto>()
                .ForMember(dto => dto.Tipo, dtm => dtm.MapFrom(dtm => dtm.Tipo.Expresion))
                .ForMember(dto => dto.Cg, dtm => dtm.MapFrom(dtm => dtm.Cg.Expresion))
                .ForMember(dto => dto.Estado, dtm => dtm.MapFrom(dtm => dtm.Estado.Nombre))
                .ForMember(dto => dto.Almacen, dtm => dtm.MapFrom(dtm => dtm.Almacen.Expresion))
                .ForMember(dto => dto.Expediente, dtm => dtm.MapFrom(dtm => dtm.Expediente == null ? null : dtm.Expediente.Expresion))
                .ForMember(dto => dto.ADevolver, dtm => dtm.Ignore())
                .ForMember(dto => dto.Recibido, dtm => dtm.Ignore())
                .ForMember(dto => dto.Pendiente, dtm => dtm.Ignore())
                .ForMember(dto => dto.EsAlmacenero, dtm => dtm.Ignore());

                CreateMap<DevolucionDeObraDto, DevolucionDeObraDtm>()
                .ForMember(dtm => dtm.Cg, dto => dto.Ignore())
                .ForMember(dtm => dtm.Tipo, dto => dto.Ignore())
                .ForMember(dtm => dtm.Estado, dto => dto.Ignore())
                .ForMember(dtm => dtm.Almacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.Expediente, dto => dto.Ignore());
            }
        }

        public override enumNegocio Negocio => enumNegocio.DevolucionObra;

        public override IGestorDeTipos GestorDeTipos => GestorDeTiposDeDevolucionDeObra.Gestor(Contexto, Contexto.Mapeador);

        public GestorDeDevolucionesDeObra(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeDevolucionesDeObra Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeDevolucionesDeObra(contexto, mapeador);
        }

        // el centro gestor es el del almacén al que vuelve el material
        protected override void DespuesDeMapearElRegistro(DevolucionDeObraDto dto, DevolucionDeObraDtm devolucion, ParametrosDeNegocio opciones)
        {
            devolucion.IdCg = devolucion.Almacen(Contexto).IdCg;
        }

        protected override IQueryable<DevolucionDeObraDtm> AplicarJoins(IQueryable<DevolucionDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            return consulta.Include(x => x.Almacen)
                           .Include(x => x.Expediente);
        }

        protected override IQueryable<DevolucionDeObraDtm> AplicarFiltros(IQueryable<DevolucionDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarFiltros(consulta, filtros, parametros);
            consulta = consulta.FiltroPorUnitario(Contexto, filtros);
            return consulta;
        }

        protected override IQueryable<DevolucionDeObraDtm> AplicarSeguridad(IQueryable<DevolucionDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarSeguridad(consulta, filtros, parametros);
            if (!Contexto.DatosDeConexion.EsAdministrador)
            {
                consulta = FiltrarPorSeguridad.DeTipo<DevolucionDeObraDtm, TipoDeDevolucionDeObraDtm, PermisoDeLaDevolucionDeObraDtm>(Contexto, Negocio, consulta);
                consulta = FiltrarPorSeguridad.DeCg<DevolucionDeObraDtm, PermisoDeLaDevolucionDeObraDtm>(Contexto, Negocio, consulta);
            }
            return consulta;
        }

        // La cabecera sólo se modifica o se borra en cumplimentación; lo que cambia el sistema al transitar o al ejecutar una acción sí se guarda.
        // Al crearla o modificarla el expediente ha de estar en una etapa en la que se le puedan asociar presupuestos o en ejecución, y ser de la
        // misma sociedad que el almacén
        protected override void AntesDePersistir(DevolucionDeObraDtm devolucion, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(devolucion, parametros);
            // lo que graba el sistema al ejecutar una acción o al cambiar de estado no pasa estas validaciones; lo editado que se guarda antes
            // de transitar sí
            if (parametros.EstaEjecutandoUnaAccion || parametros.Parametros.LeerValor(ltrDeUnaDevolucionDeObra.PersistiendoElCambioDeEstado, false))
                return;

            if (parametros.Modificando || parametros.Eliminando)
            {
                var enBd = (DevolucionDeObraDtm)parametros.registroEnBd;
                if (!enBd.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion))
                    GestorDeErrores.Emitir($"La {enumNegocio.DevolucionObra.Singular(true)} '{enBd.Referencia}' no se puede {(parametros.Eliminando ? "borrar" : "modificar")} por no estar {enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion.Nombre(true)}");
            }

            if (parametros.Insertando || parametros.Modificando)
            {
                if (devolucion.IdExpediente is null || devolucion.IdExpediente == 0)
                    GestorDeErrores.Emitir($"Ha de indicar el expediente de cuya obra vuelve el material de la {enumNegocio.DevolucionObra.Singular(true)}");
                devolucion.Expediente = null;
                devolucion.ValidarExpediente(Contexto, parametros.Insertando ? "crear la devolución de obra" : "modificar la devolución de obra");
                devolucion.ValidarSociedad(Contexto);
                devolucion.ValidarFechaDeDevolucion(Contexto, parametros.Modificando ? (DevolucionDeObraDtm)parametros.registroEnBd : null);
            }
        }

        protected override DevolucionDeObraDtm AntesDeTransitar(DevolucionDeObraDtm devolucion, TransicionDtm transicion, Dictionary<string, object> parametros)
        {
            devolucion = base.AntesDeTransitar(devolucion, transicion, parametros);
            // al persistir el cambio de estado no se valida la cabecera (ver AntesDePersistir)
            parametros[ltrDeUnaDevolucionDeObra.PersistiendoElCambioDeEstado] = true;

            // DDO: Enviar: se envía al almacén lo pendiente; sin nada que recibir no se puede enviar
            if (transicion.DestinoEstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado.Estados()))
            {
                if (!devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(Contexto, usarLaCache: false).Any(l => !l.Recibida))
                    GestorDeErrores.Emitir($"La {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' no tiene líneas que devolver, no se puede enviar");

                // sin fecha de devolución, se devuelve el día que se envía: queda en la cabecera (la graba GestorDeHitos al persistir el cambio de estado)
                if (devolucion.DevueltoEl == null)
                    devolucion.DevueltoEl = System.DateTime.Today;
            }
            else if (transicion.DestinoEstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cancelacion.Estados()))
                devolucion.AntesDeCancelar(Contexto);
            else if (transicion.DestinoEstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado.Estados()))
                devolucion.AntesDeCerrar(Contexto);
            // reabrir una devolución cerrada (DDO: Cerrado --> DDO: Recibiendo) es para volver a mover stock (recibir lo pendiente, anular
            // recepciones): sólo el almacenero, igual que esas operaciones
            else if (transicion.OrigenEstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado.Estados())
                && transicion.DestinoEstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo.Estados()))
                devolucion.ValidarQueEsAlmacenero(Contexto, $"reabrir la {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}'");

            return devolucion;
        }

        protected override void DespuesDeMapearElElemento(DevolucionDeObraDtm devolucion, DevolucionDeObraDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(devolucion, elemento, parametros);
            if (!parametros.LeerPorId)
                return;

            // en euros (ver ExtensorDeDevolucionesDeObra.ValoresDeLaCabecera)
            (elemento.ADevolver, elemento.Recibido, elemento.Pendiente) = devolucion.ValoresDeLaCabecera(Contexto);
            elemento.EsAlmacenero = Contexto.EsAlmacenero();

            // la cabecera sólo se edita en cumplimentación (ver AntesDePersistir): en el resto se consulta, aunque se puede transitar y, mientras
            // se recibe, recibir líneas y anular recepciones desde las acciones de las líneas
            if (elemento.ModoDeAcceso.HayPermisosDe(enumModoDeAccesoDeDatos.Gestor)
                && !devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion))
                elemento.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor;
        }

        //------------------------------------------------------------------------------------------------------------- material en la obra

        /// <summary>
        /// Lo que hay de un material en la obra de un expediente a una fecha (sin fecha, hoy) y el precio medio ponderado al que entraría en el
        /// almacén si se devolviera ese día (null si no ha entrado nada en la obra); ver ExtensorDeDevolucionesDeObra.StockYPmpEnObra. Lo pide la
        /// modal de las líneas al elegir el material o cambiar la fecha (DevolucionesDeObraController.epObtenerStockyPmp). Exige acceso al
        /// expediente
        /// </summary>
        public (decimal stock, decimal? pmp) ObtenerStockyPmp(int idExpediente, int idUnitario, System.DateTime? fecha)
        {
            if (idExpediente == 0)
                GestorDeErrores.Emitir("Ha de indicar el expediente de la obra");
            if (idUnitario == 0)
                GestorDeErrores.Emitir("Ha de indicar el material");
            if (ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.Expediente, idExpediente) == enumModoDeAccesoDeDatos.SinPermiso)
                GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene acceso al expediente");
            return ExtensorDeDevolucionesDeObra.StockYPmpEnObra(Contexto, idExpediente, idUnitario, (fecha ?? System.DateTime.Today).Date);
        }

        //------------------------------------------------------------------------------------------------------------- impresión

        // Documento de devolución de obra (ver ReporteDeDevolucionDeObra): se genera su pdf, se sube al servidor documental y se anexa a los
        // archivos de la devolución, como el de la salida de obra (GestorDeSalidasDeObra.ImprimirSalida)
        private static string NombreDelDocumento(DevolucionDeObraDtm devolucion) => $"DevolucionDeObra-{devolucion.Referencia}.pdf".NormalizarFichero();

        public static void ImprimirDevolucion(ContextoSe contexto, DevolucionDeObraDtm devolucion)
        {
            var nombrePropuesto = devolucion.ProponerNombreDeArchivo(contexto, NombreDelDocumento(devolucion));
            var rutaConFichero = Path.Combine(GestorDeVariables.RutaDeDescarga, nombrePropuesto);
            var rpt = new GeneradorDeDevolucionDeObraRpt(contexto, devolucion).ObtenerInformacionDeRpt(plantilla: null);
            new ReporteDeDevolucionDeObra(rpt).GeneratePdf(rutaConFichero);
            var idArchivo = ServidorDocumental.SubirArchivo(contexto, rutaConFichero, sanitizar: false);
            GestorDeVinculos.Vincular(contexto, enumNegocio.DevolucionObra, enumNegocio.Archivos, devolucion.Id, idArchivo);
        }

    }

}
