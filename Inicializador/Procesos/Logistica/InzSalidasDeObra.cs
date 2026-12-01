using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestoresDeNegocio.Negocio;
using GestoresDeNegocio.Logistica;
using GestoresDeNegocio.Seguridad;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Logistica;
using Utilidades;
using static GestorDeElementos.Extensores.ExtensorDeParmetrosDeNegocio;

namespace Inicializador.Logistica
{
    // Flujo de las salidas de obra (ver ExtensorDeSalidasDeObra):
    //   DSO: En cumplimentación --(DSO: Cancelar)--> DSO: Cancelado
    //   DSO: En cumplimentación --(DSO: Solicitar)--> DSO: Solicitado --(DSO: Rechazar)--> DSO: Cancelado
    //   DSO: En cumplimentación --(DSO: Servido (Auto))--> DSO: Sirviendo --(DSO: Cerrar (Auto))--> DSO: Cerrado    (opción "Servir")
    //   DSO: Solicitado --(DSO: Servido lo solicitado (Auto))--> DSO: Sirviendo                                     (opción "Servir")
    //   DSO: En cumplimentación --(DSO: Al servir (Auto))--> DSO: Sirviendo                                        (servir una línea o parte)
    //   DSO: Solicitado --(DSO: Al servir lo solicitado (Auto))--> DSO: Sirviendo                                   (servir una línea o parte)
    // Sirve sólo quien tiene la característica de almacenero (permiso "CARACTERISTICA: Almacenero", ver Permisos)
    //   DSO: Sirviendo --(DSO: Cerrar)--> DSO: Cerrado
    public static class InzSalidasDeObra
    {
        public static readonly string n_dso = "DSO";

        public static void ModeloDeSalidasDeObra(ContextoSe contexto)
        {
            var tran = contexto.IniciarTransaccion();
            try
            {
                Estados(contexto);
                Transiciones(contexto);
                Tipos(contexto);
                Permisos(contexto);
                DefinirEtapas(contexto);
                contexto.Commit(tran);
            }
            catch (Exception ex)
            {
                contexto.Rollback(tran, ex);
                throw;
            }
        }

        public static readonly string n_estado_dso_en_cumplimentacion = $"{n_dso}: En cumplimentación";
        public static readonly string n_estado_dso_solicitado = $"{n_dso}: Solicitado";
        public static readonly string n_estado_dso_sirviendo = $"{n_dso}: Sirviendo";
        public static readonly string n_estado_dso_cerrado = $"{n_dso}: Cerrado";
        public static readonly string n_estado_dso_cancelado = $"{n_dso}: Cancelado";

