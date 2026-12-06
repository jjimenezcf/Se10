using System;
using System.Collections.Generic;
using System.Linq;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestoresDeNegocio.Negocio;
using GestoresDeNegocio.Seguridad;
using GestoresDeNegocio.Terceros;
using ModeloDeDto.Negocio;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Logistica;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.Terceros;
using Utilidades;

namespace TestLogistica
{
    // Quién puede mover el stock de un almacén (ver GestorDeMovimientosDeAlmacen.AntesDePersistir): ha de gestionar el almacén
    // (ExtensorDeAlmacenes.ValidarQueEsGestor) y, para el inventario inicial, ser almacenero (ExtensorDeCaracteristicas.ValidarQueEsAlmacenero).
    // Se crea un usuario sin permisos con un puesto en el CG del almacén de config.json; con el rol de administrador crea el juego de datos
    // (almacén, inventario inicial en recuento y su línea, y permiso de gestor de las regularizaciones del CG y del tipo del inventario) y, sin él, intenta dar de alta el movimiento de stock inicial de la línea:
    //  1. sin permisos sobre el almacén ni la característica: falla porque no gestiona el almacén
    //  2. con permiso de gestor sobre el almacén (ALMACEN.ELEMENTO (Gestor)): falla porque no es almacenero
    //  3. con la característica de almacenero (permiso directo de su puesto): da de alta el movimiento
    // Los permisos los da el usuario con el rol de administrador, que se le quita antes de cada intento
    public class PruebaDeAlmacenero
    {
        public const string Nombre = "Almacenero: sólo mueve el stock quien gestiona el almacén y tiene la característica de almacenero";

        private readonly ConfigDeLogistica _config;
        private ContextoSe _contexto;
        private Informe _informe;

        private UsuarioDtm _administrador;
        private UsuarioDtm _usuario;
        private PuestoDtm _puesto;
        private AlmacenDtm _almacen;
        private RegularizacionDtm _inventario;
        private LineasDeUnaRegularizacionDtm _linea;

        public PruebaDeAlmacenero(ConfigDeLogistica config)
        {
            _config = config;
        }

        public void Ejecutar(ContextoSe contexto, Informe informe)
        {
            _contexto = contexto;
            _informe = informe;
            _administrador = _contexto.SeleccionarPorId<UsuarioDtm>(_contexto.DatosDeConexion.IdUsuario, usarLaCache: false);

            var idPermisoAlmacenero = IdDelPermisoDeAlmacenero();
            if (idPermisoAlmacenero == 0)
                return;

            try
            {
                CrearElUsuario();
                ConectarComoElUsuario();
                CrearElAlmacen();
                CrearElInventarioInicial();
                DarPermisoDeGestorAlTipoDeInventario();

                _informe.Paso("Sin permisos sobre el almacén: dar de alta el stock inicial falla");
                ComoUsuario(() => EsperarError("dar de alta el movimiento de stock inicial", () => DarDeAltaElStockInicial(), "ha de ser gestor del almacén"));

                _informe.Paso("Con permiso de gestor sobre el almacén pero sin ser almacenero: dar de alta el stock inicial falla");
                GestorDePemisosDelElemento.OtorgarPermisoDe(_contexto, enumNegocio.Almacen, _almacen.Id, new[] { _usuario.Id }, enumModoDeAccesoDeDatos.Gestor);
                ComoUsuario(() =>
                {
                    _informe.Comprobar(ApiDePermisos.LeerModoDeAcceso(_contexto, enumNegocio.Almacen, _almacen).HayPermisosDe(enumModoDeAccesoDeDatos.Gestor),
                        "el usuario gestiona el almacén");
                    EsperarError("dar de alta el movimiento de stock inicial", () => DarDeAltaElStockInicial(), "característica de almacenero");
                });

                _informe.Paso("Con la característica de almacenero: da de alta el stock inicial");
                new PermisosDirectosDtm { IdPuesto = _puesto.Id, IdPermiso = idPermisoAlmacenero }.Insertar(_contexto);
                ComoUsuario(() =>
                {
                    _informe.Comprobar(_contexto.EsAlmacenero(), "el usuario es almacenero");
                    var movimiento = DarDeAltaElStockInicial();
                    var leido = _contexto.Set<MovimientoDeAlmacenDtm>().FirstOrDefault(m => m.Id == movimiento.Id);
                    _informe.Comprobar(leido is not null, "el movimiento de stock inicial está dado de alta");
                    _informe.Comprobar(leido?.Stock == _linea.Cantidad, $"stock {_linea.Cantidad:0.####}", $"es {leido?.Stock:0.####}");
                    _informe.Comprobar(leido?.IdUsuaCrea == _usuario.Id, $"lo ha creado el usuario '{_usuario.Login}'", $"lo ha creado el usuario {leido?.IdUsuaCrea}");
                });
            }
            finally
            {
                _contexto.AsignarUsuario(_administrador);
                ServicioDeCaches.EliminarTodas();
            }
        }

