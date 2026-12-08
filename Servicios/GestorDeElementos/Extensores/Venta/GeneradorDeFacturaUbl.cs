using Gestor.Errores;
using ModeloDeDto.Gastos;
using ModeloDeDto.Negocio;
using ServicioDeDatos;
using ServicioDeDatos.Callejero;
using ServicioDeDatos.Contabilidad;
using ServicioDeDatos.Gastos;
using ServicioDeDatos.MaestrosTecnico;
using ServicioDeDatos.Negocio;
using ServicioDeDatos.Terceros;
using ServicioDeDatos.Ventas;
using System;
using System.IO;
using System.Linq;
using System.Xml;
using Utilidades;
using static ServicioDeDatos.Elemento.Enumerados;

namespace GestorDeElementos.Extensores
{
    
    public static class NamespacesUbl
    {
        public const string NsInvoice = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
        public const string NsCac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
        public const string NsCbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
        
        // NUEVO: Namespace oficial para las extensiones de firma
        public const string NsExt = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
    }

    /// <summary>
    /// Clase base abstracta para la generación de facturas electrónicas en formato UBL.
    /// Contiene toda la lógica de construcción del XML común a todas las versiones UBL.
    /// Las subclases concretas (GeneradorDeFacturaUbl21, GeneradorDeFacturaUbl25) solo
    /// deben proporcionar los valores que difieren entre versiones.
    /// </summary>
    public abstract class GeneradorDeFacturaUbl
    {
        // ── Namespaces ────────────────────────────────────────────────────────
        // Idénticos en UBL 2.1 y 2.5: solo el namespace raíz (Invoice-2) y cac/cbc/ext comparten URN.
        protected const string NsInvoice = NamespacesUbl.NsInvoice;
        protected const string NsCac = NamespacesUbl.NsCac;
        protected const string NsCbc = NamespacesUbl.NsCbc;

        // ── Propiedades de versión — deben implementar las subclases ──────────
        /// <summary>Valor del elemento cbc:UBLVersionID (p.ej. "2.1" o "2.5").</summary>
        protected abstract string UblVersionID { get; }

        /// <summary>
        /// Valor del elemento cbc:CustomizationID.
        /// UBL 2.1 / Peppol BIS 3.0: "urn:cen.eu:en16931:2017#compliant#urn:fdc:peppol.eu:2017:poacc:billing:3.0"
        /// UBL 2.5 / EN 16931 base:   "urn:cen.eu:en16931:2017"
        /// </summary>
        protected abstract string CustomizationID { get; }

        /// <summary>
        /// Valor de cbc:ProfileID. Solo lo emiten las subclases que lo necesiten (p.ej. UBL 2.1/Peppol).
        /// Por defecto null → no se escribe el elemento.
        /// </summary>
        protected virtual string ProfileID => null;

        // ── Estado de instancia ───────────────────────────────────────────────
        protected ContextoSe Contexto { get; }
        protected FacturaEmtDtm Factura { get; }
        protected string Ruta { get; }

        protected SociedadDtm _emisor = null;
        protected SociedadDtm Emisor => _emisor ?? Factura.Sociedad(Contexto);

        private int _idCg;
        private int _idTipo;
        private int _idProveedor;
        private int _idArchivo;

        // ── Constructores ─────────────────────────────────────────────────────
        protected GeneradorDeFacturaUbl(ContextoSe contexto, FacturaEmtDtm factura, string rutaConFichero)
        {
            Contexto = contexto;
            Factura = factura;
            Ruta = rutaConFichero;
        }

        protected GeneradorDeFacturaUbl(ContextoSe contexto, string rutaConFichero, int idCg, int idTipo, int idProveedor, int idArchivo)
        {
            Contexto = contexto;
            Ruta = rutaConFichero;
            _idCg = idCg;
            _idTipo = idTipo;
            _idProveedor = idProveedor;
            _idArchivo = idArchivo;
        }

        // ── Puntos de entrada públicos ────────────────────────────────────────

