using Gestor.Errores;
using Newtonsoft.Json.Linq;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Gastos;
using ServicioDeDatos.MaestrosTecnico;
using ServicioDeDatos.Negocio;
using ServicioDeDatos.Terceros;
using ServicioDeDatos.Ventas;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Utilidades;

namespace ServicioDeDatos.Contabilidad
{

    public enum enumSistemaContable
    {
        [Description("Contabilidad Ncs")]
        NCS,
        [Description("Contabilidad ContaSol")]
        ContaSol,
        [Description("Contabilidad Odoo")]
        Odoo,
        [Description("Contabilidad Holded")]
        Holded
    }

    public enum enumEtapasDePreasiento
    {
        [Description("Ids de estados en los un preasiento está pendiente")]
        SPR_Etapa_Pendiente,
        [Description("Ids de estados en los un preasiento está contabilizado")]
        SPR_Etapa_Contabilizado,
        [Description("Ids de estados en los que un preasiento está cancelado")]
        SPR_Etapa_Cancelado,
        [Description("Ids de estados en los que un preasiento está anulado en contabilidad")]
        SPR_Etapa_Anulado
    }

    public enum enumParametrosDePreasiento
    {
        [Description("Relación entre un id de tipo de preasiento y el código de diario a usar")]
        SPR_Codigos_De_Diario,
        [Description("Relación entre la sociedad, el negocio, el id del tipo y el código de actividad a usar")]
        SPR_Codigos_De_Actividad,
        [Description("Relación entre un id de cuenta bancaria y el código de cuenta contable")]
        SPR_CtaBancaria_CtaContable,
        [Description("código de cuenta contable de caja")]
        SPR_Cuenta_De_Caja,
        [Description("Relación entre un id de tarjeta y el código de cuenta contable")]
        SPR_Tarjeta_CtaContable,
        [Description("Relación entre un id de tipo de preasiento y el origen de su generación")]
        SPR_Negocio_Origen,
        [Description("Indica para un Id de sociedad cual es el Id del CG documental")]
        SPR_Sociedad_CG_Documental,
        [Description("Indica que id de archivador usar para almacenar el fichero de los preasientos generados")]
        SPR_Tipo_De_Archivador,
        [Description("Define los campos de la acción necesaria para contabilizar en un sistema informático (depende de la sociedad)")]
        SPR_Contabilizar_En,
        [Description("Define los campos de la acción necesaria para regenerar un lote contable (depende de la sociedad)")]
        SPR_RegenerarLote_Para,
        [Description("Define códigos contables por naturaleza")]
        SPR_CodigosPorNaturaleza,
        [Description("Define los campos de la acción necesaria para generar el fichero de cuentas contables de terceros (depende de la sociedad)")]
        SPR_CuentasDeTerceros_En,
        [Description("Define los planes contables de las sociedades gestionadas")]
        SPR_Plan_Contable,
        [Description("Indica si la sociedad usa ROI")]
        SPR_Usa_Roi,
        [Description("lista de los ids de naturalezas que indican que son materiales")]
        SPR_Naturalezas_De_Materiales,
        [Description("lista de los ids de naturalezas que indican que son suministros")]
        SPR_Naturalezas_De_Suministros,
        [Description("lista de los ids de naturalezas que indican que es arrendamiento")]
        SPR_Naturalezas_De_Arrendamiento,
        [Description("lista de ids de usuarios que pueden generar preasientos de manera manual para su contabilización")]
        SPR_Usuarios_Con_Permiso_Para_Generar,
        [Description("Indica si ha de generar asientos de pagos")]
        SPR_Generar_Preasiento_De_Pago,
        [Description("Indica si ha de generar asientos de facturas emitidas")]
        SPR_Generar_Preasiento_De_FacturaEmitida,
        [Description("Indica si ha de generar asientos de facturas recibidas")]
        SPR_Generar_Preasiento_De_FacturaRecibida,
        [Description("Indica si ha de generar asientos de cobros")]
        SPR_Generar_Preasiento_De_Cobro,
        [Description("Indica si ha de generar asientos de movimientos de almacén, por defecto no se generan")]
        SPR_Generar_Preasiento_De_Almacen,
        [Description("Indica si ha de generar asientos de las entregas y devoluciones de pedidos en la obra de un expediente, por defecto no se generan")]
        SPR_Generar_Preasiento_De_Pedido,
        [Description("Indica si ha de generar asientos de los apuntes de gastos e ingresos de los expedientes, por defecto no se generan")]
        SPR_Generar_Preasiento_De_Expediente,
        [Description("Indica el concepto de gatos en la Estimación Directa de NCS")]
        SPR_NCS_Conceptos_De_Gasto,
        [Description("Relación entre los ivas y retenciones de Se10 y el nombre del impuesto en Odoo")]
        SPR_Impuestos_De_Odoo,
        [Description("Relación entre un id de tipo de preasiento y el diario de Odoo (nombre o código) donde se importa, si no se indica Odoo usa el de por defecto")]
        SPR_Diarios_De_Odoo
    }

    // Clase de impuesto de SPR_Impuestos_De_Odoo: los ivas se relacionan por su id y las retenciones por su porcentaje
    public enum enumClaseDeImpuestoDeOdoo
    {
        IvaSoportado,
        IvaRepercutido,
        RetencionSoportada,
        RetencionRepercutida
    }

    // Ámbito de una operación con iva según la dirección fiscal de la factura y si es de bienes (materiales) o de servicios: un mismo
    // iva de Se10 puede corresponder a impuestos distintos de Odoo según el ámbito (en NCS es el tipo de operación IV01, IV02...)
    public enum enumAmbitoDeOperacion
    {
        Nacional,
        IntracomunitariaBienes,
        IntracomunitariaServicios,
        Extracomunitaria
    }

    public class ImpuestoDeOdoo
    {
        public enumClaseDeImpuestoDeOdoo Clase { get; set; }
        public int IdIva { get; set; }
        // sólo para los ivas; si no se indica es Nacional
        public enumAmbitoDeOperacion Ambito { get; set; }
        public decimal Porcentaje { get; set; }
        public string Impuesto { get; set; }
    }

    public class DiarioDeOdoo
    {
        public int IdTipoPreasiento { get; set; }
        public string Diario { get; set; }
    }

    internal class CtaContablePorCtaBancaria
    {
        internal int IdCuentaBancaria { get; set; }
        internal string CodigoDeCuenta { get; set; }
    }
    internal class TarjetaPorCtaBancaria
    {
        internal int IdTarjeta { get; set; }
        internal string CodigoDeCuenta { get; set; }
    }
    internal class UsaPreasiento
    {
        internal int IdSociedad { get; set; }
        internal string Valor { get; set; }
    }


    public class CodigosDeDiario
    {
        public int IdTipoPreasiento { get; set; }
        public string CodigoDeDiario { get; set; }
    }


    public class ActividadesEstimacionDirecta
    {
        public int IdSociedad { get; set; }
        public int IdNegocio { get; set; }
        public int IdTipo { get; set; }
        public string Actividad { get; set; }
    }

    internal class ConceptosDeGastoEnNcsDeEstimacionDirecta
    {
        internal int IdNaturaleza { get; set; }
        internal string Concepto { get; set; }
    }

    public class Negocios
    {
        public int IdTipoPreasiento { get; set; }
        public int IdNegocio { get; set; }
    }
    public class ContabilizarEn
    {
        public int IdSociedad { get; set; }
        public string Metodo { get; set; }
        public string Nombre { get; set; }
        // dígitos de las cuentas auxiliares en el sistema contable (ContaSol), opcional en el json
        public int Digitos { get; set; }
    }

    public class RegenerarLotePara
    {
        public int IdSociedad { get; set; }
        public string Metodo { get; set; }
        public string Nombre { get; set; }
    }

