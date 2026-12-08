using ServicioDeDatos.Negocio;
using System.ComponentModel;
using Utilidades;

namespace ServicioDeDatos.Guarderias
{
    public enum enumParametrosDeGuarderia
    {
        [Description("Valor boleano que indica si se usa el módulo de guardería")]
        INF_MODULO_ACTIVO,
        [Description("Id del rol que contiene los permisos de gestión de las agendas de los niños de la guardería")]
        INF_ROL_DE_ADMINISTRADOR_DE_AGENDAS,
        [Description("Indica el CG de los puestos de trabajo de los curso de guardería")]
        CURSO_CG_PARA_PUESTOS_DE_TRABAJO
    }

    public static class VariablesDeGuarderias
    {
        // Si se usa el módulo de guarderías (parámetro INF_MODULO_ACTIVO de infantes). Leído por sql para poder usarlo donde no hay gestores,
        // p. ej. para componer las reglas por defecto de la IA (ver VariablesDeNegocio.FiltoPorDefecto)
        public static bool ModuloActivo => enumNegocio.Infante.Parametro(enumParametrosDeGuarderia.INF_MODULO_ACTIVO, emitirError: false)?.Valor.EsTrue() ?? false;
    }
}
