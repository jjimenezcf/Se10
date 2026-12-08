using GestorDeElementos;
using GestorDeElementos.Extensores;
using ServicioDeDatos.Elemento;
using GestoresDeNegocio.Guarderias;
using ModeloDeDto.Guarderias;
using MVCSistemaDeElementos.Controllers;
using ServicioDeDatos;
using ServicioDeDatos.Guarderias;
using ServicioDeDatos.Seguridad;
using System.Collections.Generic;
using Utilidades;
using UtilidadesParaIu;

namespace MVCSistemaDeElementos.Descriptores
{
    // Consulta de las declaraciones del modelo 233. Menú contextual: crear la declaración de la sociedad filtrada. Menú por elemento: asociar
    // el CSV y el justificante de la presentación y navegar a las facturas presentadas (ver Modelo233.ts)
    public class DescriptorModelo233 : DescriptorDeCrud<Modelo233Dto>
    {
        public DescriptorModelo233(ContextoSe contexto, string renderCache) : base(contexto, renderCache)
        {
        }

        public DescriptorModelo233(ContextoSe contexto, ModoDescriptor modo)
        : base(contexto,
              nameof(Modelo233Controller),
              nameof(Modelo233Controller.CrudModelo233),
              modo,
              rutaBase: enumNameSpaceTs.Guarderias,
              tituloPlural: "Modelo 233")
        {
            Mnt.OrdenacionInicial = $"{nameof(Modelo233Dto.Ejercicio)}:{nameof(Modelo233Dtm.Ejercicio)}:{enumModoOrdenacion.descendente.Render()}";
            Mnt.BloqueGeneral.QuitarControl(nameof(INombre.Nombre));

            DefinirFiltros(contexto);

            modalesParaPedirDatos.Add(new ModalParaPedirDatos(this, typeof(CrearModelo233Dto), eventosDeMf.Gua_CrearModelo233, ltrDeUnModelo233.Menu_CrearModelo233));
            Mnt.IncluirMfContextual($"<li id='{menuContextual}.{eventosDeMf.Gua_CrearModelo233}' accion-menu='{eventosDeMf.Gua_CrearModelo233}' {AtributosHtml.Mf(enumCssOpcionMenu.DeVista, enumModoDeAccesoDeDatos.Consultor, false)}>{ltrDeUnModelo233.Menu_CrearModelo233}</li>");

            modalesParaPedirDatos.Add(new ModalParaPedirDatos(this, typeof(CSVModelo233Dto), eventosDeMf.Gua_CsvModelo233, ltrDeUnModelo233.Menu_CsvModelo233));
            Mnt.OpcionesPorElemento.Add($"<li id='{menuIndividual}.{eventosDeMf.Gua_CsvModelo233}' accion-menu='{eventosDeMf.Gua_CsvModelo233}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Consultor, false)}>{ltrDeUnModelo233.Menu_CsvModelo233}</li>");
            Mnt.OpcionesPorElemento.Add($"<li id='{menuIndividual}.{eventosDeMf.Gua_FacturasDelModelo233}' accion-menu='{eventosDeMf.Gua_FacturasDelModelo233}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Consultor, false)}>{ltrDeUnModelo233.Menu_FacturasDelModelo233}</li>");
        }

        // Sociedad (sólo las gestionadas que el usuario consulta; cada opción indica si la interviene para activar Crear) y ejercicio. Sin ayuda
        // la lista no tiene opción vacía: con una sola sociedad queda seleccionada
        private void DefinirFiltros(ContextoSe contexto)
        {
            var opciones = new Dictionary<string, string>();
            var atributos = new Dictionary<string, string>();
            foreach (var sociedad in GestorDelModelo233.SociedadesGestionadasConsultables(contexto))
            {
                opciones.Add(sociedad.Id.ToString(), sociedad.Expresion);
                atributos.Add(sociedad.Id.ToString(), $"es-interventor='{(sociedad.EsInterventor(contexto) ? "S" : "N")}'");
            }

            new ListaDeValores<Modelo233Dto>(Mnt.BloqueGeneral,
                etiqueta: "Sociedad",
                ayuda: opciones.Count == 1 ? null : "Seleccione la sociedad",
                opciones: opciones,
                filtraPor: ltrDelModelo233.FiltroPorSociedad,
                posicion: new Posicion() { fila = 0, columna = 0 })
            { AtributosDeLasOpciones = atributos };

            new EditorFiltro<Modelo233Dto>(padre: Mnt.BloqueGeneral,
                etiqueta: "Ejercicio",
                propiedad: ltrDelModelo233.FiltroPorEjercicio,
                ayuda: "ejercicio declarado",
                new Posicion() { fila = 0, columna = 1 });
        }

        public override string RenderControl()
        {
            if (!_renderCache.IsNullOrEmpty())
                return _renderCache;

            var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{Modo}-{GetType().FullName}";
            if (ServicioDeCaches.Obtener(CacheDe.RenderCrud).ContainsKey(indice))
                return (string)ServicioDeCaches.Obtener(CacheDe.RenderCrud)[indice];

            var render = base.RenderControl();

            render = render +
                   $@"<script src=¨../../js/{RutaBase}/Modelo233.js?v={System.DateTime.Now.Ticks}¨></script>
                      <script>
                         try {{
                           {RutaBase}.CrearCrudDeModelo233('{Mnt.IdHtml}')
                         }}
                         catch(error) {{
                            MensajesSe.Error('Creando el crud', error.message);
                         }}
                      </script>
                    ";
            ServicioDeCaches.Obtener(CacheDe.RenderCrud)[indice] = render.Render();
            return (string)ServicioDeCaches.Obtener(CacheDe.RenderCrud)[indice];
        }
    }
}