        /// <summary>
        /// Parsea un fichero UBL (2.1 o 2.5) y devuelve el JSON de <see cref="FacturaJson"/>
        /// sin persistir nada en base de datos.
        /// </summary>
        public static FacturaJson ParsearJson(string fichero)
        {
            var doc = new XmlDocument();
            doc.Load(fichero);
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("inv", NsInvoice);
            ns.AddNamespace("cac", NsCac);
            ns.AddNamespace("cbc", NsCbc);

            string Leer(string xpath) => doc.SelectSingleNode(xpath, ns)?.InnerText?.Trim();

            var factura = new FacturaJson();

            // ── Cabecera ──────────────────────────────────────────────────────
            factura.NumeroFactura = Leer("//inv:Invoice/cbc:ID");
            factura.Fecha         = Leer("//inv:Invoice/cbc:IssueDate");
            factura.Concepto      = Leer("//inv:Invoice/cbc:Note");
            factura.FechaVencimiento = Leer("//cac:PaymentMeans/cbc:PaymentDueDate");

            var tipoFactura = Leer("//inv:Invoice/cbc:InvoiceTypeCode");
            if (tipoFactura == "381")
                factura.ClaseRectificativa = "OR";

            factura.Nif = Leer("//cac:AccountingSupplierParty/cac:Party/cac:PartyTaxScheme/cbc:CompanyID");
            if (factura.Nif.IsNullOrEmpty())
                factura.Nif = Leer("//cac:AccountingSupplierParty/cac:Party/cbc:EndpointID");

            factura.Proveedor = Leer("//cac:AccountingSupplierParty/cac:Party/cac:PartyName/cbc:Name");
            if (factura.Proveedor.IsNullOrEmpty())
                factura.Proveedor = Leer("//cac:AccountingSupplierParty/cac:Party/cac:PartyLegalEntity/cbc:RegistrationName");

            factura.eMail    = Leer("//cac:AccountingSupplierParty/cac:Party/cac:Contact/cbc:ElectronicMail");
            factura.Telefono = Leer("//cac:AccountingSupplierParty/cac:Party/cac:Contact/cbc:Telephone");

            // ── Importes ──────────────────────────────────────────────────────
            factura.BaseImponible = Leer("//cac:LegalMonetaryTotal/cbc:TaxExclusiveAmount").Decimal();
            factura.TotalIva      = Leer("//cac:TaxTotal/cbc:TaxAmount").Decimal();
            factura.TotalIrpf     = Leer("//cac:WithholdingTaxTotal/cbc:TaxAmount").Decimal();
            factura.Total         = Leer("//cac:LegalMonetaryTotal/cbc:PayableAmount").Decimal();

            // ── Pago ─────────────────────────────────────────────────────────
            factura.CuentaBancaria = Leer("//cac:PaymentMeans/cac:PayeeFinancialAccount/cbc:ID");
            var payCode = Leer("//cac:PaymentMeans/cbc:PaymentMeansCode");
            if (!payCode.IsNullOrEmpty())
            {
                if (payCode == "30" || payCode == "31" || !factura.CuentaBancaria.IsNullOrEmpty())
                    factura.ClaseDePago = enumClaseDePago.Transferencia.Descripcion();
                else if (payCode == "12" || payCode == "49")
                    factura.ClaseDePago = enumClaseDePago.Remesa.Descripcion();
                else
                    factura.ClaseDePago = enumClaseDePago.Contado.Descripcion();
            }

            // ── Dirección proveedor ───────────────────────────────────────────
            factura.Calle        = Leer("//cac:AccountingSupplierParty/cac:Party/cac:PostalAddress/cbc:StreetName");
            factura.Municipio    = Leer("//cac:AccountingSupplierParty/cac:Party/cac:PostalAddress/cbc:CityName");
            factura.Provincia    = Leer("//cac:AccountingSupplierParty/cac:Party/cac:PostalAddress/cbc:CountrySubentity");
            factura.CodigoPostal = Leer("//cac:AccountingSupplierParty/cac:Party/cac:PostalAddress/cbc:PostalZone");
            factura.Pais         = Leer("//cac:AccountingSupplierParty/cac:Party/cac:PostalAddress/cac:Country/cbc:IdentificationCode");

            // ── Líneas ────────────────────────────────────────────────────────
            var lineas = new System.Collections.Generic.List<LineaFacturaJson>();
            IrpfFacturaJson irpfObj = null;

            foreach (XmlNode nodoLinea in doc.SelectNodes("//inv:Invoice/cac:InvoiceLine", ns))
            {
                string LeerL(string xpath) => nodoLinea.SelectSingleNode(xpath, ns)?.InnerText?.Trim();

                var schemeId  = LeerL("cac:Item/cac:ClassifiedTaxCategory/cac:TaxScheme/cbc:ID");
                var taxId     = LeerL("cac:Item/cac:ClassifiedTaxCategory/cbc:ID");
                var taxPct    = LeerL("cac:Item/cac:ClassifiedTaxCategory/cbc:Percent");
                var biLineaTx = LeerL("cbc:LineExtensionAmount");
                var biLinea   = biLineaTx.IsNullOrEmpty() ? 0m : biLineaTx.Decimal();

                if (schemeId == "IRPF")
                {
                    var baseIrpfTx = Leer("//cac:WithholdingTaxTotal/cac:TaxSubtotal/cbc:TaxableAmount");
                    irpfObj = new IrpfFacturaJson
                    {
                        PorcentajeRetencion = taxPct.IsNullOrEmpty() ? 0m : taxPct.Decimal(),
                        BaseRetencion       = baseIrpfTx.IsNullOrEmpty() ? factura.BaseImponible : baseIrpfTx.Decimal(),
                        ImporteRetencion    = factura.TotalIrpf
                    };
                }
                else
                {
                    var ivaTx = LeerL("cac:TaxTotal/cbc:TaxAmount");
                    lineas.Add(new LineaFacturaJson
                    {
                        Concepto        = LeerL("cac:Item/cbc:Name") ?? LeerL("cac:Item/cbc:Description") ?? string.Empty,
                        BaseImponible   = biLinea,
                        PorcentajeIva   = taxPct.IsNullOrEmpty() ? 0m : taxPct.Decimal(),
                        ImporteIva      = ivaTx.IsNullOrEmpty() ? 0m : ivaTx.Decimal(),
                        Exenta          = taxId == "E"
                    });
                }
            }

            // IRPF desde cabecera si existe importe pero no hubo línea explícita
            if (factura.TotalIrpf > 0 && irpfObj == null)
            {
                var pctTx  = Leer("//cac:WithholdingTaxTotal/cac:TaxSubtotal/cac:TaxCategory/cbc:Percent");
                var baseTx = Leer("//cac:WithholdingTaxTotal/cac:TaxSubtotal/cbc:TaxableAmount");
                irpfObj = new IrpfFacturaJson
                {
                    PorcentajeRetencion = pctTx.IsNullOrEmpty() ? 0m : pctTx.Decimal(),
                    BaseRetencion       = baseTx.IsNullOrEmpty() ? factura.BaseImponible : baseTx.Decimal(),
                    ImporteRetencion    = factura.TotalIrpf
                };
            }

            factura.Lineas = lineas;
            factura.Irpf   = irpfObj;

            return factura;
        }


