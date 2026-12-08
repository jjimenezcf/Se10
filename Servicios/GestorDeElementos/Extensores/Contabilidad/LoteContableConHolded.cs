using ServicioDeDatos;
using ServicioDeDatos.Contabilidad;

namespace GestorDeElementos.Extensores.Contabilidad
{
    using Gestor.Errores;
    using OfficeOpenXml;
    using ServicioDeDatos.Elemento;
    using ServicioDeDatos.Terceros;
    using ServicioDeDatos.Ventas;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Text;
    using Utilidades;

    // Genera el fichero para importar el lote en Holded con su plantilla del libro diario (Contabilidad > Libro diario > Importar), tal y como
    // la describe su ayuda ("Importar y exportar tus asientos contables"): una fila por apunte, con las columnas en el orden de la plantilla
    //   Número de asiento, Fecha, Nombre de la cuenta contable, Número de la cuenta contable, Debe, Haber, Descripción, Etiquetas, Notas,
    //   Tipo de asiento y Punteado
    // Las líneas de un asiento se agrupan por su número (Holded les pone el suyo al importarlas) y llevan la misma fecha.
    // Holded trabaja con subcuentas de terceros (como ContaSol): la cuenta del apunte del tercero es la suya y su nombre el del tercero.
    // Holded no evita duplicados al importar: volver a importar un lote duplica sus asientos (ver Instrucciones)
    public class LoteContableConHolded : GeneradorDePreasiento
    {
        private const string LibroDiario = nameof(LibroDiario);
        private const string Terceros = nameof(Terceros);

        // tipos de asiento de Holded (han de coincidir con su lista: mayúscula inicial y con tildes); vacío es un apunte
        private const string FacturaEmitida = "Factura emitida";
        private const string FacturaRecibida = "Factura recibida";
        private const string Cobro = "Cobro";
        private const string Pago = "Pago";
        private const int NoPunteado = 0;

        // Holded no admite asientos muy grandes: su ayuda avisa de que con más de 800 líneas probablemente fallará
        private const int MaximoDeLineasPorAsiento = 800;

        private List<PreasientoDtm> Preasientos { get; set; }
        private int Digitos { get; set; }
        private string CarpetaDeTrabajo { get; set; }
        public string LoteZip { get; private set; }

        // nombres de las cuentas del plan contable de Se10 por su código, para la columna del nombre de la cuenta
        private Dictionary<string, string> NombresDeCuentas { get; set; }

        public LoteContableConHolded(ContextoSe contexto, List<PreasientoDtm> preasientos, SociedadDtm sociedad, int ejercicio, bool respetarFechaContable, DateTime? fechaContable)
        {
            Contexto = contexto;
            Sociedad = sociedad;
            Preasientos = preasientos;
            FechaContable = fechaContable;
            RespetarFechacontable = respetarFechaContable;
            Ejercicio = fechaContable is null ? ejercicio : ((DateTime)fechaContable).Year;

            Digitos = sociedad.ContabilizarEn().Digitos;
            if (Digitos == 0)
                Digitos = VariablesDePreasiento.DigitosPorDefectoDeHolded;
            if (Digitos < VariablesDePreasiento.MinimoDeDigitos || Digitos > VariablesDePreasiento.MaximoDeDigitos)
                GestorDeErrores.Emitir($"Ha de indicar en el parámetro '{enumParametrosDePreasiento.SPR_Contabilizar_En}' de la sociedad '{sociedad.NIF}' los dígitos de las cuentas de Holded (\"Digitos\": entre {VariablesDePreasiento.MinimoDeDigitos} y {VariablesDePreasiento.MaximoDeDigitos})");

            NombresDeCuentas = contexto.Set<CuentaDtm>().Select(c => new { c.Codigo, c.Nombre }).ToList()
                .GroupBy(c => c.Codigo).ToDictionary(g => g.Key, g => g.First().Nombre);

            var nombre = $"Holded{Sociedad.PlanContable().IdPlanContable.PadLeft(4, '0')}_{Ejercicio}";
            CarpetaDeTrabajo = Path.Combine(CacheDeVariable.Cfg_RutaDeDescarga, $"{nombre}_{Guid.NewGuid():N}");
            LoteZip = ApiDeArchivos.ObtenerNombreUnico(Path.Combine(CacheDeVariable.Cfg_RutaDeDescarga, $"{nombre}.zip"));
        }