    public class CodigosPorNaturaleza
    {
        public int IdNaturaleza { get; set; }
        public string CodigoConcepto { get; set; }
        public string CodigoIva { get; set; }
    }

    public class CuentasDeTerceros
    {
        public int IdSociedad { get; set; }
        public string Metodo { get; set; }
        public string Nombre { get; set; }
    }

    public class PlanContable
    {
        public int IdSociedad { get; set; }
        public string IdPlanContable { get; set; }
    }
    public class UsaRoi
    {
        public int IdSociedad { get; set; }
        public string LoUsa { get; set; }
    }
    public class CGDocumentalDeLaSociedad
    {
        public int IdSociedad { get; set; }
        public int IdCgDocumental { get; set; }
    }

    public static class VariablesDePreasiento
    {
        private static readonly string _jsonDeSPR_CtaBancaria_CtaContable = $"[{{\"IdCuentaBancaria\": 0,\"CodigoDeCuenta\": \"{ltrCuenta.Banco}\"}}]";
        private static readonly string _jsonDeSPR_Tarjeta_CtaContable = $"[{{\"IdTarjeta\": 0,\"CodigoDeCuenta\": \"{ltrCuenta.Tarjeta}\"}}]";
        private const string _jsonDeSPR_Codigos_De_Diario = "[{\"IdTipoPreasiento\": 0,\"CodigoDeDiario\": \"0\"}]";
        private static readonly string _jsonDeSPR_Codigos_De_Actividad = $"[{{\"IdSociedad\": 0,\"IdNegocio\": 0,\"IdTipo\": 0,\"Actividad\": \"0\"}}]";
        private const string _jsonDeSPR_Negocio_Origen = "[{\"IdTipoPreasiento\": 0,\"IdNegocio\": 0}]";
        private const string _jsonDeSPR_Sociedad_Cg_Documental = "[{\"IdSociedad\": 0,\"IdCgDocumental\": 0}]";
        private const string _jsonDeSPR_Contabilizar_En = "[{\"IdSociedad\": 0,\"Metodo\": \"Contabilizar_en\",\"Nombre\": \"Contabilizar en ...\"}]";
        private const string _jsonDeSPR_RegenerarLote_Para = "[{\"IdSociedad\": 0,\"Metodo\": \"RegenerarLote_Para\",\"Nombre\": \"Regenerar lote para ...\"}]";
        private const string _jsonDeSPR_CuentasDeTercero_En = "[{\"IdSociedad\": 0,\"Metodo\": \"MetodoQueGenera\",\"Nombre\": \"Cuentas contables de tercero en ...\"}]";
        private const string _jsonDeSPR_CodigosPorNaturaleza = "[{\"IdNaturaleza\": 0,\"CodigoConcepto\": \"\",\"CodigoIva\": \"\"}]";
        private const string _jsonDeSPR_Sociedad_PlanContable = "[{\"IdSociedad\": 0,\"IdPlanContable\": \"0\"}]";
        private const string _jsonDeSPR_Sociedad_Usa_Roi = "[{\"IdSociedad\": 0,\"LoUsa\": \"-1\"}]";
        private const string _SPR_Naturalezas_Contables_Materiales = Literal.Cero;
        private const string _SPR_Naturalezas_Contables_Suministros = Literal.Cero;
        private const string _SPR_Naturalezas_Contables_Arrendamiento = Literal.Cero;
        private static readonly string _jsonDeSPR_Genera_Preasiento = $"[{{\"IdSociedad\": 0,\"Valor\": \"S\"}}]";
        private static readonly string _jsonDeSPR_NCS_Concepto_Del_Gasto = $"[{{\"IdNaturaleza\": 0,\"Concepto\": \"\"}}]";
        private const string _jsonDeSPR_Impuestos_De_Odoo = "[{\"Clase\": \"IvaSoportado\",\"IdIva\": 0,\"Ambito\": \"Nacional\",\"Impuesto\": \"\"},{\"Clase\": \"IvaRepercutido\",\"IdIva\": 0,\"Ambito\": \"Nacional\",\"Impuesto\": \"\"},{\"Clase\": \"RetencionSoportada\",\"Porcentaje\": 0,\"Impuesto\": \"\"},{\"Clase\": \"RetencionRepercutida\",\"Porcentaje\": 0,\"Impuesto\": \"\"}]";
        private const string _jsonDeSPR_Diarios_De_Odoo = "[{\"IdTipoPreasiento\": 0,\"Diario\": \"\"}]";

        private static string etapaDePendiente => enumNegocio.Preasiento.Parametro(enumEtapasDePreasiento.SPR_Etapa_Pendiente).Valor;
        private static string etapaDeContabilizado => enumNegocio.Preasiento.Parametro(enumEtapasDePreasiento.SPR_Etapa_Contabilizado).Valor;
        private static string etapaDeCancelado => enumNegocio.Preasiento.Parametro(enumEtapasDePreasiento.SPR_Etapa_Cancelado).Valor;
        private static string etapaDeAnulado => enumNegocio.Preasiento.Parametro(enumEtapasDePreasiento.SPR_Etapa_Anulado).Valor;


        public static string Estados(this enumEtapasDePreasiento etapa)
        {
            string estados = null;
            switch (etapa)
            {
                case enumEtapasDePreasiento.SPR_Etapa_Contabilizado: estados = etapaDeContabilizado; break;
                case enumEtapasDePreasiento.SPR_Etapa_Pendiente: estados = etapaDePendiente; break;
                case enumEtapasDePreasiento.SPR_Etapa_Cancelado: estados = etapaDeCancelado; break;
                case enumEtapasDePreasiento.SPR_Etapa_Anulado: estados = etapaDeAnulado; break;
            }

            return estados.IsNullOrEmpty() ? enumNegocio.Preasiento.DefinirEtapaSiLoIndicaConfiguracion(etapa, ltrEstados.EstadoNulo) : estados;
        }

        public static bool EstaEnLaEtapa(this PreasientoDtm preasiento, enumEtapasDePreasiento etapa) => etapa.Lista().Contains(preasiento.IdEstado);

        public static List<int> Lista(this enumEtapasDePreasiento etapa) => etapa.Estados().ToLista<int>(Simbolos.Coma);

        public static bool ContieneLaEtapa(this List<enumEtapasDePreasiento> etapas, enumEtapasDePreasiento etapa) => etapas.Contains(etapa);

        public static bool EstaEnAlgunaDeLasEtapa(this PreasientoDtm preasiento, List<enumEtapasDePreasiento> etapas)
        {
            var etapasDeLacircuito = preasiento.Etapas();
            foreach (var etapa in etapas)
                if (etapasDeLacircuito.Contains(etapa)) return true;
            return false;
        }

        public static (List<int> estados, enumEtapasDePreasiento etapa) EstadosDeLaEtapa(this enumEtapasDePreasiento etapa) => (etapa.Lista(), etapa);


        public static List<enumEtapasDePreasiento> Etapas(this PreasientoDtm preasiento)
        {
            var etapas = new List<enumEtapasDePreasiento>();
            if (preasiento.EstaEnLaEtapa(enumEtapasDePreasiento.SPR_Etapa_Pendiente))
                etapas.Add(enumEtapasDePreasiento.SPR_Etapa_Pendiente);
            if (preasiento.EstaEnLaEtapa(enumEtapasDePreasiento.SPR_Etapa_Contabilizado))
                etapas.Add(enumEtapasDePreasiento.SPR_Etapa_Contabilizado);
            if (preasiento.EstaEnLaEtapa(enumEtapasDePreasiento.SPR_Etapa_Cancelado))
                etapas.Add(enumEtapasDePreasiento.SPR_Etapa_Cancelado);
            if (preasiento.EstaEnLaEtapa(enumEtapasDePreasiento.SPR_Etapa_Anulado))
                etapas.Add(enumEtapasDePreasiento.SPR_Etapa_Anulado);
            return etapas;
        }

