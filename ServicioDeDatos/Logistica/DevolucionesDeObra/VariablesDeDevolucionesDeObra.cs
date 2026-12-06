using ServicioDeDatos.Elemento;
using ServicioDeDatos.Negocio;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Utilidades;

namespace ServicioDeDatos.Logistica
{

    public enum enumEtapasDeDevolucionDeObra
    {
        [Description("Ids de estados en los que una devolución de obra se está cumplimentando")]
        DDO_Etapa_Cumplimentacion,
        [Description("Ids de estados en los que una devolución de obra está enviada al almacén")]
        DDO_Etapa_Enviado,
        [Description("Ids de estados en los que una devolución de obra se está recibiendo en el almacén")]
        DDO_Etapa_Recibiendo,
        [Description("Ids de estados en los que una devolución de obra está cerrada")]
        DDO_Etapa_Cerrado,
        [Description("Ids de estados en los que una devolución de obra está cancelada")]
        DDO_Etapa_Cancelacion
    }

    public enum enumParametrosDeDevolucionesDeObra
    {
        [Description("Indica el incremento al enumerar las filas")]
        DDO_IncrementarOrdenEn
    }

    public static class VariableDeDevolucionesDeObra
    {
        private static string etapaCumplimentacion => enumNegocio.DevolucionObra.Parametro(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion)?.Valor ?? null;
        private static string etapaEnviado => enumNegocio.DevolucionObra.Parametro(enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado)?.Valor ?? null;
        private static string etapaRecibiendo => enumNegocio.DevolucionObra.Parametro(enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo)?.Valor ?? null;
        private static string etapaCerrado => enumNegocio.DevolucionObra.Parametro(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado)?.Valor ?? null;
        private static string etapaCancelacion => enumNegocio.DevolucionObra.Parametro(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cancelacion)?.Valor ?? null;

        public static string Estados(this enumEtapasDeDevolucionDeObra etapa)
        {
            string estados = null;
            switch (etapa)
            {
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion: estados = etapaCumplimentacion; break;
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado: estados = etapaEnviado; break;
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo: estados = etapaRecibiendo; break;
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado: estados = etapaCerrado; break;
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Cancelacion: estados = etapaCancelacion; break;
            }

            return estados.IsNullOrEmpty() ? enumNegocio.DevolucionObra.DefinirEtapaSiLoIndicaConfiguracion(etapa, ltrEstados.EstadoNulo) : estados;
        }

        public static bool EstaEnLaEtapa(this DevolucionDeObraDtm devolucion, enumEtapasDeDevolucionDeObra etapa) => etapa.Lista().Contains(devolucion.IdEstado);

        public static bool ContieneLaEtapa(this List<enumEtapasDeDevolucionDeObra> etapas, enumEtapasDeDevolucionDeObra etapa) => etapas.Contains(etapa);

        public static bool EstaEnAlgunaDeLasEtapa(this DevolucionDeObraDtm devolucion, List<enumEtapasDeDevolucionDeObra> etapas)
        {
            var etapasDeLaDevolucion = devolucion.Etapas();
            foreach (var etapa in etapas)
                if (etapasDeLaDevolucion.Contains(etapa)) return true;
            return false;
        }

        public static List<string> Lista(this DevolucionDeObraDtm devolucion) => devolucion.CadenaDeEtapas().ToLista<string>(Simbolos.separadorDeEtapas);

        public static (List<int> estados, enumEtapasDeDevolucionDeObra etapa) EstadosDeLaEtapa(this enumEtapasDeDevolucionDeObra etapa) => (etapa.Lista(), etapa);

        public static List<int> Lista(this enumEtapasDeDevolucionDeObra etapa) => etapa.Estados().ToLista<int>(Simbolos.Coma);

        public static List<enumEtapasDeDevolucionDeObra> Etapas(this DevolucionDeObraDtm devolucion)
        {
            var etapas = new List<enumEtapasDeDevolucionDeObra>();
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion))
                etapas.Add(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion);
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado))
                etapas.Add(enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado);
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo))
                etapas.Add(enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo);
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado))
                etapas.Add(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado);
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cancelacion))
                etapas.Add(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cancelacion);
            return etapas;
        }

        public static string CadenaDeEtapas(this DevolucionDeObraDtm devolucion) => string.Join(Simbolos.separadorDeEtapas, devolucion.Etapas());

        public static enumEtapasDeDevolucionDeObra Etapa(this DevolucionDeObraDtm devolucion)
        {
            var etapas = devolucion.Etapas();
            if (etapas.Count == 0)
                throw new Exception($"No se ha definido la etapa {enumNegocio.DevolucionObra.ConArticulo()}, " +
                    $"cuando ésta está en el estado {devolucion.Propiedad<EstadoDtm>(typeof(EstadoDeUnaDevolucionDeObraDtm)).Nombre}");
            if (etapas.Count > 1)
                throw new Exception($"La {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' " +
                    $"se encuentra en las etapas {string.Join(',', etapas)} y sólo ha de estar en una");
            return etapas[0];
        }

        public static string Nombre(this enumEtapasDeDevolucionDeObra etapa, bool minusculas = true)
        {
            switch (etapa)
            {
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion: return minusculas ? "en cumplimentación" : "En cumplimentación";
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado: return minusculas ? "enviada" : "Enviada";
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo: return minusculas ? "recibiendo" : "Recibiendo";
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado: return minusculas ? "cerrado" : "Cerrado";
                case enumEtapasDeDevolucionDeObra.DDO_Etapa_Cancelacion: return minusculas ? "cancelado" : "Cancelado";
            }
            return etapa.ToString();
        }

    }

}
