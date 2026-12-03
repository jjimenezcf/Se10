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
    public class DescriptorDeSalidasDeObra : DescriptorDeCrud<SalidaDeObraDto>
    {
        public DescriptorDeSalidasDeObra(ContextoSe contexto, string renderCache) : base(contexto, renderCache)
        {
        }

        public DescriptorDeSalidasDeObra(ContextoSe contexto, ModoDescriptor modo)
        : base(contexto
               , nameof(SalidasDeObraController)
               , nameof(SalidasDeObraController.CrudSalidasDeObra)
               , modo
               , rutaBase: enumNameSpaceTs.Logistica)
        {
            // en el bloque general en lugar del centro gestor se filtra por almacén
            Mnt.BloqueGeneral.QuitarControl(Mnt.Filtro.FiltroDeCg.Propiedad);
            new ListasDinamicas<SalidaDeObraDto>(Mnt.BloqueGeneral,
                etiqueta: enumNegocio.Almacen.Singular(),
                filtrarPor: nameof(SalidaDeObraDto.IdAlmacen),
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

            // modales de las acciones de las líneas (ver Logistica.Dso_ServicioParcial y Logistica.Dso_DevolverLinea)
            modalesParaPedirDatos.Add(new ModalParaPedirDatos(this, typeof(ServicioParcialDto), eventosDeMf.Dso_ServicioParcial, "Entrega parcial"));
            modalesParaPedirDatos.Add(new ModalParaPedirDatos(this, typeof(DevolverSobranteDto), eventosDeMf.Dso_DevolverSobrante, "Devolver sobrante"));

            // "Servir": sirve todo lo pendiente y cierra la salida (ver Logistica.CrudEdicionSalidaDeObra y SalidasDeObraController.epServir);
            // con permiso de consultor porque fuera de cumplimentación la edición está en consulta, el de gestor lo valida el servidor
            Editor.IncluirMfIndividual("Servir", eventosDeMf.Dso_Servir, enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Consultor);

            DescriptorDeLineas();
            DescriptorDeSobrantes();
        }

        private void IncluirFiltros()
        {
            var modal = new ModalDeFiltrado<SalidaDeObraDto>(Mnt.Filtro, "filtrosDeSalidasDeObra", "Datos de la salida de obra");
            Mnt.Filtro.Modales.Add(modal);

            modal.ControlesDeFiltrado.Add(new ListasDinamicas<SalidaDeObraDto>(modal,
                 etiqueta: "Unitario",
                 filtrarPor: ServicioDeDatos.Logistica.ltrDeUnaSalidaDeObra.FiltroPorUnitario,
                 ayuda: "salidas de obra con alguna línea del material",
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

            modal.ControlesDeFiltrado.Add(new ListasDinamicas<SalidaDeObraDto>(modal,
                 etiqueta: enumNegocio.Expediente.Singular(),
                 filtrarPor: nameof(SalidaDeObraDto.IdExpediente),
                 ayuda: "salidas de obra a la obra del expediente",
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

        // Líneas: el material pedido; al lado de cada una su fecha de salida y de devolución. Acciones: servir la línea entera, entrega parcial,
        // anular su salida y devolver sobrante (ver Logistica.CrudEdicionSalidaDeObra.AjustarLineasSegunEtapa)
        private void DescriptorDeLineas()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-lineasDeUnaSalidaDeObra", "Detalle", mostrarPlegado: true, "Líneas de la salida de obra");
            expansor.EsDetalle = true;
            Editor.Expanes.Insert(0, expansor);

            var columnas = new DescriptorDeColumnas("lineasDeUnaSalidaDeObra");
            columnas.Add(titulo: nameof(LineaDeUnaSalidaDeObraDto.Orden), alineacion: enumAliniacion.derecha, tamano: 80);
            columnas.Add(titulo: "Material", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Unitario));
            columnas.Add(titulo: nameof(LineaDeUnaSalidaDeObraDto.Cantidad), tamano: 120, formato: enumFormato.Numero_6);
            columnas.Add(titulo: nameof(LineaDeUnaSalidaDeObraDto.Stock), formato: enumFormato.Numero_6, tamano: 110);
            columnas.Add(titulo: "Servida el", propiedad: nameof(LineaDeUnaSalidaDeObraDto.ServidaEl), formato: enumFormato.Fecha, tamano: 110);
            columnas.Add(titulo: "Precio salida", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Precio), formato: enumFormato.Moneda, tamano: 120);
            columnas.Add(titulo: nameof(LineaDeUnaSalidaDeObraDto.Importe), formato: enumFormato.Moneda, tamano: 120);
            columnas.Add(titulo: nameof(LineaDeUnaSalidaDeObraDto.Devuelto), formato: enumFormato.Numero_6, tamano: 110);
            columnas.Add(titulo: "Devuelto el", propiedad: nameof(LineaDeUnaSalidaDeObraDto.DevueltoEl), formato: enumFormato.Fecha, tamano: 110);
            columnas.Add(titulo: "Servida", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Servida), mostrar: false);
            // el material de la línea para la modal de entrega parcial (ver Logistica.Dso_ServicioParcial)
            columnas.Add(titulo: "IdUnitario", propiedad: nameof(LineaDeUnaSalidaDeObraDto.IdUnitario), mostrar: false);
            columnas.Add(titulo: "IdElemento", propiedad: nameof(LineaDeUnaSalidaDeObraDto.IdElemento), mostrar: false);
            columnas.Add(titulo: "Id", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Id), mostrar: false);

            var parametros = new Dictionary<string, object> {
                   { nameof(GridDeRelacion.Controlador), typeof(LineasDeUnaSalidaDeObraController) }
                 , { nameof(GridDeRelacion.AccionDeConsulta), nameof(LineasDeUnaSalidaDeObraController.epLeerElementos)}
                 , { nameof(GridDeRelacion.PropiedadRestrictora), nameof(LineaDeUnaSalidaDeObraDto.IdElemento) }
                 , { nameof(GridDeRelacion.OrdenarPor), $"{nameof(LineaDeUnaSalidaDeObraDto.Orden)}:{enumModoOrdenacion.ascendente.Render()}" }
                 , { nameof(GridDeRelacion.OcultarSiVacio), false}
                };
            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = true;
            gridDeRelacion.acciones.Add(new ColumnaAccion { accion = Referencia.SalidaDeObra(expansor, enumFunctionTs.Dso_ServirLinea), titulo = "Servir", tamano = 80, visible = true });
            gridDeRelacion.acciones.Add(new ColumnaAccion { accion = Referencia.SalidaDeObra(expansor, enumFunctionTs.Dso_ServicioParcial), titulo = "Parcial", tamano = 80, visible = true });
            gridDeRelacion.acciones.Add(new ColumnaAccion { accion = Referencia.SalidaDeObra(expansor, enumFunctionTs.Dso_AnularSalida), titulo = "Anular", tamano = 80, visible = true });
            gridDeRelacion.acciones.Add(new ColumnaAccion { accion = Referencia.SalidaDeObra(expansor, enumFunctionTs.Dso_DevolverLinea), titulo = "Devolver", tamano = 80, visible = true });

            var modalDeCreacion = expansor.DescriptorDeCrearRelaciones(Editor.Crud.Contexto, typeof(LineaDeUnaSalidaDeObraDto), typeof(LineasDeUnaSalidaDeObraController), nameof(LineaDeUnaSalidaDeObraDto.IdElemento), "Añadir línea");
            modalDeCreacion.AccionTrasAbrirModal = $"javascript: {RutaBase}.{enumFunctionTs.Dso_InicializarModalParaCrearLineas}({ExtensorDeSalidasDeObra.IncrementarOrdenEn(Contexto)})";
            // con "Dar por solicitado" o "Dar por servido" la salida cambia de estado al crear la línea: se recarga (ver Logistica.Dso_TrasCrearLinea)
            modalDeCreacion.AccionTrasCrear = $"javascript: {RutaBase}.{enumFunctionTs.Dso_TrasCrearLinea}()";

            expansor.DescriptorDeEditarRelaciones(Editor.Crud.Contexto, typeof(LineaDeUnaSalidaDeObraDto), typeof(LineasDeUnaSalidaDeObraController), "Editar línea", soloConsulta: false);
        }

        // Sobrantes devueltos al almacén, con su fecha de devolución; se anulan con la acción Anular (ver Logistica.Dso_AnularSobrante)
        private void DescriptorDeSobrantes()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-sobrantesDeObra", "Sobrantes", mostrarPlegado: true, "Sobrantes devueltos al almacén");
            expansor.EsDetalle = true;
            Editor.Expanes.Insert(1, expansor);

            var columnas = new DescriptorDeColumnas("sobrantesDeObra");
            columnas.Add(titulo: "Línea", propiedad: nameof(SobranteDeObraDto.Linea));
            columnas.Add(titulo: "Devuelto el", propiedad: nameof(SobranteDeObraDto.DevueltoEl), formato: enumFormato.Fecha, tamano: 110);
            columnas.Add(titulo: nameof(SobranteDeObraDto.Cantidad), formato: enumFormato.Numero_6, tamano: 120);
            columnas.Add(titulo: nameof(SobranteDeObraDto.Precio), formato: enumFormato.Moneda, tamano: 120);
            columnas.Add(titulo: nameof(SobranteDeObraDto.Importe), formato: enumFormato.Moneda, tamano: 120);
            columnas.Add(titulo: "IdElemento", propiedad: nameof(SobranteDeObraDto.IdElemento), mostrar: false);
            columnas.Add(titulo: "Id", propiedad: nameof(SobranteDeObraDto.Id), mostrar: false);

            var parametros = new Dictionary<string, object> {
                   { nameof(GridDeRelacion.Controlador), typeof(SobrantesDeObraController) }
                 , { nameof(GridDeRelacion.AccionDeConsulta), nameof(SobrantesDeObraController.epLeerElementos)}
                 , { nameof(GridDeRelacion.PropiedadRestrictora), nameof(SobranteDeObraDto.IdElemento) }
                 , { nameof(GridDeRelacion.OrdenarPor), $"{nameof(SobranteDeObraDto.DevueltoEl)}:{enumModoOrdenacion.ascendente.Render()}" }
                 , { nameof(GridDeRelacion.OcultarSiVacio), false}
                };
            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = false;
            gridDeRelacion.PermitirEditar = false;
            gridDeRelacion.acciones.Add(new ColumnaAccion { accion = Referencia.SalidaDeObra(expansor, enumFunctionTs.Dso_AnularSobrante), titulo = "Anular", tamano = 80, visible = true });
        }

        public override string RenderControl()
        {
            var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{Modo}-{GetType().FullName}";
            if (ServicioDeCaches.Obtener(CacheDe.RenderCrud).ContainsKey(indice))
                return (string)ServicioDeCaches.Obtener(CacheDe.RenderCrud)[indice];
            var render = base.RenderControl();

            render = render +
                   $@"<script src='../../js/{RutaBase}/ApiDeLogistica.js?v={System.DateTime.Now.Ticks}'></script>
                      <script src=¨../../js/{RutaBase}/SalidasDeObra.js?v={System.DateTime.Now.Ticks}¨></script>
                      <script>
                         try {{
                           {RutaBase}.CrearCrudDeSalidasDeObra('{Mnt.IdHtml}', '{Creador.IdHtml}', '{Editor.IdHtml}', '{Borrado.IdHtml}')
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
