using GestorDeElementos.Extensores;
using GestoresDeNegocio.SistemaDocumental;
using ServicioDeDatos;
using ServicioDeDatos.Negocio;
using ServicioDeDatos.SistemaDocumental;
using Utilidades;

namespace Inicializador.SistemaDocumental
{
    // Maestros del negocio de archivadores. Se ejecuta al inicializar el entorno, tras definir los menús (ArbolDeMenuController)
    public static class InzArchivadores
    {
        public static void DefinirArchivadores(ContextoSe contexto)
        {
            var tran = contexto.IniciarTransaccion();
            contexto.IniciarTraza("Maestros de archivadores");
            try
            {
                DefinirPapelera(contexto);
                contexto.Commit(tran);
            }
            catch
            {
                contexto.Rollback(tran);
                throw;
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }

        // La papelera de un elemento es un archivador del tipo de copia de seguridad (BAK) vinculado a él: al eliminar un archivo anexado,
        // en vez de borrarlo se lleva a ese archivador (ver ExtensorDePapeleras)
        private static void DefinirPapelera(ContextoSe contexto)
        {
            // tipo BAK y su id en ARC_Tipo_Papelera
            GestorDeTiposDeArchivadores.DefinirTipoPapelera(contexto);

            // se crean con su valor por defecto sólo si no existen: si en un cliente se cambian, se respeta su valor
            // (con el contexto: ParametroDeNegocioSql usa otra conexión y, con una BD nueva, se bloquea contra la transacción en curso)
            enumNegocio.Archivador.LeerCrearParametro(contexto, enumParametrosDeArchivadores.ARC_Papelera_Habilitada, true.ToString());
            enumNegocio.Archivador.LeerCrearParametro(contexto, enumParametrosDeArchivadores.ARC_Meses_En_Papelera, 6.ToString());
        }
    }
}
