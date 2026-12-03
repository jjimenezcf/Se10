using GestorDeElementos;
using GestorDeElementos.Extensores;
using ModeloDeDto;
using ModeloDeDto.Entorno;
using ModeloDeDto.Expediente;
using ModeloDeDto.Gastos;
using ModeloDeDto.Juridico;
using ModeloDeDto.Logistica;
using ModeloDeDto.Presupuesto;
using ModeloDeDto.RegistroEs;
using ModeloDeDto.Tarea;
using ModeloDeDto.Terceros;
using ModeloDeDto.Ventas;
using MVCSistemaDeElementos.Controllers;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Expediente;
using ServicioDeDatos.Gastos;
using ServicioDeDatos.Juridico;
using ServicioDeDatos.Presupuesto;
using ServicioDeDatos.RegistroEs;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.Tarea;
using ServicioDeDatos.Ventas;
using System.Collections.Generic;
using System.Linq;
using Utilidades;
using UtilidadesParaIu;

namespace MVCSistemaDeElementos.Descriptores
{
    public class DescriptorDeExpedientes : DescriptorDeCrud<ExpedienteDto>
    {
        public enumClaseDeExpediente? _clase { get; set; }

        public DescriptorDeExpedientes(ContextoSe contexto, string renderCache, string clase) 
        : base(contexto, renderCache)
        {
            if (clase != ltrDeUnExpediente.ExpedieteNoJuridico)
                _clase = ApiDeEnsamblados.ToEnumerado<enumClaseDeExpediente>(clase);
        }

        public DescriptorDeExpedientes(ContextoSe contexto, ModoDescriptor modo, string clase)
        : base(contexto
               , nameof(ExpedientesController)
               , nameof(ExpedientesController.CrudExpedientes)
               , modo
               , rutaBase: enumNameSpaceTs.Administracion)
        {
            if (clase == enumClaseDeExpediente.juridico.ToString())
            {
                _clase = ApiDeEnsamblados.ToEnumerado<enumClaseDeExpediente>(clase);
                Mnt.Etiqueta = ltrVistasTitulos.CrudProcedimientosJudiciales;
                Creador.Etiqueta = "Procedimiento";
                Editor.Etiqueta = "Procedimiento";
            }


            if (_clase != enumClaseDeExpediente.juridico)
            {
                IncluirFiltrosDatosExpedientes();
                IncluirFiltrosRelacionados();
            }


            modalesParaPedirDatos.Add(new ModalDeTotales(this, typeof(TotalesDeExpedientes), eventosDeMf.Totalizador_Mostrar, $"Mostrar los totales de la selección"));
            Mnt.IncluirMfContextual($"<li id='{menuContextual}.{eventosDeMf.Totalizador_Mostrar}' accion-menu='{eventosDeMf.Totalizador_Mostrar}' {AtributosHtml.Mf(enumCssOpcionMenu.DeVista, enumModoDeAccesoDeDatos.Consultor, false)}>Mostrar totales</li>");

            Mnt.Filtro.EtapasDeUnProceso.Opciones[enumEtapasDeExpedientes.EXP_Etapa_Asociar_Tareas.ToString()] = "Etapa de: " + enumEtapasDeExpedientes.EXP_Etapa_Asociar_Tareas.Nombre(minusculas: false);
            Mnt.Filtro.EtapasDeUnProceso.Opciones[enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos.ToString()] = "Etapa de: " + enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos.Nombre(minusculas: false);
            Mnt.Filtro.EtapasDeUnProceso.Opciones[enumEtapasDeExpedientes.EXP_Etapa_Ejecucion.ToString()] = "Etapa de: " + enumEtapasDeExpedientes.EXP_Etapa_Ejecucion.Nombre(minusculas: false);

            if (_clase != enumClaseDeExpediente.juridico)
            {
                Mnt.Filtro.EtapasDeUnProceso.Opciones[enumEtapasDeExpedientes.EXP_Etapa_Asociar_SC_Venta.ToString()] = "Etapa de: " + enumEtapasDeExpedientes.EXP_Etapa_Asociar_SC_Venta.Nombre(minusculas: false);
                Mnt.Filtro.EtapasDeUnProceso.Opciones[enumEtapasDeExpedientes.EXP_Etapa_Asociar_SC_Compra.ToString()] = "Etapa de: " + enumEtapasDeExpedientes.EXP_Etapa_Asociar_SC_Compra.Nombre(minusculas: false);
            }

            Mnt.IncluirMfDeRelacion($"<li id='{menuDeRelaciones}.{enumNegocio.Tarea}' accion-menu='{eventosDeMf.Exp_IrATareas}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Consultor, false)}>Tareas vinculadas</li>");

            if (_clase == enumClaseDeExpediente.juridico) DescriptorDeDatosJuridicos();
            DescriptorDeSpanDePpts();
            if (_clase != enumClaseDeExpediente.juridico)
            {
                DescriptorDeSpanDeContratos(enumClaseDeContrato.Venta);
                DescriptorDeSpanDeContratos(enumClaseDeContrato.Compra);
            }
            DescriptorDeSpanDeRegistroEs();
            DescriptorDeSpanDeFacturasRec();
            DescriptorDeSpanDeFacturasEmt();
            DescriptorDeApuntes();
            DescriptorDeSpanDeRecepcionesDePedido();
            DescriptorDeSpanDeEntregasDeAlmacen();
            DescriptorDeSpanDeDevolucionesAlAlmacen();

            DefinirMf(menuEdicion, Editor.OpcionesMf);


            Mnt.IncluirMfDeRelacion($"<li id='{menuDeRelaciones}.{eventosDeMf.Exp_ImputarFacturas}' accion-menu='{eventosDeMf.Exp_ImputarFacturas}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Interventor, false)}>Imputar facturas</li>");
            var modalDeFacturas2 = new ModalParaImputar<ExpedienteDto, FacturaRecDto>(mantenimiento: Mnt
                   , id: $"{this.Id}-{eventosDeMf.Exp_ImputarFacturas}"
                   , tituloModal: "Seleccione las facturas a imputar"
                   , crudModal: new DescriptorDeFacturasRec(contexto)
                   , propiedadRestrictora: nameof(FacturaRecDto.IdExpediente)
                   , filtrarPor: ltrDeUnaFacturaRec.FacturasImputablesEnUnExpediente
                   , faltaRestrictor: "Debe seleccionar el expediente al que imputar las facturas");
            modalDeFacturas2.Criterio = enumCriteriosDeFiltrado.diferente;
            modalesParaPedirDatos.Add(modalDeFacturas2);

            Mnt.IncluirMfDeRelacion($"<li id='{menuDeRelaciones}.{eventosDeMf.Exp_IrAFacturasRec}' accion-menu='{eventosDeMf.Exp_IrAFacturasRec}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Consultor, false)}>Facturas recibidas</li>");


            var nuevoElemento = new KeyValuePair<string, string>(ltrSucesosExcluir.presupuestos, "Presupuestos");

            var index = Historial.OpcionesDeFiltrado.ToList().FindIndex(x => x.Key == ltrSucesosExcluir.nivel2hitos);
            Historial.OpcionesDeFiltrado = Historial.OpcionesDeFiltrado.Take(index + 1)
                .Concat(new[] { nuevoElemento })
                .Concat(Historial.OpcionesDeFiltrado.Skip(index + 1))
                .ToDictionary(x => x.Key, x => x.Value);
        }


