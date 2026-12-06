using System;
using System.Collections.Generic;
using System.Linq;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestoresDeNegocio.Negocio;
using GestoresDeNegocio.Terceros;
using Inicializador;
using Inicializador.Logistica;
using ModeloDeDto.Negocio;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Expediente;
using ServicioDeDatos.Logistica;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.Terceros;
using SistemaDeElementos.Inicializador;
using Utilidades;

namespace TestLogistica
{
    // Devolución de obra con los roles del tipo (ver InzRolesDelTipo) y la característica de almacenero:
    //  - con el perfil de administrador se crea el juego de datos: un almacén con su inventario inicial y una compra (PruebaDeCompras, sin
    //    variación de existencias), y una salida a obra del primer material al expediente (ExtensorDeSalidasDeObra.CrearSalidaDeMaterial)
    //  - un usuario nuevo, con un puesto en el CG del almacén que gestiona las devoluciones de obra de ese CG, intenta devolver material:
    //     1. con el rol "Devolución de obra: (Consultor) DDO: General": no puede crear la devolución
    //     2. con el rol "Devolución de obra: (Gestor) DDO: General": la crea con su línea, pero al recibirla falla por no ser almacenero
    //     3. con la característica de almacenero: la recibe, entra en el almacén al precio medio en la obra y queda cerrada
    // Los permisos los da el usuario con el rol de administrador, que se le quita antes de cada intento. Los maestros de salidas y
    // devoluciones de obra han de estar inicializados en la BD (ver ComprobarLosMaestros), porque las etapas se leen con otra conexión
    public class PruebaDeDevolucionDeObra
    {
        public const string Nombre = "Devolución de obra: el consultor no la crea, el gestor no la recibe sin ser almacenero y el almacenero sí";

        private readonly ConfigDeLogistica _config;
        private ContextoSe _contexto;
        private Informe _informe;

        private UsuarioDtm _administrador;
        private UsuarioDtm _usuario;
        private PuestoDtm _puesto;
        private AlmacenDtm _almacen;
        private ExpedienteDtm _expediente;
        private int _idUnitario;
        private decimal _servido;
        private DevolucionDeObraDtm _devolucion;

        private static string RolDeConsultor => InzRolesDelTipo.NombreDelRol(enumNegocio.DevolucionObra, enumModoDeAccesoDeDatos.Consultor, InzDevolucionesDeObra.n_ddo_tipo_general);
        private static string RolDeGestor => InzRolesDelTipo.NombreDelRol(enumNegocio.DevolucionObra, enumModoDeAccesoDeDatos.Gestor, InzDevolucionesDeObra.n_ddo_tipo_general);

        public PruebaDeDevolucionDeObra(ConfigDeLogistica config)
        {
            _config = config;
        }