        public string Generar(bool esCopia)
        {
            var doc = new XmlDocument();
            doc.AppendChild(doc.CreateXmlDeclaration("1.0", "UTF-8", null));

            doc.PreserveWhitespace = true;

            // 1. Crear el elemento raíz Invoice estándar
            var root = doc.CreateElement("", "Invoice", NamespacesUbl.NsInvoice);
            root.SetAttribute("xmlns:cac", NamespacesUbl.NsCac);
            root.SetAttribute("xmlns:cbc", NamespacesUbl.NsCbc);
            doc.AppendChild(root);

            // 2. Mapeo de campos estándar usando tu método Cbc
            Cbc(doc, root, "UBLVersionID", UblVersionID);
            Cbc(doc, root, "CustomizationID", CustomizationID);

            if (!string.IsNullOrEmpty(ProfileID))
                Cbc(doc, root, "ProfileID", ProfileID);

            Cbc(doc, root, "ID", Factura.NumeroDeFactura);
            Cbc(doc, root, "CopyIndicator", esCopia.ToString().ToLower());
            // Misma fecha de expedición que se envía a Verifactu: forma parte del código único de la factura en la AEAT
            var expedidaEl = (Factura.EmitidaEl ?? DateTime.Now).Date;
            Cbc(doc, root, "IssueDate", expedidaEl.ToString("yyyy-MM-dd"));
            if (Factura.VenceEl.HasValue)
                Cbc(doc, root, "DueDate", Factura.VenceEl.Value.ToString("yyyy-MM-dd"));

            // Corregido: Usando Cbc que es el que lee tu clase base
            Cbc(doc, root, "InvoiceTypeCode", Factura.EsRectificativa ? "381" : "380");

            // BT-7: fecha de realización de la operación, solo si difiere de la de expedición
            if (Factura.FacturadaEl.HasValue && Factura.FacturadaEl.Value.Date != expedidaEl)
                Cbc(doc, root, "TaxPointDate", Factura.FacturadaEl.Value.ToString("yyyy-MM-dd"));

            Cbc(doc, root, "DocumentCurrencyCode", Factura.Moneda);

            // PEPPOL-EN16931-R003: BuyerReference o OrderReference obligatorio en Peppol
            // Para una administración pública FACe enruta la factura con los códigos DIR3 en BuyerReference: 01|oficina contable|02|órgano gestor|03|unidad tramitadora
            Cbc(doc, root, "BuyerReference", ReferenciaDelComprador());

            if (Factura.EsRectificativa)
                AgregarReferenciaFacturaRectificada(doc, root);

            AgregarEmisor(doc, root);
            AgregarComprador(doc, root);

            if (Factura.VenceEl.HasValue)
                AgregarMedioDePago(doc, root);

            AgregarTotalesImpuestos(doc, root);
            AgregarTotalesMonetarios(doc, root);
            AgregarLineas(doc, root);

            var directorio = Path.GetDirectoryName(Ruta);
            if (directorio != null && !Directory.Exists(directorio))
                Directory.CreateDirectory(directorio);

            var settings = new XmlWriterSettings { Indent = true, Encoding = System.Text.Encoding.UTF8 };
            using var writer = XmlWriter.Create(Ruta, settings);
            doc.Save(writer);

            return Ruta;
        }