        // terceros: los que aún no están migrados a Holded; van en una hoja aparte para darlos de alta como contactos si hiciera falta
        public void GenerarLoteContable((List<ProveedorDtm> proveedores, List<ClienteDtm> clientes) terceros)
        {
            Directory.CreateDirectory(CarpetaDeTrabajo);
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var apuntes = new List<object[]>();
            var numeroDeAsiento = 0;
            foreach (var preasiento in Preasientos)
            {
                try
                {
                    apuntes.AddRange(FilasDelAsiento(preasiento, ++numeroDeAsiento));
                }
                catch (Exception ex)
                {
                    throw Excepciones.Emitir($"No se ha podido generar el asiento contable del preasiento '{preasiento.Referencia}'{Environment.NewLine}{GestorDeErrores.Detalle(ex)}");
                }
            }

            Guardar(LibroDiario, ColumnasDelLibroDiario, apuntes);

            var filasDeTerceros = terceros.proveedores.Select(p => FilaDeTercero(p, p.NIF(Contexto), "Proveedor"))
                .Concat(terceros.clientes.Select(c => FilaDeTercero(c, c.NIF(Contexto), "Cliente")))
                .ToList();
            if (filasDeTerceros.Count > 0)
                Guardar(Terceros, ColumnasDeTerceros, filasDeTerceros);

            File.WriteAllText(Path.Combine(CarpetaDeTrabajo, "LEEME.txt"), Instrucciones(), Encoding.UTF8);

            ZipFile.CreateFromDirectory(CarpetaDeTrabajo, LoteZip);
            Directory.Delete(CarpetaDeTrabajo, recursive: true);
        }

        public void Deshacer()
        {
            if (Directory.Exists(CarpetaDeTrabajo)) Directory.Delete(CarpetaDeTrabajo, recursive: true);
            if (File.Exists(LoteZip)) File.Delete(LoteZip);
        }

        // Una fila por apunte. Los importes negativos (rectificativas) pasan en positivo al otro lado, como en Odoo
        private List<object[]> FilasDelAsiento(PreasientoDtm preasiento, int numeroDeAsiento)
        {
            var filas = new List<object[]>();
            var fecha = FechaDelAsiento(preasiento);
            var tipo = TipoDeAsiento(preasiento);
            var notas = $"{preasiento.Referencia} {preasiento.Nombre}".Left(250);
            foreach (var apunte in preasiento.Detalles<ApunteDeUnPreasientoDtm>(Contexto).OrderBy(a => a.Orden))
            {
                var importe = (decimal)(apunte.Importe).Redondear();
                var alDebe = (apunte.Posicion == enumPosicionContable.Debe) == (importe >= 0);
                var cuenta = Cuenta(apunte.Cuenta);

                var fila = new object[ColumnasDelLibroDiario.Length];
                fila[0] = numeroDeAsiento;
                fila[1] = fecha;
                fila[2] = NombreDeLaCuenta(preasiento, apunte).Left(100);
                fila[3] = cuenta;
                fila[4] = alDebe ? Math.Abs(importe) : 0m;
                fila[5] = alDebe ? 0m : Math.Abs(importe);
                fila[6] = (apunte.Concepto.IsNullOrEmpty() ? preasiento.Nombre : apunte.Concepto).Left(250);
                fila[7] = null;
                fila[8] = notas;
                fila[9] = tipo;
                fila[10] = NoPunteado;
                filas.Add(fila);
            }

            if (filas.Count < 2)
                GestorDeErrores.Emitir($"El preasiento '{preasiento.Referencia}' tiene {filas.Count} apunte(s) y Holded necesita al menos dos líneas por asiento");
            if (filas.Count > MaximoDeLineasPorAsiento)
                GestorDeErrores.Emitir($"El preasiento '{preasiento.Referencia}' tiene {filas.Count} apuntes y Holded no admite asientos de más de {MaximoDeLineasPorAsiento} líneas");

            var debe = filas.Sum(f => (decimal)f[4]);
            var haber = filas.Sum(f => (decimal)f[5]);
            if (debe != haber)
                GestorDeErrores.Emitir($"El preasiento '{preasiento.Referencia}' está descuadrado (debe: {debe}, haber: {haber})");

            return filas;
        }