        //------------------------------------------------------------------------------------------------------------ preparación

        // El permiso lo crea Inicializar entorno (InzRolesFuncionales.DefinirCaracteristicas) o los maestros de salidas de obra
        private int IdDelPermisoDeAlmacenero()
        {
            _informe.Paso("Comprobar que existe el permiso de la característica de almacenero");
            var nombre = enumCaracteristica.Almacenero.NombreDelPermiso();
            var id = _contexto.Set<PermisoDtm>().Where(p => p.Nombre == nombre).Select(p => p.Id).FirstOrDefault();
            _informe.Comprobar(id > 0, $"existe el permiso '{nombre}'", "ejecute 'Inicializar entorno' o 'Maestros de salidas de obra' en la web");
            return id;
        }

        // Un usuario sin permisos con un puesto en el CG del almacén de config.json (aún sin roles ni permisos)
        private void CrearElUsuario()
        {
            var referencia = _contexto.SeleccionarPorId<AlmacenDtm>(_config.IdAlmacen, usarLaCache: false);
            var sello = DateTime.Now.ToString("yyyyMMddHHmmss");
            _informe.Paso($"Crear un usuario con un puesto en el centro gestor del almacén {_config.IdAlmacen}");

            _usuario = new UsuarioDtm
            {
                Login = $"prueba.almacenero.{sello}",
                Nombre = "Prueba",
                Apellido = $"Almacenero {sello}",
                eMail = $"prueba.almacenero.{sello}@example.test",
                EsAdministrador = false
            }.Insertar(_contexto, new Dictionary<string, object> { { nameof(ltrDeUnUsuario.PasswordPorDefecto), ltrDeUnUsuario.PasswordPorDefecto } });

            _puesto = new PuestoDtm { IdCg = referencia.IdCg, Nombre = $"Almacenero de prueba {sello}", Descripcion = "Puesto de la prueba del almacenero" }.Insertar(_contexto);
            new PuestosDeUnUsuarioDtm { IdUsuario = _usuario.Id, IdPuesto = _puesto.Id }.Insertar(_contexto);

            _usuario = _contexto.SeleccionarPorId<UsuarioDtm>(_usuario.Id, usarLaCache: false);
            _informe.Comprobar(!_usuario.EsAdministrador, $"el usuario '{_usuario.Login}' no es administrador");
        }

        // a partir de aquí el contexto es el del usuario; con el rol de administrador para crear el juego de datos
        private void ConectarComoElUsuario()
        {
            _informe.Paso("Conectar como el usuario, con el rol de administrador para crear el juego de datos");
            _contexto.AsignarUsuario(_usuario);
            _contexto.AsignarRolDeAdministrador();
            ServicioDeCaches.EliminarTodas();
            _informe.Comprobar(_contexto.DatosDeConexion.IdUsuario == _usuario.Id, $"conectado como '{_usuario.Login}'");
        }

        // un almacén nuevo, sin movimientos, en el CG, del tipo y con la cuenta de existencias del almacén de config.json
        private void CrearElAlmacen()
        {
            _informe.Paso("Crear un almacén");
            var referencia = _contexto.SeleccionarPorId<AlmacenDtm>(_config.IdAlmacen, usarLaCache: false);
            var nuevo = new AlmacenDtm
            {
                IdCg = referencia.IdCg,
                IdTipo = referencia.IdTipo,
                IdEstado = 0,
                Nombre = $"Prueba del almacenero {DateTime.Now:dd/MM/yyyy HH:mm:ss}",
                UsaVariacionDeExistencias = false,
                IdCuentaDeExistencias = referencia.IdCuentaDeExistencias,
                IdCuentaDeVariacion = null,
                IdCuentaDeCompras = null,
                IdCuentaDeDevoluciones = null
            }.Insertar(_contexto);
            _almacen = _contexto.SeleccionarPorId<AlmacenDtm>(nuevo.Id, usarLaCache: false);
            _informe.Dato($"almacén '{_almacen.Referencia}'");
        }

        // regularización de clase Inicial en recuento (el almacén pasa a en inventario) con una línea del primer material de config.json
        private void CrearElInventarioInicial()
        {
            _informe.Paso("Crear el inventario inicial del almacén, en recuento, con una línea");
            var tipo = _contexto.Set<TipoDeRegularizacionDtm>().First(t => t.ClaseDeRegularizacion == enumRegularizacionAlm.Inicial);
            _inventario = new RegularizacionDtm
            {
                IdCg = _almacen.IdCg,
                IdTipo = tipo.Id,
                IdEstado = 0,
                Nombre = $"Inventario inicial de la prueba del almacenero {DateTime.Now:dd/MM/yyyy HH:mm:ss}",
                IdAlmacen = _almacen.Id
            }.Insertar(_contexto);
            _inventario = _inventario.TransitarALaEtapa(_contexto, enumEtapasDeRegularizacion.RAL_Recontando.EstadosDeLaEtapa(), delSistema: false);

            var material = _config.Lineas.First();
            _linea = new LineasDeUnaRegularizacionDtm
            {
                IdElemento = _inventario.Id,
                Orden = 10,
                Fecha = DateTime.Today.AddDays(-1),
                IdUnitario = material.IdUnitario,
                Cantidad = _config.CantidadInicial,
                Precio = material.Precio
            }.Insertar(_contexto);
        }