        // ── Secciones del documento ───────────────────────────────────────────

        // Sin centro administrativo: el id del cliente. Con centro: los tres DIR3 en la sintaxis de FACe
        private string ReferenciaDelComprador()
        {
            var centro = Factura.CentroAdministrativo(Contexto);
            if (centro == null)
                return Factura.Cliente(Contexto).Id.ToString();

            return $"01|{centro.Dir3DeLaOficinaContable()}|02|{centro.Dir3DelOrganoGestor()}|03|{centro.Dir3DeLaUnidadTramitadora()}";
        }

        private void AgregarReferenciaFacturaRectificada(XmlDocument doc, XmlElement root)
        {
            var rectificada = Factura.RectificaA(Contexto);
            var billing = Cac(doc, root, "BillingReference");
            var invoiceRef = Cac(doc, billing, "InvoiceDocumentReference");
            Cbc(doc, invoiceRef, "ID", rectificada.NumeroDeFactura);
            Cbc(doc, invoiceRef, "IssueDate", (rectificada.EmitidaEl ?? DateTime.Now).ToString("yyyy-MM-dd"));
        }

        private void AgregarEmisor(XmlDocument doc, XmlElement root)
        {
            var supplierParty = Cac(doc, root, "AccountingSupplierParty");
            var party = Cac(doc, supplierParty, "Party");

            // PEPPOL-EN16931-R020: EndpointID obligatorio — NIF con schemeID="0002" (ES)
            var endpointEmisor = Cbc(doc, party, "EndpointID", Emisor.NIFConIsoEs);
            endpointEmisor.SetAttribute("schemeID", "0002");

            var partyName = Cac(doc, party, "PartyName");
            Cbc(doc, partyName, "Name", Emisor.Nombre.IsNullOrEmpty() ? Emisor.RazonSocial : Emisor.Nombre);

            var postalAddress = Cac(doc, party, "PostalAddress");
            var direccionEmisor = Factura.Sociedad(Contexto).DireccionFiscal(Contexto);
            AgregarDireccion(doc, postalAddress, direccionEmisor);

            var partyTaxScheme = Cac(doc, party, "PartyTaxScheme");
            Cbc(doc, partyTaxScheme, "CompanyID", Emisor.NIFConIsoEs);
            var taxScheme = Cac(doc, partyTaxScheme, "TaxScheme");
            Cbc(doc, taxScheme, "ID", "VAT");

            var partyLegalEntity = Cac(doc, party, "PartyLegalEntity");
            Cbc(doc, partyLegalEntity, "RegistrationName", Emisor.RazonSocial);
            Cbc(doc, partyLegalEntity, "CompanyID", Emisor.NIFConIsoEs);

            if (!Emisor.Telefono.IsNullOrEmpty() || !Emisor.eMail.IsNullOrEmpty())
            {
                var contact = Cac(doc, party, "Contact");
                if (!Emisor.Telefono.IsNullOrEmpty()) Cbc(doc, contact, "Telephone", Emisor.Telefono);
                if (!Emisor.eMail.IsNullOrEmpty()) Cbc(doc, contact, "ElectronicMail", Emisor.eMail);
            }
        }

