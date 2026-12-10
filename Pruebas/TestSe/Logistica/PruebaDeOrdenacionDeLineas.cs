using System.Collections.Generic;
using System.Linq;
using GestoresDeNegocio.Logistica;
using ModeloDeDto.Logistica;
using ServicioDeDatos;

namespace TestLogistica
{
    // Las fechas de recepción (devoluciones de obra) y de servida (salidas de obra) de las líneas son calculadas: la ordenación por ellas
    // se traduce a la RealizadoEl de su movimiento de almacén. Se leen las líneas ordenadas por esas fechas, como hacen los grids del expediente
    public class PruebaDeOrdenacionDeLineas
    {
        public const string Nombre = "Ordenar las líneas de salidas y devoluciones de obra por su fecha de servida / recibida";

        public void Ejecutar(ContextoSe contexto, Informe informe)
        {
            var orden = new List<ClausulaDeOrdenacion> { new ClausulaDeOrdenacion(nameof(LineaDeUnaDevolucionDeObraDto.RecibidaEl), ModoDeOrdenancion.descendente) };
            var devoluciones = new GestorDeLineasDeUnaDevolucionDeObra(contexto, contexto.Mapeador).LeerElementos(0, 10, new List<ClausulaDeFiltrado>(), orden, new Dictionary<string, object>()).ToList();
            informe.Paso($"Líneas de devoluciones de obra ordenadas por RecibidaEl: {devoluciones.Count}");
            foreach (var l in devoluciones) informe.Paso($"  {l.Id}: recibida el {l.RecibidaEl:dd/MM/yyyy}");

            orden = new List<ClausulaDeOrdenacion> { new ClausulaDeOrdenacion(nameof(LineaDeUnaSalidaDeObraDto.ServidaEl), ModoDeOrdenancion.descendente) };
            var salidas = new GestorDeLineasDeUnaSalidaDeObra(contexto, contexto.Mapeador).LeerElementos(0, 10, new List<ClausulaDeFiltrado>(), orden, new Dictionary<string, object>()).ToList();
            informe.Paso($"Líneas de salidas de obra ordenadas por ServidaEl: {salidas.Count}");
            foreach (var l in salidas) informe.Paso($"  {l.Id}: servida el {l.ServidaEl:dd/MM/yyyy}");
        }
    }
}
