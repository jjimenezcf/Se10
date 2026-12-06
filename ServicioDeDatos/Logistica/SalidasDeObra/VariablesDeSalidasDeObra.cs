using ServicioDeDatos.Elemento;
using ServicioDeDatos.Negocio;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Utilidades;

namespace ServicioDeDatos.Logistica
{

    public enum enumEtapasDeSalidaDeObra
    {
        [Description("Ids de estados en los que una salida de obra se está cumplimentando")]
        DSO_Etapa_Cumplimentacion,
        [Description("Ids de estados en los que una salida de obra está solicitada al almacén")]
        DSO_Etapa_Solicitado,
        [Description("Ids de estados en los que una salida de obra se está sirviendo")]
        DSO_Etapa_Sirviendo,
        [Description("Ids de estados en los que una salida de obra está cerrada")]
        DSO_Etapa_Cerrado,
        [Description("Ids de estados en los que una salida de obra está cancelada")]
        DSO_Etapa_Cancelacion
    }

    public enum enumParametrosDeSalidasDeObra
    {
        [Description("Indica el incremento al enumerar las filas")]
        DSO_IncrementarOrdenEn
    }

    public static class VariableDeSalidasDeObra
    {
        private static string etapaCumplimentacion => enumNegocio.SalidaObra.Parametro(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion)?.Valor ?? null;
        private static string etapaSolicitado => enumNegocio.SalidaObra.Parametro(enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado)?.Valor ?? null;
        private static string etapaSirviendo => enumNegocio.SalidaObra.Parametro(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo)?.Valor ?? null;
        private static string etapaCerrado => enumNegocio.SalidaObra.Parametro(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado)?.Valor ?? null;
        private static string etapaCancelacion => enumNegocio.SalidaObra.Parametro(enumEtapasDeSalidaDeObra.DSO_Etapa_Cancelacion)?.Valor ?? null;

        public static string Estados(this enumEtapasDeSalidaDeObra etapa)
        {
            string estados = null;
            switch (etapa)
            {
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion: estados = etapaCumplimentacion; break;
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado: estados = etapaSolicitado; break;
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo: estados = etapaSirviendo; break;
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado: estados = etapaCerrado; break;
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Cancelacion: estados = etapaCancelacion; break;
            }

            return estados.IsNullOrEmpty() ? enumNegocio.SalidaObra.DefinirEtapaSiLoIndicaConfiguracion(etapa, ltrEstados.EstadoNulo) : estados;
        }

        public static bool EstaEnLaEtapa(this SalidaDeObraDtm salida, enumEtapasDeSalidaDeObra etapa) => etapa.Lista().Contains(salida.IdEstado);

        public static bool ContieneLaEtapa(this List<enumEtapasDeSalidaDeObra> etapas, enumEtapasDeSalidaDeObra etapa) => etapas.Contains(etapa);

        public static bool EstaEnAlgunaDeLasEtapa(this SalidaDeObraDtm salida, List<enumEtapasDeSalidaDeObra> etapas)
        {
            var etapasDeLaSalida = salida.Etapas();
            foreach (var etapa in etapas)
                if (etapasDeLaSalida.Contains(etapa)) return true;
            return false;
        }

        public static List<string> Lista(this SalidaDeObraDtm salida) => salida.CadenaDeEtapas().ToLista<string>(Simbolos.separadorDeEtapas);

        public static (List<int> estados, enumEtapasDeSalidaDeObra etapa) EstadosDeLaEtapa(this enumEtapasDeSalidaDeObra etapa) => (etapa.Lista(), etapa);

        public static List<int> Lista(this enumEtapasDeSalidaDeObra etapa) => etapa.Estados().ToLista<int>(Simbolos.Coma);

        public static List<enumEtapasDeSalidaDeObra> Etapas(this SalidaDeObraDtm salida)
        {
            var etapas = new List<enumEtapasDeSalidaDeObra>();
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion))
                etapas.Add(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion);
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado))
                etapas.Add(enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado);
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo))
                etapas.Add(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo);
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado))
                etapas.Add(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado);
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cancelacion))
                etapas.Add(enumEtapasDeSalidaDeObra.DSO_Etapa_Cancelacion);
            return etapas;
        }

        public static string CadenaDeEtapas(this SalidaDeObraDtm salida) => string.Join(Simbolos.separadorDeEtapas, salida.Etapas());

        public static enumEtapasDeSalidaDeObra Etapa(this SalidaDeObraDtm salida)
        {
            var etapas = salida.Etapas();
            if (etapas.Count == 0)
                throw new Exception($"No se ha definido la etapa {enumNegocio.SalidaObra.ConArticulo()}, " +
                    $"cuando ésta está en el estado {salida.Propiedad<EstadoDtm>(typeof(EstadoDeUnaSalidaDeObraDtm)).Nombre}");
            if (etapas.Count > 1)
                throw new Exception($"La {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' " +
                    $"se encuentra en las etapas {string.Join(',', etapas)} y sólo ha de estar en una");
            return etapas[0];
        }

        public static string Nombre(this enumEtapasDeSalidaDeObra etapa, bool minusculas = true)
        {
            switch (etapa)
            {
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion: return minusculas ? "en cumplimentación" : "En cumplimentación";
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado: return minusculas ? "solicitada" : "Solicitada";
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo: return minusculas ? "sirviendo" : "Sirviendo";
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado: return minusculas ? "cerrado" : "Cerrado";
                case enumEtapasDeSalidaDeObra.DSO_Etapa_Cancelacion: return minusculas ? "cancelado" : "Cancelado";
            }
            return etapa.ToString();
        }

    }

}
