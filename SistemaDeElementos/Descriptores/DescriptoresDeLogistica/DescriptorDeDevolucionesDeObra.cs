using ServicioDeDatos;
using MVCSistemaDeElementos.Controllers;
using UtilidadesParaIu;
using Utilidades;
using ModeloDeDto;
using ModeloDeDto.Logistica;
using ModeloDeDto.MaestrosTecnico;
using System.Collections.Generic;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using ServicioDeDatos.Seguridad;

namespace MVCSistemaDeElementos.Descriptores
{
    public class DescriptorDeDevolucionesDeObra : DescriptorDeCrud<DevolucionDeObraDto>
    {
        public DescriptorDeDevolucionesDeObra(ContextoSe contexto, string renderCache) : base(contexto, renderCache)
        {
        }

        public DescriptorDeDevolucionesDeObra(ContextoSe contexto, ModoDescriptor modo)
        : base(contexto
               , nameof(DevolucionesDeObraController)
               , nameof(DevolucionesDeObraController.CrudDevolucionesDeObra)
               , modo
               , rutaBase: enumNameSpaceTs.Logistica)
        {
            // en el bloque general en lugar del centro gestor se filtra por almacén
            Mnt.BloqueGeneral.QuitarControl(Mnt.Filtro.FiltroDeCg.Propiedad);
            new ListasDinamicas<DevolucionDeObraDto>(Mnt.BloqueGeneral,
                etiqueta: enumNegocio.Almacen.Singular(),
                filtrarPor: nameof(DevolucionDeObraDto.IdAlmacen),
                ayuda: "seleccione el almacén",
                seleccionarDe: nameof(AlmacenDto),
                buscarPor: nameof(AlmacenDto.Expresion),
                mostrarExpresion: nameof(AlmacenDto.Expresion),
                criterioDeBusqueda: enumCriteriosDeFiltrado.contiene,
                posicion: new Posicion(0, 0),
                controlador: nameof(AlmacenesController),
                navegarA: nameof(AlmacenesController.CrudAlmacenes),
                restringirPor: "",
                alSeleccionarBlanquearControl: "")
            { LongitudMinimaParaBuscar = 1 };

            IncluirFiltros();

            // "Recibir": recibe todo lo pendiente y cierra la devolución (ver Logistica.CrudEdicionDevolucionDeObra y
            // DevolucionesDeObraController.epRecibir); con permiso de consultor porque fuera de cumplimentación la edición está en consulta, el
            // de gestor lo valida el servidor
            Editor.IncluirMfIndividual("Recibir", eventosDeMf.Ddo_Recibir, enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Consultor);

            DescriptorDeLineas();
        }

        private void IncluirFiltros()
        {
            var modal = new ModalDeFiltrado<DevolucionDeObraDto>(Mnt.Filtro, "filtrosDeDevolucionesDeObra", "Datos de la devolución de obra");
            Mnt.Filtro.Modales.Add(modal);

            modal.ControlesDeFiltrado.Add(new ListasDinamicas<DevolucionDeObraDto>(modal,
                 etiqueta: "Unitario",
                 filtrarPor: ServicioDeDatos.Logistica.ltrDeUnaDevolucionDeObra.FiltroPorUnitario,
                 ayuda: "devoluciones de obra con alguna línea del material",
                 seleccionarDe: nameof(UnitarioDto),
                 buscarPor: nameof(UnitarioDto.Expresion),
                 mostrarExpresion: nameof(UnitarioDto.Expresion),
                 criterioDeBusqueda: enumCriteriosDeFiltrado.contiene,
                 posicion: new Posicion(1, 0),
                 controlador: nameof(UnitariosController),
                 navegarA: nameof(UnitariosController.CrudUnitarios),
                 restringirPor: "",
                 alSeleccionarBlanquearControl: "")
            { LongitudMinimaParaBuscar = 1 });

            modal.ControlesDeFiltrado.Add(new ListasDinamicas<DevolucionDeObraDto>(modal,
                 etiqueta: enumNegocio.Expediente.Singular(),
                 filtrarPor: nameof(DevolucionDeObraDto.IdExpediente),
                 ayuda: "devoluciones desde la obra del expediente",
                 seleccionarDe: nameof(ModeloDeDto.Expediente.ExpedienteDto),
                 buscarPor: nameof(ModeloDeDto.Expediente.ExpedienteDto.Expresion),
                 mostrarExpresion: nameof(ModeloDeDto.Expediente.ExpedienteDto.Expresion),
                 criterioDeBusqueda: enumCriteriosDeFiltrado.contiene,
                 posicion: new Posicion(2, 0),
                 controlador: nameof(ExpedientesController),
                 navegarA: nameof(ExpedientesController.CrudExpedientes),
                 restringirPor: "",
                 alSeleccionarBlanquearControl: "")
            { LongitudMinimaParaBuscar = 1 });
        }

