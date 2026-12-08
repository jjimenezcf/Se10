using System.Collections.Generic;

namespace ModeloDeDto.Negocio
{
    // Totales de la vista en árbol de un negocio con flujo. Las ramas vienen planas (una por cada combinación de centro gestor,
    // tipo y estado con elementos) para que el cliente anide los niveles en el orden que quiera sin volver a pedirlas
    public class ArbolDeElementosDto
    {
        public List<ValorDeNivelDto> CentrosGestores { get; set; } = new List<ValorDeNivelDto>();
        public List<ValorDeNivelDto> Tipos { get; set; } = new List<ValorDeNivelDto>();
        public List<ValorDeNivelDto> Estados { get; set; } = new List<ValorDeNivelDto>();
        public List<RamaDelArbolDto> Ramas { get; set; } = new List<RamaDelArbolDto>();
        public int Total { get; set; }
        // icono del negocio, para los nodos de tipo
        public string Icono { get; set; }
    }

    public class ValorDeNivelDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        // posición del nodo entre sus hermanos
        public int Orden { get; set; }
        // sólo en los estados: se colorean como las filas del grid
        public bool Cancelado { get; set; }
        public bool Terminado { get; set; }
    }

    public class RamaDelArbolDto
    {
        public int IdCg { get; set; }
        public int IdTipo { get; set; }
        public int IdEstado { get; set; }
        public int Total { get; set; }
    }
}
