using ServicioDeDatos;
using ServicioDeDatos.Contabilidad;

namespace GestorDeElementos.Extensores.Contabilidad
{
    using Gestor.Errores;
    using OfficeOpenXml;
    using ServicioDeDatos.Elemento;
    using ServicioDeDatos.Gastos;
    using ServicioDeDatos.Terceros;
    using ServicioDeDatos.Ventas;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Text;
    using Utilidades;

    // Genera los ficheros para importar el lote en Odoo con su importador estándar (Importar registros), que no depende de la versión:
    //   Clientes / Proveedores: contactos (res.partner) de los terceros del lote, con su cuenta a cobrar / a pagar. Van en ficheros separados
    //                           para que importar uno no blanquee la cuenta que fija el otro en un tercero que es cliente y proveedor
    //   Facturas: facturas emitidas y recibidas (account.move de cliente / proveedor) con sus líneas e impuestos; Odoo calcula las cuotas y
    //             el apunte del tercero, así salen en sus libros de iva y modelos
    //   Asientos: el resto de preasientos (cobros, pagos, almacén, expedientes...) como asientos (account.move de tipo entry)
    // Todos los registros llevan identificador externo (columna id): volver a importar el lote actualiza los borradores en lugar de duplicarlos.
    // Odoo no usa subcuentas de terceros: las cuentas de clientes, proveedores y acreedores se agrupan en la cuenta del grupo (430000, 400000...)
    // y el tercero va en el apunte
    public class LoteContableConOdoo : GeneradorDePreasiento
    {
        private const string Clientes = nameof(Clientes);
        private const string Proveedores = nameof(Proveedores);
        private const string Facturas = nameof(Facturas);
        private const string Asientos = nameof(Asientos);

        private List<PreasientoDtm> Preasientos { get; set; }
        private int Digitos { get; set; }
        private string CarpetaDeTrabajo { get; set; }
        public string LoteZip { get; private set; }

        private List<ImpuestoDeOdoo> Impuestos { get; set; }
        private List<DiarioDeOdoo> Diarios { get; set; }

        // terceros del lote por su identificador externo en Odoo
        private Dictionary<string, (ClienteDtm cliente, ProveedorDtm proveedor)> Terceros { get; } = new();

        public LoteContableConOdoo(ContextoSe contexto, List<PreasientoDtm> preasientos, SociedadDtm sociedad, int ejercicio, bool respetarFechaContable, DateTime? fechaContable)
        {
            Contexto = contexto;
            Sociedad = sociedad;
            Preasientos = preasientos;
            FechaContable = fechaContable;
            RespetarFechacontable = respetarFechaContable;
            Ejercicio = fechaContable is null ? ejercicio : ((DateTime)fechaContable).Year;

            Digitos = sociedad.ContabilizarEn().Digitos;
            if (Digitos == 0)
                Digitos = VariablesDePreasiento.DigitosPorDefectoDeOdoo;
            if (Digitos < VariablesDePreasiento.MinimoDeDigitos || Digitos > VariablesDePreasiento.MaximoDeDigitos)
                GestorDeErrores.Emitir($"Ha de indicar en el parámetro '{enumParametrosDePreasiento.SPR_Contabilizar_En}' de la sociedad '{sociedad.NIF}' los dígitos de las cuentas de Odoo (\"Digitos\": entre {VariablesDePreasiento.MinimoDeDigitos} y {VariablesDePreasiento.MaximoDeDigitos})");

            Impuestos = VariablesDePreasiento.ImpuestosDeOdoo();
            Diarios = VariablesDePreasiento.DiariosDeOdoo();

            var nombre = $"Odoo{Sociedad.PlanContable().IdPlanContable.PadLeft(4, '0')}_{Ejercicio}";
            CarpetaDeTrabajo = Path.Combine(CacheDeVariable.Cfg_RutaDeDescarga, $"{nombre}_{Guid.NewGuid():N}");
            LoteZip = ApiDeArchivos.ObtenerNombreUnico(Path.Combine(CacheDeVariable.Cfg_RutaDeDescarga, $"{nombre}.zip"));
        }