        private void IncluirFiltrosRelacionados()
        {
            var modal = new ModalDeFiltrado<ExpedienteDto>(Mnt.Filtro, "filtrosDeRelaciones", "Elementos relacionados");
            Mnt.Filtro.Modales.Add(modal);
            FiltroRelacionadosConTareas(modal);
            FiltroRelacionadosConPpts(modal);
            FiltroRelacionadosConRegistroEs(modal);
        }

        private static void FiltroRelacionadosConPpts(ModalDeFiltrado<ExpedienteDto> modal)
        {
            var lista = new ListasDinamicas<ExpedienteDto>(modal,
                 etiqueta: enumNegocio.Presupuesto.Singular(),
                 filtrarPor: ltrDeUnExpediente.IdPresupuesto,
                 ayuda: "seleccione el presupuesto",
                 seleccionarDe: nameof(PresupuestoDto),
                 buscarPor: ltrDeUnPresupuesto.PptDeUnExpediente,
                 mostrarExpresion: nameof(PresupuestoDto.Expresion),
                 criterioDeBusqueda: enumCriteriosDeFiltrado.contiene,
                 posicion: new Posicion(1, 0),
                 controlador: nameof(PresupuestosController),
                 navegarA: nameof(PresupuestosController.CrudPresupuestos),
                 restringirPor: "",
                 alSeleccionarBlanquearControl: "")
            { LongitudMinimaParaBuscar = 1 };

            var opciones = new Dictionary<string, string> {
                      { $"{ltrParametrosNeg.MostrarTodos}", "Con o sin presupuestos asociados" }
                    , { $"{ltrParametrosNeg.ConRelacion}", "Con presupuestos" }
                    , { $"{ltrParametrosNeg.SinRelacion}", "Sin presupuestos" } };

            modal.ControlesDeFiltrado.Add(new FiltroDeRelacion<ExpedienteDto>(modal,
                lista: lista,
                opciones: opciones,
                propiedad: ltrDeUnExpediente.PresupuestoHijo,
                filtrarPor: ltrDeUnExpediente.ExpedientesConPpts,
                ayuda: "Filtros de presupuestos"
                ));

            modal.ControlesDeFiltrado.Add(new FiltroDelTipoRelacionado<ExpedienteDto>(modal,
                lista: lista,
                opciones: opciones,
                propiedad: ltrDeUnExpediente.TiposDePptsAsociados,
                negocioVinculado: enumNegocio.Presupuesto,
                ayuda: "Filtros de tipos de presupuestos asociados"
                ));
        }
        private static void FiltroRelacionadosConTareas(ModalDeFiltrado<ExpedienteDto> modal)
        {
            var lista = new ListasDinamicas<ExpedienteDto>(modal,
                etiqueta: "Tarea",
                filtrarPor: ltrDeUnaTarea.IdTarea,
                ayuda: "seleccione la tarea",
                seleccionarDe: nameof(TareaDto),
                buscarPor: nameof(TareaDto.Expresion),
                mostrarExpresion: nameof(TareaDto.Expresion),
                criterioDeBusqueda: enumCriteriosDeFiltrado.contiene,
                posicion: new Posicion(1, 0),
                controlador: nameof(TareasController),
                navegarA: nameof(TareasController.CrudTareas),
                restringirPor: "",
                alSeleccionarBlanquearControl: "")
            { LongitudMinimaParaBuscar = 1 };

            var opciones = new Dictionary<string, string> {
                      { $"{ltrParametrosNeg.MostrarTodos}", "Con o sin tareas relacionadas" }
                    , { $"{ltrParametrosNeg.ConRelacion}", "Con tareas" }
                    , { $"{ltrParametrosNeg.SinRelacion}", "Sin tareas" } };

            modal.ControlesDeFiltrado.Add(new FiltroDeRelacion<ExpedienteDto>(modal,
                lista: lista,
                opciones: opciones,
                propiedad: nameof(ltrDeUnaTarea.VinculosATareas),
                filtrarPor: nameof(ltrDeUnaTarea.VinculosATareas),
                ayuda: "Filtros de tareas"
                ));

            modal.ControlesDeFiltrado.Add(new FiltroDelTipoRelacionado<ExpedienteDto>(modal,
                lista: lista,
                opciones: opciones,
                propiedad: "tiposDeTareasRelacionados",
                negocioVinculado: enumNegocio.Tarea,
                ayuda: "Filtros de tipos de tareas relacionadas"
                ));
        }
        private static void FiltroRelacionadosConRegistroEs(ModalDeFiltrado<ExpedienteDto> modal)
        {
            var lista = new ListasDinamicas<ExpedienteDto>(modal,
                etiqueta: "Registro E/S",
                filtrarPor: ltrDeUnRegistroEs.IdRegistroEs,
                ayuda: "seleccione un registro de entrada o salida",
                seleccionarDe: nameof(RegistroEsDto),
                buscarPor: nameof(RegistroEsDto.Expresion),
                mostrarExpresion: nameof(RegistroEsDto.Expresion),
                criterioDeBusqueda: enumCriteriosDeFiltrado.contiene,
                posicion: new Posicion(1, 0),
                controlador: nameof(RegistrosEsController),
                navegarA: nameof(RegistrosEsController.CrudRegistrosEs),
                restringirPor: "",
                alSeleccionarBlanquearControl: "")
            { LongitudMinimaParaBuscar = 1 };

            var opciones = new Dictionary<string, string> {
                      { $"{ltrParametrosNeg.MostrarTodos}", "Con o sin registros relacionados" }
                    , { $"{ltrParametrosNeg.ConRelacion}", "Con registros de E/S" }
                    , { $"{ltrParametrosNeg.SinRelacion}", "Sin registro de E/S" } };

            modal.ControlesDeFiltrado.Add(new FiltroDeRelacion<ExpedienteDto>(modal,
                lista: lista,
                opciones: opciones,
                propiedad: "RegistrosEsRelacionados",
                filtrarPor: nameof(ltrDeUnRegistroEs.MostraRegistrosEsRelacionados),
                ayuda: "Filtros de registros de entrada o salida"
                ));

            modal.ControlesDeFiltrado.Add(new FiltroDelTipoRelacionado<ExpedienteDto>(modal,
                lista: lista,
                opciones: opciones,
                propiedad: "tiposDeRegistrosRelacionados",
                negocioVinculado: enumNegocio.Registro,
                ayuda: "Filtros de tipos de registros relacionados"
                ));
        }