        // al dar de alta el movimiento se lee el inventario con la seguridad del usuario (GestorDeRegularizaciones.AplicarSeguridad: por tipo
        // y por CG): su puesto ha de gestionar el tipo 'Inventario Inicial' (REGULARIZACION.TIPO (Gestor)) y las regularizaciones del CG del
        // almacén (CENTROGESTOR (Gestor): Regularizaciones - CG), como permisos directos, y se genera su seguridad por tipo y por CG como hace
        // el trabajo de generar seguridad
        private void DarPermisoDeGestorAlTipoDeInventario()
        {
            var tipo = _contexto.SeleccionarPorId<TipoDeRegularizacionDtm>(_inventario.IdTipo, usarLaCache: false);
            var idNegocio = enumNegocio.Regularizacion.IdNegocio();
            var permisosDelCg = _contexto.Set<NegociosDeUnCgDtm>().FirstOrDefault(n => n.IdCg == _almacen.IdCg && n.IdNegocio == idNegocio);
            _informe.Paso($"Dar al puesto del usuario permiso de gestor de las regularizaciones del CG del almacén y del tipo '{tipo.Nombre}'");
            if (!_informe.Comprobar(permisosDelCg is not null, "el CG del almacén tiene definidos los permisos de regularizaciones"))
                return;

            new PermisosDirectosDtm { IdPuesto = _puesto.Id, IdPermiso = tipo.IdPermisoDeGestor }.Insertar(_contexto);
            new PermisosDirectosDtm { IdPuesto = _puesto.Id, IdPermiso = permisosDelCg.IdGestor }.Insertar(_contexto);
            GestorDeTiposDeElemento<ContextoSe, TipoDeElementoDtm, TipoDeElementoDto>.GenerarSeguridadParaElUsuario(_contexto, _usuario.Id);
            GestorDeCentrosGestores.GenerarSeguridadParaElUsuario(_contexto, _usuario.Id);
            ServicioDeCaches.EliminarTodas();

            _informe.Comprobar(PermisosPorTipoSql.UsuarioConAlgunPermiso(_contexto, _usuario.Id, new List<int> { tipo.IdPermisoDeGestor }),
                $"el usuario gestiona el tipo '{tipo.Nombre}'");
            _informe.Comprobar(_contexto.Set<PermisosPorCgDtm>().Any(p => p.IdUsuario == _usuario.Id && p.IdCg == _almacen.IdCg && p.IdPermiso == permisosDelCg.IdGestor),
                "el usuario gestiona las regularizaciones del CG del almacén");
        }

        //------------------------------------------------------------------------------------------------------------ ayudas

        // el movimiento de stock inicial de la línea del inventario, como lo da de alta "Aplicar recuento" pero con el usuario conectado
        private MovimientoDeAlmacenDtm DarDeAltaElStockInicial() =>
            new MovimientoDeAlmacenDtm
            {
                IdAlmacen = _almacen.Id,
                IdUnitario = _linea.IdUnitario,
                IdTipoMovimiento = enumTiposDeMovimiento.StockInicial.LeerTipoDeMovimiento(_contexto).Id,
                Cantidad = _linea.Cantidad,
                Precio = _linea.Precio,
                RealizadoEl = _linea.Fecha.Date,
                IdLineaInventario = _linea.Id
            }.Insertar(_contexto);

        // el intento lo hace el usuario sin el rol de administrador; después lo recupera para seguir preparando datos
        private void ComoUsuario(Action intento)
        {
            var quitado = _contexto.QuitarRolDeAdministrador();
            ServicioDeCaches.EliminarTodas();
            try
            {
                _informe.Comprobar(!_contexto.DatosDeConexion.EsAdministrador, "el usuario no tiene el rol de administrador");
                intento();
            }
            finally
            {
                if (quitado) _contexto.AsignarRolDeAdministrador();
                ServicioDeCaches.EliminarTodas();
            }
        }

        private void EsperarError(string que, Action accion, string contiene)
        {
            try
            {
                accion();
                _informe.Comprobar(false, $"{que}: da error", "no ha dado error");
            }
            catch (Exception e)
            {
                var mensaje = e.GetBaseException().Message + " " + e.Message;
                _informe.Comprobar(mensaje.Contains(contiene, StringComparison.CurrentCultureIgnoreCase), $"{que}: da el error esperado ('{contiene}')", $"error inesperado: {e.Message}");
            }
        }
    }
}