        private void AgregarComprador(XmlDocument doc, XmlElement root)
        {
            var customerParty = Cac(doc, root, "AccountingCustomerParty");
            var party = Cac(doc, customerParty, "Party");

            // PEPPOL-EN16931-R010: EndpointID obligatorio — NIF con schemeID="0002" (ES)
            var nifReceptor = Factura.Cliente(Contexto).NIF(Contexto, quitarPrefijoEs: false);
            var endpointReceptor = Cbc(doc, party, "EndpointID", nifReceptor);
            endpointReceptor.SetAttribute("schemeID", "0002");

            var partyName = Cac(doc, party, "PartyName");
            Cbc(doc, partyName, "Name", Factura.Cliente(Contexto).RazonSocial(Contexto));

            var postalAddress = Cac(doc, party, "PostalAddress");
            var direccionCliente = Factura.DireccionFiscal(Contexto);
            AgregarDireccion(doc, postalAddress, direccionCliente);

            var partyTaxScheme = Cac(doc, party, "PartyTaxScheme");
            Cbc(doc, partyTaxScheme, "CompanyID", Factura.Cliente(Contexto).NIF(Contexto, quitarPrefijoEs: false));
            var taxScheme = Cac(doc, partyTaxScheme, "TaxScheme");
            Cbc(doc, taxScheme, "ID", "VAT");

            var partyLegalEntity = Cac(doc, party, "PartyLegalEntity");
            Cbc(doc, partyLegalEntity, "RegistrationName", Factura.Cliente(Contexto).RazonSocial(Contexto));
        }

        private void AgregarDireccion(XmlDocument doc, XmlElement parent, DireccionDto direccion)
        {
            if (!direccion.NombreDireccion.IsNullOrEmpty())
                Cbc(doc, parent, "StreetName", direccion.NombreDireccion);
            if (!direccion.Municipio.IsNullOrEmpty())
                Cbc(doc, parent, "CityName", direccion.Municipio);
            if (!direccion.CodigoPostal.IsNullOrEmpty())
                Cbc(doc, parent, "PostalZone", direccion.CodigoPostal);
            if (!direccion.Provincia.IsNullOrEmpty())
                Cbc(doc, parent, "CountrySubentity", direccion.Provincia);

            var country = Cac(doc, parent, "Country");
            var iso2 = Contexto.SeleccionarPorId<PaisDtm>(direccion.IdPais).ISO2;
            Cbc(doc, country, "IdentificationCode", iso2);
        }