        public static string CadenaDeEtapas(this PreasientoDtm preasiento) => string.Join(Simbolos.separadorDeEtapas, preasiento.Etapas());

        public static enumEtapasDePreasiento Etapa(this PreasientoDtm preasiento)
        {
            var etapas = preasiento.Etapas();
            if (etapas.Count == 0)
                Excepciones.EtapaNoDefinida(enumNegocio.Preasiento, preasiento.Propiedad<EstadoDtm>(typeof(EstadoDeUnPreasientoDtm)).Nombre);

            if (etapas.Count > 1)
                Excepciones.MasDeUnaEtapa(enumNegocio.Preasiento, preasiento.Referencia, etapas);

            return etapas[0];
        }

        public static string Nombre(this enumEtapasDePreasiento etapa, bool minusculas = true)
        {
            switch (etapa)
            {
                case enumEtapasDePreasiento.SPR_Etapa_Pendiente: return minusculas ? "pendiente" : "Pendiente";
                case enumEtapasDePreasiento.SPR_Etapa_Contabilizado: return minusculas ? "contabilizado" : "Contabilizado";
                case enumEtapasDePreasiento.SPR_Etapa_Cancelado: return minusculas ? "cancelado" : "Cancelado";
                case enumEtapasDePreasiento.SPR_Etapa_Anulado: return minusculas ? "anulado" : "Anulado";
            }
            return etapa.ToString();
        }


        public static ContabilizarEn ContabilizarEn(this SociedadDtm sociedad, bool errorSiNoDefinido = true)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Contabilizar_En, valorPorDefecto: _jsonDeSPR_Contabilizar_En).Valor;

