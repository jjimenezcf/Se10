using Newtonsoft.Json.Linq;
using ServicioDeDatos.Terceros;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security;
using System.Text;

namespace GestoresDeNegocio.Terceros
{
    /// <summary>
    /// Comprueba contra el directorio de FACe que los tres códigos DIR3 de un centro administrativo existen, están adheridos
    /// a FACe y forman una relación válida (oficina contable - órgano gestor - unidad tramitadora).
    /// FACe no publica un servicio de consulta del directorio sin certificado, así que se usa su validador de facturas
    /// (el mismo que la web de proveedores): se le envía una Facturae 3.2.2 mínima con los tres códigos y sólo se tienen en
    /// cuenta los errores de centros, relación y adhesión; los de firma o contenido de la factura se ignoran.
    /// </summary>
    public static class ValidadorDir3EnFace
    {
        private const string UrlDelValidador = "https://proveedores.face.gob.es/api/v1/invoice-validation";

        private static readonly HttpClient Cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        // Errores de FACe que se refieren a los centros: INVALID_ADMINISTRATIVE_CENTRE-108 (no existe), INVALID-RELATION-102
        // (la terna no va junta), INVALID_ADHESION-10x (no adherido) e INVALID_INVOICE-119/120/121 (datos de OC/OG/UT)
        private static readonly string[] PrefijosDeErroresDeCentros = { "INVALID_ADMINISTRATIVE_CENTRE", "INVALID-RELATION", "INVALID_ADHESION" };
        private static readonly string[] ErroresDeDatosDeCentros = { "INVALID_INVOICE-119", "INVALID_INVOICE-120", "INVALID_INVOICE-121" };

        /// <summary>
        /// Devuelve la lista de errores que da FACe para los códigos del centro; vacía si son correctos.
        /// Lanza una excepción si no se puede consultar FACe.
        /// </summary>
        public static List<string> Validar(CentroAdministrativoDtm centro)
        {
            // un código con espacios, símbolos o más de 10 caracteres hace que FACe rechace la factura por esquema
            // (INVALID_INVOICE-105) sin llegar a mirar los centros: se detecta aquí con un mensaje claro
            var erroresDeFormato = ErroresDeFormato(
                ("de la oficina contable", centro.Dir3DeLaOficinaContable()),
                ("del órgano gestor", centro.Dir3DelOrganoGestor()),
                ("de la unidad tramitadora", centro.Dir3DeLaUnidadTramitadora()));
            if (erroresDeFormato.Count > 0)
                return erroresDeFormato;

            var xml = FacturaMinima(centro.Dir3DeLaOficinaContable(), centro.Dir3DelOrganoGestor(), centro.Dir3DeLaUnidadTramitadora());
            var peticion = new JObject
            {
                ["filename"] = "validacion-dir3.xml",
                ["content"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(xml)),
                ["validateSignature"] = false,
                ["validateAdministrativeCentres"] = true,
                ["validateDuplicity"] = false
            };

            string respuesta;
            try
            {
                using var contenido = new StringContent(peticion.ToString(), Encoding.UTF8, "application/json");
                using var resultado = Cliente.PostAsync(UrlDelValidador, contenido).GetAwaiter().GetResult();
                respuesta = resultado.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            }
            catch (Exception e)
            {
                throw new Exception($"No se ha podido conectar con FACe para validar los códigos DIR3 ({e.Message})", e);
            }

            JObject json;
            try
            {
                json = JObject.Parse(respuesta);
            }
            catch (Exception e)
            {
                throw new Exception($"FACe ha devuelto una respuesta inesperada al validar los códigos DIR3", e);
            }

            if (json["errors"] is not JArray errores)
                throw new Exception($"FACe no ha podido validar los códigos DIR3: {json["detail"] ?? json["message"] ?? respuesta}");

            return errores.OfType<JObject>()
                          .SelectMany(e => e.Properties())
                          .Where(p => EsErrorDeCentros(p.Name, p.Value.ToString()))
                          .Select(p => p.Value.ToString())
                          .Distinct()
                          .ToList();
        }

        private static bool EsErrorDeCentros(string codigo, string mensaje) =>
            PrefijosDeErroresDeCentros.Any(p => codigo.StartsWith(p, StringComparison.OrdinalIgnoreCase))
            || ErroresDeDatosDeCentros.Contains(codigo, StringComparer.OrdinalIgnoreCase)
            // error de esquema provocado por los códigos de los centros
            || (codigo.Equals(ErrorDeEsquema, StringComparison.OrdinalIgnoreCase) && mensaje.Contains("CentreCode", StringComparison.OrdinalIgnoreCase));

        private const string ErrorDeEsquema = "INVALID_INVOICE-105";