        private void IncluirFiltrosDatosExpedientes()
        {
            var modal = new ModalDeFiltrado<ExpedienteDto>(Mnt.Filtro, "filtrosDeCabecera", "Filtros de expedientes");
            Mnt.Filtro.Modales.Add(modal);

            modal.ControlesDeFiltrado.Add(new ListasDinamicas<ExpedienteDto>(modal,
                etiqueta: "Solicitante",
                filtrarPor: ltrDeUnExpediente.IdCliente,
                ayuda: "seleccione el solicitante",
                seleccionarDe: nameof(InterlocutorDto),
                buscarPor: nameof(InterlocutorDto.Expresion),
                mostrarExpresion: nameof(InterlocutorDto.Expresion),
                criterioDeBusqueda: enumCriteriosDeFiltrado.contiene,
                posicion: new Posicion(1, 0),
                controlador: nameof(InterlocutoresController),
                navegarA: nameof(InterlocutoresController.CrudInterlocutores),
                restringirPor: "",
                alSeleccionarBlanquearControl: "")
            { LongitudMinimaParaBuscar = 1 });

            modal.ControlesDeFiltrado.Add(new ListasDinamicas<ExpedienteDto>(modal,
                 etiqueta: "Responsable",
                 filtrarPor: ltrDeUnExpediente.IdResponsable,
                 ayuda: "seleccione el responsable",
                 seleccionarDe: nameof(UsuarioDto),
                 buscarPor: nameof(UsuarioDto.NombreCompleto),
                 mostrarExpresion: $"[{nameof(UsuarioDto.NombreCompleto)}]",
                 criterioDeBusqueda: enumCriteriosDeFiltrado.contiene,
                 posicion: new Posicion(1, 0),
                 controlador: nameof(UsuariosController),
                 navegarA: nameof(UsuariosController.CrudUsuario),
                 restringirPor: "",
                 alSeleccionarBlanquearControl: "")
            { LongitudMinimaParaBuscar = 1 });

            modal.ControlesDeFiltrado.Add(new EditorFiltro<ExpedienteDto>(modal,
                "Datos contacto", ltrDeUnExpediente.DatosContacto,
                "contacto, teléfono o mail"
                , new Posicion(3, 0)));
        }

        private void DefinirMf(string idMenu, List<string> opciones)
        {
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, "<hr>");
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<li id='{idMenu}.1' accion-menu='{eventosDeMf.Exp_VincularRegistroEntrada}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Gestor, false)}>Asociar registro de E/S</li>");
            // hacen lo mismo que las referencias de los spans, que no se ven cuando están vacíos; se habilitan según la etapa (ver Expedientes.ts)
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<li id='{idMenu}.2' accion-menu='{eventosDeMf.Exp_VincularFacturaRec}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Gestor, false)}>Asociar factura recibida</li>");
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<li id='{idMenu}.3' accion-menu='{eventosDeMf.Exp_CrearFacturaRec}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Gestor, false)}>Crear factura recibida</li>");
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<li id='{idMenu}.4' accion-menu='{eventosDeMf.Exp_AnadirApunte}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Gestor, false)}>Añadir apunte</li>");
            // bloque de presupuestos: se oculta (con su raya) si el tipo del expediente no usa presupuestos (ver Expedientes.ts)
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<hr id='{idMenu}.hr-ppts' bloque-mf='presupuestos'>");
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<li id='{idMenu}.5' accion-menu='{eventosDeMf.Exp_CrearValoracion}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Gestor, false)}>Crear valoración</li>");
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<li id='{idMenu}.6' accion-menu='{eventosDeMf.Exp_CrearPresupuesto}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Gestor, false)}>Crear presupuesto</li>");
            DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<li id='{idMenu}.7' accion-menu='{eventosDeMf.Exp_VincularPresupuesto}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Gestor, false)}>Asociar presupuesto</li>");
            //DescriptorDeEdicion<ExpedienteDto>.IncluirMfIndividual(opciones, $"<li id='{idMenu}.3' accion-menu='{eventosDeMf.Interlocutores}' {AtributosHtml.Mf(enumCssOpcionMenu.DeElemento, enumModoDeAccesoDeDatos.Consultor, false)}>Gestionar interlocutores</li>");
        }