        private void AgregarMedioDePago(XmlDocument doc, XmlElement root)
        {
            var paymentMeans = Cac(doc, root, "PaymentMeans");
            var cuentas = Factura.Sociedad(Contexto)
                                 .Detalles<CuentaDeMiSociedadDtm>(Contexto)
                                 .Where(x => x.Activa == true)
                                 .ToList();

            if (cuentas.Count == 1)
            {
                Cbc(doc, paymentMeans, "PaymentMeansCode", "30");
                Cbc(doc, paymentMeans, "PaymentDueDate", Factura.VenceEl!.Value.ToString("yyyy-MM-dd"));
                var cuenta = cuentas[0].Cuenta(Contexto);
                var payeeAccount = Cac(doc, paymentMeans, "PayeeFinancialAccount");
                Cbc(doc, payeeAccount, "ID", cuenta.NumeroIban);
                var banco = cuenta.Banco(Contexto, errorSiNoHay: false);
                if (banco != null && !banco.BicSwift.IsNullOrEmpty())
                {
                    // BT-86: el BIC va directamente en FinancialInstitutionBranch/ID (UBL-SR-58, UBL-CR-664), no en FinancialInstitution
                    var financialInstitutionBranch = Cac(doc, payeeAccount, "FinancialInstitutionBranch");
                    Cbc(doc, financialInstitutionBranch, "ID", banco.BicSwift.PadRight(11, 'X').Substring(0, 11));
                }
            }
            else
            {
                // BR-61: código 30 exige IBAN (PayeeFinancialAccount/ID). Sin cuenta bancaria
                // concreta usamos código 1 (instrumento no definido) que no obliga a incluirlo.
                Cbc(doc, paymentMeans, "PaymentMeansCode", "1");
                Cbc(doc, paymentMeans, "PaymentDueDate", Factura.VenceEl!.Value.ToString("yyyy-MM-dd"));
            }
        }

        private void AgregarTotalesImpuestos(XmlDocument doc, XmlElement root)
        {
            var ivas = Factura.Ivas(Contexto);
            var totalIva = (ivas.Sum(x => x.Importe)).Redondear(2);

            var taxTotal = Cac(doc, root, "TaxTotal");
            CbcConAtributo(doc, taxTotal, "TaxAmount", Fmt(totalIva), "currencyID", Factura.Moneda);

            foreach (var iva in ivas)
            {
                if (iva.EsNosujeto) continue;

                var taxSubtotal = Cac(doc, taxTotal, "TaxSubtotal");
                CbcConAtributo(doc, taxSubtotal, "TaxableAmount",
                    Fmt((iva.BI).Redondear(2)), "currencyID", Factura.Moneda);
                CbcConAtributo(doc, taxSubtotal, "TaxAmount",
                    Fmt((iva.Importe).Redondear(2)), "currencyID", Factura.Moneda);

                var taxCategory = Cac(doc, taxSubtotal, "TaxCategory");
                Cbc(doc, taxCategory, "ID", CodigoCategoriaIva(iva));
                Cbc(doc, taxCategory, "Percent", Fmt((iva.Porcentaje).Redondear(2)));
                if (iva.EsIsp)
                    Cbc(doc, taxCategory, "TaxExemptionReasonCode", "VATEX-EU-AE");
                var taxScheme = Cac(doc, taxCategory, "TaxScheme");
                Cbc(doc, taxScheme, "ID", "VAT");
            }

            var irpf = Factura.Irpf(Contexto);
            if (irpf > 0)
            {
                // aplicarJoin: true para que BiSujeta e Irpf estén cargados
                var irpfEmt = Factura.IrpfEmt(Contexto, errorSiNoHay: false, aplicarJoin: true);

                var withholdingTaxTotal = Cac(doc, root, "WithholdingTaxTotal");
                // TaxAmount [1..1] a nivel de WithholdingTaxTotal
                CbcConAtributo(doc, withholdingTaxTotal, "TaxAmount",
                    Fmt((irpf).Redondear(2)), "currencyID", Factura.Moneda);

                var taxSubtotal = Cac(doc, withholdingTaxTotal, "TaxSubtotal");
                // TaxableAmount [0..1] — base imponible sujeta a retención
                if (irpfEmt?.BiSujeta != null)
                    CbcConAtributo(doc, taxSubtotal, "TaxableAmount",
                        Fmt((decimal)irpfEmt.BiSujeta), "currencyID", Factura.Moneda);
                // TaxAmount [1..1] — obligatorio en TaxSubtotal según XSD UBL 2.1 y 2.5
                CbcConAtributo(doc, taxSubtotal, "TaxAmount",
                    Fmt((irpf).Redondear(2)), "currencyID", Factura.Moneda);

                var taxCategory = Cac(doc, taxSubtotal, "TaxCategory");
                Cbc(doc, taxCategory, "ID", "S");
                // Percent [0..1] — porcentaje real de retención
                if (irpfEmt?.Irpf != null)
                    Cbc(doc, taxCategory, "Percent", Fmt((decimal)irpfEmt.Irpf));
                var taxScheme = Cac(doc, taxCategory, "TaxScheme");
                Cbc(doc, taxScheme, "ID", "IRPF");
            }
        }

