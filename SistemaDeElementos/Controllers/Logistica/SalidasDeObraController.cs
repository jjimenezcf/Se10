using ServicioDeDatos;
using Gestor.Errores;
using Microsoft.AspNetCore.Mvc;
using MVCSistemaDeElementos.Descriptores;
using System;
using System.Collections.Generic;
using Utilidades;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.Logistica;
using ModeloDeDto.Logistica;
using GestoresDeNegocio.Logistica;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Inicializador.Logistica;
using GestoresDeNegocio.SistemaDocumental;
using ModeloDeDto.SistemaDocumental;

namespace MVCSistemaDeElementos.Controllers
{
    public class SalidasDeObraController : EntidadController<ContextoSe, SalidaDeObraDtm, SalidaDeObraDto>
    {
        public SalidasDeObraController(GestorDeSalidasDeObra gestorDeSalidasDeObra, GestorDeErrores gestorDeErrores)
         : base
         (
           gestorDeSalidasDeObra,
           gestorDeErrores
         )
        {
        }

        // "Imprimir seleccionado": si no hay más plantillas que la estándar se imprime directamente el documento de cada salida seleccionada;
        // si las hay, se abre la modal para elegir y al aceptar se llama a Imprimir (como en VentasController)
        protected override dynamic ProcesarOpcionMf(enumNegocio negocio, string opcion, Dictionary<string, object> parametros)
        {
            switch (opcion)
            {
                case eventosDeMf.Dso_ModalDeImprimir:
                    var ids = (List<int>)parametros[ltrParametrosEp.ids];
                    var plantillas = new ServicioDePlantillas(Contexto, enumNegocio.SalidaObra, ids).Plantillas();
                    if (!plantillas.Abrir)
                        ImprimirSalidas(ids);
                    return plantillas;
            }
            return base.ProcesarOpcionMf(negocio, opcion, parametros);
        }

        protected override bool Imprimir(int idNegocio, Dictionary<string, object> parametros)
        {
            if (base.Imprimir(idNegocio, parametros))
                return true;

            var plantilla = parametros.LeerValor<string>(ltrParametrosEp.Plantilla);
            if (plantilla != EstandarPlt.Estandard)
                return false;

            ImprimirSalidas(new List<int> { (int)parametros.LeerValor<long>(ltrParametrosEp.idElemento) });
            return true;
        }

        private void ImprimirSalidas(List<int> ids)
        {
            foreach (var id in ids)
                GestorDeSalidasDeObra.ImprimirSalida(Contexto, Contexto.SeleccionarPorId<SalidaDeObraDtm>(id));
        }

        public IActionResult CrudSalidasDeObra()
        {
            ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Contexto.Mapeador, HttpContext);

            var modo = ModoDescriptor.Mantenimiento;
            var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{modo}-{typeof(DescriptorDeSalidasDeObra).FullName}";
            var cache = ServicioDeCaches.Obtener(CacheDe.RenderCrud);
            try
            {
                if (cache.ContainsKey(indice))
                {
                    ViewBag.DatosDeConexion = DatosDeConexion;
                    var destino = $"../{enumNameSpaceTs.Logistica}/{nameof(CrudSalidasDeObra)}";
                    return base.View(destino, new DescriptorDeSalidasDeObra(Contexto, (string)cache[indice]));
                }
                else
                {
                    var descriptor = DescriptorDeCrud<SalidaDeObraDto>.CrearDescriptor(Contexto, modo, () => new DescriptorDeSalidasDeObra(Contexto, modo));
                    return ViewCrud(descriptor);
                }
            }
            catch (Exception e)
            {
                return RenderizarErrorDe(indice, e);
            }
        }

        //------------------------------------------------------------------------------------------------------------- acciones

        // Lee la salida de la que se ejecuta la acción (la de la línea o el sobrante si se indican), exige permiso de gestor y valida la versión
        // leída en pantalla (RowVersion, la añade el cliente al llamar desde la edición)
        private SalidaDeObraDtm LeerSalidaParaGestionar(Dictionary<string, object> parametros, int idSalida, string accion)
        {
            if (idSalida == 0)
                GestorDeErrores.Emitir($"Ha de indicar la {enumNegocio.SalidaObra.Singular(true)}");
            if (!ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.SalidaObra, idSalida).HayPermisosDe(enumModoDeAccesoDeDatos.Gestor))
                GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene permiso de gestor sobre la {enumNegocio.SalidaObra.Singular(true)}, no puede {accion}");

