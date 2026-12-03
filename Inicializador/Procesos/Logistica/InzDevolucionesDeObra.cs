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
    // Flujo de las devoluciones de obra (ver ExtensorDeDevolucionesDeObra):
    //   DDO: En cumplimentación --(DDO: Cancelar)--> DDO: Cancelado
    //   DDO: En cumplimentación --(DDO: Enviar)--> DDO: Enviado --(DDO: Rechazar)--> DDO: Cancelado
    //   DDO: Recibiendo --(DDO: Cerrar)--> DDO: Cerrado
    // Del sistema, una por cada cambio de etapa: el código transita por etapas (TransitarALaEtapa), nunca por el nombre de la transición, que
    // sólo está aquí. Al recibir (todo o una línea) desde cumplimentación se encadenan las dos primeras; recibido todo, la tercera
    //   DDO: En cumplimentación --(DDO: Enviar (Auto))--> DDO: Enviado
    //   DDO: Enviado --(DDO: Recibir (Auto))--> DDO: Recibiendo
    //   DDO: Recibiendo --(DDO: Cerrar (Auto))--> DDO: Cerrado
    // Recibe sólo quien tiene la característica de almacenero (permiso "CARACTERISTICA: Almacenero", ver Permisos)
    public static class InzDevolucionesDeObra
    {
        public static readonly string n_ddo = "DDO";

        public static void ModeloDeDevolucionesDeObra(ContextoSe contexto)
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

        public static readonly string n_estado_ddo_en_cumplimentacion = $"{n_ddo}: En cumplimentación";
        public static readonly string n_estado_ddo_enviado = $"{n_ddo}: Enviado";
        public static readonly string n_estado_ddo_recibiendo = $"{n_ddo}: Recibiendo";
        public static readonly string n_estado_ddo_cerrado = $"{n_ddo}: Cerrado";
        public static readonly string n_estado_ddo_cancelado = $"{n_ddo}: Cancelado";

        private static void Estados(ContextoSe contexto)
        {
            contexto.IniciarTraza("Estados de la devolución de obra");
            try
            {
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.DevolucionObra, n_estado_ddo_en_cumplimentacion, inicial: true, orden: 10);
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.DevolucionObra, n_estado_ddo_enviado, orden: 15);
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.DevolucionObra, n_estado_ddo_recibiendo, orden: 20);
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.DevolucionObra, n_estado_ddo_cerrado, terminado: true, orden: 30);
                GestorDeEstados.PersistirEstado(contexto, enumNegocio.DevolucionObra, n_estado_ddo_cancelado, cancelado: true, orden: 90);
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }

        private static void DefinirEtapas(ContextoSe contexto)
        {
            var cumplimentacion = contexto.SeleccionarEstado<EstadoDeUnaDevolucionDeObraDtm>(n_estado_ddo_en_cumplimentacion).Id.ToString();
            enumNegocio.DevolucionObra.ResetearParametro(contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion, cumplimentacion);

            var enviado = contexto.SeleccionarEstado<EstadoDeUnaDevolucionDeObraDtm>(n_estado_ddo_enviado).Id.ToString();
            enumNegocio.DevolucionObra.ResetearParametro(contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado, enviado);

            var recibiendo = contexto.SeleccionarEstado<EstadoDeUnaDevolucionDeObraDtm>(n_estado_ddo_recibiendo).Id.ToString();
            enumNegocio.DevolucionObra.ResetearParametro(contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo, recibiendo);

            var cerrado = contexto.SeleccionarEstado<EstadoDeUnaDevolucionDeObraDtm>(n_estado_ddo_cerrado).Id.ToString();
            enumNegocio.DevolucionObra.ResetearParametro(contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado, cerrado);

            var cancelado = contexto.SeleccionarEstado<EstadoDeUnaDevolucionDeObraDtm>(n_estado_ddo_cancelado).Id.ToString();
            enumNegocio.DevolucionObra.ResetearParametro(contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Cancelacion, cancelado);
        }

        public static readonly string n_tran_ddo_cancelar = $"{n_ddo}: Cancelar";
        public static readonly string n_tran_ddo_cerrar = $"{n_ddo}: Cerrar";
        public static readonly string n_tran_ddo_enviar = $"{n_ddo}: Enviar";
        public static readonly string n_tran_ddo_rechazar = $"{n_ddo}: Rechazar";
        public static readonly string n_tran_ddo_reabrir = $"{n_ddo}: Reabrir";

        // del sistema: una por cada cambio de etapa (el código transita con TransitarALaEtapa, ver ExtensorDeDevolucionesDeObra.PasarARecibiendo)
        public static readonly string n_tran_ddo_enviar_auto = $"{n_ddo}: Enviar (Auto)";
        public static readonly string n_tran_ddo_recibir_auto = $"{n_ddo}: Recibir (Auto)";
        public static readonly string n_tran_ddo_cerrar_auto = $"{n_ddo}: Cerrar (Auto)";

        private static void Transiciones(ContextoSe contexto)
        {
            contexto.IniciarTraza("Transiciones de devoluciones de obra");
            try
            {
                // en cumplimentación --> cancelado (usuario o almacenero); enviado (quien la cumplimenta la envía al almacén, o el sistema al
                // empezar a recibirla el almacenero)
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.DevolucionObra, n_tran_ddo_cancelar, n_estado_ddo_en_cumplimentacion, n_estado_ddo_cancelado, asunto: "Motivo de cancelación");
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.DevolucionObra, n_tran_ddo_enviar, n_estado_ddo_en_cumplimentacion, n_estado_ddo_enviado);
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.DevolucionObra, n_tran_ddo_enviar_auto, n_estado_ddo_en_cumplimentacion, n_estado_ddo_enviado, delSistema: true);

                // enviado --> cancelado (el almacén la rechaza), recibiendo (del sistema: al recibirlo todo o al recibir una línea, sólo el almacenero)
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.DevolucionObra, n_tran_ddo_rechazar, n_estado_ddo_enviado, n_estado_ddo_cancelado, asunto: "Motivo del rechazo");
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.DevolucionObra, n_tran_ddo_recibir_auto, n_estado_ddo_enviado, n_estado_ddo_recibiendo, delSistema: true);

                // recibiendo --> cerrado (del sistema al recibirlo todo, o del usuario)
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.DevolucionObra, n_tran_ddo_cerrar_auto, n_estado_ddo_recibiendo, n_estado_ddo_cerrado, delSistema: true);
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.DevolucionObra, n_tran_ddo_cerrar, n_estado_ddo_recibiendo, n_estado_ddo_cerrado, delSistema: false);

                // cerrado --> recibiendo (del usuario, sólo el almacenero: reabrirla para recibir lo que quedó pendiente o anular recepciones); sale
                // de un estado terminado, así que no se deduce del flujo y se da expresamente al rol de gestor (ver Permisos)
                GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.DevolucionObra, n_tran_ddo_reabrir, n_estado_ddo_cerrado, n_estado_ddo_recibiendo, delSistema: false, asunto: "Por qué se reabre el documento");
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }

        // Característica de almacenero: quien la tiene recibe las devoluciones de obra, añade líneas una vez enviadas y anula recepciones. La
        // crea también la inicialización del entorno (InzRolesFuncionales.DefinirCaracteristicas); aquí se asegura por si se ejecutan los
        // maestros de devoluciones de obra sin haberla repetido (CrearObtener no la duplica).
        // Roles del tipo general (ver InzRolesDelTipo):
        //   - "Devolución de obra: (Gestor) DDO: General": gestor del tipo, los estados en cumplimentación, enviado y recibiendo y las
        //     transiciones del usuario (cancelar, enviar, rechazar, cerrar y reabrir)
        //   - "Devolución de obra: (Consultor) DDO: General": consultor del tipo
        private static void Permisos(ContextoSe contexto)
        {
            contexto.IniciarTraza("Permisos de devoluciones de obra");
            try
            {
                GestorDePermisos.CrearObtener(contexto, enumCaracteristica.Almacenero);

                InzRolesDelTipo.CrearRoles(contexto, enumNegocio.DevolucionObra, n_ddo_tipo_general,
                    estadosDelGestor: new[] { n_estado_ddo_en_cumplimentacion, n_estado_ddo_enviado, n_estado_ddo_recibiendo },
                    transicionesDelGestor: new[] { n_tran_ddo_cancelar, n_tran_ddo_enviar, n_tran_ddo_rechazar, n_tran_ddo_cerrar, n_tran_ddo_reabrir });
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }

        public static readonly string n_ddo_tipo_general = $"{n_ddo}: General";
        public static readonly string n_ddo_sigla_general = "DDO";

        private static void Tipos(ContextoSe contexto)
        {
            contexto.IniciarTraza("Tipos de devoluciones de obra");
            try
            {
                var estadoInicial = enumNegocio.DevolucionObra.Estado(contexto, n_estado_ddo_en_cumplimentacion);
                GestorDeTiposDeDevolucionDeObra.PersistirTipo(contexto, n_ddo_tipo_general, estadoInicial.Id, enumClaseDeLibro.POR_CG_TIPO, n_ddo_sigla_general, permiteCrear: true, editarTrasCrear: true);
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }
    }
}