        private static string TipoDeAsiento(PreasientoDtm preasiento)
        {
            switch (preasiento.NegocioReferenciado)
            {
                case enumNegocio.FacturaEmitida: return FacturaEmitida;
                case enumNegocio.FacturaRecibida: return FacturaRecibida;
                case enumNegocio.Cobro: return Cobro;
                case enumNegocio.Pago: return Pago;
            }
            return null;
        }

        // La de los terceros es su razón social; la del resto, la de la cuenta en el plan contable de Se10 y, si no está, la de la cuenta
        // del subgrupo (472000...) o el nombre del subgrupo en el PGC
        private string NombreDeLaCuenta(PreasientoDtm preasiento, ApunteDeUnPreasientoDtm apunte)
        {
            var tercero = TerceroDelApunte(preasiento, apunte);
            if (tercero is not null)
                return tercero.Interlocutor(Contexto).RazonSocial(Contexto).Trim();

            if (NombresDeCuentas.TryGetValue(apunte.Cuenta, out var nombre) && !nombre.IsNullOrEmpty())
                return nombre.Trim();

            var subgrupo = apunte.Cuenta.Length >= 3 ? apunte.Cuenta.Left(3) : null;
            if (subgrupo is not null && NombresDeCuentas.TryGetValue(subgrupo.PadRight(6, '0'), out var nombreDelSubgrupo) && !nombreDelSubgrupo.IsNullOrEmpty())
                return nombreDelSubgrupo.Trim();
            if (subgrupo is not null && SubgruposDelPgc.TryGetValue(subgrupo, out var nombreEnElPgc))
                return nombreEnElPgc;

            return $"Cuenta {apunte.Cuenta}";
        }

        private ITerceroContable TerceroDelApunte(PreasientoDtm preasiento, ApunteDeUnPreasientoDtm apunte)
        {
            switch (apunte.Clase)
            {
                case enumClaseDeApunte.Far_Proveedor:
                case enumClaseDeApunte.Pag_Acreedor:
                    return preasiento.Proveedor(Contexto, errorSiNoHay: false);
                case enumClaseDeApunte.Fae_Cliente:
                    return preasiento.Cliente(Contexto, errorSiNoHay: false);
                case enumClaseDeApunte.Cob_Deudor:
                    return preasiento.Referenciado(Contexto) is CobroDeFaeDtm cobro ? cobro.Cliente(Contexto) : preasiento.Cliente(Contexto, errorSiNoHay: false);
            }
            return null;
        }

        private object[] FilaDeTercero(ITerceroContable tercero, string nif, string clase)
        {
            var fila = new object[ColumnasDeTerceros.Length];
            fila[0] = Cuenta(tercero.CodigoDeCtaContable(Contexto));
            fila[1] = tercero.Interlocutor(Contexto).RazonSocial(Contexto).Trim().Left(250);
            fila[2] = nif;
            fila[3] = clase;
            return fila;
        }

        // Holded exige las cuentas con los dígitos de su plan (8 por defecto): se ajustan como en ContaSol
        private string Cuenta(string cuenta) => AjustarCuenta(cuenta, Digitos, enumSistemaContable.Holded);

        private void Guardar(string fichero, string[] columnas, List<object[]> filas)
        {
            using (var libro = new ExcelPackage())
            {
                var hoja = libro.Workbook.Worksheets.Add(fichero);
                for (var c = 0; c < columnas.Length; c++)
                    hoja.Cells[1, c + 1].Value = columnas[c];

                for (var f = 0; f < filas.Count; f++)
                {
                    for (var c = 0; c < filas[f].Length; c++)
                    {
                        var celda = hoja.Cells[f + 2, c + 1];
                        celda.Value = filas[f][c];
                        if (filas[f][c] is DateTime) celda.Style.Numberformat.Format = "dd/mm/yyyy";
                        // importes numéricos sin separador de miles (Excel muestra la coma decimal según la configuración regional)
                        else if (filas[f][c] is decimal) celda.Style.Numberformat.Format = "0.00";
                        // las cuentas como texto para conservar sus dígitos
                        else if (filas[f][c] is string) celda.Style.Numberformat.Format = "@";
                    }
                }
                hoja.Cells[hoja.Dimension.Address].AutoFitColumns();
                libro.SaveAs(new FileInfo(Path.Combine(CarpetaDeTrabajo, $"{fichero}.{enumExtensiones.xlsx}")));
            }
        }