        public void GenerarLoteContable()
        {
            Directory.CreateDirectory(CarpetaDeTrabajo);
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var facturas = new List<object[]>();
            var asientos = new List<object[]>();
            foreach (var preasiento in Preasientos)
            {
                try
                {
                    if (preasiento.NegocioReferenciado == enumNegocio.FacturaRecibida || preasiento.NegocioReferenciado == enumNegocio.FacturaEmitida)
                        facturas.AddRange(FilasDeFactura(preasiento));
                    else
                        asientos.AddRange(FilasDeAsiento(preasiento));
                }
                catch (Exception ex)
                {
                    throw Excepciones.Emitir($"No se ha podido generar el asiento contable del preasiento '{preasiento.Referencia}'{Environment.NewLine}{GestorDeErrores.Detalle(ex)}");
                }
            }

            var clientes = Terceros.Where(t => t.Value.cliente is not null).Select(t => FilaDeTercero(t.Key, t.Value.cliente, t.Value.cliente.NIF(Contexto))).ToList();
            var proveedores = Terceros.Where(t => t.Value.proveedor is not null).Select(t => FilaDeTercero(t.Key, t.Value.proveedor, t.Value.proveedor.NIF(Contexto))).ToList();

            if (clientes.Count > 0) Guardar(Clientes, ColumnasDeClientes, clientes);
            if (proveedores.Count > 0) Guardar(Proveedores, ColumnasDeProveedores, proveedores);
            if (facturas.Count > 0) Guardar(Facturas, ColumnasDeFacturas, facturas);
            if (asientos.Count > 0) Guardar(Asientos, ColumnasDeAsientos, asientos);
            File.WriteAllText(Path.Combine(CarpetaDeTrabajo, "LEEME.txt"), Instrucciones(), Encoding.UTF8);

            ZipFile.CreateFromDirectory(CarpetaDeTrabajo, LoteZip);
            Directory.Delete(CarpetaDeTrabajo, recursive: true);
        }

        public void Deshacer()
        {
            if (Directory.Exists(CarpetaDeTrabajo)) Directory.Delete(CarpetaDeTrabajo, recursive: true);
            if (File.Exists(LoteZip)) File.Delete(LoteZip);
        }

        //------------------------------------------------------------------------------------------------ facturas

        // Una fila por línea de base; la primera lleva además los datos de la factura (así lee Odoo las líneas de un registro). Las
        // rectificativas, que en Se10 van en negativo, son abonos (in_refund / out_refund) con los importes en positivo
        private List<object[]> FilasDeFactura(PreasientoDtm preasiento)
        {
            var esRecibida = preasiento.NegocioReferenciado == enumNegocio.FacturaRecibida;
            var apuntes = preasiento.Detalles<ApunteDeUnPreasientoDtm>(Contexto).OrderBy(a => a.Orden).ToList();
            var claseDeBase = esRecibida ? enumClaseDeApunte.Far_Gasto : enumClaseDeApunte.Fae_Ingreso;
            var claseDeTercero = esRecibida ? enumClaseDeApunte.Far_Proveedor : enumClaseDeApunte.Fae_Cliente;
            var claseDeIva = esRecibida ? enumClaseDeApunte.Far_Iva : enumClaseDeApunte.Fae_Iva;
            var claseDeRetencion = esRecibida ? enumClaseDeApunte.Far_Irpf : enumClaseDeApunte.Fae_Irpf;

            var otros = apuntes.Where(a => a.Clase != claseDeBase && a.Clase != claseDeTercero && a.Clase != claseDeIva && a.Clase != claseDeRetencion).ToList();
            if (otros.Count > 0)
                GestorDeErrores.Emitir($"La factura tiene apuntes de clase '{string.Join(", ", otros.Select(a => a.Clase).Distinct())}' que no se pueden llevar a una factura de Odoo");

            var bases = apuntes.Where(a => a.Clase == claseDeBase).ToList();
            if (bases.Count == 0)
                GestorDeErrores.Emitir("La factura no tiene apuntes de base imponible");

            var retencion = ImpuestoDeRetencion(apuntes.Where(a => a.Clase == claseDeRetencion).ToList(), bases, esRecibida);
            var esAbono = bases.Sum(a => a.Importe) < 0;
            var ambito = preasiento.AmbitoDeOperacion(Contexto);

            string tipo, numero, nombre;
            DateTime? facturadaEl;
            string idTercero;
            if (esRecibida)
            {
                var factura = (FacturaRecDtm)preasiento.Referenciado(Contexto);
                tipo = esAbono ? "in_refund" : "in_invoice";
                numero = factura.Numero;
                nombre = null;
                facturadaEl = factura.FacturadaEl;
                idTercero = IdDelProveedor(preasiento.Proveedor(Contexto));
            }
            else
            {
                var factura = (FacturaEmtDtm)preasiento.Referenciado(Contexto);
                tipo = esAbono ? "out_refund" : "out_invoice";
                numero = factura.NumeroDeFactura;
                // las emitidas conservan en Odoo su número (el declarado en Verifactu), Odoo solo numera las que no lo traen
                nombre = factura.NumeroDeFactura;
                facturadaEl = factura.FacturadaEl;
                idTercero = IdDelCliente(preasiento.Cliente(Contexto));
            }

            var filas = new List<object[]>();
            foreach (var apunte in bases)
            {
                var fila = new object[ColumnasDeFacturas.Length];
                if (filas.Count == 0)
                {
                    fila[0] = IdDelPreasiento(preasiento);
                    fila[1] = tipo;
                    fila[2] = idTercero;
                    fila[3] = nombre;
                    fila[4] = numero;
                    fila[5] = facturadaEl?.Date ?? FechaDelAsiento(preasiento);
                    fila[6] = FechaDelAsiento(preasiento);
                    fila[7] = Diario(preasiento);
                }
                fila[8] = $"se10_apunte_{apunte.Id}";
                fila[9] = (apunte.Concepto.IsNullOrEmpty() ? preasiento.Nombre : apunte.Concepto).Left(250);
                fila[10] = Cuenta(apunte.Cuenta);
                fila[11] = 1;
                fila[12] = (decimal)(Math.Abs(apunte.Importe)).Redondear();
                fila[13] = string.Join(",", new[] { ImpuestoDeIva(apunte, esRecibida, ambito), retencion }.Where(i => !i.IsNullOrEmpty()));
                filas.Add(fila);
            }
            return filas;
        }