        public void Ejecutar(ContextoSe contexto, Informe informe)
        {
            _contexto = contexto;
            _informe = informe;
            _administrador = _contexto.SeleccionarPorId<UsuarioDtm>(_contexto.DatosDeConexion.IdUsuario, usarLaCache: false);

            if (!ComprobarLosMaestros())
                return;
            var idPermisoAlmacenero = IdDelPermisoDeAlmacenero();
            if (idPermisoAlmacenero == 0)
                return;

            // juego de datos con el perfil de administrador
            var compras = new PruebaDeCompras(_config, conVariacion: false);
            compras.Ejecutar(contexto, informe);
            _almacen = compras.Almacen;
            if (!ElegirElExpediente() || !SacarMaterialALaObra())
                return;

            try
            {
                CrearElUsuario();
                if (!DarPermisoDeGestorDelCg())
                    return;

                _informe.Paso($"Con el rol '{RolDeConsultor}': crear la devolución de obra falla");
                AsignarRol(RolDeConsultor);
                ComoUsuario(() => EsperarError("crear la devolución de obra", () => CrearLaDevolucion(), "permiso"));

                _informe.Paso($"Con el rol '{RolDeGestor}': crea la devolución, pero recibirla falla por no ser almacenero");
                AsignarRol(RolDeGestor);
                ComoUsuario(() =>
                {
                    _devolucion = CrearLaDevolucion();
                    _informe.Comprobar(_devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion), "la devolución está en cumplimentación");
                    AnadirLaLinea();
                    EsperarError("recibir la devolución", () => ExtensorDeDevolucionesDeObra.RecibirTodo(_contexto, Releer()), "característica de almacenero");
                });

                _informe.Paso("Con la característica de almacenero: recibe la devolución");
                new PermisosDirectosDtm { IdPuesto = _puesto.Id, IdPermiso = idPermisoAlmacenero }.Insertar(_contexto);
                ComoUsuario(() =>
                {
                    _informe.Comprobar(_contexto.EsAlmacenero(), "el usuario es almacenero");
                    var stockAntes = Stock();
                    _devolucion = ExtensorDeDevolucionesDeObra.RecibirTodo(_contexto, Releer());
                    ComprobarLaRecepcion(stockAntes);
                });

                // lo que queda en la obra de lo servido vuelve con otra devolución, cerrándola al crear la línea
                var queda = _servido - CantidadDeLaPrimeraLinea;
                if (queda <= 0)
                    _informe.Dato("no queda material en la obra para probar el check 'Cerrar documento'");
                else
                {
                    _informe.Paso("Con la característica de almacenero: 'Cerrar documento' sin 'Dar por devuelto' falla");
                    ComoUsuario(() =>
                    {
                        _devolucion = CrearLaDevolucion();
                        EsperarError("cerrar la devolución sin recibirla", () => AnadirLaLinea(queda, enviar: true, cerrar: true), "sin recibirla");
                    });

                    _informe.Paso("Con la característica de almacenero: una línea con 'Dar por enviado', 'Dar por devuelto' y 'Cerrar documento' recibe y cierra la devolución");
                    ComoUsuario(() =>
                    {
                        var stockAntes = Stock();
                        AnadirLaLinea(queda, enviar: true, recibir: true, cerrar: true);
                        _devolucion = Releer();
                        ComprobarLaRecepcion(stockAntes);
                    });
                }
            }
            finally
            {
                _contexto.AsignarUsuario(_administrador);
                ServicioDeCaches.EliminarTodas();
            }
        }

        //------------------------------------------------------------------------------------------------------------ preparación

        // Los negocios, sus tipos, sus etapas y los roles han de estar ya en la BD (Inicializar entorno y Maestros de salidas y de devoluciones
        // de obra desde la web): las etapas se leen con otra conexión, que no ve lo que la prueba no ha confirmado
        private bool ComprobarLosMaestros()
        {
            _informe.Paso("Comprobar los maestros de salidas y devoluciones de obra y los roles de las devoluciones");
            bool hayNegocio;
            using (var gestor = GestorDeNegocios.Gestor(_contexto, _contexto.Mapeador))
                hayNegocio = gestor.LeerNegocioParaModificar(enumNegocio.DevolucionObra, errorSiNoHay: false) is not null;
            if (!_informe.Comprobar(hayNegocio, "está dado de alta el negocio de devoluciones de obra", "ejecute 'Inicializar entorno' en la web"))
                return false;
            if (!_informe.Comprobar(HayEtapas<enumEtapasDeSalidaDeObra>(e => e.Lista()) && HayEtapas<enumEtapasDeDevolucionDeObra>(e => e.Lista()),
                    "están definidas las etapas de salidas y devoluciones de obra", "ejecute 'Maestros de salidas de obra' y 'Maestros de devoluciones de obra' en la web"))
                return false;
            if (!_informe.Comprobar(_contexto.Set<TipoDeDevolucionDeObraDtm>().Any(t => t.Nombre == InzDevolucionesDeObra.n_ddo_tipo_general && t.Activo),
                    $"existe el tipo '{InzDevolucionesDeObra.n_ddo_tipo_general}'", "ejecute 'Maestros de devoluciones de obra' en la web"))
                return false;
            return _informe.Comprobar(new[] { RolDeConsultor, RolDeGestor }.All(nombre => _contexto.Set<RolDtm>().Any(r => r.Nombre == nombre)),
                $"existen los roles '{RolDeConsultor}' y '{RolDeGestor}'", "ejecute 'Maestros de devoluciones de obra' en la web");
        }

