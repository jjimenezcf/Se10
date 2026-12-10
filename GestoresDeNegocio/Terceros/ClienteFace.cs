using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace GestoresDeNegocio.Terceros
{
    /// <summary>
    /// Respuesta de FACe a una operación del servicio web de proveedores (facturasspp2).
    /// </summary>
    public class RespuestaDeFace
    {
        public bool Correcta => Codigo == "0";
        public string Codigo { get; set; }
        public string Descripcion { get; set; }
        public string CodigoSeguimiento { get; set; }

        // datos de la factura registrada (enviarFactura)
        public string NumeroRegistro { get; set; }
        public string FechaRecepcion { get; set; }
        public string OficinaContable { get; set; }
        public string OrganoGestor { get; set; }
        public string UnidadTramitadora { get; set; }

        // estado de la factura (consultarFactura)
        public string Tramitacion { get; set; }
        public string Anulacion { get; set; }

        public string PeticionXml { get; set; }
        public string RespuestaXml { get; set; }

        public string Resumen()
        {
            var sb = new StringBuilder($"Código: {Codigo}{Environment.NewLine}Descripción: {Descripcion}");
            if (!string.IsNullOrEmpty(CodigoSeguimiento)) sb.Append($"{Environment.NewLine}Código de seguimiento: {CodigoSeguimiento}");
            if (!string.IsNullOrEmpty(NumeroRegistro)) sb.Append($"{Environment.NewLine}Número de registro: {NumeroRegistro}");
            if (!string.IsNullOrEmpty(FechaRecepcion)) sb.Append($"{Environment.NewLine}Fecha de recepción: {FechaRecepcion}");
            if (!string.IsNullOrEmpty(OficinaContable)) sb.Append($"{Environment.NewLine}DIR3: OC {OficinaContable} / OG {OrganoGestor} / UT {UnidadTramitadora}");
            if (!string.IsNullOrEmpty(Tramitacion)) sb.Append($"{Environment.NewLine}Tramitación: {Tramitacion}");
            if (!string.IsNullOrEmpty(Anulacion)) sb.Append($"{Environment.NewLine}Anulación: {Anulacion}");
            return sb.ToString();
        }
    }

    /// <summary>
    /// Cliente del servicio web de FACe para proveedores (https://webservice.face.gob.es/facturasspp2, pruebas en
    /// https://se-face-webservice.redsara.es/facturasspp2). Es SOAP rpc/literal y cada petición se firma con WS-Security
    /// (BinarySecurityToken X.509, Timestamp y Body firmados con RSA-SHA1 y exc-c14n), como hace FACe en sus respuestas.
    /// </summary>
    public class ClienteFace
    {
        public const string UrlDeProduccion = ServicioDeDatos.Ventas.EndpointsDe.ProdFace;
        public const string UrlDePruebas = ServicioDeDatos.Ventas.EndpointsDe.TestFace;

        private const string NsSoap = "http://schemas.xmlsoap.org/soap/envelope/";
        private const string NsFace = "https://webservice.face.gob.es";
        private const string NsWsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";
        private const string NsWsu = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd";
        private const string X509v3 = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-x509-token-profile-1.0#X509v3";
        private const string Base64Binary = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-soap-message-security-1.0#Base64Binary";

        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };

        private readonly string _url;
        private readonly X509Certificate2 _certificado;

        public ClienteFace(string url, X509Certificate2 certificado)
        {
            if (!certificado.HasPrivateKey)
                throw new Exception("El certificado con el que se firman las peticiones a FACe no tiene clave privada");
            _url = string.IsNullOrWhiteSpace(url) ? UrlDePruebas : url.Trim();
            _certificado = certificado;
        }

        public bool EsProduccion => _url.Equals(UrlDeProduccion, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// NIF del titular del certificado: el organizationIdentifier (OID 2.5.4.97, VATES-) o el serialNumber (OID 2.5.4.5, IDCES-) del sujeto
        /// </summary>
        public static string NifDelCertificado(X509Certificate2 certificado)
        {
            return GestorDeElementos.ApiDeCertificados.NifDelCertificado(certificado);
        }

        /// <summary>
        /// Presenta en FACe una factura ya firmada (Facturae 3.2.x con firma XAdES). El correo es al que FACe notifica los cambios de estado.
        /// </summary>
        public RespuestaDeFace EnviarFactura(string correo, string rutaDeLaFacturaFirmada, string nombreDelFichero = null)
        {
            var contenido = Convert.ToBase64String(File.ReadAllBytes(rutaDeLaFacturaFirmada));
            var nombre = string.IsNullOrWhiteSpace(nombreDelFichero) ? Path.GetFileName(rutaDeLaFacturaFirmada) : nombreDelFichero;

            var cuerpo = $"<web:enviarFactura xmlns:web=\"{NsFace}\"><request>"
                       + $"<correo>{Escapar(correo)}</correo>"
                       + $"<factura><factura>{contenido}</factura><nombre>{Escapar(nombre)}</nombre><mime>application/xml</mime></factura>"
                       + "<anexos></anexos>"
                       + "</request></web:enviarFactura>";

            return Llamar("enviarFactura", cuerpo);
        }

        /// <summary>
        /// Consulta el estado de tramitación y anulación de una factura presentada.
        /// </summary>
        public RespuestaDeFace ConsultarFactura(string numeroRegistro) =>
            Llamar("consultarFactura", $"<web:consultarFactura xmlns:web=\"{NsFace}\"><numeroRegistro>{Escapar(numeroRegistro)}</numeroRegistro></web:consultarFactura>");

        /// <summary>
        /// Lista de estados de FACe; útil para comprobar que el certificado y la firma son aceptados.
        /// </summary>
        public RespuestaDeFace ConsultarEstados() =>
            Llamar("consultarEstados", $"<web:consultarEstados xmlns:web=\"{NsFace}\"/>");

        private RespuestaDeFace Llamar(string operacion, string cuerpo)
        {
            var peticion = PeticionFirmada(cuerpo);

            string respuestaXml;
            try
            {
                using var contenido = new StringContent(peticion, Encoding.UTF8, "text/xml");
                contenido.Headers.Add("SOAPAction", $"\"{NsFace}#{operacion}\"");
                using var respuesta = Http.PostAsync(_url, contenido).GetAwaiter().GetResult();
                respuestaXml = respuesta.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            }
            catch (Exception e)
            {
                throw new Exception($"No se ha podido conectar con FACe ({_url}): {e.Message}", e);
            }

            var resultado = Interpretar(respuestaXml);
            resultado.PeticionXml = SinContenidoDeLaFactura(peticion);
            resultado.RespuestaXml = respuestaXml;
            return resultado;
        }

        private static RespuestaDeFace Interpretar(string respuestaXml)
        {
            var doc = new XmlDocument();
            try
            {
                doc.LoadXml(respuestaXml);
            }
            catch (Exception e)
            {
                throw new Exception($"FACe ha devuelto una respuesta que no es XML: {(respuestaXml.Length > 500 ? respuestaXml[..500] : respuestaXml)}", e);
            }

            string Valor(XmlNode nodo, string nombre) => nodo?.SelectSingleNode($".//*[local-name()='{nombre}']")?.InnerText?.Trim();

            var fault = doc.SelectSingleNode("//*[local-name()='Fault']");
            if (fault != null)
                return new RespuestaDeFace { Codigo = Valor(fault, "faultcode") ?? "fault", Descripcion = Valor(fault, "faultstring") };

            var resultado = doc.SelectSingleNode("//*[local-name()='resultado']");
            var factura = doc.SelectSingleNode("//*[local-name()='factura']");
            string Estado(string nombre)
            {
                var nodo = factura?.SelectSingleNode($"*[local-name()='{nombre}']");
                return nodo == null ? null : $"{Valor(nodo, "codigo")} {Valor(nodo, "descripcion")}".Trim();
            }

            return new RespuestaDeFace
            {
                Codigo = Valor(resultado, "codigo"),
                Descripcion = Valor(resultado, "descripcion"),
                CodigoSeguimiento = Valor(resultado, "codigoSeguimiento"),
                NumeroRegistro = Valor(factura, "numeroRegistro"),
                FechaRecepcion = Valor(factura, "fechaRecepcion"),
                OficinaContable = Valor(factura, "oficinaContable"),
                OrganoGestor = Valor(factura, "organoGestor"),
                UnidadTramitadora = Valor(factura, "unidadTramitadora"),
                Tramitacion = Estado("tramitacion"),
                Anulacion = Estado("anulacion")
            };
        }

        // para el log no se guarda el base64 de la factura, que ya está anexada
        private static string SinContenidoDeLaFactura(string peticion)
        {
            var inicio = peticion.IndexOf("<factura><factura>", StringComparison.Ordinal);
            if (inicio < 0) return peticion;
            inicio += "<factura><factura>".Length;
            var fin = peticion.IndexOf("</factura>", inicio, StringComparison.Ordinal);
            return fin < 0 ? peticion : peticion[..inicio] + "[factura en base64]" + peticion[fin..];
        }

        private string PeticionFirmada(string cuerpo)
        {
            var idToken = "X509-" + Guid.NewGuid().ToString("N");
            var idTimestamp = "TS-" + Guid.NewGuid().ToString("N");
            var idBody = "Body-" + Guid.NewGuid().ToString("N");
            var ahora = DateTime.UtcNow;

            var sobre = $"<soapenv:Envelope xmlns:soapenv=\"{NsSoap}\" xmlns:wsse=\"{NsWsse}\" xmlns:wsu=\"{NsWsu}\">"
                      + "<soapenv:Header><wsse:Security soapenv:mustUnderstand=\"1\">"
                      + $"<wsse:BinarySecurityToken EncodingType=\"{Base64Binary}\" ValueType=\"{X509v3}\" wsu:Id=\"{idToken}\">{Convert.ToBase64String(_certificado.RawData)}</wsse:BinarySecurityToken>"
                      + $"<wsu:Timestamp wsu:Id=\"{idTimestamp}\"><wsu:Created>{ahora:yyyy-MM-ddTHH:mm:ss.fff}Z</wsu:Created><wsu:Expires>{ahora.AddMinutes(5):yyyy-MM-ddTHH:mm:ss.fff}Z</wsu:Expires></wsu:Timestamp>"
                      + "</wsse:Security></soapenv:Header>"
                      + $"<soapenv:Body wsu:Id=\"{idBody}\">{cuerpo}</soapenv:Body>"
                      + "</soapenv:Envelope>";

            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(sobre);

            var firmador = new SignedXmlConWsuId(doc) { SigningKey = _certificado.GetRSAPrivateKey() };
            firmador.SignedInfo.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
            firmador.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA1Url;
            foreach (var id in new[] { idTimestamp, idBody })
            {
                var referencia = new Reference("#" + id) { DigestMethod = SignedXml.XmlDsigSHA1Url };
                referencia.AddTransform(new XmlDsigExcC14NTransform());
                firmador.AddReference(referencia);
            }

            var str = doc.CreateElement("wsse", "SecurityTokenReference", NsWsse);
            var refToken = doc.CreateElement("wsse", "Reference", NsWsse);
            refToken.SetAttribute("URI", "#" + idToken);
            refToken.SetAttribute("ValueType", X509v3);
            str.AppendChild(refToken);
            firmador.KeyInfo = new KeyInfo();
            firmador.KeyInfo.AddClause(new KeyInfoNode(str));

            firmador.ComputeSignature();

            var seguridad = doc.GetElementsByTagName("Security", NsWsse)[0];
            seguridad.AppendChild(doc.ImportNode(firmador.GetXml(), true));
            return doc.OuterXml;
        }

        private static string Escapar(string texto) => System.Security.SecurityElement.Escape(texto ?? "");

        /// <summary>
        /// SignedXml sólo localiza por defecto los atributos Id sin espacio de nombres; WS-Security usa wsu:Id.
        /// </summary>
        private class SignedXmlConWsuId : SignedXml
        {
            private readonly XmlDocument _doc;
            public SignedXmlConWsuId(XmlDocument doc) : base(doc) { _doc = doc; }

            public override XmlElement GetIdElement(XmlDocument document, string idValue) =>
                base.GetIdElement(document, idValue)
                ?? _doc.SelectNodes("//*[@*[local-name()='Id']]").OfType<XmlElement>()
                       .FirstOrDefault(e => e.GetAttribute("Id", NsWsu) == idValue);
        }
    }
}