        private void AgregarTotalesMonetarios(XmlDocument doc, XmlElement root)
        {
            var legalMonetaryTotal = Cac(doc, root, "LegalMonetaryTotal");
            var bi = (Factura.Bi(Contexto)).Redondear(2);
            var biConIva = (Factura.BiConIva(Contexto)).Redondear(2);
            var sinDescuento = (Factura.SinDescuento(Contexto)).Redondear(2);
            var aPagar = (Factura.APagar(Contexto)).Redondear(2);
            var descuento = Math.Round(sinDescuento - bi, 2);

            CbcConAtributo(doc, legalMonetaryTotal, "LineExtensionAmount", Fmt(bi), "currencyID", Factura.Moneda);
            CbcConAtributo(doc, legalMonetaryTotal, "TaxExclusiveAmount", Fmt(bi), "currencyID", Factura.Moneda);
            CbcConAtributo(doc, legalMonetaryTotal, "TaxInclusiveAmount", Fmt(biConIva), "currencyID", Factura.Moneda);
            if (descuento > 0)
                CbcConAtributo(doc, legalMonetaryTotal, "AllowanceTotalAmount", Fmt(descuento), "currencyID", Factura.Moneda);
            CbcConAtributo(doc, legalMonetaryTotal, "PayableAmount", Fmt(aPagar), "currencyID", Factura.Moneda);
        }

