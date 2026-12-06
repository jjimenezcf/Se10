using System;
using ServicioDeDatos;
using Utilidades;
using ValidacionesBase;

namespace TestLogistica
{
    // Ejecución de las pruebas de logística con el entorno común (Inicializaciones): la aplicación web sin arrancarla
    public static class Entorno
    {
        // Contexto del administrador en modo test, en un ámbito nuevo: un Commit de los gestores no confirma nada (ver ExtensorDeContexto.Commit)
        public static ContextoSe CrearContexto()
        {
            Inicializaciones.NuevoAmbito();
            return Inicializaciones.CrearContextoParaUsuario(ContextoSe.Login_Admin);
        }

        // Ejecuta la prueba en una transacción que siempre se deshace: la BD queda como estaba
        public static void EjecutarConRollback(string nombre, Action<ContextoSe, Informe> prueba)
        {
            var informe = new Informe(nombre);
            var contexto = CrearContexto();
            var transaccion = contexto.IniciarTransaccion();
            try
            {
                prueba(contexto, informe);
            }
            catch (Exception e)
            {
                informe.Excepcion(e);
            }
            finally
            {
                contexto.Rollback(transaccion);
                ServicioDeCaches.EliminarTodas();
                informe.Resumen();
                Console.WriteLine("Rollback realizado: la BD queda como estaba.");
            }
        }

        // Maestros de salidas de obra (estados, transiciones, tipos, permisos, etapas y roles del tipo) grabados en la BD, como la opción
        // "Maestros de salidas de obra" de la web (SalidasDeObraController.MaestrosDeSalidasDeObra): fuera del modo test para que su Commit
        // confirme. Es idempotente
        // Maestros de devoluciones de obra, como la opción "Maestros de devoluciones de obra" de la web
        // (DevolucionesDeObraController): fuera del modo test para que su Commit confirme. Es idempotente
        public static void MaestrosDeDevolucionesDeObra() => Maestros("devoluciones de obra", Inicializador.Logistica.InzDevolucionesDeObra.ModeloDeDevolucionesDeObra);

        public static void MaestrosDeSalidasDeObra() => Maestros("salidas de obra", Inicializador.Logistica.InzSalidasDeObra.ModeloDeSalidasDeObra);

        private static void Maestros(string de, Action<ContextoSe> inicializar)
        {
            var contexto = CrearContexto();
            contexto.Test = false;
            try
            {
                inicializar(contexto);
                Console.WriteLine($"Maestros de {de} inicializados en la BD.");
            }
            catch (Exception e)
            {
                Console.WriteLine($"No se han podido inicializar los maestros de {de}: {e.GetBaseException().Message}");
            }
            finally
            {
                contexto.Test = true;
                ServicioDeCaches.EliminarTodas();
            }
        }
    }
}
