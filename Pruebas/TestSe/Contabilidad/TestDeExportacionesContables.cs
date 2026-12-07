using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestorDeElementos.Extensores.Contabilidad;
using PruebasDeIntegracion;
using ServicioDeDatos;
using ServicioDeDatos.Contabilidad;
using ServicioDeDatos.Terceros;
using Utilidades;
using ValidacionesBase;

namespace TestContabilidad
{
    // Cierre contable de una muestra de preasientos de la BD de test hacia cada sistema contable (Ncs, ContaSol, Odoo y Holded), para revisar
    // los ficheros que se le entregarían a la contabilidad. Se toman los últimos preasientos de cada clase (negocio referenciado) de una sociedad,
    // la sociedad se configura con el sistema contable de la prueba y se generan los ficheros con el mismo generador que usa el cierre
    // (LoteContableConNcs, LoteContableConContasol, LoteContableConOdoo y LoteContableConHolded), sin transitar los preasientos ni crear el lote.
    // Los ficheros se copian a <CarpetaDeResultados>/CierresContables/<fecha y hora de la ejecución>/<sistema>. Todo se hace en una transacción que
    // se deshace al terminar: la BD queda como estaba (también la configuración contable de la sociedad).
    // Si un preasiento de la muestra no se puede generar (datos antiguos o configuración que le falta, por ejemplo los impuestos de Odoo), se
    // informa del motivo y se genera el resto; la prueba falla si no se ha podido generar ninguno
    public class TestDeExportacionesContables
    {
        // una carpeta por ejecución del programa: si se lanzan todas, los cuatro sistemas quedan juntos
        private static readonly string Ejecucion = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");

        private const int MaximoDeCandidatosPorClase = 50;

        [Prueba]
        public void CierreContableEnNcs() => GenerarCierre(enumSistemaContable.NCS);

        [Prueba]
        public void CierreContableEnContaSol() => GenerarCierre(enumSistemaContable.ContaSol);

        [Prueba]
        public void CierreContableEnOdoo() => GenerarCierre(enumSistemaContable.Odoo);

        [Prueba]
        public void CierreContableEnHolded() => GenerarCierre(enumSistemaContable.Holded);

        private static void GenerarCierre(enumSistemaContable sistema)
        {
            var config = Config.CargarOCrear().Contabilidad;
            var contexto = Inicializaciones.CrearContextoParaUsuario(ContextoSe.Login_Admin);
            void prueba()
            {
                var sociedad = Sociedad(contexto, config);
                Console.WriteLine($"  sociedad: {sociedad.Expresion} (código contable {sociedad.CodigoContable})");

                sociedad.CambiarSistemaContable(contexto, sistema, sistema.DigitosPorDefecto());
                var (configurado, digitos) = sociedad.SistemaYDigitosParaContabilizar();
                Validar.Que(configurado == sistema, $"La sociedad no ha quedado configurada para contabilizar en {sistema}");
                Console.WriteLine($"  contabilizar en {sistema} con cuentas de {digitos} dígitos");

                var muestra = Muestra(contexto, sociedad, config.PreasientosPorClase);
                Validar.Que(muestra.Count > 0, $"La sociedad '{sociedad.Expresion}' no tiene preasientos con apuntes para la muestra");
                foreach (var clase in muestra.GroupBy(p => p.NegocioReferenciado))
                    Console.WriteLine($"  {clase.Key}: {string.Join(", ", clase.Select(p => p.Referencia))}");

                var destino = Path.Combine(CarpetaDeResultados(config), "CierresContables", Ejecucion, sistema.ToString());
                Directory.CreateDirectory(destino);

                var (generados, descartados) = GenerarConLaMuestra(contexto, sociedad, sistema, muestra, destino);
                foreach (var (referencia, motivo) in descartados)
                    Console.WriteLine($"  descartado {referencia}: {motivo}");

                var ficheros = Directory.GetFiles(destino);
                Validar.Que(generados > 0 && ficheros.Length > 0, $"No se ha podido generar ningún preasiento de la muestra en {sistema}");
                Console.WriteLine($"  {generados} preasiento(s) generados, {descartados.Count} descartado(s)");
                foreach (var fichero in ficheros)
                    Console.WriteLine($"  fichero: {fichero}");
            }
            ApiDeValidaciones.EjecutarConRollback(contexto, prueba);
        }