        // sin los maestros, leer la etapa lanza "No se localiza el parámetro ..."
        private static bool HayEtapas<T>(Func<T, List<int>> estados) where T : struct, Enum
        {
            try
            {
                return Enum.GetValues<T>().All(e => estados(e).Count > 0);
            }
            catch
            {
                return false;
            }
        }

        // El permiso lo crea Inicializar entorno (InzRolesFuncionales.DefinirCaracteristicas) o los maestros de salidas y devoluciones de obra
        private int IdDelPermisoDeAlmacenero()
        {
            var nombre = enumCaracteristica.Almacenero.NombreDelPermiso();
            var id = _contexto.Set<PermisoDtm>().Where(p => p.Nombre == nombre).Select(p => p.Id).FirstOrDefault();
            _informe.Comprobar(id > 0, $"existe el permiso '{nombre}'", "ejecute 'Inicializar entorno' en la web");
            return id;
        }

        // el de config.json, uno de la sociedad del almacén o uno de obra que crea el administrador (ver ExpedienteDeLaObra)
        private bool ElegirElExpediente()
        {
            _expediente = ExpedienteDeLaObra.ElegirOCrear(_contexto, _informe, _config, _almacen);
            return _expediente is not null;
        }

        // salida a obra del primer material de la compra (como la opción "Salida a obra" del inventario): se crea, se sirve y se cierra
        private bool SacarMaterialALaObra()
        {
            _idUnitario = _config.Lineas[0].IdUnitario;
            var stock = Stock();
            _servido = Math.Min(2, stock);
            _informe.Paso($"Sacar {_servido:0.####} del primer material a la obra del expediente con una salida de obra");
            if (!_informe.Comprobar(_servido > 0, "hay stock del material en el almacén", $"el stock es {stock:0.####}"))
                return false;

            var salida = ExtensorDeSalidasDeObra.CrearSalidaDeMaterial(_contexto, _almacen.Id, _idUnitario, _expediente.Id, DateTime.Today, _servido);
            _informe.Comprobar(salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado), $"la salida de obra '{salida.Referencia}' está servida y cerrada",
                $"está en '{salida.Estado(_contexto).Nombre}'");
            _informe.Comprobar(Stock() == stock - _servido, $"el stock del almacén baja a {stock - _servido:0.####}", $"es {Stock():0.####}");
            return true;
        }

        // Un usuario sin permisos con un puesto en el CG del almacén; a partir de aquí el contexto es el suyo, con el rol de administrador
        // para dar los permisos
        private void CrearElUsuario()
        {
            var sello = DateTime.Now.ToString("yyyyMMddHHmmss");
            _informe.Paso("Crear un usuario con un puesto en el centro gestor del almacén y conectar como él");

            _usuario = new UsuarioDtm
            {
                Login = $"prueba.devolucion.{sello}",
                Nombre = "Prueba",
                Apellido = $"Devolución de obra {sello}",
                eMail = $"prueba.devolucion.{sello}@example.test",
                EsAdministrador = false
            }.Insertar(_contexto, new Dictionary<string, object> { { nameof(ltrDeUnUsuario.PasswordPorDefecto), ltrDeUnUsuario.PasswordPorDefecto } });

            _puesto = new PuestoDtm { IdCg = _almacen.IdCg, Nombre = $"Devoluciones de obra de prueba {sello}", Descripcion = "Puesto de la prueba de devolución de obra" }.Insertar(_contexto);
            new PuestosDeUnUsuarioDtm { IdUsuario = _usuario.Id, IdPuesto = _puesto.Id }.Insertar(_contexto);

            _usuario = _contexto.SeleccionarPorId<UsuarioDtm>(_usuario.Id, usarLaCache: false);
            _contexto.AsignarUsuario(_usuario);
            _contexto.AsignarRolDeAdministrador();
            ServicioDeCaches.EliminarTodas();
            _informe.Comprobar(_contexto.DatosDeConexion.IdUsuario == _usuario.Id, $"conectado como '{_usuario.Login}'");
        }

        // las devoluciones de obra se filtran por CG (FiltrarPorSeguridad.DeCg): el puesto gestiona las del CG del almacén (permiso directo
        // CENTROGESTOR (Gestor): Devoluciones de obra - CG). Lo que cambia en cada paso es el rol del tipo
        private bool DarPermisoDeGestorDelCg()
        {
            var idNegocio = enumNegocio.DevolucionObra.IdNegocio();
            var permisosDelCg = _contexto.Set<NegociosDeUnCgDtm>().FirstOrDefault(n => n.IdCg == _almacen.IdCg && n.IdNegocio == idNegocio);
            _informe.Paso("Dar al puesto del usuario permiso de gestor de las devoluciones de obra del CG del almacén");
            if (!_informe.Comprobar(permisosDelCg is not null, "el CG del almacén tiene definidos los permisos de devoluciones de obra", "ejecute 'Inicializar entorno' en la web"))
                return false;

            new PermisosDirectosDtm { IdPuesto = _puesto.Id, IdPermiso = permisosDelCg.IdGestor }.Insertar(_contexto);
            GenerarLaSeguridad();
            return _informe.Comprobar(_contexto.Set<PermisosPorCgDtm>().Any(p => p.IdUsuario == _usuario.Id && p.IdCg == _almacen.IdCg && p.IdPermiso == permisosDelCg.IdGestor),
                "el usuario gestiona las devoluciones de obra del CG del almacén");
        }

        // asigna el rol al puesto y genera la seguridad del usuario por tipo, por CG y por estado, como el trabajo de generar seguridad
        private void AsignarRol(string nombre)
        {
            InzSeguridadComun.AsignarRolesAlPuesto(_contexto, _puesto.Id, new[] { nombre });
            GenerarLaSeguridad();
            _informe.Comprobar(_contexto.Set<RolesDeUnPuestoDtm>().Any(r => r.IdPuesto == _puesto.Id && r.Rol.Nombre == nombre), $"el puesto tiene el rol '{nombre}'");
        }

        private void GenerarLaSeguridad()
        {
            GestorDeTiposDeElemento<ContextoSe, TipoDeElementoDtm, TipoDeElementoDto>.GenerarSeguridadParaElUsuario(_contexto, _usuario.Id);
            GestorDeCentrosGestores.GenerarSeguridadParaElUsuario(_contexto, _usuario.Id);
            // los estados del rol de gestor (crear en cumplimentación)
            GestorDeEstados.GenerarSeguridadParaElUsuario(_contexto, _usuario.Id);
            ServicioDeCaches.EliminarTodas();
        }

        //------------------------------------------------------------------------------------------------------------ la devolución

        private DevolucionDeObraDtm CrearLaDevolucion()
        {
            var tipo = _contexto.Set<TipoDeDevolucionDeObraDtm>().First(t => t.Nombre == InzDevolucionesDeObra.n_ddo_tipo_general);
            var devolucion = new DevolucionDeObraDtm
            {
                IdCg = _almacen.IdCg,
                IdTipo = tipo.Id,
                IdEstado = 0,
                Nombre = $"Devolución de obra de prueba {DateTime.Now:dd/MM/yyyy HH:mm:ss}",
                IdAlmacen = _almacen.Id,
                IdExpediente = _expediente.Id,
                DevueltoEl = DateTime.Today
            }.Insertar(_contexto);
            _informe.Dato($"devolución de obra '{devolucion.Referencia}'");
            return _contexto.SeleccionarPorId<DevolucionDeObraDtm>(devolucion.Id, usarLaCache: false);
        }

        // la primera devolución devuelve la mitad de lo servido (o todo si es una unidad)
        private decimal CantidadDeLaPrimeraLinea => _servido > 1 ? Math.Floor(_servido / 2) : _servido;

        // con los checks de la modal de crear la línea (ver GestorDeLineasDeUnaDevolucionDeObra)
        private void AnadirLaLinea() => AnadirLaLinea(CantidadDeLaPrimeraLinea);

        private void AnadirLaLinea(decimal cantidad, bool enviar = false, bool recibir = false, bool cerrar = false)
        {
            var checks = new Dictionary<string, object> { { ltrDeUnaDevolucionDeObra.EnviarAlCrear, enviar }, { ltrDeUnaDevolucionDeObra.RecibirAlCrear, recibir }, { ltrDeUnaDevolucionDeObra.CerrarAlCrear, cerrar } };
            new LineaDeUnaDevolucionDeObraDtm { IdElemento = _devolucion.Id, Orden = 10, IdUnitario = _idUnitario, Cantidad = cantidad }.Insertar(_contexto, checks);
            _informe.Comprobar(_devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(_contexto, usarLaCache: false).Count == 1, $"tiene una línea de {cantidad:0.####} del material");
        }

        // recibida: cerrada, con la línea al precio medio en la obra, su entrada en el almacén a ese precio y el stock subido
        private void ComprobarLaRecepcion(decimal stockAntes)
        {
            _informe.Comprobar(_devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado), "la devolución está recibida y cerrada",
                $"está en '{_devolucion.Estado(_contexto).Nombre}'");

            var linea = _devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(_contexto, usarLaCache: false).Single();
            _informe.Comprobar(linea.Recibida && linea.Precio > 0, $"la línea está recibida a {linea.Precio:N4}, el precio medio del material en la obra",
                $"recibida el {linea.FechaDelMovimiento(_contexto):dd/MM/yyyy} a {linea.Precio:N4}");

            var entrada = _contexto.Set<MovimientoDeAlmacenDtm>().FirstOrDefault(m => m.IdLineaDeDevolucionDeObra == linea.Id);
            _informe.Comprobar(entrada is not null && linea.IdMovimientoDeAlmacen == entrada.Id, "la línea apunta a su entrada en el almacén",
                $"apunta a {linea.IdMovimientoDeAlmacen}");
            _informe.Comprobar(entrada is not null && entrada.Cantidad == linea.Cantidad && entrada.Precio == linea.Precio,
                "su entrada en el almacén tiene su cantidad y su precio", entrada is null ? "no hay entrada" : $"entrada de {entrada.Cantidad:0.####} a {entrada.Precio:N4}");
            _informe.Comprobar(entrada?.IdUsuaCrea == _usuario.Id, $"la entrada la ha hecho el usuario '{_usuario.Login}'", $"la ha hecho el usuario {entrada?.IdUsuaCrea}");
            _informe.Comprobar(Stock() == stockAntes + linea.Cantidad, $"el stock del almacén sube a {stockAntes + linea.Cantidad:0.####}", $"es {Stock():0.####}");
        }

        //------------------------------------------------------------------------------------------------------------ ayudas

        private DevolucionDeObraDtm Releer() => _contexto.SeleccionarPorId<DevolucionDeObraDtm>(_devolucion.Id, usarLaCache: false);

        private decimal Stock() =>
            ExtensorDeAlmacenes.UltimoMovimientoHasta(_contexto, _almacen.Id, _idUnitario, DateTime.Today.AddDays(1).AddTicks(-1))?.Stock ?? 0;

        // el intento lo hace el usuario sin el rol de administrador; después lo recupera para seguir dando permisos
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
                _informe.Dato(e.Message);
            }
        }
    }
}