        private void DescriptorDeDatosJuridicos()
        {
            var datos = new AmpliacionDeEdicion(Editor, Ampliaciones.Expedientes.DatosJuridicos, "Datos Jurídicos", new Dimension(2, 2), ayuda: "Información de los datos jurídicos del expediente");
            datos.Dto = typeof(DatosJuridicosDto);
            datos.Controlador = nameof(DatosJuridicosController);
            Editor.Ampliaciones.Add(datos);
        }

        private void DescriptorDeSpanDePpts()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-ppts", "Presupuestos", true, "Presupuestos del expediente");
            Editor.Expanes.Insert(0, expansor);
            var columnas = new DescriptorDeColumnas("presupuestos");
            columnas.Add(titulo: "Presupuesto", propiedad: nameof(PresupuestoDto.Expresion), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(PresupuestoDto.Tipo), propiedad: nameof(PresupuestoDto.Tipo), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(PresupuestoDto.Estado), propiedad: nameof(PresupuestoDto.Estado), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: "Total sin iva", propiedad: nameof(PresupuestoDto.TotalSinIva), alineacion: enumAliniacion.derecha, mostrar: true, formato: enumFormato.Moneda);
            columnas.Add(titulo: "Facturado", propiedad: nameof(PresupuestoDto.Facturado), alineacion: enumAliniacion.derecha, mostrar: true, formato: enumFormato.Moneda);
            columnas.Add(titulo: nameof(PresupuestoDto.Id), propiedad: nameof(PresupuestoDto.Id), alineacion: enumAliniacion.derecha, mostrar: false);
            var parametros = new Dictionary<string, object> {
               { nameof(GridDeRelacion.Controlador), typeof(PresupuestosController) },
               { nameof(GridDeRelacion.AccionDeConsulta), nameof(PresupuestosController.epLeerElementos)},
               { nameof(GridDeRelacion.PropiedadRestrictora), nameof(PresupuestoDto.idExpediente) },
               { nameof(GridDeRelacion.PaginaDondeNavegarAlEditar) , $"{nameof(PresupuestosController)}/{nameof(PresupuestosController.CrudPresupuestos)}?id={nameof(PresupuestoDto.Id)}"},
               { nameof(GridDeRelacion.OcultarSiVacio), true}
            };

            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = true;
            gridDeRelacion.PermitirEditar = false;


            var accion = new AccionDeGetionarDatosDependientes(
                    urlDelCrud: $@"/{nameof(PresupuestosController)}/{nameof(PresupuestosController.CrudPresupuestos)}?origen=dependencia"
                  , datosDependientes: nameof(PresupuestoDto)
                  , nombreDelMnt: DescriptorDeMantenimiento<PresupuestoDto>.NombreMnt
                  , propiedadQueRestringe: nameof(ExpedienteDto.Id)
                  , propiedadRestrictora: nameof(PresupuestoDto.idExpediente)
                  , "Crear o gestionar presupuestos");

            expansor.DescriptorParaVincular(Editor.Crud.Contexto, NegociosDeSe.IdNegocio(enumNegocio.Presupuesto), typeof(SelectorDePptDto), nameof(PresupuestosController), "Asociar presupuesto");
            expansor.DescriptorDeNavegadorRefParaCrear("Crear presupuesto", accion, enumParaQueNavegar.crear);
            //expansor.DescriptorDeEditarRelaciones(Editor.Crud.Contexto, typeof(PresupuestoDto), typeof(PresupuestosController), "Editar presupuesto", false);