        // Genera los ficheros del sistema; si falla un preasiento (el generador dice cuál) se quita de la muestra y se vuelve a intentar
        private static (int generados, List<(string referencia, string motivo)> descartados) GenerarConLaMuestra(ContextoSe contexto, SociedadDtm sociedad,
            enumSistemaContable sistema, List<PreasientoDtm> muestra, string destino)
        {
            var descartados = new List<(string, string)>();
            var pendientes = muestra.ToList();
            while (pendientes.Count > 0)
            {
                try
                {
                    Generar(contexto, sociedad, sistema, pendientes, destino);
                    return (pendientes.Count, descartados);
                }
                catch (Exception e)
                {
                    var mensaje = Mensaje(e);
                    var coincidencia = Regex.Match(mensaje, @"preasiento '([^']+)'");
                    var fallido = coincidencia.Success ? pendientes.FirstOrDefault(p => p.Referencia == coincidencia.Groups[1].Value) : null;
                    if (fallido is null)
                        throw;
                    descartados.Add((fallido.Referencia, PrimeraLinea(mensaje.Substring(coincidencia.Index + coincidencia.Length))));
                    pendientes.Remove(fallido);
                }
            }
            return (0, descartados);
        }

        private static void Generar(ContextoSe contexto, SociedadDtm sociedad, enumSistemaContable sistema, List<PreasientoDtm> preasientos, string destino)
        {
            foreach (var fichero in Directory.GetFiles(destino))
                File.Delete(fichero);

            var ejercicio = DateTime.Now.Year;
            var terceros = (
                proveedores: preasientos.Select(p => p.Proveedor(contexto, errorSiNoHay: false)).Where(p => p is not null).GroupBy(p => p.Id).Select(g => g.First()).ToList(),
                clientes: preasientos.Select(p => p.Cliente(contexto, errorSiNoHay: false)).Where(c => c is not null).GroupBy(c => c.Id).Select(g => g.First()).ToList());

            switch (sistema)
            {
                case enumSistemaContable.NCS:
                    var ncs = new LoteContableConNcs(contexto, preasientos, sociedad, ejercicio, respetarFechaContable: true, fechaContable: null);
                    try
                    {
                        ncs.GenerarLoteContable();
                        if (terceros.proveedores.Count > 0 || terceros.clientes.Count > 0)
                            ncs.GenerarTerceros(terceros);
                        Copiar(ncs.DiarioXml, destino);
                        Copiar(ncs.TercerosXml, destino);
                    }
                    finally { ncs.Deshacer(); }
                    break;

                case enumSistemaContable.ContaSol:
                    var contasol = new LoteContableConContasol(contexto, preasientos, sociedad, ejercicio, respetarFechaContable: true, fechaContable: null);
                    try
                    {
                        contasol.GenerarLoteContable(terceros);
                        Copiar(contasol.LoteZip, destino);
                    }
                    finally { contasol.Deshacer(); }
                    break;

                case enumSistemaContable.Odoo:
                    var odoo = new LoteContableConOdoo(contexto, preasientos, sociedad, ejercicio, respetarFechaContable: true, fechaContable: null);
                    try
                    {
                        odoo.GenerarLoteContable();
                        Copiar(odoo.LoteZip, destino);
                    }
                    finally { odoo.Deshacer(); }
                    break;

                case enumSistemaContable.Holded:
                    var holded = new LoteContableConHolded(contexto, preasientos, sociedad, ejercicio, respetarFechaContable: true, fechaContable: null);
                    try
                    {
                        holded.GenerarLoteContable(terceros);
                        Copiar(holded.LoteZip, destino);
                    }
                    finally { holded.Deshacer(); }
                    break;

                default:
                    Validar.Fallo($"La prueba no sabe generar los ficheros de {sistema}");
                    break;
            }
        }