        private void AgregarLineas(XmlDocument doc, XmlElement root)
        {
            var lineas = Factura.Detalles<LineaDeUnaFaeDtm>(Contexto, aplicarJoin: true);
            int lineaUbl = 0;

            foreach (var linea in lineas)
            {
                if (linea.TipoDeLinea == enumTipoDeLinea.Comentario) continue;

                lineaUbl++;
                var invoiceLine = Cac(doc, root, "InvoiceLine");
                Cbc(doc, invoiceLine, "ID", lineaUbl.ToString());

                var unidad = ObtenerCodigoUnidad(linea.Unidad?.Sigla);
                var qty = Cbc(doc, invoiceLine, "InvoicedQuantity",
                                 Fmt((linea.Cantidad ?? 0).Redondear(2)));
                qty.SetAttribute("unitCode", unidad);

                CbcConAtributo(doc, invoiceLine, "LineExtensionAmount",
                    Fmt((linea.ImporteConDto).Redondear(2)), "currencyID", Factura.Moneda);

                if (linea.ImporteDeDto > 0)
                {
                    var allowanceCharge = Cac(doc, invoiceLine, "AllowanceCharge");
                    Cbc(doc, allowanceCharge, "ChargeIndicator", "false");
                    CbcConAtributo(doc, allowanceCharge, "Amount",
                        Fmt((linea.ImporteDeDto).Redondear(2)), "currencyID", Factura.Moneda);
                    CbcConAtributo(doc, allowanceCharge, "BaseAmount",
                        Fmt((linea.ImporteSinDto).Redondear(2)), "currencyID", Factura.Moneda);
                }

                var item = Cac(doc, invoiceLine, "Item");
                if (!linea.Anotacion.IsNullOrEmpty())
                    Cbc(doc, item, "Description", linea.Anotacion);
                Cbc(doc, item, "Name", linea.Concepto);

                if (linea.IdIvaR.HasValue && linea.IvaRepercutido != null &&
                    linea.IvaRepercutido.Clase != enumClasesDeIvaRep.NSJ)
                {
                    var classifiedTaxCategory = Cac(doc, item, "ClassifiedTaxCategory");
                    Cbc(doc, classifiedTaxCategory, "ID", CodigoCategoriaIvaLinea(linea));
                    Cbc(doc, classifiedTaxCategory, "Percent",
                        Fmt((linea.IvaRepercutido.Porcentaje).Redondear(2)));
                    var taxScheme = Cac(doc, classifiedTaxCategory, "TaxScheme");
                    Cbc(doc, taxScheme, "ID", "VAT");
                }

                var price = Cac(doc, invoiceLine, "Price");
                CbcConAtributo(doc, price, "PriceAmount",
                    Fmt((linea.Precio ?? 0).Redondear(6), 6), "currencyID", Factura.Moneda);
            }
        }

        // ── Helpers estáticos de categoría de IVA ─────────────────────────────

        private static string CodigoCategoriaIva(ImportePorTipoDeIva iva)
        {
            if (iva.EsIsp) return "AE";
            if (iva.EsExportacion) return iva.EsIntraComunitario ? "K" : "G";
            if (iva.EsExento) return "E";
            return "S";
        }

        private static string CodigoCategoriaIvaLinea(LineaDeUnaFaeDtm linea)
        {
            if (linea.IvaRepercutido == null) return "S";
            if (linea.IvaRepercutido.Clase == enumClasesDeIvaRep.ISP) return "AE";
            if (linea.IvaRepercutido.Exento) return "E";
            return "S";
        }

        private static string ObtenerCodigoUnidad(string sigla)
        {
            if (sigla.IsNullOrEmpty()) return "EA";
            return sigla.ToUpper() switch
            {
                "H" or "HR" or "HOR" => "HUR",
                "D" or "DÍA" or "DIA" => "DAY",
                "MES" => "MON",
                "KG" => "KGM",
                "L" or "LT" => "LTR",
                "M" => "MTR",
                "M2" => "MTK",
                "M3" => "MTQ",
                "KM" => "KMT",
                "UD" or "UDS" or "UNI" or "U" => "EA",
                _ => "EA"
            };
        }

        // ── Helpers de construcción XML ───────────────────────────────────────

        /// <summary>Formatea decimales con cultura invariante (punto como separador).</summary>
        protected static string Fmt(double value, int decimales = 2) => Fmt((decimal)value, decimales);

        protected static string Fmt(decimal value, int decimales = 2)
            => value.Formatear(decimales: decimales, alineacion: false, separadorDecimal: ".");

        protected static XmlElement Cac(XmlDocument doc, XmlElement parent, string localName)
        {
            var element = doc.CreateElement("cac", localName, NsCac);
            parent.AppendChild(element);
            return element;
        }

        protected static XmlElement Cbc(XmlDocument doc, XmlElement parent, string localName, string value)
        {
            var element = doc.CreateElement("cbc", localName, NsCbc);
            element.InnerText = value ?? string.Empty;
            parent.AppendChild(element);
            return element;
        }

        protected static XmlElement CbcConAtributo(XmlDocument doc, XmlElement parent,
            string localName, string value, string atributo, string valorAtributo)
        {
            var element = Cbc(doc, parent, localName, value);
            element.SetAttribute(atributo, valorAtributo);
            return element;
        }
    }
}