        // Impuesto de Odoo del iva de la base en el ámbito de la factura; las bases sin iva van sin impuesto. Si el ámbito no está
        // configurado es un error, no se usa el nacional: declararía mal la operación en Odoo
        private string ImpuestoDeIva(ApunteDeUnPreasientoDtm apunte, bool esRecibida, enumAmbitoDeOperacion ambito)
        {
            if (apunte.IdIva is null)
                return null;

            var clase = esRecibida ? enumClaseDeImpuestoDeOdoo.IvaSoportado : enumClaseDeImpuestoDeOdoo.IvaRepercutido;
            var impuesto = Impuestos.FirstOrDefault(i => i.Clase == clase && i.IdIva == apunte.IdIva && i.Ambito == ambito);
            if (impuesto is null)
            {
                var iva = esRecibida
                    ? Contexto.SeleccionarPorId<IvaSoportadoDtm>((int)apunte.IdIva).Expresion
                    : Contexto.SeleccionarPorId<IvaRepercutidoDtm>((int)apunte.IdIva).Expresion;
                GestorDeErrores.Emitir($"Ha de indicar en el parámetro '{enumParametrosDePreasiento.SPR_Impuestos_De_Odoo}' el impuesto de Odoo del iva '{iva}' en operaciones de ámbito '{ambito}' (Clase '{clase}', IdIva {apunte.IdIva}, Ambito '{ambito}')");
            }
            return impuesto.Impuesto;
        }

        // En Odoo la retención es un impuesto más de las líneas: se busca por su porcentaje y se aplica a todas las bases, por eso su
        // base ha de ser la de la factura
        private string ImpuestoDeRetencion(List<ApunteDeUnPreasientoDtm> retenciones, List<ApunteDeUnPreasientoDtm> bases, bool esRecibida)
        {
            var importe = retenciones.Sum(r => r.Importe);
            if (importe == 0)
                return null;

            var baseDeLaRetencion = retenciones.Sum(r => r.BaseDelImporte ?? 0);
            var baseDeLaFactura = bases.Sum(b => b.Importe);
            if (Math.Abs(Math.Abs(baseDeLaRetencion) - Math.Abs(baseDeLaFactura)) > 0.01m)
                GestorDeErrores.Emitir($"La retención se aplica sobre {baseDeLaRetencion:0.00} y la base de la factura es {baseDeLaFactura:0.00}: en Odoo la retención se aplica a todas las líneas");

            var porcentaje = (decimal)(Math.Abs(importe) * 100 / Math.Abs(baseDeLaRetencion)).Redondear();
            var clase = esRecibida ? enumClaseDeImpuestoDeOdoo.RetencionSoportada : enumClaseDeImpuestoDeOdoo.RetencionRepercutida;
            var impuesto = Impuestos.FirstOrDefault(i => i.Clase == clase && i.Porcentaje == porcentaje);
            if (impuesto is null)
                GestorDeErrores.Emitir($"Ha de indicar en el parámetro '{enumParametrosDePreasiento.SPR_Impuestos_De_Odoo}' el impuesto de Odoo de la retención del {porcentaje}% (Clase '{clase}', Porcentaje {porcentaje})");
            return impuesto.Impuesto;
        }