        private static void Copiar(string fichero, string destino)
        {
            if (!fichero.IsNullOrEmpty() && File.Exists(fichero))
                File.Copy(fichero, Path.Combine(destino, Path.GetFileName(fichero)), overwrite: true);
        }

        //------------------------------------------------------------------------------------------------ muestra

        // La indicada en config.json o la que tiene preasientos de más clases distintas (y, a igualdad, más preasientos)
        private static SociedadDtm Sociedad(ContextoSe contexto, ConfigDeContabilidad config)
        {
            if (config.IdSociedad > 0)
                return contexto.SeleccionarPorId<SociedadDtm>(config.IdSociedad, usarLaCache: false);

            var elegida = contexto.Set<PreasientoDtm>()
                .Select(p => new { p.Id, p.SociedadContable, p.NegocioReferenciado })
                .ToList()
                .GroupBy(p => p.SociedadContable)
                .OrderByDescending(g => g.Select(p => p.NegocioReferenciado).Distinct().Count())
                .ThenByDescending(g => g.Count())
                .FirstOrDefault();
            if (elegida is null)
                Validar.Fallo("La BD no tiene preasientos");

            var preasiento = contexto.SeleccionarPorId<PreasientoDtm>(elegida.Max(p => p.Id), usarLaCache: false);
            return preasiento.Sociedad(contexto);
        }

        // Los últimos preasientos de cada clase de la sociedad con al menos dos apuntes y cuadrados
        private static List<PreasientoDtm> Muestra(ContextoSe contexto, SociedadDtm sociedad, int porClase)
        {
            var codigo = sociedad.CodigoContable;
            var candidatos = contexto.Set<PreasientoDtm>()
                .Where(p => p.SociedadContable == codigo)
                .Select(p => new { p.Id, p.NegocioReferenciado })
                .ToList();

            var muestra = new List<PreasientoDtm>();
            foreach (var clase in candidatos.GroupBy(c => c.NegocioReferenciado).OrderBy(g => g.Key.ToString()))
            {
                var elegidos = 0;
                foreach (var candidato in clase.OrderByDescending(c => c.Id).Take(MaximoDeCandidatosPorClase))
                {
                    if (elegidos >= porClase)
                        break;
                    var preasiento = contexto.SeleccionarPorId<PreasientoDtm>(candidato.Id, usarLaCache: false);
                    if (preasiento.Sociedad(contexto).Id != sociedad.Id || !Cuadrado(contexto, preasiento))
                        continue;
                    muestra.Add(preasiento);
                    elegidos++;
                }
            }
            return muestra;
        }

        private static bool Cuadrado(ContextoSe contexto, PreasientoDtm preasiento)
        {
            var apuntes = contexto.Set<ApunteDeUnPreasientoDtm>().Where(a => a.IdElemento == preasiento.Id).ToList();
            if (apuntes.Count < 2)
                return false;
            var debe = apuntes.Where(a => a.Posicion == enumPosicionContable.Debe).Sum(a => Math.Round(a.Importe, 2));
            var haber = apuntes.Where(a => a.Posicion == enumPosicionContable.Haber).Sum(a => Math.Round(a.Importe, 2));
            return debe == haber;
        }

        //------------------------------------------------------------------------------------------------ utilidades

        // CarpetaDeResultados de config.json o la carpeta Resultados del proyecto de pruebas (la que tiene TestSe.csproj)
        private static string CarpetaDeResultados(ConfigDeContabilidad config)
        {
            if (!config.CarpetaDeResultados.IsNullOrEmpty())
                return config.CarpetaDeResultados;

            var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
            while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "TestSe.csproj")))
                carpeta = carpeta.Parent;
            return Path.Combine(carpeta?.FullName ?? AppContext.BaseDirectory, "Resultados");
        }

        private static string Mensaje(Exception e)
        {
            var mensajes = new List<string>();
            for (var actual = e; actual is not null; actual = actual.InnerException)
                mensajes.Add(actual.Message);
            return string.Join(Environment.NewLine, mensajes);
        }

        private static string PrimeraLinea(string texto)
        {
            var lineas = texto.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            return lineas.FirstOrDefault() ?? "";
        }
    }
}