            var salida = Contexto.SeleccionarPorId<SalidaDeObraDtm>(idSalida, usarLaCache: false);
            var rowVersion = parametros.LeerValor<string>(nameof(SalidaDeObraDtm.RowVersion), null);
            if (!rowVersion.IsNullOrEmpty())
                salida.ValidarRowId(Contexto, rowVersion, releer: false);
            return salida;
        }

        private int IdSalidaDeLaLinea(int idLinea)
        {
            if (idLinea == 0)
                GestorDeErrores.Emitir("Ha de indicar la línea");
            return Contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(idLinea).IdElemento;
        }

        private JsonResult EjecutarAccion(string parametrosJson, string nombre, string error, Func<Dictionary<string, object>, (object datos, string consola)> accion)
        {
            var r = new Resultado();
            Contexto.IniciarTraza(GetType().Name + "_" + nombre);
            var tran = Contexto.IniciarTransaccion();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);
                var parametros = parametrosJson.ToDiccionarioDeParametros();
                var (datos, consola) = accion(parametros);
                r.Datos = datos;
                r.Consola = consola;
                r.Estado = enumEstadoPeticion.Ok;
                Contexto.Commit(tran);
            }
            catch (Exception e)
            {
                Contexto.Rollback(tran);
                ApiController.PrepararError(e, r, error);
            }
            finally
            {
                Contexto.CerrarTraza();
            }
            return new JsonResult(r);
        }

        // Opción "Servir" del menú de edición: sirve todo lo pendiente y cierra la salida (ver ExtensorDeSalidasDeObra.ServirTodo)
        public JsonResult epServir(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epServir), "Error al servir la salida de obra.", parametros =>
        {
            var idSalida = (int)parametros.LeerValor<long>(ltrParametrosEp.idElemento, 0);
            var salida = LeerSalidaParaGestionar(parametros, idSalida, "servirla");
            salida = ExtensorDeSalidasDeObra.ServirTodo(Contexto, salida);
            return (salida.Id, $"Se ha servido y cerrado la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}'");
        });

        // Check "Servir" de una línea: sale toda la línea a la fecha de servicio (ver ExtensorDeSalidasDeObra.ServirLinea)
        public JsonResult epServirLinea(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epServirLinea), "Error al servir la línea.", parametros =>
        {
            var idLinea = (int)parametros.LeerValor<long>(nameof(ServicioParcialDto.IdLinea), 0);
            LeerSalidaParaGestionar(parametros, IdSalidaDeLaLinea(idLinea), "servir la línea");
            var salida = ExtensorDeSalidasDeObra.ServirLinea(Contexto, idLinea, fecha: null, cantidad: null);
            return (salida.Id, "Se ha servido la línea");
        });

        // Datos para la modal de entrega parcial: almacén, expediente, fecha propuesta, stock a esa fecha y cantidad que se puede servir
        public JsonResult epDatosServicioParcial(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epDatosServicioParcial), "Error al leer el stock disponible.", parametros =>
        {
            var idLinea = (int)parametros.LeerValor<long>(nameof(ServicioParcialDto.IdLinea), 0);
            var linea = Contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(idLinea);
            var salida = Contexto.SeleccionarPorId<SalidaDeObraDtm>(IdSalidaDeLaLinea(idLinea));
            if (ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.SalidaObra, salida.Id) == enumModoDeAccesoDeDatos.SinPermiso)
                GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene acceso a la {enumNegocio.SalidaObra.Singular(true)}");

            var fecha = (parametros.LeerValor<DateTime?>(nameof(ServicioParcialDto.Fecha), null) ?? linea.FechaDeServicio(Contexto, salida)).Date;
            var stock = salida.StockA(Contexto, linea.IdUnitario, fecha);
            var datos = new ServicioParcialDto
            {
                IdLinea = linea.Id,
                IdAlmacen = salida.IdAlmacen,
                Almacen = salida.Almacen(Contexto).Expresion,
                IdExpediente = salida.IdExpediente,
                Expediente = salida.Expediente(Contexto).Expresion,
                IdUnitario = linea.IdUnitario,
                Unitario = linea.Unitario(Contexto).Expresion,
                Fecha = fecha,
                Stock = stock,
                Cantidad = Math.Max(0, Math.Min(stock, linea.Cantidad))
            };
            return (datos, null);
        });

        // Stock y precio de salida de un material en el almacén de la salida a la fecha en que sale la línea (la de servida indicada o, si no
        // la hay, hoy): lo pide la modal de la línea al salir de la cantidad (ver ExtensorDeSalidasDeObra.StockYPrecioDeSalida y
        // Logistica.Dso_LeerStockYPrecio)
        public JsonResult epStockYPrecio(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epStockYPrecio), "Error al leer el stock y el precio del almacén.", parametros =>
        {
            var idSalida = (int)parametros.LeerValor<long>(nameof(LineaDeUnaSalidaDeObraDto.IdElemento), 0);
            var idUnitario = (int)parametros.LeerValor<long>(nameof(LineaDeUnaSalidaDeObraDto.IdUnitario), 0);
            var servidaEl = parametros.LeerValor<DateTime?>(nameof(LineaDeUnaSalidaDeObraDto.ServidaEl), null);
            var salida = Contexto.SeleccionarPorId<SalidaDeObraDtm>(idSalida);
            if (ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.SalidaObra, salida.Id) == enumModoDeAccesoDeDatos.SinPermiso)
                GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene acceso a la {enumNegocio.SalidaObra.Singular(true)}");
            var fecha = (servidaEl ?? salida.FechaDeServicioPrevista()).Date;
            var (stock, precio) = salida.StockYPrecioDeSalida(Contexto, idUnitario, fecha);
            return (new { Stock = stock, Precio = precio, Fecha = fecha }, null);
        });

        // Entrega parcial de una línea (modal ServicioParcialDto, ver ExtensorDeSalidasDeObra.ServirLinea)
        public JsonResult epServicioParcial(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epServicioParcial), "Error al servir parte de la línea.", parametros =>
        {
            var idLinea = (int)parametros.LeerValor<long>(nameof(ServicioParcialDto.IdLinea), 0);
            var fecha = parametros.LeerValor<DateTime?>(nameof(ServicioParcialDto.Fecha), null);
            var cantidad = parametros.LeerValor<decimal?>(nameof(ServicioParcialDto.Cantidad), null);
            if (fecha is null) GestorDeErrores.Emitir("Ha de indicar la fecha de salida");
            if (cantidad is null) GestorDeErrores.Emitir("Ha de indicar la cantidad servida");
            LeerSalidaParaGestionar(parametros, IdSalidaDeLaLinea(idLinea), "servir la línea");
            var salida = ExtensorDeSalidasDeObra.ServirLinea(Contexto, idLinea, fecha, cantidad);
            return (salida.Id, $"Se han servido {cantidad:0.####} de la línea");
        });

        // Anular la salida de una línea servida (ver ExtensorDeSalidasDeObra.AnularSalidaDeLinea)
        public JsonResult epAnularSalida(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epAnularSalida), "Error al anular la salida de la línea.", parametros =>
        {
            var idLinea = (int)parametros.LeerValor<long>(nameof(ServicioParcialDto.IdLinea), 0);
            LeerSalidaParaGestionar(parametros, IdSalidaDeLaLinea(idLinea), "anular la salida");
            var salida = ExtensorDeSalidasDeObra.AnularSalidaDeLinea(Contexto, idLinea);
            return (salida.Id, "Se ha anulado la salida de la línea, que vuelve a estar pendiente");
        });

        // Devolver sobrante de una línea servida (modal DevolverSobranteDto, ver ExtensorDeSalidasDeObra.DevolverSobrante)
        public JsonResult epDevolverSobrante(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epDevolverSobrante), "Error al devolver el sobrante.", parametros =>
        {
            var idLinea = (int)parametros.LeerValor<long>(nameof(DevolverSobranteDto.IdLinea), 0);
            var fecha = parametros.LeerValor<DateTime?>(nameof(DevolverSobranteDto.Fecha), null);
            var cantidad = parametros.LeerValor<decimal?>(nameof(DevolverSobranteDto.Cantidad), null);
            if (cantidad is null) GestorDeErrores.Emitir("Ha de indicar la cantidad devuelta");
            LeerSalidaParaGestionar(parametros, IdSalidaDeLaLinea(idLinea), "devolver sobrante");
            var sobrante = ExtensorDeSalidasDeObra.DevolverSobrante(Contexto, idLinea, fecha, (decimal)cantidad);
            return (sobrante.Id, $"Se han devuelto {cantidad:0.####} al almacén el {sobrante.DevueltoEl:dd/MM/yyyy}");
        });

        // Anular un sobrante (ver ExtensorDeSalidasDeObra.AnularSobrante)
        public JsonResult epAnularSobrante(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epAnularSobrante), "Error al anular el sobrante.", parametros =>
        {
            var idSobrante = (int)parametros.LeerValor<long>(nameof(SobranteDeObraDto.Id), 0);
            if (idSobrante == 0)
                GestorDeErrores.Emitir("Ha de indicar el sobrante");
            LeerSalidaParaGestionar(parametros, Contexto.SeleccionarPorId<SobranteDeObraDtm>(idSobrante).IdElemento, "anular el sobrante");
            var salida = ExtensorDeSalidasDeObra.AnularSobrante(Contexto, idSobrante);
            return (salida.Id, "Se ha anulado el sobrante y su entrada en el almacén");
        });

        // Salida a obra desde la consulta de inventario (modal CrearSalidaDeObraDto, ver Inventario.ts): crea la salida de obra con su línea,
        // la sirve (salida del almacén, su preasiento si procede y el barrido) y la cierra (ver ExtensorDeSalidasDeObra.CrearSalidaDeMaterial).
        // Devuelve la url de edición de la salida
        public JsonResult epCrearSalidaDeObra(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epCrearSalidaDeObra), "Error al crear la salida a obra.", parametros =>
        {
            var idAlmacen = (int)parametros.LeerValor<long>(nameof(CrearSalidaDeObraDto.IdAlmacen), 0);
            var idUnitario = (int)parametros.LeerValor<long>(nameof(CrearSalidaDeObraDto.IdUnitario), 0);
            var idExpediente = (int)parametros.LeerValor<long>(nameof(CrearSalidaDeObraDto.IdExpediente), 0);
            var fecha = parametros.LeerValor<DateTime?>(nameof(CrearSalidaDeObraDto.Fecha), null);
            var cantidad = parametros.LeerValor<decimal?>(nameof(CrearSalidaDeObraDto.Cantidad), null);
            if (fecha is null) GestorDeErrores.Emitir("Ha de indicar la fecha de salida");
            if (cantidad is null) GestorDeErrores.Emitir("Ha de indicar la cantidad de salida");

            var salida = ExtensorDeSalidasDeObra.CrearSalidaDeMaterial(Contexto, idAlmacen, idUnitario, idExpediente, (DateTime)fecha, (decimal)cantidad);
            return (new { salida.Id, Url = enumNegocio.SalidaObra.UrlDeEdicion(Contexto, salida.Id) },
                    $"Se ha creado, servido y cerrado la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}'");
        });

        public IActionResult MaestrosDeSalidasDeObra()
        {
            var r = new Resultado();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);

                if (!Contexto.SePuedeParametrizar())
                    GestorDeErrores.Emitir("Esta opción sólo se permite a parametrizadores");

                InzSalidasDeObra.ModeloDeSalidasDeObra(Contexto);
                ViewBag.Mensaje = "Maestros inicializados";
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                return RenderMensaje($"No se ha podido inicializar los maestros.{Environment.NewLine}{GestorDeErrores.Detalle(e)}");
            }
            finally
            {
                ServicioDeCaches.EliminarTodas();
            }
            return VistaDelPanelDeControl(Contexto);
        }
    }
}