        private static void Estados(ContextoSe contexto)
        {
            contexto.IniciarTraza("Estados de la salida de obra");
            try
            {
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.SalidaObra, n_estado_dso_en_cumplimentacion, inicial: true, orden: 10);
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.SalidaObra, n_estado_dso_solicitado, orden: 15);
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.SalidaObra, n_estado_dso_sirviendo, orden: 20);
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.SalidaObra, n_estado_dso_cerrado, terminado: true, orden: 30);
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.SalidaObra, n_estado_dso_cancelado, cancelado: true, orden: 90);
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }

        private static void DefinirEtapas(ContextoSe contexto)
        {
            var cumplimentacion = contexto.SeleccionarEstado<EstadoDeUnaSalidaDeObraDtm>(n_estado_dso_en_cumplimentacion).Id.ToString();
            enumNegocio.SalidaObra.ResetearParametro(contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion, cumplimentacion);

            var solicitado = contexto.SeleccionarEstado<EstadoDeUnaSalidaDeObraDtm>(n_estado_dso_solicitado).Id.ToString();
            enumNegocio.SalidaObra.ResetearParametro(contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado, solicitado);

            var sirviendo = contexto.SeleccionarEstado<EstadoDeUnaSalidaDeObraDtm>(n_estado_dso_sirviendo).Id.ToString();
            enumNegocio.SalidaObra.ResetearParametro(contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo, sirviendo);

            var cerrado = contexto.SeleccionarEstado<EstadoDeUnaSalidaDeObraDtm>(n_estado_dso_cerrado).Id.ToString();
            enumNegocio.SalidaObra.ResetearParametro(contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado, cerrado);

            var cancelado = contexto.SeleccionarEstado<EstadoDeUnaSalidaDeObraDtm>(n_estado_dso_cancelado).Id.ToString();
            enumNegocio.SalidaObra.ResetearParametro(contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Cancelacion, cancelado);
        }

        public static readonly string n_tran_dso_cancelar = $"{n_dso}: Cancelar";
        public static readonly string n_tran_dso_cerrar = $"{n_dso}: Cerrar";
        public static readonly string n_tran_dso_solicitar = $"{n_dso}: Solicitar";
        public static readonly string n_tran_dso_rechazar = $"{n_dso}: Rechazar";

        private static void Transiciones(ContextoSe contexto)
        {
            contexto.IniciarTraza("Transiciones de salidas de obra");
            try
            {
                // en cumplimentación --> cancelado (usuario o almacenero), sirviendo (del sistema: al servirlo todo o al servir una línea)
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, n_tran_dso_cancelar, n_estado_dso_en_cumplimentacion, n_estado_dso_cancelado, asunto: "Motivo de cancelación");
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, ExtensorDeSalidasDeObra.n_tran_dso_servido_auto, n_estado_dso_en_cumplimentacion, n_estado_dso_sirviendo, delSistema: true);
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, ExtensorDeSalidasDeObra.n_tran_dso_al_servir_auto, n_estado_dso_en_cumplimentacion, n_estado_dso_sirviendo, delSistema: true);

                // en cumplimentación --> solicitado (quien la cumplimenta la envía al almacén); solicitado --> cancelado (el almacén la rechaza),
                // sirviendo (del sistema: al servirlo todo o al servir una línea, sólo el almacenero)
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, n_tran_dso_solicitar, n_estado_dso_en_cumplimentacion, n_estado_dso_solicitado);
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, n_tran_dso_rechazar, n_estado_dso_solicitado, n_estado_dso_cancelado, asunto: "Motivo del rechazo");
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, ExtensorDeSalidasDeObra.n_tran_dso_servido_desde_solicitado_auto, n_estado_dso_solicitado, n_estado_dso_sirviendo, delSistema: true);
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, ExtensorDeSalidasDeObra.n_tran_dso_al_servir_lo_solicitado_auto, n_estado_dso_solicitado, n_estado_dso_sirviendo, delSistema: true);

                // sirviendo --> cerrado (del sistema al servirlo todo, o del usuario)
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, ExtensorDeSalidasDeObra.n_tran_dso_cerrar_auto, n_estado_dso_sirviendo, n_estado_dso_cerrado, delSistema: true);
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.SalidaObra, n_tran_dso_cerrar, n_estado_dso_sirviendo, n_estado_dso_cerrado, delSistema: false);
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }


        // Característica de almacenero: permiso funcional "CARACTERISTICA: Almacenero" (clase Caracteristica, tipo Acceso). Se asigna a un rol
        // (y éste a puestos) o como permiso directo de un puesto; quien lo tiene sirve las salidas de obra, añade líneas una vez solicitadas y
        // devuelve sobrantes. Lo crea también la inicialización del entorno (InzRolesFuncionales.DefinirCaracteristicas); aquí se asegura por si
        // se ejecutan los maestros de salidas de obra sin haberla repetido (CrearObtener no lo duplica)
        private static void Permisos(ContextoSe contexto)
        {
            contexto.IniciarTraza("Permisos de salidas de obra");
            try
            {
                GestorDePermisos.CrearObtener(contexto, enumCaracteristica.Almacenero);
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }
        public static readonly string n_dso_tipo_general = $"{n_dso}: General";
        public static readonly string n_dso_sigla_general = "DSO";

        private static void Tipos(ContextoSe contexto)
        {
            contexto.IniciarTraza("Tipos de salidas de obra");
            try
            {
                var estadoInicial = enumNegocio.SalidaObra.Estado(contexto, n_estado_dso_en_cumplimentacion);
                GestorDeTiposDeSalidaDeObra.PersistirTipo(contexto, n_dso_tipo_general, estadoInicial.Id, enumClaseDeLibro.POR_CG_TIPO, n_dso_sigla_general, permiteCrear: true, editarTrasCrear: true);
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }
    }
}