            var sistemasContables = ParsearContabilizarEn(json);
            var contabilizarEn = sistemasContables.FirstOrDefault(x => x.IdSociedad == sociedad.Id);
            if (contabilizarEn == null && errorSiNoDefinido)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_Contabilizar_En.ToString()}' para la sociedad '{sociedad.NIF}' con id '{sociedad.Id}'");

            return contabilizarEn;
        }

        // Dígitos de las cuentas auxiliares de ContaSol cuando no se indican en el parámetro SPR_Contabilizar_En
        public const int DigitosPorDefectoDeContasol = 8;

        // Dígitos de las cuentas del plan contable de Odoo cuando no se indican (los del plan español por defecto)
        public const int DigitosPorDefectoDeOdoo = 6;

        // Dígitos de las cuentas de Holded cuando no se indican (Holded trabaja por defecto con 8)
        public const int DigitosPorDefectoDeHolded = 8;

        // Ncs siempre trabaja con cuentas de 11 dígitos
        public const int DigitosDeNcs = 11;

        // ContaSol, Odoo y Holded trabajan con cuentas de los dígitos que se indican en la sociedad, entre estos límites
        public const int MinimoDeDigitos = 4;
        public const int MaximoDeDigitos = 10;

        public static bool UsaDigitosVariables(this enumSistemaContable sistema) => sistema != enumSistemaContable.NCS;

        public static int DigitosPorDefecto(this enumSistemaContable sistema) =>
            sistema == enumSistemaContable.ContaSol ? DigitosPorDefectoDeContasol
            : sistema == enumSistemaContable.Odoo ? DigitosPorDefectoDeOdoo
            : sistema == enumSistemaContable.Holded ? DigitosPorDefectoDeHolded
            : DigitosDeNcs;

        // Sistema contable configurado para la sociedad y dígitos de sus cuentas; (null, 0) si la sociedad no tiene sistema contable
        public static (enumSistemaContable? sistema, int digitos) SistemaYDigitosParaContabilizar(this SociedadDtm sociedad)
        {
            var contabilizarEn = sociedad.ContabilizarEn(errorSiNoDefinido: false);
            if (contabilizarEn is null)
                return (null, 0);

            var sistema = contabilizarEn.SistemaContable();
            if (!sistema.UsaDigitosVariables())
                return (sistema, DigitosDeNcs);

            return (sistema, contabilizarEn.Digitos > 0 ? contabilizarEn.Digitos : sistema.DigitosPorDefecto());
        }

        // Sistema contable al que apunta el método configurado (la estimación directa también es de Ncs)
        public static enumSistemaContable SistemaContable(this ContabilizarEn contabilizarEn) =>
            contabilizarEn?.Metodo == MetodoParaContabilizar(enumSistemaContable.ContaSol) ? enumSistemaContable.ContaSol
            : contabilizarEn?.Metodo == MetodoParaContabilizar(enumSistemaContable.Odoo) ? enumSistemaContable.Odoo
            : contabilizarEn?.Metodo == MetodoParaContabilizar(enumSistemaContable.Holded) ? enumSistemaContable.Holded
            : enumSistemaContable.NCS;

        public static string MetodoParaContabilizar(this enumSistemaContable sistema) =>
            sistema == enumSistemaContable.ContaSol ? "ContabilizarEnContasol"
            : sistema == enumSistemaContable.Odoo ? "ContabilizarEnOdoo"
            : sistema == enumSistemaContable.Holded ? "ContabilizarEnHolded"
            : "ContabilizarEnNcs";

        // Json del parámetro SPR_Contabilizar_En con la sociedad apuntando al sistema contable y dígitos indicados (los dígitos solo se guardan
        // para ContaSol, Odoo y Holded, Ncs siempre usa 11); null si ya estaba así configurada
        public static string JsonParaContabilizarEn(this SociedadDtm sociedad, enumSistemaContable sistema, int digitos)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Contabilizar_En, valorPorDefecto: _jsonDeSPR_Contabilizar_En).Valor;
            var actual = ParsearContabilizarEn(json).FirstOrDefault(x => x.IdSociedad == sociedad.Id);
            if (actual is not null && actual.SistemaContable() == sistema && (!sistema.UsaDigitosVariables() || actual.Digitos == digitos))
                return null;

            var jsonArray = JArray.Parse(json);
            var item = jsonArray.FirstOrDefault(x => x["IdSociedad"]?.Value<int>() == sociedad.Id) as JObject;
            if (item is null)
            {
                item = new JObject { ["IdSociedad"] = sociedad.Id };
                jsonArray.Add(item);
            }
            item["Metodo"] = sistema.MetodoParaContabilizar();
            item["Nombre"] = sistema.Descripcion();
            if (sistema.UsaDigitosVariables())
                item["Digitos"] = digitos > 0 ? digitos : sistema.DigitosPorDefecto();
            else
                item.Remove("Digitos");
            return jsonArray.ToString(Newtonsoft.Json.Formatting.None);
        }

        public static RegenerarLotePara RegenerarLotePara(this SociedadDtm sociedad)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_RegenerarLote_Para, valorPorDefecto: _jsonDeSPR_RegenerarLote_Para).Valor;

            var metodParaRegenerar = ParsearRegenerarLotePara(json);
            var regenerarPara = metodParaRegenerar.FirstOrDefault(x => x.IdSociedad == sociedad.Id);
            if (regenerarPara == null)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_RegenerarLote_Para.ToString()}' para la sociedad '{sociedad.NIF}' con id '{sociedad.Id}'");

            return regenerarPara;
        }

        public static CodigosPorNaturaleza CodigosPorNaturaleza(this NaturalezaDtm naturaleza)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_CodigosPorNaturaleza, valorPorDefecto: _jsonDeSPR_CodigosPorNaturaleza).Valor;

            var codigosPorNaturaleza = ParsearCodigosPorNaturaleza(json);
            var codigoPorNaturaleza = codigosPorNaturaleza.FirstOrDefault(x => x.IdNaturaleza == naturaleza.Id);
            if (codigoPorNaturaleza == null)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_CodigosPorNaturaleza.ToString()}' para la naturaleza '{naturaleza.Nombre}' con Id '{naturaleza.Id}'");

            return codigoPorNaturaleza;
        }

        private static List<CodigosPorNaturaleza> ParsearCodigosPorNaturaleza(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new CodigosPorNaturaleza
                {
                    IdNaturaleza = item["IdNaturaleza"].Value<int>(),
                    CodigoConcepto = item["CodigoConcepto"].Value<string>(),
                    CodigoIva = item["CodigoIva"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_CodigosPorNaturaleza}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_CodigosPorNaturaleza.ToString()}'", ex);
            }
            return null;
        }

        public static CuentasDeTerceros CuentasDeTerceros(this SociedadDtm sociedad)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_CuentasDeTerceros_En, valorPorDefecto: _jsonDeSPR_CuentasDeTercero_En).Valor;

            var cuentasDeTerceros = ParsearCuentasDeTercerosEn(json);
            var cuentasDeTercerosEn = cuentasDeTerceros.FirstOrDefault(x => x.IdSociedad == sociedad.Id);
            if (cuentasDeTercerosEn == null)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_CuentasDeTerceros_En.ToString()}' para la sociedad '{sociedad.NIF}'");

            return cuentasDeTercerosEn;
        }

        // Impuestos de Odoo con los que se relacionan los ivas y retenciones de Se10 (las filas sin impuesto no cuentan)
        public static List<ImpuestoDeOdoo> ImpuestosDeOdoo()
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Impuestos_De_Odoo, crearParametro: true, valorPorDefecto: _jsonDeSPR_Impuestos_De_Odoo).Valor;
            try
            {
                return JArray.Parse(json).Select(item => new ImpuestoDeOdoo
                {
                    Clase = Enum.Parse<enumClaseDeImpuestoDeOdoo>(item["Clase"].Value<string>(), ignoreCase: true),
                    IdIva = item["IdIva"]?.Value<int>() ?? 0,
                    Ambito = (item["Ambito"]?.Value<string>()).IsNullOrEmpty()
                        ? enumAmbitoDeOperacion.Nacional
                        : Enum.Parse<enumAmbitoDeOperacion>(item["Ambito"].Value<string>(), ignoreCase: true),
                    Porcentaje = item["Porcentaje"]?.Value<decimal>() ?? 0,
                    Impuesto = item["Impuesto"]?.Value<string>()?.Trim()
                }).Where(i => !i.Impuesto.IsNullOrEmpty()).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' del parámetro de negocio '{enumParametrosDePreasiento.SPR_Impuestos_De_Odoo}', ha de tener el formato '{_jsonDeSPR_Impuestos_De_Odoo}'", ex);
            }
            return null;
        }

        // Diario de Odoo de cada tipo de preasiento; si un tipo no lo tiene, Odoo usa su diario por defecto
        public static List<DiarioDeOdoo> DiariosDeOdoo()
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Diarios_De_Odoo, crearParametro: true, valorPorDefecto: _jsonDeSPR_Diarios_De_Odoo).Valor;
            try
            {
                return JArray.Parse(json).Select(item => new DiarioDeOdoo
                {
                    IdTipoPreasiento = item["IdTipoPreasiento"].Value<int>(),
                    Diario = item["Diario"]?.Value<string>()?.Trim()
                }).Where(d => !d.Diario.IsNullOrEmpty()).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' del parámetro de negocio '{enumParametrosDePreasiento.SPR_Diarios_De_Odoo}', ha de tener el formato '{_jsonDeSPR_Diarios_De_Odoo}'", ex);
            }
            return null;
        }


        private static List<CuentasDeTerceros> ParsearCuentasDeTercerosEn(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new CuentasDeTerceros
                {
                    IdSociedad = item["IdSociedad"].Value<int>(),
                    Metodo = item["Metodo"].Value<string>(),
                    Nombre = item["Nombre"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Contabilizar_En}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Contabilizar_En.ToString()}'", ex);
            }
            return null;
        }

        private static List<ContabilizarEn> ParsearContabilizarEn(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new ContabilizarEn
                {
                    IdSociedad = item["IdSociedad"].Value<int>(),
                    Metodo = item["Metodo"].Value<string>(),
                    Nombre = item["Nombre"].Value<string>(),
                    Digitos = item["Digitos"]?.Value<int>() ?? 0,
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Contabilizar_En}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Contabilizar_En.ToString()}'", ex);
            }
            return null;
        }

        private static List<RegenerarLotePara> ParsearRegenerarLotePara(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new RegenerarLotePara
                {
                    IdSociedad = item["IdSociedad"].Value<int>(),
                    Metodo = item["Metodo"].Value<string>(),
                    Nombre = item["Nombre"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_RegenerarLote_Para}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_RegenerarLote_Para.ToString()}'", ex);
            }
            return null;
        }

        public static PlanContable PlanContable(this SociedadDtm sociedad)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Plan_Contable, valorPorDefecto: _jsonDeSPR_Sociedad_PlanContable).Valor;

            var planesContables = ParsearPlanesContables(json);
            var planContable = planesContables.FirstOrDefault(x => x.IdSociedad == sociedad.Id);
            if (planContable == null)
                GestorDeErrores.Emitir($"Ha de configurar el plan contable '{enumParametrosDePreasiento.SPR_Plan_Contable.ToString()}' para la sociedad '{sociedad.NIF}'");

            return planContable;
        }

        public static bool UsaRoi(this SociedadDtm sociedad)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Usa_Roi, valorPorDefecto: _jsonDeSPR_Sociedad_Usa_Roi).Valor;

            var quienUsaRoi = ParsearUsaRoi(json);
            var usaRoi = quienUsaRoi.FirstOrDefault(x => x.IdSociedad == sociedad.Id);
            if (usaRoi == null || (usaRoi.LoUsa != "S" && usaRoi.LoUsa != "N"))
                GestorDeErrores.Emitir($"Ha de configurar si la sociedad '{sociedad.NIF}' usa Roi, valores válidos: S/N");

            return usaRoi.LoUsa == "S";
        }

        public static bool EsSuministro(NaturalezaDtm naturaleza)
        =>
        NaturalezasDeSuministros().Contains(naturaleza.Id);

        public static bool EsMaterial(NaturalezaDtm naturaleza)
        =>
        NaturalezasDeMateriales().Contains(naturaleza.Id);

        public static bool EsArrendamiento(NaturalezaDtm naturaleza)
        =>
        NaturalezasDeArrendamiento().Contains(naturaleza.Id);

        private static List<int> NaturalezasDeMateriales()
        {
            var lista = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Naturalezas_De_Materiales, valorPorDefecto: _SPR_Naturalezas_Contables_Materiales).Valor.ToLista<int>();
            return lista;
        }

        private static List<int> NaturalezasDeArrendamiento()
        {
            var lista = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Naturalezas_De_Arrendamiento, valorPorDefecto: _SPR_Naturalezas_Contables_Arrendamiento).Valor.ToLista<int>();
            return lista;
        }

        private static List<int> NaturalezasDeSuministros()
        {
            var lista = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Naturalezas_De_Suministros, valorPorDefecto: _SPR_Naturalezas_Contables_Suministros).Valor.ToLista<int>();
            return lista;
        }

        public static void ValidarNaturalezasContables()
        {
            var naturalezas = NaturalezasDeMateriales();
            if (naturalezas.Count == 0 || (naturalezas.Count == 1 && naturalezas[0] == 0))
            {
                GestorDeErrores.Emitir($"Debe definir las clases de naturalezas contables en el parámetro '{enumParametrosDePreasiento.SPR_Naturalezas_De_Materiales.ToString()}'");
            }
            naturalezas = NaturalezasDeSuministros();
            if (naturalezas.Count == 0 || (naturalezas.Count == 1 && naturalezas[0] == 0))
            {
                GestorDeErrores.Emitir($"Debe definir las clases de naturalezas contables en el parámetro '{enumParametrosDePreasiento.SPR_Naturalezas_De_Suministros.ToString()}'");
            }
            naturalezas = NaturalezasDeArrendamiento();
            if (naturalezas.Count == 0 || (naturalezas.Count == 1 && naturalezas[0] == 0))
            {
                GestorDeErrores.Emitir($"Debe definir las clases de naturalezas contables en el parámetro '{enumParametrosDePreasiento.SPR_Naturalezas_De_Arrendamiento.ToString()}'");
            }
        }

        private static List<PlanContable> ParsearPlanesContables(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new PlanContable
                {
                    IdSociedad = item["IdSociedad"].Value<int>(),
                    IdPlanContable = item["IdPlanContable"].Value<string>()
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Sociedad_PlanContable}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Plan_Contable.ToString()}'", ex);
            }
            return null;
        }

        private static List<UsaRoi> ParsearUsaRoi(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new UsaRoi
                {
                    IdSociedad = item["IdSociedad"].Value<int>(),
                    LoUsa = item["LoUsa"].Value<string>()
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Sociedad_Usa_Roi}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Usa_Roi.ToString()}'", ex);
            }
            return null;
        }
        // CG donde se crean los lotes contables de la sociedad: ha de estar configurado y ser de la sociedad
        public static int IdCgDocumentalDeSpr(this SociedadDtm sociedad, ContextoSe contexto)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Sociedad_CG_Documental, valorPorDefecto: _jsonDeSPR_Sociedad_Cg_Documental).Valor;

            var cgsDocumentales = ParsearCGDocumental(json);
            var cgDocumental = cgsDocumentales.FirstOrDefault(x => x.IdSociedad == sociedad.Id);
            if (cgDocumental == null)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_Sociedad_CG_Documental.ToString()}' para la sociedad '{sociedad.NIF}'");

            sociedad.ValidarCgDocumental(contexto, cgDocumental.IdCgDocumental);
            return cgDocumental.IdCgDocumental;
        }

        private static List<CGDocumentalDeLaSociedad> ParsearCGDocumental(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new CGDocumentalDeLaSociedad
                {
                    IdSociedad = item["IdSociedad"].Value<int>(),
                    IdCgDocumental = item["IdCgDocumental"].Value<int>()
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Sociedad_Cg_Documental}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Sociedad_CG_Documental.ToString()}'", ex);
            }
            return null;
        }

        public static int IdNegocio(this ITipoDeElementoDtm tipo)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Negocio_Origen, valorPorDefecto: _jsonDeSPR_Negocio_Origen).Valor;

            var relaciones = ParsearNegocios(json);
            var relacion = relaciones.FirstOrDefault(x => x.IdTipoPreasiento == tipo.Id);
            if (relacion == null)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_Codigos_De_Diario.ToString()}' para el id de tipo preasiento '{tipo.Id}'");

            return relacion.IdNegocio;
        }


        // Al revés que IdNegocio: el tipo de preasiento que tiene como origen el negocio indicado (ha de haber uno y sólo uno)
        public static int IdTipoPreasientoDelNegocio(int idNegocio, string negocio)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Negocio_Origen, valorPorDefecto: _jsonDeSPR_Negocio_Origen).Valor;

            var relaciones = ParsearNegocios(json).Where(x => x.IdNegocio == idNegocio).ToList();
            if (relaciones.Count != 1)
                GestorDeErrores.Emitir($"Ha de configurar en el parámetro '{enumParametrosDePreasiento.SPR_Negocio_Origen}' un único tipo de preasiento para el negocio '{negocio}' (id {idNegocio}), hay {relaciones.Count}");

            return relaciones[0].IdTipoPreasiento;
        }

        private static List<Negocios> ParsearNegocios(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new Negocios
                {
                    IdTipoPreasiento = item["IdTipoPreasiento"].Value<int>(),
                    IdNegocio = item["IdNegocio"].Value<int>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Negocio_Origen}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Negocio_Origen.ToString()}'", ex);
            }
            return null;
        }


        public static string CodigoDeDiario(this ITipoDeElementoDtm tipo, ContextoSe contexto)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Codigos_De_Diario, crearParametro: true, valorPorDefecto: _jsonDeSPR_Codigos_De_Diario).Valor;

            var relaciones = ParsearDiarios(json);
            var relacion = relaciones.FirstOrDefault(x => x.IdTipoPreasiento == tipo.Id);
            if (relacion == null)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_Codigos_De_Diario.ToString()}' para el id de tipo preasiento '{tipo.Id}'");

            return relacion.CodigoDeDiario;
        }

        public static string CodigoDeActividad(this SociedadDtm sociedad, int idNegocio, int idTipo)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Codigos_De_Actividad, crearParametro: true, valorPorDefecto: _jsonDeSPR_Codigos_De_Actividad).Valor;

            var relaciones = ParsearActividades(json);
            var relacion = relaciones.FirstOrDefault(x => x.IdSociedad == sociedad.Id && x.IdNegocio == idNegocio && x.IdTipo == idTipo);
            if (relacion == null)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_Codigos_De_Actividad.ToString()}' para el id de sociedad '{sociedad.Id}',  el id de negocio '{idNegocio}' y id de tipo '{idTipo}'");

            return relacion.Actividad;
        }

        public static string ConceptoDeGasto(this NaturalezaDtm naturaleza)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_NCS_Conceptos_De_Gasto, crearParametro: true, valorPorDefecto: _jsonDeSPR_NCS_Concepto_Del_Gasto).Valor;

            var relaciones = ParsearConceptoDeGastoEnNcs(json);
            var relacion = relaciones.FirstOrDefault(x => x.IdNaturaleza == naturaleza.Id);
            
            if (relacion == null)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_NCS_Conceptos_De_Gasto.ToString()}' para el id de naturaleza '{naturaleza.Id}'");

            if (relaciones.Count() > 1)
                GestorDeErrores.Emitir($"La naturaleza '{naturaleza.Nombre}' tiene más de una asignación en el parámetro '{enumParametrosDePreasiento.SPR_NCS_Conceptos_De_Gasto.ToString()}', sólo puede tener un concepto");

            if (relacion.Concepto.Entero() <= 0 || relacion.Concepto.Entero() > 20)
                GestorDeErrores.Emitir($"El concepto asignado en el parámetro '{enumParametrosDePreasiento.SPR_NCS_Conceptos_De_Gasto.ToString()}' para el id de naturaleza '{naturaleza.Id}' no es válido, ha de ser un valor numérico mayor de '0' y menor de '21'");

            return relacion.Concepto;
        }

        public static List<ActividadesEstimacionDirecta> ActividadesDeEstimacionDirecto(this SociedadDtm sociedad)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Codigos_De_Actividad, crearParametro: true, valorPorDefecto: _jsonDeSPR_Codigos_De_Actividad).Valor;

            var relaciones = ParsearActividades(json);
            if (relaciones.Count(x => x.IdSociedad == sociedad.Id) == 0)
                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_Codigos_De_Actividad.ToString()}' para el id de sociedad '{sociedad.Id}'");

            return relaciones;
        }

        public static bool UsaPreasientos(this SociedadDtm sociedad, ContextoSe contexto, enumNegocio negocio)
        {
            var parametro = ParametroDeGenerarPreasiento(negocio);

            var json = enumNegocio.Preasiento.Parametro(parametro, crearParametro: true, valorPorDefecto: _jsonDeSPR_Genera_Preasiento).Valor;
            if (json == _jsonDeSPR_Genera_Preasiento)
            {
                // los de almacén, pedidos y expedientes son opcionales: si no se han configurado no se generan
                if (negocio == enumNegocio.Almacen || negocio == enumNegocio.Pedido || negocio == enumNegocio.Expediente)
                    return false;

                GestorDeErrores.Emitir($"Ha de indicar en el parámetro '{parametro}' si se generan preasientos para la sociedad '{sociedad.Id}'");
            }
            var relaciones = ParsearUsaPreasiento(json);

            var relacion = relaciones.FirstOrDefault(x => x.IdSociedad == sociedad.Id);

            if (relacion == null)
            {
                if (negocio == enumNegocio.Almacen || negocio == enumNegocio.Pedido || negocio == enumNegocio.Expediente)
                    return false;

                GestorDeErrores.Emitir($"Ha de configurar el parámetro '{parametro}' para el id de sociedad '{sociedad.Id}'");
            }

            if (relacion.Valor != Literal.True && relacion.Valor != Literal.False)
                GestorDeErrores.Emitir($"El valor asignado en el parámetro '{parametro}' para el id de sociedad '{sociedad.Id}' no es válido, ha de ser o '{Literal.True}' o '{Literal.False}'");

            return relacion.Valor.EsTrue();
        }

        private static List<UsaPreasiento> ParsearUsaPreasiento(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new UsaPreasiento
                {
                    IdSociedad = item["IdSociedad"].Value<int>(),
                    Valor = item["Valor"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Genera_Preasiento}'", ex);
            }
            return null;
        }

        // ---------- Parámetros contables por sociedad: lectura sin errores (null si no están definidos) y escritura de la entrada de una sociedad ----------

        public static enumParametrosDePreasiento ParametroDeGenerarPreasiento(enumNegocio negocio) =>
            negocio == enumNegocio.Pago ? enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Pago
            : negocio == enumNegocio.FacturaEmitida ? enumParametrosDePreasiento.SPR_Generar_Preasiento_De_FacturaEmitida
            : negocio == enumNegocio.FacturaRecibida ? enumParametrosDePreasiento.SPR_Generar_Preasiento_De_FacturaRecibida
            : negocio == enumNegocio.Almacen ? enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Almacen
            : negocio == enumNegocio.Pedido ? enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Pedido
            : negocio == enumNegocio.Expediente ? enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Expediente
            : enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Cobro;

        // Negocio cuyo parámetro SPR_Generar_Preasiento_De_xxx tiene el nombre indicado; null si no es uno de ellos
        public static enumNegocio? NegocioDelParametroDeGenerarPreasiento(string nombreDelParametro)
        {
            foreach (var negocio in new[] { enumNegocio.FacturaEmitida, enumNegocio.FacturaRecibida, enumNegocio.Cobro, enumNegocio.Pago, enumNegocio.Almacen, enumNegocio.Pedido, enumNegocio.Expediente })
                if (ParametroDeGenerarPreasiento(negocio).ToString() == nombreDelParametro)
                    return negocio;
            return null;
        }

        // Sociedades que en el json anterior generaban preasientos ("S") y en el nuevo no (otro valor o sin entrada); la entrada 0 es la plantilla
        public static List<int> SociedadesQueDejanDeGenerarPreasientos(string jsonAnterior, string jsonNuevo)
        {
            var anteriores = ParsearUsaPreasiento(jsonAnterior.IsNullOrEmpty() ? "[]" : jsonAnterior);
            var nuevos = ParsearUsaPreasiento(jsonNuevo.IsNullOrEmpty() ? "[]" : jsonNuevo);
            return anteriores
                .Where(a => a.IdSociedad > 0 && a.Valor.EsTrue())
                .Where(a => !nuevos.Any(n => n.IdSociedad == a.IdSociedad && n.Valor.EsTrue()))
                .Select(a => a.IdSociedad)
                .Distinct()
                .ToList();
        }

        // Sociedades que en el json nuevo generan preasientos ("S") y en el anterior no (otro valor o sin entrada); la entrada 0 es la plantilla
        public static List<int> SociedadesQueEmpiezanAGenerarPreasientos(string jsonAnterior, string jsonNuevo) =>
            SociedadesQueDejanDeGenerarPreasientos(jsonNuevo, jsonAnterior);

        // Ids de las sociedades configuradas para generar preasientos del negocio ("S"); la entrada 0 es la plantilla
        public static List<int> SociedadesQueGeneranPreasientos(enumNegocio negocio)
        {
            var json = enumNegocio.Preasiento.Parametro(ParametroDeGenerarPreasiento(negocio), crearParametro: true, valorPorDefecto: _jsonDeSPR_Genera_Preasiento).Valor;
            return ParsearUsaPreasiento(json).Where(x => x.IdSociedad > 0 && x.Valor.EsTrue()).Select(x => x.IdSociedad).Distinct().ToList();
        }

        // Si la sociedad genera preasientos del negocio; null si no está configurado para ella
        public static bool? GeneraPreasientos(this SociedadDtm sociedad, enumNegocio negocio)
        {
            var json = enumNegocio.Preasiento.Parametro(ParametroDeGenerarPreasiento(negocio), crearParametro: true, valorPorDefecto: _jsonDeSPR_Genera_Preasiento).Valor;
            var relacion = ParsearUsaPreasiento(json).FirstOrDefault(x => x.IdSociedad == sociedad.Id);
            return relacion is null ? null : relacion.Valor.EsTrue();
        }

        public static string IdPlanContableDe(this SociedadDtm sociedad)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Plan_Contable, crearParametro: true, valorPorDefecto: _jsonDeSPR_Sociedad_PlanContable).Valor;
            return ParsearPlanesContables(json).FirstOrDefault(x => x.IdSociedad == sociedad.Id)?.IdPlanContable;
        }

        // Id del CG documental de la sociedad (null si no está configurado); emite un error si el configurado no existe o no es de la sociedad
        public static int? IdCgDocumentalDe(this SociedadDtm sociedad, ContextoSe contexto)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Sociedad_CG_Documental, crearParametro: true, valorPorDefecto: _jsonDeSPR_Sociedad_Cg_Documental).Valor;
            var idCgDocumental = ParsearCGDocumental(json).FirstOrDefault(x => x.IdSociedad == sociedad.Id)?.IdCgDocumental;
            if (idCgDocumental is null)
                return null;

            sociedad.ValidarCgDocumental(contexto, (int)idCgDocumental);
            return idCgDocumental;
        }

        // El CG documental donde se crean los lotes contables ha de existir y ser de la sociedad; se valida al leerlo y antes de grabarlo
        public static CentroGestorDtm ValidarCgDocumental(this SociedadDtm sociedad, ContextoSe contexto, int idCgDocumental)
        {
            var cg = contexto.Set<CentroGestorDtm>().FirstOrDefault(x => x.Id == idCgDocumental);
            if (cg is null)
                GestorDeErrores.Emitir($"El cg con id '{idCgDocumental}' definido en el parámetro '{enumParametrosDePreasiento.SPR_Sociedad_CG_Documental}' para la sociedad '{sociedad.Expresion}' no existe");
            if (cg.IdSociedad != sociedad.Id)
                GestorDeErrores.Emitir($"El cg '{cg.Expresion}' no es de la sociedad '{sociedad.Expresion}'");

            return cg;
        }

        // Json del parámetro con la entrada de la sociedad creada o actualizada con los campos indicados; null si no cambia
        public static string JsonDelParametroConLaSociedad(enumParametrosDePreasiento parametro, int idSociedad, Dictionary<string, object> campos)
        {
            var json = enumNegocio.Preasiento.Parametro(parametro, crearParametro: true, valorPorDefecto: ValorPorDefectoDelParametroPorSociedad(parametro)).Valor;
            var original = JArray.Parse(json);
            var jsonArray = JArray.Parse(json);
            var item = jsonArray.FirstOrDefault(x => x["IdSociedad"]?.Value<int>() == idSociedad) as JObject;
            if (item is null)
            {
                item = new JObject { ["IdSociedad"] = idSociedad };
                jsonArray.Add(item);
            }
            foreach (var campo in campos)
                item[campo.Key] = JToken.FromObject(campo.Value);

            var nuevo = jsonArray.ToString(Newtonsoft.Json.Formatting.None);
            return nuevo == original.ToString(Newtonsoft.Json.Formatting.None) ? null : nuevo;
        }

        private static string ValorPorDefectoDelParametroPorSociedad(enumParametrosDePreasiento parametro)
        {
            switch (parametro)
            {
                case enumParametrosDePreasiento.SPR_Plan_Contable: return _jsonDeSPR_Sociedad_PlanContable;
                case enumParametrosDePreasiento.SPR_Sociedad_CG_Documental: return _jsonDeSPR_Sociedad_Cg_Documental;
                case enumParametrosDePreasiento.SPR_Contabilizar_En: return _jsonDeSPR_Contabilizar_En;
                case enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Pago:
                case enumParametrosDePreasiento.SPR_Generar_Preasiento_De_FacturaEmitida:
                case enumParametrosDePreasiento.SPR_Generar_Preasiento_De_FacturaRecibida:
                case enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Cobro:
                case enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Almacen:
                case enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Pedido:
                case enumParametrosDePreasiento.SPR_Generar_Preasiento_De_Expediente:
                    return _jsonDeSPR_Genera_Preasiento;
            }
            throw new Exception($"El parámetro '{parametro}' no se define por sociedad");
        }

        public static string CuentaContableDelCobro(this CobroDeFaeDtm cobro, ContextoSe contexto)
        {
            if (cobro.Clase == enumClaseDeCobro.Contado)
            {
                return enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Cuenta_De_Caja, crearParametro: true, valorPorDefecto: ltrCuenta.Caja).Valor;
            }

            //en los cobros de remesa la cuenta de ingreso es la cuenta de abono de la remesa
            if (cobro.Clase == enumClaseDeCobro.Transferencia || cobro.Clase == enumClaseDeCobro.Remesa)
            {
                if (cobro.IdCuentaDeIngreso is null)
                    GestorDeErrores.Emitir($"El cobro '{cobro.Referencia}' es por {cobro.Clase.Descripcion().ToLower()}, y necesita tener informado la cuenta de ingreso");

                var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_CtaBancaria_CtaContable, crearParametro: true, valorPorDefecto: _jsonDeSPR_CtaBancaria_CtaContable).Valor;
                var relaciones = ParsearCtaBancariaParaCtaContable(json);
                var relacion = relaciones.FirstOrDefault(x => x.IdCuentaBancaria == (int)cobro.IdCuentaDeIngreso);
                if (relacion == null)
                {
                    var mensaje = $"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_CtaBancaria_CtaContable.ToString()}' para el id de la cta bancaria '{(int)cobro.IdCuentaDeIngreso}'";
                    GestorDeErrores.Emitir(mensaje);
                }
                if (relacion.CodigoDeCuenta == ltrCuenta.Banco)
                    return (relacion.CodigoDeCuenta.Entero() + (int)cobro.IdCuentaDeIngreso).ToString();

                return relacion.CodigoDeCuenta;
            }

            throw new Exception($"Pendiente de implementar la modalidad de cobro: {cobro.Clase.Descripcion()}");
        }

        public static string CuentaContableDelPago(this PagoDtm pago, ContextoSe contexto)
        {
            if (pago.IdTarjetaDePago is not null)
            {
                var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Tarjeta_CtaContable, crearParametro: true, valorPorDefecto: _jsonDeSPR_Tarjeta_CtaContable).Valor;
                if (_jsonDeSPR_Tarjeta_CtaContable != json)
                {

                    var relaciones = ParsearTarjetaParaCtaContable(json);
                    var relacion = relaciones.FirstOrDefault(x => x.IdTarjeta == (int)pago.IdTarjetaDePago);
                    if (relacion != null)
                    {
                        if (relacion.CodigoDeCuenta == ltrCuenta.Tarjeta)
                            return (relacion.CodigoDeCuenta.Entero() + (int)pago.IdTarjetaDePago).ToString();

                        return relacion.CodigoDeCuenta;
                    }
                }
            }

            if (pago.IdCuentaDePago is not null)
            {
                var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_CtaBancaria_CtaContable, crearParametro: true, valorPorDefecto: _jsonDeSPR_CtaBancaria_CtaContable).Valor;
                var relaciones = ParsearCtaBancariaParaCtaContable(json);
                var relacion = relaciones.FirstOrDefault(x => x.IdCuentaBancaria == (int)pago.IdCuentaDePago);
                if (relacion == null)
                {
                    var mensaje = pago.IdTarjetaDePago is not null
                    ? $"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_CtaBancaria_CtaContable.ToString()}' o '{enumParametrosDePreasiento.SPR_Tarjeta_CtaContable.ToString()}'o para el id de la cta bancaria '{(int)pago.IdCuentaDePago}' o el id de la tarjeta '{(int)pago.IdTarjetaDePago}' "
                    : $"Ha de configurar el parámetro '{enumParametrosDePreasiento.SPR_CtaBancaria_CtaContable.ToString()}' para el id de la cta bancaria '{(int)pago.IdCuentaDePago}'";
                    GestorDeErrores.Emitir(mensaje);
                }
                if (relacion.CodigoDeCuenta == ltrCuenta.Banco)
                    return (relacion.CodigoDeCuenta.Entero() + (int)pago.IdCuentaDePago).ToString();

                return relacion.CodigoDeCuenta;
            }

            return enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Cuenta_De_Caja, crearParametro: true, valorPorDefecto: ltrCuenta.Caja).Valor;
        }

        // ---------- Cuentas contables (grupo 5) de las cuentas bancarias y tarjetas de mis sociedades: parámetros SPR_CtaBancaria_CtaContable y SPR_Tarjeta_CtaContable

        // Cuenta contable definida para la cuenta bancaria de la sociedad; null si no tiene
        public static string CuentaContableDeLaCuentaBancaria(int idCuentaDeMiSociedad)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_CtaBancaria_CtaContable, crearParametro: true, valorPorDefecto: _jsonDeSPR_CtaBancaria_CtaContable).Valor;
            return ParsearCtaBancariaParaCtaContable(json).FirstOrDefault(x => x.IdCuentaBancaria == idCuentaDeMiSociedad)?.CodigoDeCuenta;
        }

        // Cuenta contable definida para la tarjeta de la sociedad; null si no tiene
        public static string CuentaContableDeLaTarjeta(int idTarjetaDeMiSociedad)
        {
            var json = enumNegocio.Preasiento.Parametro(enumParametrosDePreasiento.SPR_Tarjeta_CtaContable, crearParametro: true, valorPorDefecto: _jsonDeSPR_Tarjeta_CtaContable).Valor;
            return ParsearTarjetaParaCtaContable(json).FirstOrDefault(x => x.IdTarjeta == idTarjetaDeMiSociedad)?.CodigoDeCuenta;
        }

        // Json del parámetro con la cuenta contable de la cuenta bancaria añadida, modificada o, si no se indica, quitada; null si no cambia
        public static string JsonConCuentaContableDeLaCuentaBancaria(int idCuentaDeMiSociedad, string codigoDeCuenta) =>
            JsonConCuentaContable(enumParametrosDePreasiento.SPR_CtaBancaria_CtaContable, nameof(CtaContablePorCtaBancaria.IdCuentaBancaria), idCuentaDeMiSociedad, codigoDeCuenta, _jsonDeSPR_CtaBancaria_CtaContable);

        // Json del parámetro con la cuenta contable de la tarjeta añadida, modificada o, si no se indica, quitada; null si no cambia
        public static string JsonConCuentaContableDeLaTarjeta(int idTarjetaDeMiSociedad, string codigoDeCuenta) =>
            JsonConCuentaContable(enumParametrosDePreasiento.SPR_Tarjeta_CtaContable, nameof(TarjetaPorCtaBancaria.IdTarjeta), idTarjetaDeMiSociedad, codigoDeCuenta, _jsonDeSPR_Tarjeta_CtaContable);

        // La cuenta contable ha de ser numérica, del grupo 5 y con los dígitos de la contabilidad de la sociedad: hasta 11 en Ncs, entre 4 y 10 en ContaSol, Odoo y Holded
        public static void ValidarCuentaContableDeTesoreria(this SociedadDtm sociedad, string codigoDeCuenta)
        {
            if (codigoDeCuenta.IsNullOrEmpty())
                return;

            if (!codigoDeCuenta.All(char.IsDigit))
                GestorDeErrores.Emitir($"La cuenta contable '{codigoDeCuenta}' solo puede contener dígitos");
            if (codigoDeCuenta[0] != '5')
                GestorDeErrores.Emitir($"La cuenta contable '{codigoDeCuenta}' ha de ser del grupo 5");

            var (sistema, _) = sociedad.SistemaYDigitosParaContabilizar();
            if (sistema is null)
                GestorDeErrores.Emitir($"Antes de indicar la cuenta contable ha de definir en qué contabilidad se contabiliza la sociedad '{sociedad.Expresion}' (información contable de la sociedad)");

            // en Ncs las cuentas con menos dígitos las extiende a 11 la generación del lote
            if (sistema == enumSistemaContable.NCS && codigoDeCuenta.Length > DigitosDeNcs)
                GestorDeErrores.Emitir($"La sociedad '{sociedad.Expresion}' contabiliza en Ncs y la cuenta contable no puede tener más de {DigitosDeNcs} dígitos");
            if (((enumSistemaContable)sistema).UsaDigitosVariables() && (codigoDeCuenta.Length < MinimoDeDigitos || codigoDeCuenta.Length > MaximoDeDigitos))
                GestorDeErrores.Emitir($"La sociedad '{sociedad.Expresion}' contabiliza en {sistema} y la cuenta contable ha de tener entre {MinimoDeDigitos} y {MaximoDeDigitos} dígitos");
        }

        // Antes de exportar a ContaSol, Odoo o Holded: las cuentas contables indicadas en las cuentas bancarias y tarjetas de la sociedad han de tener los
        // dígitos de sus cuentas; si no, se avisa para que el usuario las cambie (la exportación las ajustaría sin avisar). Las que usan la
        // cuenta por defecto (572000 / 520100 + id) no se validan
        public static void ValidarCuentasDeTesoreria(this SociedadDtm sociedad, ContextoSe contexto)
        {
            var (sistema, digitos) = sociedad.SistemaYDigitosParaContabilizar();
            if (sistema is null || !((enumSistemaContable)sistema).UsaDigitosVariables())
                return;

            var malConfiguradas = new List<string>();
            foreach (var cuenta in contexto.Set<CuentaDeMiSociedadDtm>().Where(c => c.IdElemento == sociedad.Id).ToList())
            {
                var codigo = CuentaContableDeLaCuentaBancaria(cuenta.Id);
                if (!codigo.IsNullOrEmpty() && codigo != ltrCuenta.Banco && codigo.Length != digitos)
                    malConfiguradas.Add($"la cuenta bancaria '{(cuenta.Alias.IsNullOrEmpty() ? cuenta.Id.ToString() : cuenta.Alias)}' tiene la cuenta contable '{codigo}'");
            }

            foreach (var tarjeta in contexto.Set<TarjetaDeMiSociedadDtm>().Where(t => t.IdElemento == sociedad.Id).ToList())
            {
                var codigo = CuentaContableDeLaTarjeta(tarjeta.Id);
                if (!codigo.IsNullOrEmpty() && codigo != ltrCuenta.Tarjeta && codigo.Length != digitos)
                    malConfiguradas.Add($"la tarjeta '{tarjeta.Expresion}' tiene la cuenta contable '{codigo}'");
            }

            if (malConfiguradas.Count > 0)
                GestorDeErrores.Emitir($"La sociedad '{sociedad.Expresion}' contabiliza en {sistema} con cuentas de {digitos} dígitos y {string.Join(", ", malConfiguradas)}. Cámbielas en las cuentas y tarjetas de la sociedad antes de contabilizar");
        }

        // Si no queda ninguna cuenta informada (id > 0) se deja el valor por defecto del parámetro
        private static string JsonConCuentaContable(enumParametrosDePreasiento parametro, string clave, int id, string codigoDeCuenta, string porDefecto)
        {
            var json = enumNegocio.Preasiento.Parametro(parametro, crearParametro: true, valorPorDefecto: porDefecto).Valor;
            var original = JArray.Parse(json);
            var jsonArray = JArray.Parse(json);
            var item = jsonArray.FirstOrDefault(x => x[clave]?.Value<int>() == id) as JObject;

            if (codigoDeCuenta.IsNullOrEmpty())
                item?.Remove();
            else if (item is null)
                jsonArray.Add(new JObject { [clave] = id, ["CodigoDeCuenta"] = codigoDeCuenta });
            else
                item["CodigoDeCuenta"] = codigoDeCuenta;

            if (!jsonArray.Any(x => x[clave]?.Value<int>() > 0))
                return json == porDefecto ? null : porDefecto;

            return JToken.DeepEquals(original, jsonArray) ? null : jsonArray.ToString(Newtonsoft.Json.Formatting.None);
        }

        private static List<ActividadesEstimacionDirecta> ParsearActividades(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new ActividadesEstimacionDirecta
                {
                    IdSociedad = item["IdSociedad"].Value<int>(),
                    IdNegocio = item["IdNegocio"].Value<int>(),
                    IdTipo = item["IdTipo"].Value<int>(),
                    Actividad = item["Actividad"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Codigos_De_Actividad}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Codigos_De_Actividad.ToString()}'", ex);
            }
            return null;
        }

        private static List<ConceptosDeGastoEnNcsDeEstimacionDirecta> ParsearConceptoDeGastoEnNcs(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new ConceptosDeGastoEnNcsDeEstimacionDirecta
                {
                    IdNaturaleza = item["IdNaturaleza"].Value<int>(),
                    Concepto = item["Concepto"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_NCS_Concepto_Del_Gasto}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_NCS_Conceptos_De_Gasto.ToString()}'", ex);
            }
            return null;
        }

        private static List<CodigosDeDiario> ParsearDiarios(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new CodigosDeDiario
                {
                    IdTipoPreasiento = item["IdTipoPreasiento"].Value<int>(),
                    CodigoDeDiario = item["CodigoDeDiario"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Codigos_De_Diario}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Codigos_De_Diario.ToString()}'", ex);
            }
            return null;
        }

        private static List<CtaContablePorCtaBancaria> ParsearCtaBancariaParaCtaContable(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new CtaContablePorCtaBancaria
                {
                    IdCuentaBancaria = item["IdCuentaBancaria"].Value<int>(),
                    CodigoDeCuenta = item["CodigoDeCuenta"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_CtaBancaria_CtaContable}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_CtaBancaria_CtaContable.ToString()}'", ex);
            }
            return null;
        }

        private static List<TarjetaPorCtaBancaria> ParsearTarjetaParaCtaContable(string json)
        {
            try
            {
                var jsonArray = JArray.Parse(json);
                return jsonArray.Select(item => new TarjetaPorCtaBancaria
                {
                    IdTarjeta = item["IdTarjeta"].Value<int>(),
                    CodigoDeCuenta = item["CodigoDeCuenta"].Value<string>(),
                }).ToList();
            }
            catch (Exception ex)
            {
                GestorDeErrores.Emitir($"Error al parsear el json: '{json}' al objeto del tipo '{_jsonDeSPR_Tarjeta_CtaContable}', debe definirlo en el parámetro de negocio '{enumParametrosDePreasiento.SPR_Tarjeta_CtaContable.ToString()}'", ex);
            }
            return null;
        }

        public static string IndicarMigrado(enumSistemaContable sistema, string codigoSociedad) => $"Migrado al sistema {sistema} de la sociedad {codigoSociedad}";


    }
}