        //------------------------------------------------------------------------------------------------ asientos

        // Una fila por apunte; el importe va al debe o al haber según su posición, y si es negativo al lado contrario en positivo
        private List<object[]> FilasDeAsiento(PreasientoDtm preasiento)
        {
            var filas = new List<object[]>();
            foreach (var apunte in preasiento.Detalles<ApunteDeUnPreasientoDtm>(Contexto).OrderBy(a => a.Orden))
            {
                var importe = (decimal)(apunte.Importe).Redondear();
                var alDebe = (apunte.Posicion == enumPosicionContable.Debe) == (importe >= 0);
                var idTercero = IdDelTerceroDelApunte(preasiento, apunte);

                var fila = new object[ColumnasDeAsientos.Length];
                if (filas.Count == 0)
                {
                    fila[0] = IdDelPreasiento(preasiento);
                    fila[1] = "entry";
                    fila[2] = DocumentoDelPreasiento(preasiento);
                    fila[3] = FechaDelAsiento(preasiento);
                    fila[4] = Diario(preasiento);
                }
                fila[5] = $"se10_apunte_{apunte.Id}";
                fila[6] = (apunte.Concepto.IsNullOrEmpty() ? preasiento.Nombre : apunte.Concepto).Left(250);
                fila[7] = idTercero is null ? Cuenta(apunte.Cuenta) : CuentaDelTercero(apunte.Cuenta);
                fila[8] = idTercero;
                fila[9] = alDebe ? Math.Abs(importe) : 0m;
                fila[10] = alDebe ? 0m : Math.Abs(importe);
                filas.Add(fila);
            }

            var debe = filas.Sum(f => (decimal)f[9]);
            var haber = filas.Sum(f => (decimal)f[10]);
            if (debe != haber)
                GestorDeErrores.Emitir($"El preasiento '{preasiento.Referencia}' está descuadrado (debe: {debe}, haber: {haber})");

            return filas;
        }

        // Los apuntes del cliente de un cobro y del proveedor de un pago van a la cuenta del grupo con el tercero
        private string IdDelTerceroDelApunte(PreasientoDtm preasiento, ApunteDeUnPreasientoDtm apunte)
        {
            switch (apunte.Clase)
            {
                case enumClaseDeApunte.Cob_Deudor: return IdDelCliente(((CobroDeFaeDtm)preasiento.Referenciado(Contexto)).Cliente(Contexto));
                case enumClaseDeApunte.Pag_Acreedor: return IdDelProveedor(preasiento.Proveedor(Contexto));
            }
            return null;
        }

        //------------------------------------------------------------------------------------------------ terceros

        private string IdDelCliente(ClienteDtm cliente)
        {
            var id = IdDelTercero(cliente.NIF(Contexto), $"cliente_{cliente.Id}");
            Terceros[id] = (cliente, Terceros.TryGetValue(id, out var tercero) ? tercero.proveedor : null);
            return id;
        }

        private string IdDelProveedor(ProveedorDtm proveedor)
        {
            var id = IdDelTercero(proveedor.NIF(Contexto), $"proveedor_{proveedor.Id}");
            Terceros[id] = (Terceros.TryGetValue(id, out var tercero) ? tercero.cliente : null, proveedor);
            return id;
        }