        // Líneas: el material que vuelve, lo que hay de él en la obra, su precio (el medio en la obra) y su fecha de recepción. Acciones:
        // recibir la línea y anular su recepción (ver Logistica.CrudEdicionDevolucionDeObra.AjustarLineasSegunEtapa)
        private void DescriptorDeLineas()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-lineasDeUnaDevolucionDeObra", "Detalle", mostrarPlegado: true, "Líneas de la devolución de obra");
            expansor.EsDetalle = true;
            Editor.Expanes.Insert(0, expansor);

            var columnas = new DescriptorDeColumnas("lineasDeUnaDevolucionDeObra");
            columnas.Add(titulo: nameof(LineaDeUnaDevolucionDeObraDto.Orden), alineacion: enumAliniacion.derecha, tamano: 80);
            columnas.Add(titulo: "Material", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Unitario));
            columnas.Add(titulo: nameof(LineaDeUnaDevolucionDeObraDto.Cantidad), tamano: 120, formato: enumFormato.Numero_6);
            columnas.Add(titulo: "En obra", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.EnObra), formato: enumFormato.Numero_6, tamano: 110);
            columnas.Add(titulo: "Recibida el", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.RecibidaEl), formato: enumFormato.Fecha, tamano: 110);
            columnas.Add(titulo: "Precio", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Precio), formato: enumFormato.Moneda, tamano: 120);
            columnas.Add(titulo: nameof(LineaDeUnaDevolucionDeObraDto.Importe), formato: enumFormato.Moneda, tamano: 120);
            columnas.Add(titulo: "Recibida", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Recibida), mostrar: false);
            columnas.Add(titulo: "IdElemento", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.IdElemento), mostrar: false);
            columnas.Add(titulo: "Id", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Id), mostrar: false);

            var parametros = new Dictionary<string, object> {
                   { nameof(GridDeRelacion.Controlador), typeof(LineasDeUnaDevolucionDeObraController) }
                 , { nameof(GridDeRelacion.AccionDeConsulta), nameof(LineasDeUnaDevolucionDeObraController.epLeerElementos)}
                 , { nameof(GridDeRelacion.PropiedadRestrictora), nameof(LineaDeUnaDevolucionDeObraDto.IdElemento) }
                 , { nameof(GridDeRelacion.OrdenarPor), $"{nameof(LineaDeUnaDevolucionDeObraDto.Orden)}:{enumModoOrdenacion.ascendente.Render()}" }
                 , { nameof(GridDeRelacion.OcultarSiVacio), false}
                };
            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = true;
            gridDeRelacion.acciones.Add(new ColumnaAccion { accion = Referencia.DevolucionDeObra(expansor, enumFunctionTs.Ddo_RecibirLinea), titulo = "Recibir", tamano = 80, visible = true });
            gridDeRelacion.acciones.Add(new ColumnaAccion { accion = Referencia.DevolucionDeObra(expansor, enumFunctionTs.Ddo_AnularRecepcion), titulo = "Anular", tamano = 80, visible = true });

            var modalDeCreacion = expansor.DescriptorDeCrearRelaciones(Editor.Crud.Contexto, typeof(LineaDeUnaDevolucionDeObraDto), typeof(LineasDeUnaDevolucionDeObraController), nameof(LineaDeUnaDevolucionDeObraDto.IdElemento), "Añadir línea");
            modalDeCreacion.AccionTrasAbrirModal = $"javascript: {RutaBase}.{enumFunctionTs.Ddo_InicializarModalParaCrearLineas}({ExtensorDeDevolucionesDeObra.IncrementarOrdenEn(Contexto)})";
            // con "Enviado" o "Recibido" la devolución cambia de estado al crear la línea: se recarga la cabecera
            modalDeCreacion.AccionTrasCrear = $"javascript: {RutaBase}.{enumFunctionTs.Ddo_TrasCrearLinea}()";

            expansor.DescriptorDeEditarRelaciones(Editor.Crud.Contexto, typeof(LineaDeUnaDevolucionDeObraDto), typeof(LineasDeUnaDevolucionDeObraController), "Editar línea", soloConsulta: false);
        }

        public override string RenderControl()
        {
            var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{Modo}-{GetType().FullName}";
            if (ServicioDeCaches.Obtener(CacheDe.RenderCrud).ContainsKey(indice))
                return (string)ServicioDeCaches.Obtener(CacheDe.RenderCrud)[indice];
            var render = base.RenderControl();

            render = render +
                   $@"<script src='../../js/{RutaBase}/ApiDeLogistica.js?v={System.DateTime.Now.Ticks}'></script>
                      <script src=¨../../js/{RutaBase}/DevolucionesDeObra.js?v={System.DateTime.Now.Ticks}¨></script>
                      <script>
                         try {{
                           {RutaBase}.CrearCrudDeDevolucionesDeObra('{Mnt.IdHtml}', '{Creador.IdHtml}', '{Editor.IdHtml}', '{Borrado.IdHtml}')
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
