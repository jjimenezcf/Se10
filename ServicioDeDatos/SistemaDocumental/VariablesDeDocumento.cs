using ServicioDeDatos.Elemento;
using ServicioDeDatos.Negocio;
using System.ComponentModel;
using Utilidades;

namespace ServicioDeDatos.SistemaDocumental
{

    public enum enumParametrosDeArchivadores
    {
        [Description("Indica la clave del sistema ConvertApi")]
        ARC_Clave_ConvertApi,
        [Description("Indica la ruta de soffice.exe (o de la carpeta de LibreOffice) con el que convertir docx a pdf; si no se encuentra se usa ConvertApi")]
        ARC_Ruta_LibreOffice,
        [Description("Indica si al importar un ZIP somete la descompresión")]
        ARC_Someter_Importar_ZIP,
        [Description("Indica para el negocio donde se encuentra, si el estado pertenece a la etapa documental")]
        NEGOCIO_Etapa_Documental,
        [Description("Indica si hay sincronización de archivos con alguna carpeta")]
        ARC_Sincronizacion_Habilitada,
        [Description("Indica la localización que se muestra en un archivo pdf firmado")]
        CER_Location,
        [Description("Indica el Sistema Informático en un archivo pdf firmado")]
        CER_Razon,
        [Description("Indica el id del tipo de archivador de copia de seguridad, que se usa como papelera de los archivos eliminados de un elemento (lo define InzArchivadores)")]
        ARC_Tipo_Papelera,
        [Description("Indica si al eliminar un archivo anexado a un elemento se envía a su papelera en vez de borrarlo")]
        ARC_Papelera_Habilitada,
        [Description("Indica los meses que se conserva un archivo en la papelera antes de que el trabajo de vaciar papeleras lo elimine")]
        ARC_Meses_En_Papelera,
    }

    public static class ParametrosDeArchivadores
    {
        public static string ClaveConvertApi => enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.ARC_Clave_ConvertApi).Valor;
        public static string RutaLibreOffice => enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.ARC_Ruta_LibreOffice, crearParametro: true, valorPorDefecto: @"C:\LibreOffice\program\soffice.exe").Valor;
        public static string LugarDeFirma => enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.CER_Location, crearParametro: true, valorPorDefecto: "España").Valor;
        public static string SistemaInformaticoQueFirma => enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.CER_Razon, crearParametro: true, valorPorDefecto: "Firmado por S.E.").Valor;

        // id del tipo de archivador de copia de seguridad / papelera; 0 si aún no se ha definido (ver GestorDeTiposDeArchivadores.IdTipoPapelera)
        // Si el parámetro aún no existe (no se ha pasado InzArchivadores) se define con el tipo BAK si ya existe en la BD
        public static int IdTipoPapelera
        {
            get
            {
                var parametro = enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.ARC_Tipo_Papelera, emitirError: false);
                if (parametro != null)
                    return parametro.Valor.Entero();

                var tipos = new ConsultaSql<ParametroDeNegocioDtm>($"SELECT ID as {nameof(ParametroDeNegocioDtm.Id)} FROM {Esquemas.SISDOC}.{Tablas.ARCHIVADOR_TIPO} WHERE SIGLA = '{ltrTipoArchivador.SiglasDeBackUp}'")
                    .LanzarConsulta(new Dapper.DynamicParameters());
                if (tipos.Count != 1)
                    return 0;

                return enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.ARC_Tipo_Papelera, crearParametro: true, valorPorDefecto: tipos[0].Id).Valor.Entero();
            }
        }
        public static bool PapeleraHabilitada => enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.ARC_Papelera_Habilitada, crearParametro: true, valorPorDefecto: true).Valor.EsTrue();
        public static int MesesEnPapelera => enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.ARC_Meses_En_Papelera, crearParametro: true, valorPorDefecto: 6).Valor.Entero();

    }

}