        // Un mismo contacto de Odoo para el cliente y el proveedor con el mismo NIF
        private static string IdDelTercero(string nif, string siNoHayNif)
        {
            var limpio = new string((nif ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpper();
            return $"se10_tercero_{(limpio.IsNullOrEmpty() ? siNoHayNif : limpio)}";
        }

        private object[] FilaDeTercero(string id, ITerceroContable tercero, string nif)
        {
            var fila = new object[5];
            fila[0] = id;
            fila[1] = tercero.Interlocutor(Contexto).RazonSocial(Contexto).Left(250);
            fila[2] = nif.IsNullOrEmpty() ? null : SociedadDtm.PonerIsoDeNif(nif);
            fila[3] = 1;
            fila[4] = CuentaDelTercero(tercero.CodigoDeCtaContable(Contexto));
            return fila;
        }

        //------------------------------------------------------------------------------------------------ comunes

        private static string IdDelPreasiento(PreasientoDtm preasiento) => $"se10_preasiento_{preasiento.Id}";

        private string Cuenta(string cuenta) => AjustarCuenta(cuenta, Digitos, enumSistemaContable.Odoo);

        // Odoo no tiene subcuentas de terceros: la cuenta del grupo (sus tres primeros dígitos) con los dígitos del plan, 4300000012 --> 430000
        private string CuentaDelTercero(string cuenta)
        {
            if (cuenta.IsNullOrEmpty() || cuenta.Length < 3 || !cuenta.All(char.IsDigit))
                GestorDeErrores.Emitir($"La cuenta de tercero '{cuenta}' no es una cuenta contable válida para Odoo");
            return cuenta.Left(3).PadRight(Digitos, '0');
        }

        private string Diario(PreasientoDtm preasiento) => Diarios.FirstOrDefault(d => d.IdTipoPreasiento == preasiento.IdTipo)?.Diario;

        private string DocumentoDelPreasiento(PreasientoDtm preasiento) => $"{preasiento.Referencia} {preasiento.Nombre}".Left(250);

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
                        if (filas[f][c] is DateTime) celda.Style.Numberformat.Format = "yyyy-mm-dd";
                        else if (filas[f][c] is decimal) celda.Style.Numberformat.Format = "0.00";
                        // las cuentas se escriben como texto para que Odoo las busque por su código
                        else if (filas[f][c] is string) celda.Style.Numberformat.Format = "@";
                    }
                }
                libro.SaveAs(new FileInfo(Path.Combine(CarpetaDeTrabajo, $"{fichero}.{enumExtensiones.xlsx}")));
            }
        }

        private string Instrucciones() =>
            $@"Lote contable de {Sociedad.Expresion} para Odoo (ejercicio {Ejercicio})

Importar en Odoo con 'Importar registros' (activar el modo desarrollador si no aparece), en este orden y sin cambiar las columnas:
  1. {Clientes}.xlsx y {Proveedores}.xlsx en Contactos.
  2. {Facturas}.xlsx en Contabilidad > Clientes > Facturas (sirve para emitidas y recibidas, el tipo va en la columna move_type).
  3. {Asientos}.xlsx en Contabilidad > Contabilidad > Asientos contables.

Se importan en borrador: revíselos y valídelos en Odoo. Si hay que volver a importar el lote (por ejemplo tras regenerarlo), se actualizan
los borradores ya importados gracias a la columna id; los ya validados no se pueden modificar.

Requisitos en Odoo:
  - Las cuentas han de existir con {Digitos} dígitos. Las de clientes, proveedores y acreedores se agrupan en la cuenta del grupo (430000, 400000...).
  - Los impuestos se buscan por su nombre, tal y como está en el parámetro {enumParametrosDePreasiento.SPR_Impuestos_De_Odoo}; han de ser únicos. Los de iva se eligen también por el
    ámbito de la factura: Nacional, IntracomunitariaBienes, IntracomunitariaServicios o Extracomunitaria.
  - Los diarios, si se indican en {enumParametrosDePreasiento.SPR_Diarios_De_Odoo}, se buscan por su nombre o código.
  - Odoo calcula las cuotas de iva de las facturas: si redondea por línea y Se10 por total puede haber diferencias de céntimos.
";

        private static readonly string[] ColumnasDeClientes = { "id", "name", "vat", "is_company", "property_account_receivable_id" };
        private static readonly string[] ColumnasDeProveedores = { "id", "name", "vat", "is_company", "property_account_payable_id" };
        private static readonly string[] ColumnasDeFacturas = { "id", "move_type", "partner_id/id", "name", "ref", "invoice_date", "date", "journal_id",
            "invoice_line_ids/id", "invoice_line_ids/name", "invoice_line_ids/account_id", "invoice_line_ids/quantity", "invoice_line_ids/price_unit", "invoice_line_ids/tax_ids" };
        private static readonly string[] ColumnasDeAsientos = { "id", "move_type", "ref", "date", "journal_id",
            "line_ids/id", "line_ids/name", "line_ids/account_id", "line_ids/partner_id/id", "line_ids/debit", "line_ids/credit" };
    }
}