        private string Instrucciones() =>
            $@"Lote contable de {Sociedad.Expresion} para Holded (ejercicio {Ejercicio})

Importar en Holded {LibroDiario}.xlsx desde Contabilidad > Libro diario > Importar (Menú > Importar > Libro diario), sin cambiar ni
quitar columnas: Holded lee las columnas de su plantilla en este orden. Si la importación pide una plantilla con otras cabeceras,
copie las filas de {LibroDiario}.xlsx en la plantilla descargada de Holded respetando el orden de las columnas.

  - Cada asiento agrupa sus líneas por el 'Número de asiento' (Holded les asigna su propio número correlativo al importarlas).
  - Las cuentas tienen {Digitos} dígitos. Si en Holded se usan otros dígitos, marque la casilla de dígitos distintos antes de subir el fichero.
  - Los clientes y proveedores van en su subcuenta, con su razón social como nombre de la cuenta. {(File.Exists(Path.Combine(CarpetaDeTrabajo, $"{Terceros}.{enumExtensiones.xlsx}")) ? $"Los que aún no estaban migrados a Holded están en {Terceros}.xlsx por si hay que darlos de alta como contactos." : "")}
  - El tipo de asiento es Factura emitida, Factura recibida, Cobro o Pago según el documento; el resto son apuntes.

IMPORTANTE: Holded no detecta duplicados. Si se vuelve a importar el lote (por ejemplo tras regenerarlo), borre antes en Holded los
asientos ya importados de ese lote. Los asientos de facturas importados así no alimentan los modelos de iva ni la analítica de Holded.
";


        // Nombre del subgrupo del PGC (tres primeros dígitos) de las cuentas que usa Se10, para las que no están en su plan contable
        private static readonly Dictionary<string, string> SubgruposDelPgc = new()
        {
            { "300", "Mercaderías" }, { "310", "Materias primas" }, { "320", "Otros aprovisionamientos" },
            { "400", "Proveedores" }, { "410", "Acreedores por prestaciones de servicios" }, { "430", "Clientes" },
            { "438", "Anticipos de clientes" }, { "440", "Deudores" }, { "465", "Remuneraciones pendientes de pago" },
            { "472", "Hacienda Pública, IVA soportado" }, { "473", "Hacienda Pública, retenciones y pagos a cuenta" },
            { "475", "Hacienda Pública, acreedora por conceptos fiscales" }, { "476", "Organismos de la Seguridad Social, acreedores" },
            { "477", "Hacienda Pública, IVA repercutido" }, { "520", "Deudas a corto plazo con entidades de crédito" },
            { "555", "Partidas pendientes de aplicación" }, { "570", "Caja" }, { "572", "Bancos e instituciones de crédito c/c vista" },
            { "600", "Compras de mercaderías" }, { "601", "Compras de materias primas" }, { "602", "Compras de otros aprovisionamientos" },
            { "607", "Trabajos realizados por otras empresas" }, { "608", "Devoluciones de compras" },
            { "610", "Variación de existencias de mercaderías" }, { "611", "Variación de existencias de materias primas" },
            { "612", "Variación de existencias de otros aprovisionamientos" }, { "621", "Arrendamientos y cánones" },
            { "622", "Reparaciones y conservación" }, { "623", "Servicios de profesionales independientes" }, { "624", "Transportes" },
            { "625", "Primas de seguros" }, { "626", "Servicios bancarios y similares" }, { "627", "Publicidad, propaganda y relaciones públicas" },
            { "628", "Suministros" }, { "629", "Otros servicios" }, { "631", "Otros tributos" }, { "640", "Sueldos y salarios" },
            { "642", "Seguridad Social a cargo de la empresa" }, { "700", "Ventas de mercaderías" }, { "705", "Prestaciones de servicios" },
            { "759", "Ingresos por servicios diversos" }
        };
        private static readonly string[] ColumnasDelLibroDiario = { "Número de asiento", "Fecha", "Nombre de la cuenta contable", "Número de la cuenta contable",
            "Debe", "Haber", "Descripción", "Etiquetas", "Notas", "Tipo de asiento", "Punteado" };
        private static readonly string[] ColumnasDeTerceros = { "Cuenta", "Nombre", "NIF", "Tipo" };
    }
}