        private static List<string> ErroresDeFormato(params (string centro, string codigo)[] codigos) =>
            codigos.Where(c => string.IsNullOrWhiteSpace(c.codigo) || c.codigo.Length > 10 || !c.codigo.All(char.IsLetterOrDigit))
                   .Select(c => string.IsNullOrWhiteSpace(c.codigo)
                       ? $"Falta el código DIR3 {c.centro}"
                       : $"El código DIR3 {c.centro} ('{c.codigo}') no es válido: debe tener como máximo 10 letras o números, sin espacios")
                   .ToList();

        private static string FacturaMinima(string oficinaContable, string organoGestor, string unidadTramitadora)
        {
            const string direccion = "<AddressInSpain><Address>-</Address><PostCode>00000</PostCode><Town>-</Town><Province>-</Province><CountryCode>ESP</CountryCode></AddressInSpain>";
            string Centro(string rol, string codigo) =>
                $"<AdministrativeCentre><CentreCode>{SecurityElement.Escape(codigo ?? "")}</CentreCode><RoleTypeCode>{rol}</RoleTypeCode>{direccion}</AdministrativeCentre>";
            const string impuesto = "<Tax><TaxTypeCode>01</TaxTypeCode><TaxRate>0.00</TaxRate><TaxableBase><TotalAmount>1.00</TotalAmount></TaxableBase><TaxAmount><TotalAmount>0.00</TotalAmount></TaxAmount></Tax>";

            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
                + "<fe:Facturae xmlns:fe=\"http://www.facturae.gob.es/formato/Versiones/Facturaev3_2_2.xml\" xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\">"
                + "<FileHeader><SchemaVersion>3.2.2</SchemaVersion><Modality>I</Modality><InvoiceIssuerType>EM</InvoiceIssuerType>"
                + "<Batch><BatchIdentifier>VALIDACIONDIR3</BatchIdentifier><InvoicesCount>1</InvoicesCount>"
                + "<TotalInvoicesAmount><TotalAmount>1.00</TotalAmount></TotalInvoicesAmount><TotalOutstandingAmount><TotalAmount>1.00</TotalAmount></TotalOutstandingAmount>"
                + "<TotalExecutableAmount><TotalAmount>1.00</TotalAmount></TotalExecutableAmount><InvoiceCurrencyCode>EUR</InvoiceCurrencyCode></Batch></FileHeader>"
                + "<Parties>"
                + "<SellerParty><TaxIdentification><PersonTypeCode>J</PersonTypeCode><ResidenceTypeCode>R</ResidenceTypeCode><TaxIdentificationNumber>B00000000</TaxIdentificationNumber></TaxIdentification>"
                + $"<LegalEntity><CorporateName>Validacion DIR3</CorporateName>{direccion}</LegalEntity></SellerParty>"
                + "<BuyerParty><TaxIdentification><PersonTypeCode>J</PersonTypeCode><ResidenceTypeCode>R</ResidenceTypeCode><TaxIdentificationNumber>B00000000</TaxIdentificationNumber></TaxIdentification>"
                + $"<AdministrativeCentres>{Centro("01", oficinaContable)}{Centro("02", organoGestor)}{Centro("03", unidadTramitadora)}</AdministrativeCentres>"
                + $"<LegalEntity><CorporateName>Administracion</CorporateName>{direccion}</LegalEntity></BuyerParty>"
                + "</Parties>"
                + "<Invoices><Invoice><InvoiceHeader><InvoiceNumber>1</InvoiceNumber><InvoiceDocumentType>FC</InvoiceDocumentType><InvoiceClass>OO</InvoiceClass></InvoiceHeader>"
                + "<InvoiceIssueData><IssueDate>2026-01-01</IssueDate><InvoiceCurrencyCode>EUR</InvoiceCurrencyCode><TaxCurrencyCode>EUR</TaxCurrencyCode><LanguageName>es</LanguageName></InvoiceIssueData>"
                + $"<TaxesOutputs>{impuesto}</TaxesOutputs>"
                + "<InvoiceTotals><TotalGrossAmount>1.00</TotalGrossAmount><TotalGrossAmountBeforeTaxes>1.00</TotalGrossAmountBeforeTaxes><TotalTaxOutputs>0.00</TotalTaxOutputs>"
                + "<TotalTaxesWithheld>0.00</TotalTaxesWithheld><InvoiceTotal>1.00</InvoiceTotal><TotalOutstandingAmount>1.00</TotalOutstandingAmount><TotalExecutableAmount>1.00</TotalExecutableAmount></InvoiceTotals>"
                + $"<Items><InvoiceLine><ItemDescription>Validacion</ItemDescription><Quantity>1</Quantity><UnitPriceWithoutTax>1.00</UnitPriceWithoutTax><TotalCost>1.00</TotalCost><GrossAmount>1.00</GrossAmount><TaxesOutputs>{impuesto}</TaxesOutputs></InvoiceLine></Items>"
                + "</Invoice></Invoices></fe:Facturae>";
        }
    }
}