            var modal = expansor.DescriptorDeCrearDetalles(Contexto, typeof(ValoracionDto), nameof(ExpedientesController), "Añadir valoración"
                , permisosNecesarios: enumModoDeAccesoDeDatos.Gestor
                , accionControlador: nameof(ExpedientesController.epCrearValoracion));
            modal.AccionTrasAbrirModal = $"javascript:{enumNameSpaceTs.Administracion}.{enumFunctionTs.Exp_TrasAbrirModalDeCrearValoracion}('{modal.IdHtml}')";
        }

        private void DescriptorDeSpanDeContratos(enumClaseDeContrato claseContrato)
        {
            var crud = claseContrato == enumClaseDeContrato.Compra ? nameof(ContratosController.CrudContratosDeCompras) : nameof(ContratosController.CrudContratosDeVenta);
            var postId = claseContrato == enumClaseDeContrato.Compra ? "contratosCompra" : "contratosVenta";
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-{postId}", $"Contratos de {(claseContrato == enumClaseDeContrato.Compra ? "compra" : "venta")}", true, "Contratos de la solicitud de contratos");
            Editor.Expanes.Insert(0, expansor);
            var columnas = new DescriptorDeColumnas(postId);
            columnas.Add(titulo: "Contrato", propiedad: nameof(ContratoDto.Expresion), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(ContratoDto.Tipo), propiedad: nameof(ContratoDto.Tipo), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(ContratoDto.Estado), propiedad: nameof(ContratoDto.Estado), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(ContratoDto.Importe), propiedad: nameof(ContratoDto.Importe), alineacion: enumAliniacion.derecha, mostrar: true, formato: enumFormato.Moneda);
            columnas.Add(titulo: nameof(ContratoDto.Id), propiedad: nameof(ContratoDto.Id), alineacion: enumAliniacion.derecha, mostrar: false);
            var parametros = new Dictionary<string, object> {
               { nameof(GridDeRelacion.Controlador), typeof(ContratosController) },
               { nameof(GridDeRelacion.AccionDeConsulta), nameof(ContratosController.epLeerElementos)},
               { nameof(GridDeRelacion.PropiedadRestrictora), nameof(ContratoDto.IdExpediente) },
               { nameof(GridDeRelacion.RestrictorFijo), nameof(ContratoDto.ClaseDeContrato) + "=" + claseContrato},
               { nameof(GridDeRelacion.PaginaDondeNavegarAlEditar) , $"{nameof(ContratosController)}/{crud}?id={nameof(ContratoDto.Id)}"},
               { nameof(GridDeRelacion.OcultarSiVacio), true}
            };

            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = false;
            var accion = new AccionDeGetionarDatosDependientes(
                    urlDelCrud: $@"/{nameof(ContratosController)}/{crud}?origen=dependencia"
                  , datosDependientes: nameof(ContratoDto)
                  , nombreDelMnt: DescriptorDeMantenimiento<ContratoDto>.NombreMnt
                  , propiedadQueRestringe: nameof(ExpedienteDto.Id)
                  , propiedadRestrictora: nameof(ContratoDto.IdExpediente)
                  , "Crear o gestionar Contratos");

            expansor.DescriptorDeNavegadorRefParaCrear("Crear Contrato", accion, enumParaQueNavegar.crear);
            expansor.DescriptorDeEditarRelaciones(Editor.Crud.Contexto, typeof(ContratoDto), typeof(ContratosController), "Editar Contrato", false);
            expansor.PostFijoNombreIdDeLaTabla = "-" + claseContrato.ToString().ToLower();

            //expansor.DescriptorParaVincular(Editor.Crud.Contexto, NegociosDeSe.IdNegocio(enumNegocio.Contrato), typeof(SelectorDePptDto), nameof(ContratosController), "Adjuntar un Contrato");
        }

        private void DescriptorDeSpanDeRegistroEs()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-registrosEs", "RegistrosEs", true, "Registros de ES del expediente");
            Editor.Expanes.Insert(1, expansor);

            //Definimos el grid de detalles del cuerpo
            var columnas = new DescriptorDeColumnas("registrosEs");
            columnas.Add(titulo: "Registro", propiedad: nameof(RegistroEsDto.Expresion), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: "Estado", propiedad: nameof(RegistroEsDto.Estado), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: "Id", propiedad: nameof(RegistroEsDtm.Id), alineacion: enumAliniacion.derecha, mostrar: false);
            var parametros = new Dictionary<string, object> {
                   { nameof(GridDeRelacion.Controlador), typeof(RegistrosEsController) }
                 , { nameof(GridDeRelacion.AccionDeConsulta), nameof(BaseController<ExpedienteDto>.epLeerVinculosCon)}
                 , { nameof(GridDeRelacion.PropiedadRestrictora), nameof(VinculoDtm.idElemento1) }
                 , { nameof(ltrParametrosEp.idVinculado) , NegociosDeSe.IdNegocio(enumNegocio.Registro) }
                 , { nameof(GridDeRelacion.PaginaDondeNavegarAlEditar) , $"{nameof(RegistrosEsController)}/{nameof(RegistrosEsController.CrudRegistrosEs)}"}
                 , { nameof(GridDeRelacion.OcultarSiVacio), true}
                };
            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = true;

            expansor.DescriptorParaVincular(Editor.Crud.Contexto, NegociosDeSe.IdNegocio(enumNegocio.Registro), typeof(SelectorDeRegistroEsDto), nameof(RegistrosEsController), "Asociar registro de E/S");
        }

        private void DescriptorDeSpanDeFacturasRec()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-facturasrec", "Facturas Recibidas", true, "Facturas recibidas del expediente");
            Editor.Expanes.Insert(2, expansor);
            var columnas = new DescriptorDeColumnas("facturasrec");
            columnas.Add(titulo: "Factura", propiedad: nameof(FacturaRecDto.Expresion), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(FacturaRecDto.Proveedor), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(FacturaRecDto.Numero), alineacion: enumAliniacion.derecha, mostrar: true);
            columnas.Add(titulo: nameof(FacturaRecDto.Tipo), propiedad: nameof(FacturaRecDto.Tipo), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(FacturaRecDto.Estado), propiedad: nameof(FacturaRecDto.Estado), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: "B.I", propiedad: nameof(FacturaRecDto.BaseImponible), alineacion: enumAliniacion.derecha, mostrar: true, formato: enumFormato.Moneda);
            columnas.Add(titulo: "Total", propiedad: nameof(FacturaRecDto.TotalDelPago), alineacion: enumAliniacion.derecha, mostrar: true, formato: enumFormato.Moneda);
            columnas.Add(titulo: "Pagado", propiedad: nameof(FacturaRecDto.TotalPagado), alineacion: enumAliniacion.derecha, mostrar: true, formato: enumFormato.Moneda);
            columnas.Add(titulo: nameof(FacturaRecDto.Id), propiedad: nameof(FacturaRecDto.Id), alineacion: enumAliniacion.derecha, mostrar: false);
            var parametros = new Dictionary<string, object> {
               { nameof(GridDeRelacion.Controlador), typeof(FacturasRecController) },
               { nameof(GridDeRelacion.AccionDeConsulta), nameof(FacturasRecController.epLeerElementos)},
               { nameof(GridDeRelacion.PropiedadRestrictora), nameof(FacturaRecDto.IdExpediente) },
               { nameof(GridDeRelacion.PaginaDondeNavegarAlEditar) , $"{nameof(FacturasRecController)}/{nameof(FacturasRecController.CrudFacturasRec)}?id={nameof(FacturaRecDto.Id)}"},
               { nameof(GridDeRelacion.OcultarSiVacio), true}
            };

            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = true;
            gridDeRelacion.PermitirEditar = false;

            var accion = new AccionDeGetionarDatosDependientes(
                    urlDelCrud: $@"/{nameof(FacturasRecController)}/{nameof(FacturasRecController.CrudFacturasRec)}?origen=dependencia"
                  , datosDependientes: nameof(FacturaRecDto)
                  , nombreDelMnt: DescriptorDeMantenimiento<FacturaRecDto>.NombreMnt
                  , propiedadQueRestringe: nameof(ExpedienteDto.Id)
                  , propiedadRestrictora: nameof(FacturaRecDto.IdExpediente)
                  , "Crear o gestionar facturas");
            expansor.DescriptorParaVincular(Editor.Crud.Contexto, NegociosDeSe.IdNegocio(enumNegocio.FacturaRecibida), typeof(SelectorDeFarDto), nameof(FacturasRecController), "Asociar factura");
            expansor.DescriptorDeNavegadorRefParaCrear("Crear factura", accion, enumParaQueNavegar.crear);
        }

        private void DescriptorDeSpanDeFacturasEmt()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-facturaemt", "Facturas Emitidas", true, "Facturas emitidas del expediente");
            Editor.Expanes.Insert(3, expansor);
            var columnas = new DescriptorDeColumnas("facturasemt");
            columnas.Add(titulo: "Factura", propiedad: nameof(FacturaEmtDto.Expresion), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(FacturaEmtDto.Cliente), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: "Número", propiedad: nameof(FacturaEmtDto.NumeroFactura), alineacion: enumAliniacion.derecha, mostrar: true);
            columnas.Add(titulo: nameof(FacturaEmtDto.Tipo), propiedad: nameof(FacturaEmtDto.Tipo), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: nameof(FacturaEmtDto.Estado), propiedad: nameof(FacturaEmtDto.Estado), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: "B.I", propiedad: nameof(FacturaEmtDto.TotalSinIva), alineacion: enumAliniacion.derecha, mostrar: true, formato: enumFormato.Moneda);
            columnas.Add(titulo: "Cobrado", propiedad: nameof(FacturaEmtDto.Cobrado), alineacion: enumAliniacion.derecha, mostrar: true, formato: enumFormato.Moneda);
            columnas.Add(titulo: nameof(FacturaEmtDto.Id), propiedad: nameof(FacturaEmtDto.Id), alineacion: enumAliniacion.derecha, mostrar: false);
            var parametros = new Dictionary<string, object> {
               { nameof(GridDeRelacion.Controlador), typeof(FacturasEmtController) },
               { nameof(GridDeRelacion.AccionDeConsulta), nameof(FacturasEmtController.epLeerElementos)},
               { nameof(GridDeRelacion.PropiedadRestrictora), nameof(ltrDeUnaFacturaEmt.IdExpediente) },
               { nameof(GridDeRelacion.PaginaDondeNavegarAlEditar) , $"{nameof(FacturasEmtController)}/{nameof(FacturasEmtController.CrudFacturasEmt)}?id={nameof(FacturaEmtDto.Id)}"},
               { nameof(GridDeRelacion.OcultarSiVacio), true}
            };

            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = false;
            gridDeRelacion.PermitirEditar = false;

        }

        // Entregas de las líneas de los pedidos recepcionadas en la obra del expediente; lo no devuelto suma en sus gastos
        // (ver ExtensorDeExpedientes.Recepcionado). Se consultan: desde cada una se navega a la edición de su pedido
        private void DescriptorDeSpanDeRecepcionesDePedido()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-recepcionesdepedido", "Recepciones de pedido", true, "Líneas de pedido recepcionadas en la obra del expediente");
            Editor.Expanes.Insert(5, expansor);

            var columnas = new DescriptorDeColumnas("recepcionesDePedido");
            columnas.Add(titulo: "Pedido", propiedad: nameof(EntregaDeUnPedidoDto.Pedido), alineacion: enumAliniacion.izquierda, mostrar: true);
            columnas.Add(titulo: "Recibido el", propiedad: nameof(EntregaDeUnPedidoDto.RecepcionadaEl), formato: enumFormato.Fecha, tamano: 120);
            columnas.Add(titulo: nameof(EntregaDeUnPedidoDto.Concepto));
            columnas.Add(titulo: "Cantidad", propiedad: nameof(EntregaDeUnPedidoDto.Cantidad), formato: enumFormato.Numero_6, tamano: 120);
            columnas.Add(titulo: "Devuelto", propiedad: nameof(EntregaDeUnPedidoDto.CantidadDevuelta), formato: enumFormato.Numero_6, tamano: 120);
            columnas.Add(titulo: "Precio", propiedad: nameof(EntregaDeUnPedidoDto.Precio), formato: enumFormato.Moneda, tamano: 120);
            columnas.Add(titulo: "Dto.", propiedad: nameof(EntregaDeUnPedidoDto.Descuento), formato: enumFormato.Porcentaje, tamano: 100);
            columnas.Add(titulo: "Importe", propiedad: nameof(EntregaDeUnPedidoDto.Importe), formato: enumFormato.Moneda, tamano: 150);
            columnas.Add(titulo: "IdExpediente", propiedad: nameof(EntregaDeUnPedidoDto.IdExpediente), mostrar: false);
            columnas.Add(titulo: "IdElemento", propiedad: nameof(EntregaDeUnPedidoDto.IdElemento), mostrar: false);
            columnas.Add(titulo: nameof(EntregaDeUnPedidoDto.Id), propiedad: nameof(EntregaDeUnPedidoDto.Id), mostrar: false);

            var parametros = new Dictionary<string, object> {
               { nameof(GridDeRelacion.Controlador), typeof(EntregasDeUnPedidoController) },
               { nameof(GridDeRelacion.AccionDeConsulta), nameof(EntregasDeUnPedidoController.epLeerElementos)},
               { nameof(GridDeRelacion.PropiedadRestrictora), nameof(EntregaDeUnPedidoDto.IdExpediente) },
               { nameof(GridDeRelacion.OrdenarPor), $"{nameof(EntregaDeUnPedidoDto.RecepcionadaEl)}:{enumModoOrdenacion.descendente.Render()}" },
               // la entrega es de una línea del pedido (IdElemento): se edita el pedido
               { nameof(GridDeRelacion.PaginaDondeNavegarAlEditar) , $"{nameof(PedidosController)}/{nameof(PedidosController.CrudPedidos)}?id={nameof(EntregaDeUnPedidoDto.IdElemento)}"},
               { nameof(GridDeRelacion.OcultarSiVacio), true}
            };

            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = false;
        }

        // Entregas de almacén: las líneas de las salidas de obra servidas en la obra del expediente; lo no devuelto suma en sus gastos (ver
        // ExtensorDeSalidasDeObra.EntregadoDesdeAlmacenes). Se consultan: desde cada una se navega a la edición de su salida de obra
        private void DescriptorDeSpanDeEntregasDeAlmacen()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-entregasdealmacen", "Entregas de almacén", true, "Material servido desde los almacenes a la obra del expediente");
            Editor.Expanes.Insert(6, expansor);

            var columnas = new DescriptorDeColumnas("entregasDeAlmacen");
            columnas.Add(titulo: "Salida de obra", propiedad: nameof(LineaDeUnaSalidaDeObraDto.SalidaDeObra), tamano: 150);
            columnas.Add(titulo: "Almacén", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Almacen));
            columnas.Add(titulo: "Salida el", propiedad: nameof(LineaDeUnaSalidaDeObraDto.ServidaEl), formato: enumFormato.Fecha, tamano: 120);
            columnas.Add(titulo: "Material", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Unitario));
            columnas.Add(titulo: "Servido", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Cantidad), formato: enumFormato.Numero_6, tamano: 120);
            columnas.Add(titulo: "Devuelto", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Devuelto), formato: enumFormato.Numero_6, tamano: 120);
            columnas.Add(titulo: "En obra", propiedad: nameof(LineaDeUnaSalidaDeObraDto.EnObra), formato: enumFormato.Numero_6, tamano: 120);
            columnas.Add(titulo: "Precio", propiedad: nameof(LineaDeUnaSalidaDeObraDto.Precio), formato: enumFormato.Moneda, tamano: 120);
            // lo que queda en la obra (servido menos devuelto), lo que suma en los gastos del expediente
            columnas.Add(titulo: "Importe en obra", propiedad: nameof(LineaDeUnaSalidaDeObraDto.ImporteEnObra), formato: enumFormato.Moneda, tamano: 150);
            columnas.Add(titulo: "IdExpediente", propiedad: nameof(LineaDeUnaSalidaDeObraDto.IdExpediente), mostrar: false);
            columnas.Add(titulo: "IdElemento", propiedad: nameof(LineaDeUnaSalidaDeObraDto.IdElemento), mostrar: false);
            columnas.Add(titulo: nameof(LineaDeUnaSalidaDeObraDto.Id), propiedad: nameof(LineaDeUnaSalidaDeObraDto.Id), mostrar: false);

            var parametros = new Dictionary<string, object> {
               { nameof(GridDeRelacion.Controlador), typeof(LineasDeUnaSalidaDeObraController) },
               { nameof(GridDeRelacion.AccionDeConsulta), nameof(LineasDeUnaSalidaDeObraController.epLeerElementos)},
               { nameof(GridDeRelacion.PropiedadRestrictora), nameof(LineaDeUnaSalidaDeObraDto.IdExpediente) },
               { nameof(GridDeRelacion.OrdenarPor), $"{nameof(LineaDeUnaSalidaDeObraDto.ServidaEl)}:{enumModoOrdenacion.descendente.Render()}" },
               // la línea es de una salida de obra (IdElemento): se edita la salida
               { nameof(GridDeRelacion.PaginaDondeNavegarAlEditar) , $"{nameof(SalidasDeObraController)}/{nameof(SalidasDeObraController.CrudSalidasDeObra)}?id={nameof(LineaDeUnaSalidaDeObraDto.IdElemento)}"},
               { nameof(GridDeRelacion.OcultarSiVacio), true}
            };

            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = false;
        }

        // Devoluciones al almacén: las líneas de las devoluciones de obra recibidas desde la obra del expediente; su importe se descuenta de
        // sus gastos (ver ExtensorDeDevolucionesDeObra.DevueltoDesdeLaObra). Se consultan: desde cada una se navega a la edición de su
        // devolución de obra
        private void DescriptorDeSpanDeDevolucionesAlAlmacen()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-devolucionesalalmacen", "Devoluciones al almacén", true, "Material devuelto desde la obra del expediente a los almacenes");
            Editor.Expanes.Insert(7, expansor);

            var columnas = new DescriptorDeColumnas("devolucionesAlAlmacen");
            columnas.Add(titulo: "Devolución de obra", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.DevolucionDeObra), tamano: 150);
            columnas.Add(titulo: "Almacén", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Almacen));
            columnas.Add(titulo: "Recibida el", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.RecibidaEl), formato: enumFormato.Fecha, tamano: 120);
            columnas.Add(titulo: "Material", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Unitario));
            columnas.Add(titulo: "Cantidad", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Cantidad), formato: enumFormato.Numero_6, tamano: 120);
            columnas.Add(titulo: "Precio", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Precio), formato: enumFormato.Moneda, tamano: 120);
            columnas.Add(titulo: "Importe", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Importe), formato: enumFormato.Moneda, tamano: 150);
            columnas.Add(titulo: "IdExpediente", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.IdExpediente), mostrar: false);
            columnas.Add(titulo: "IdElemento", propiedad: nameof(LineaDeUnaDevolucionDeObraDto.IdElemento), mostrar: false);
            columnas.Add(titulo: nameof(LineaDeUnaDevolucionDeObraDto.Id), propiedad: nameof(LineaDeUnaDevolucionDeObraDto.Id), mostrar: false);

            var parametros = new Dictionary<string, object> {
               { nameof(GridDeRelacion.Controlador), typeof(LineasDeUnaDevolucionDeObraController) },
               { nameof(GridDeRelacion.AccionDeConsulta), nameof(LineasDeUnaDevolucionDeObraController.epLeerElementos)},
               { nameof(GridDeRelacion.PropiedadRestrictora), nameof(LineaDeUnaDevolucionDeObraDto.IdExpediente) },
               { nameof(GridDeRelacion.OrdenarPor), $"{nameof(LineaDeUnaDevolucionDeObraDto.RecibidaEl)}:{enumModoOrdenacion.descendente.Render()}" },
               // la línea es de una devolución de obra (IdElemento): se edita la devolución
               { nameof(GridDeRelacion.PaginaDondeNavegarAlEditar) , $"{nameof(DevolucionesDeObraController)}/{nameof(DevolucionesDeObraController.CrudDevolucionesDeObra)}?id={nameof(LineaDeUnaDevolucionDeObraDto.IdElemento)}"},
               { nameof(GridDeRelacion.OcultarSiVacio), true}
            };

            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = false;
        }

        private DescriptorDeExpansor DescriptorDeApuntes()
        {
            var expansor = new DescriptorDeExpansor(Editor, $"{Editor.Id}-apuntes", "Apuntes de gastos e ingresos", true, "apuntes económicos");
            Editor.Expanes.Insert(4, expansor);

            var columnas = new DescriptorDeColumnas("apuntes");
            columnas.Add(titulo: nameof(ApunteDeExpedienteDto.Orden), alineacion: enumAliniacion.derecha, tamano: 100);
            columnas.Add(titulo: nameof(ApunteDeExpedienteDto.Clase), tamano: 100);
            columnas.Add(titulo: nameof(ApunteDeExpedienteDto.Naturaleza));
            columnas.Add(titulo: nameof(ApunteDeExpedienteDto.Concepto));
            columnas.Add(titulo: nameof(ApunteDeExpedienteDto.Valor), alineacion: enumAliniacion.derecha, tamano: 150, formato: enumFormato.Moneda);
            columnas.Add(titulo: nameof(ApunteDeExpedienteDto.IdElemento), mostrar: false);
            columnas.Add(titulo: nameof(ApunteDeExpedienteDto.Id), mostrar: false);

            var orden = $"{nameof(ApunteDeExpedienteDto.Orden)}:{enumModoOrdenacion.ascendente.Render()}";


            var parametros = new Dictionary<string, object> {
                   { nameof(GridDeRelacion.Controlador), typeof(ApuntesDeExpedienteController) }
                 , { nameof(GridDeRelacion.AccionDeConsulta), nameof(ApuntesDeExpedienteController.epLeerElementos)}
                 , { nameof(GridDeRelacion.PropiedadRestrictora), nameof(ApunteDeExpedienteDto.IdElemento) }
                 , { nameof(GridDeRelacion.OrdenarPor), orden }
                 , { nameof(GridDeRelacion.OcultarSiVacio), true}
                };
            var gridDeRelacion = new GridDeRelacion(expansor, columnas, parametros);
            gridDeRelacion.PermitirBorrar = true;

            var modalDeCreacion = expansor.DescriptorDeCrearRelaciones(Editor.Crud.Contexto, typeof(ApunteDeExpedienteDto), typeof(ApuntesDeExpedienteController), nameof(ApunteDeExpedienteDto.IdElemento), "Añadir apunte");
            modalDeCreacion.AccionTrasAbrirModal = $"javascript: {enumNameSpaceTs.Administracion}.{enumFunctionTs.Exp_InicializarModalParaCrearApuntes}()";

            var modalDeEdicion = expansor.DescriptorDeEditarRelaciones(Editor.Crud.Contexto, typeof(ApunteDeExpedienteDto), typeof(ApuntesDeExpedienteController), "Editar apunte", soloConsulta: false);
            modalDeEdicion.AccionTrasAbrirModal = $"javascript: {enumNameSpaceTs.Administracion}.{enumFunctionTs.Exp_InicializarModalParaEditarApuntes}();";

            return expansor;
        }


        public override string RenderControl()
        {
            if (!_renderCache.IsNullOrEmpty())
                return _renderCache;

            var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{Modo}-{GetType().FullName}";
            var clase =  _clase != null ? _clase.ToString() : ltrDeUnExpediente.ExpedieteNoJuridico;
            indice = $"{indice}-{clase}";

            if (ServicioDeCaches.Obtener(CacheDe.RenderCrud).ContainsKey(indice))
                return (string)ServicioDeCaches.Obtener(CacheDe.RenderCrud)[indice];

            var render = base.RenderControl();
            render = render +
                   $@"<script src=¨../../js/{enumNameSpaceTs.Negocio}/TiposDeElemento.js?v={System.DateTime.Now.Ticks}¨></script>
                      <script src=¨../../js/{enumNameSpaceTs.Venta}/ApiDeTipoDePpt.js?v={System.DateTime.Now.Ticks}¨></script>
                      <script src=¨../../js/{RutaBase}/ApiDeAdministracion.js?v={System.DateTime.Now.Ticks}¨></script>
                      <script src=¨../../js/{RutaBase}/Expedientes.js?v={System.DateTime.Now.Ticks}¨></script>
                      <script>
                         try {{      
                           {RutaBase}.CrearCrudDeExpedientes('{Mnt.IdHtml}', '{Creador.IdHtml}', '{Editor.IdHtml}', '{Borrado.IdHtml}', '{_clase}') 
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
