using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using MVCSistemaDeElementos.Controllers;
using UtilidadesParaIu;
using Utilidades;
using ModeloDeDto.Guarderias;

namespace MVCSistemaDeElementos.Descriptores
{
    // Autorizaciones de las guarderías para el modelo 233 (una por sociedad). Las mantiene un administrador parametrizador; el resto las
    // consulta (ver AutorizacionesModelo233Controller y AutorizacionesModelo233.ts)
    public class DescriptorDeAutorizacionesModelo233 : DescriptorDeCrud<AutorizacionDelModelo233Dto>
    {
        public DescriptorDeAutorizacionesModelo233(ContextoSe contexto, ModoDescriptor modo)
        : base(contexto
               , nameof(AutorizacionesModelo233Controller)
               , nameof(AutorizacionesModelo233Controller.CrudAutorizacionesModelo233)
               , modo
               , rutaBase: enumNameSpaceTs.Guarderias
               , tituloPlural: "Autorizaciones Modelo 233"
               , tituloSingular: "Autorización del modelo 233")
        {
            // el registro no tiene nombre: sin filtro por nombre
            Mnt.BloqueGeneral.QuitarControl(nameof(INombre.Nombre));
        }

        public override string RenderControl()
        {
            var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{Modo}-{GetType().FullName}";
            if (ServicioDeCaches.Obtener(CacheDe.RenderCrud).ContainsKey(indice))
                return (string)ServicioDeCaches.Obtener(CacheDe.RenderCrud)[indice];
            var render = base.RenderControl();

            render = render +
                   $@"<script src=¨../../js/{RutaBase}/AutorizacionesModelo233.js?v={System.DateTime.Now.Ticks}¨></script>
                      <script>
                         try {{
                           {RutaBase}.CrearCrudDeAutorizacionesModelo233('{Mnt.IdHtml}', '{Creador.IdHtml}', '{Editor.IdHtml}', '{Borrado.IdHtml}')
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
