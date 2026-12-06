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

    public class GestorDeSalidasDeObra : GestorDeElementos<ContextoSe, SalidaDeObraDtm, SalidaDeObraDto>
    {
        public class MapearSalidaDeObra : Profile
        {
            public MapearSalidaDeObra()
            {
                CreateMap<SalidaDeObraDtm, SalidaDeObraDto>()
                .ForMember(dto => dto.Tipo, dtm => dtm.MapFrom(dtm => dtm.Tipo.Expresion))
                .ForMember(dto => dto.Cg, dtm => dtm.MapFrom(dtm => dtm.Cg.Expresion))
                .ForMember(dto => dto.Estado, dtm => dtm.MapFrom(dtm => dtm.Estado.Nombre))
                .ForMember(dto => dto.Almacen, dtm => dtm.MapFrom(dtm => dtm.Almacen.Expresion))
                .ForMember(dto => dto.Expediente, dtm => dtm.MapFrom(dtm => dtm.Expediente == null ? null : dtm.Expediente.Expresion))
                .ForMember(dto => dto.Solicitado, dtm => dtm.Ignore())
                .ForMember(dto => dto.Servido, dtm => dtm.Ignore())
                .ForMember(dto => dto.Devuelto, dtm => dtm.Ignore())
                .ForMember(dto => dto.Pendiente, dtm => dtm.Ignore())
                .ForMember(dto => dto.ValorEnObra, dtm => dtm.Ignore())
                .ForMember(dto => dto.EsAlmacenero, dtm => dtm.Ignore());

                CreateMap<SalidaDeObraDto, SalidaDeObraDtm>()
                .ForMember(dtm => dtm.Cg, dto => dto.Ignore())
                .ForMember(dtm => dtm.Tipo, dto => dto.Ignore())
                .ForMember(dtm => dtm.Estado, dto => dto.Ignore())
                .ForMember(dtm => dtm.Almacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.Expediente, dto => dto.Ignore());
            }
        }

        public override enumNegocio Negocio => enumNegocio.SalidaObra;

        public override IGestorDeTipos GestorDeTipos => GestorDeTiposDeSalidaDeObra.Gestor(Contexto, Contexto.Mapeador);

        public GestorDeSalidasDeObra(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeSalidasDeObra Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeSalidasDeObra(contexto, mapeador);
        }

        // el centro gestor es el del almacén del que sale
        protected override void DespuesDeMapearElRegistro(SalidaDeObraDto dto, SalidaDeObraDtm salida, ParametrosDeNegocio opciones)
        {
            salida.IdCg = salida.Almacen(Contexto).IdCg;
        }

        protected override IQueryable<SalidaDeObraDtm> AplicarJoins(IQueryable<SalidaDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            return consulta.Include(x => x.Almacen)
                           .Include(x => x.Expediente);
        }

        protected override IQueryable<SalidaDeObraDtm> AplicarFiltros(IQueryable<SalidaDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarFiltros(consulta, filtros, parametros);
            consulta = consulta.FiltroPorUnitario(Contexto, filtros);
            return consulta;
        }

        protected override IQueryable<SalidaDeObraDtm> AplicarSeguridad(IQueryable<SalidaDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarSeguridad(consulta, filtros, parametros);
            if (!Contexto.DatosDeConexion.EsAdministrador)
            {
                consulta = FiltrarPorSeguridad.DeTipo<SalidaDeObraDtm, TipoDeSalidaDeObraDtm, PermisoDeLaSalidaDeObraDtm>(Contexto, Negocio, consulta);
                consulta = FiltrarPorSeguridad.DeCg<SalidaDeObraDtm, PermisoDeLaSalidaDeObraDtm>(Contexto, Negocio, consulta);
            }
            return consulta;
        }

        // La cabecera sólo se modifica o se borra en cumplimentación; lo que cambia el sistema al transitar o al ejecutar una acción sí se guarda.
        // Al crearla o modificarla el expediente ha de estar en una etapa en la que se le puedan asociar presupuestos o en ejecución, y ser de la
        // misma sociedad que el almacén
        protected override void AntesDePersistir(SalidaDeObraDtm salida, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(salida, parametros);
            // lo que graba el sistema al ejecutar una acción, o al cambiar de estado (con la fecha de solicitud que le haya asignado
            // AntesDeTransitar), no pasa estas validaciones; lo editado que se guarda antes de transitar sí
            if (parametros.EstaEjecutandoUnaAccion || parametros.Parametros.LeerValor(ltrDeUnaSalidaDeObra.AsignandoFechasAlTransitar, false))
                return;

            if (parametros.Modificando || parametros.Eliminando)
            {
                var enBd = (SalidaDeObraDtm)parametros.registroEnBd;
                if (!enBd.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion))
                    GestorDeErrores.Emitir($"La {enumNegocio.SalidaObra.Singular(true)} '{enBd.Referencia}' no se puede {(parametros.Eliminando ? "borrar" : "modificar")} por no estar {enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion.Nombre(true)}");
            }

            if (parametros.Insertando || parametros.Modificando)
            {
                if (salida.IdExpediente is null || salida.IdExpediente == 0)
                    GestorDeErrores.Emitir($"Ha de indicar el expediente a cuya obra va la {enumNegocio.SalidaObra.Singular(true)}");
                salida.Expediente = null;
                salida.ValidarExpediente(Contexto, parametros.Insertando ? "crear la salida de obra" : "modificar la salida de obra");
                salida.ValidarSociedad(Contexto);
                // las fechas indicadas (pueden venir vacías): "Solicitado el" no puede estar en un periodo cerrado ni ser posterior a
                // "Entregarla el" (al modificar, sólo si cambian)
                // "Solicitado el" vacía se asigna al solicitarla o al pasar a sirviendo (ver AntesDeTransitar)
                salida.ValidarFechasDeLaSolicitud(Contexto, parametros.Modificando ? (SalidaDeObraDtm)parametros.registroEnBd : null);
            }
        }

        protected override SalidaDeObraDtm AntesDeTransitar(SalidaDeObraDtm salida, TransicionDtm transicion, Dictionary<string, object> parametros)
        {
            salida = base.AntesDeTransitar(salida, transicion, parametros);
            // al persistir el cambio de estado se graban las fechas que se asignen aquí sin validar la cabecera (ver AntesDePersistir)
            parametros[ltrDeUnaSalidaDeObra.AsignandoFechasAlTransitar] = true;

            // DSO: Solicitar: se envía al almacén lo pendiente; sin nada que servir no se puede enviar. "Solicitado el" es obligatoria: si no
            // se indicó se solicita hoy
            if (transicion.DestinoEstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado.Estados()))
            {
                if (!salida.Detalles<LineaDeUnaSalidaDeObraDtm>(Contexto, usarLaCache: false).Any(l => !l.Servida(Contexto)))
                    GestorDeErrores.Emitir($"La {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' no tiene líneas que pedir, no se puede solicitar");
                salida.AsignarLaFechaDeSolicitud(Contexto, validar: true);
            }
            // al empezar a servir (desde cumplimentación o desde solicitado), si no tiene fecha de solicitud se le asigna la de hoy. Reabrir una
            // salida cerrada (DSO: Cerrado --> DSO: Sirviendo) es para volver a mover stock (servir, anular salidas, devolver o anular sobrantes):
            // sólo el almacenero, igual que esas operaciones
            else if (transicion.DestinoEstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo.Estados()))
            {
                if (transicion.OrigenEstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado.Estados()))
                    salida.ValidarQueEsAlmacenero(Contexto, $"reabrir la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}'");
                salida.AsignarLaFechaDeSolicitud(Contexto, validar: false);
            }
            else if (transicion.DestinoEstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cancelacion.Estados()))
                salida.AntesDeCancelar(Contexto);
            else if (transicion.DestinoEstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado.Estados()))
                salida.AntesDeCerrar(Contexto);

            return salida;
        }

        protected override void DespuesDeMapearElElemento(SalidaDeObraDtm salida, SalidaDeObraDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(salida, elemento, parametros);
            if (!parametros.LeerPorId)
                return;

            // en euros (ver ExtensorDeSalidasDeObra.ValoresDeLaCabecera)
            (elemento.Solicitado, elemento.Servido, elemento.Devuelto, elemento.Pendiente) = salida.ValoresDeLaCabecera(Contexto);
            elemento.ValorEnObra = salida.ValorEnObra(Contexto);
            elemento.EsAlmacenero = Contexto.EsAlmacenero();

            // la cabecera sólo se edita en cumplimentación (ver AntesDePersistir): en el resto se consulta, aunque se puede transitar y, mientras
            // se sirve, servir líneas y devolver sobrante desde las acciones de las líneas
            if (elemento.ModoDeAcceso.HayPermisosDe(enumModoDeAccesoDeDatos.Gestor)
                && !salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion))
                elemento.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor;
        }

        //------------------------------------------------------------------------------------------------------------- impresión

        // Documento de salida de obra (ver ReporteDeSalidaDeObra): se genera su pdf, se sube al servidor documental y se anexa a los archivos de
        // la salida, como la oferta del documento de venta (GestorDeVentas.ImprimirOferta)
        private static string NombreDelDocumento(SalidaDeObraDtm salida) => $"SalidaDeObra-{salida.Referencia}.pdf".NormalizarFichero();

        public static void ImprimirSalida(ContextoSe contexto, SalidaDeObraDtm salida)
        {
            var nombrePropuesto = salida.ProponerNombreDeArchivo(contexto, NombreDelDocumento(salida));
            var rutaConFichero = Path.Combine(GestorDeVariables.RutaDeDescarga, nombrePropuesto);
            var rpt = new GeneradorDeSalidaDeObraRpt(contexto, salida).ObtenerInformacionDeRpt(plantilla: null);
            new ReporteDeSalidaDeObra(rpt).GeneratePdf(rutaConFichero);
            var idArchivo = ServidorDocumental.SubirArchivo(contexto, rutaConFichero, sanitizar: false);
            GestorDeVinculos.Vincular(contexto, enumNegocio.SalidaObra, enumNegocio.Archivos, salida.Id, idArchivo);
        }

    }

}
