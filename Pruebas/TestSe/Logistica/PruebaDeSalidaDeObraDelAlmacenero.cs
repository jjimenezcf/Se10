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
    // Salida de obra con los roles del tipo (ver InzRolesDelTipo) y la característica de almacenero, como la prueba de devolución de obra:
    //  - con el perfil de administrador se crea el juego de datos: un almacén con su inventario inicial y una compra (PruebaDeCompras, sin
    //    variación de existencias), el expediente de la obra si no hay ninguno (ExpedienteDeLaObra) y, si faltan, los roles del tipo general
    //  - un usuario nuevo, con un puesto en el CG del almacén que gestiona las salidas de obra de ese CG, intenta sacar material a la obra:
    //     1. con el rol "Salida de obra: (Consultor) DSO: General": no puede crear la salida
    //     2. con el rol "Salida de obra: (Gestor) DSO: General": la crea con su línea, pero al servirla falla por no ser almacenero
    //     3. con la característica de almacenero: la sirve, sale del almacén al precio medio y queda cerrada
    //     4. el almacenero crea otra con su línea y "Dar por servido": sin "Dar por solicitado" falla; con los dos queda servida y cerrada
    // Los permisos los da el usuario con el rol de administrador, que se le quita antes de cada intento. Los maestros de salidas de obra han
    // de estar inicializados en la BD (ver ComprobarLosMaestros), porque las etapas se leen con otra conexión
    public class PruebaDeSalidaDeObraDelAlmacenero
    {
        public const string Nombre = "Salida de obra: el consultor no la crea, el gestor no la sirve sin ser almacenero y el almacenero sí, también al crear la línea";

        private readonly ConfigDeLogistica _config;
        private ContextoSe _contexto;
        private Informe _informe;

        private UsuarioDtm _administrador;
        private UsuarioDtm _usuario;
        private PuestoDtm _puesto;
        private AlmacenDtm _almacen;
        private ExpedienteDtm _expediente;
        private int _idUnitario;
        private SalidaDeObraDtm _salida;

        private static string RolDeConsultor => InzRolesDelTipo.NombreDelRol(enumNegocio.SalidaObra, enumModoDeAccesoDeDatos.Consultor, InzSalidasDeObra.n_dso_tipo_general);
        private static string RolDeGestor => InzRolesDelTipo.NombreDelRol(enumNegocio.SalidaObra, enumModoDeAccesoDeDatos.Gestor, InzSalidasDeObra.n_dso_tipo_general);

        public PruebaDeSalidaDeObraDelAlmacenero(ConfigDeLogistica config)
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
            _idUnitario = _config.Lineas[0].IdUnitario;
            _expediente = ExpedienteDeLaObra.ElegirOCrear(_contexto, _informe, _config, _almacen);
            if (_expediente is null || !CrearLosRolesDelTipo())
                return;

            try
            {
                CrearElUsuario();
                if (!DarPermisoDeGestorDelCg())
                    return;

                _informe.Paso($"Con el rol '{RolDeConsultor}': crear la salida de obra falla");
                AsignarRol(RolDeConsultor);
                ComoUsuario(() => EsperarError("crear la salida de obra", () => CrearLaSalida(), "permiso"));

                _informe.Paso($"Con el rol '{RolDeGestor}': crea la salida, pero servirla falla por no ser almacenero");
                AsignarRol(RolDeGestor);
                ComoUsuario(() =>
                {
                    _salida = CrearLaSalida();
                    _informe.Comprobar(_salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion), "la salida está en cumplimentación");
                    AnadirLaLinea();
                    EsperarError("servir la salida", () => ExtensorDeSalidasDeObra.ServirTodo(_contexto, Releer()), "almacenero");
                });

                _informe.Paso("Con la característica de almacenero: sirve la salida");
                new PermisosDirectosDtm { IdPuesto = _puesto.Id, IdPermiso = idPermisoAlmacenero }.Insertar(_contexto);
                ComoUsuario(() =>
                {
                    _informe.Comprobar(_contexto.EsAlmacenero(), "el usuario es almacenero");
                    var stockAntes = Stock();
                    _salida = ExtensorDeSalidasDeObra.ServirTodo(_contexto, Releer());
                    ComprobarElServicio(stockAntes);
                });

                _informe.Paso("El almacenero crea otra salida y su línea con los checks 'Dar por solicitado' y 'Dar por servido': se sirve sin cerrarla");
                ComoUsuario(() =>
                {
                    _salida = CrearLaSalida();
                    EsperarError("dar por servido sin solicitar", () => AnadirLaLinea(solicitar: false, servir: true), "sin solicitarla");
                    EsperarError("cerrar sin servir", () => AnadirLaLinea(solicitar: true, servir: false, cerrar: true), "sin servirla");
                    var stockAntes = Stock();
                    AnadirLaLinea(solicitar: true, servir: true);
                    _salida = Releer();
                    ComprobarElServicio(stockAntes, cerrada: false);
                });

                _informe.Paso("El almacenero crea otra salida y su línea con los checks 'Dar por solicitado', 'Dar por servido' y 'Cerrar documento'");
                ComoUsuario(() =>
                {
                    _salida = CrearLaSalida();
                    var stockAntes = Stock();
                    AnadirLaLinea(solicitar: true, servir: true, cerrar: true);
                    _salida = Releer();
                    ComprobarElServicio(stockAntes);
                });
            }
            finally
            {
                _contexto.AsignarUsuario(_administrador);
                ServicioDeCaches.EliminarTodas();
            }
        }

        //------------------------------------------------------------------------------------------------------------ preparación

        // El negocio, su tipo y sus etapas han de estar ya en la BD (Inicializar entorno y Maestros de salidas de obra desde la web): las
        // etapas se leen con otra conexión, que no ve lo que la prueba no ha confirmado
        private bool ComprobarLosMaestros()
        {
            _informe.Paso("Comprobar los maestros de salidas de obra");
            bool hayNegocio;
            using (var gestor = GestorDeNegocios.Gestor(_contexto, _contexto.Mapeador))
                hayNegocio = gestor.LeerNegocioParaModificar(enumNegocio.SalidaObra, errorSiNoHay: false) is not null;
            if (!_informe.Comprobar(hayNegocio, "está dado de alta el negocio de salidas de obra", "ejecute 'Inicializar entorno' en la web"))
                return false;
            if (!_informe.Comprobar(HayEtapas(), "están definidas las etapas de salidas de obra", "ejecute 'Maestros de salidas de obra' en la web"))
                return false;
            // al servir se transita por etapas con las transiciones del sistema (ver ExtensorDeSalidasDeObra.PasarASirviendo)
            var transiciones = enumNegocio.SalidaObra.Transiciones(_contexto);
            bool HayDelSistema(enumEtapasDeSalidaDeObra origen, enumEtapasDeSalidaDeObra destino)
                => transiciones.Any(t => t.Activo && t.DelSistema && origen.Lista().Contains(t.IdOrigen) && destino.Lista().Contains(t.IdDestino));
            if (!_informe.Comprobar(HayDelSistema(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion, enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado)
                    && HayDelSistema(enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo)
                    && HayDelSistema(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo, enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado),
                    "hay transiciones del sistema de cumplimentación a solicitado, a sirviendo y a cerrado", "los maestros son antiguos: ejecute 'Maestros de salidas de obra' en la web"))
                return false;
            return _informe.Comprobar(_contexto.Set<TipoDeSalidaDeObraDtm>().Any(t => t.Nombre == InzSalidasDeObra.n_dso_tipo_general && t.Activo && t.PermiteCrear),
                $"existe el tipo '{InzSalidasDeObra.n_dso_tipo_general}' y permite crear", "ejecute 'Maestros de salidas de obra' en la web");
        }

        // sin los maestros, leer la etapa lanza "No se localiza el parámetro ..."
        private static bool HayEtapas()
        {
            try
            {
                return Enum.GetValues<enumEtapasDeSalidaDeObra>().All(e => e.Lista().Count > 0);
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

        // los crean los maestros de salidas de obra (InzRolesDelTipo.CrearRolesDeLosTipos); si la BD es anterior, los crea el administrador
        // dentro de la prueba, como lo harían los maestros
        private bool CrearLosRolesDelTipo()
        {
            _informe.Paso($"Roles del tipo '{InzSalidasDeObra.n_dso_tipo_general}'");
            if (!HayLosRoles())
            {
                _informe.Dato("no están en la BD: los crea el administrador (como los maestros de salidas de obra)");
                InzRolesDelTipo.CrearRoles(_contexto, enumNegocio.SalidaObra, InzSalidasDeObra.n_dso_tipo_general);
            }
            return _informe.Comprobar(HayLosRoles(), $"existen los roles '{RolDeConsultor}' y '{RolDeGestor}'");
        }

        private bool HayLosRoles() => new[] { RolDeConsultor, RolDeGestor }.All(nombre => _contexto.Set<RolDtm>().Any(r => r.Nombre == nombre));

        // Un usuario sin permisos con un puesto en el CG del almacén; a partir de aquí el contexto es el suyo, con el rol de administrador
        // para dar los permisos
        private void CrearElUsuario()
        {
            var sello = DateTime.Now.ToString("yyyyMMddHHmmss");
            _informe.Paso("Crear un usuario con un puesto en el centro gestor del almacén y conectar como él");

            _usuario = new UsuarioDtm
            {
                Login = $"prueba.salida.{sello}",
                Nombre = "Prueba",
                Apellido = $"Salida de obra {sello}",
                eMail = $"prueba.salida.{sello}@example.test",
                EsAdministrador = false
            }.Insertar(_contexto, new Dictionary<string, object> { { nameof(ltrDeUnUsuario.PasswordPorDefecto), ltrDeUnUsuario.PasswordPorDefecto } });

            _puesto = new PuestoDtm { IdCg = _almacen.IdCg, Nombre = $"Salidas de obra de prueba {sello}", Descripcion = "Puesto de la prueba de salida de obra" }.Insertar(_contexto);
            new PuestosDeUnUsuarioDtm { IdUsuario = _usuario.Id, IdPuesto = _puesto.Id }.Insertar(_contexto);

            _usuario = _contexto.SeleccionarPorId<UsuarioDtm>(_usuario.Id, usarLaCache: false);
            _contexto.AsignarUsuario(_usuario);
            _contexto.AsignarRolDeAdministrador();
            ServicioDeCaches.EliminarTodas();
            _informe.Comprobar(_contexto.DatosDeConexion.IdUsuario == _usuario.Id, $"conectado como '{_usuario.Login}'");
        }

        // las salidas de obra se filtran por CG: el puesto gestiona las del CG del almacén (permiso directo CENTROGESTOR (Gestor): Salidas de
        // obra - CG). Lo que cambia en cada paso es el rol del tipo
        private bool DarPermisoDeGestorDelCg()
        {
            var idNegocio = enumNegocio.SalidaObra.IdNegocio();
            var permisosDelCg = _contexto.Set<NegociosDeUnCgDtm>().FirstOrDefault(n => n.IdCg == _almacen.IdCg && n.IdNegocio == idNegocio);
            _informe.Paso("Dar al puesto del usuario permiso de gestor de las salidas de obra del CG del almacén");
            if (!_informe.Comprobar(permisosDelCg is not null, "el CG del almacén tiene definidos los permisos de salidas de obra", "ejecute 'Inicializar entorno' en la web"))
                return false;

            new PermisosDirectosDtm { IdPuesto = _puesto.Id, IdPermiso = permisosDelCg.IdGestor }.Insertar(_contexto);
            GenerarLaSeguridad();
            return _informe.Comprobar(_contexto.Set<PermisosPorCgDtm>().Any(p => p.IdUsuario == _usuario.Id && p.IdCg == _almacen.IdCg && p.IdPermiso == permisosDelCg.IdGestor),
                "el usuario gestiona las salidas de obra del CG del almacén");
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
            // los estados del rol de gestor (crear y servir en cumplimentación)
            GestorDeEstados.GenerarSeguridadParaElUsuario(_contexto, _usuario.Id);
            ServicioDeCaches.EliminarTodas();
        }

        //------------------------------------------------------------------------------------------------------------ la salida

        private SalidaDeObraDtm CrearLaSalida()
        {
            var tipo = _contexto.Set<TipoDeSalidaDeObraDtm>().First(t => t.Nombre == InzSalidasDeObra.n_dso_tipo_general);
            var salida = new SalidaDeObraDtm
            {
                IdCg = _almacen.IdCg,
                IdTipo = tipo.Id,
                IdEstado = 0,
                Nombre = $"Salida de obra de prueba {DateTime.Now:dd/MM/yyyy HH:mm:ss}",
                IdAlmacen = _almacen.Id,
                IdExpediente = _expediente.Id
            }.Insertar(_contexto);
            _informe.Dato($"salida de obra '{salida.Referencia}'");
            return _contexto.SeleccionarPorId<SalidaDeObraDtm>(salida.Id, usarLaCache: false);
        }

        // saca a la obra 2 del primer material de la compra (o lo que haya si es menos); solicitar y servir son los checks de la modal de crear
        // la línea "Dar por solicitado" y "Dar por servido" (ver GestorDeLineasDeUnaSalidaDeObra)
        private void AnadirLaLinea(bool solicitar = false, bool servir = false, bool cerrar = false)
        {
            var cantidad = Math.Min(2, Stock());
            var checks = new Dictionary<string, object> { { ltrDeUnaSalidaDeObra.SolicitarAlCrear, solicitar }, { ltrDeUnaSalidaDeObra.ServirAlCrear, servir }, { ltrDeUnaSalidaDeObra.CerrarAlCrear, cerrar } };
            new LineaDeUnaSalidaDeObraDtm { IdElemento = _salida.Id, Orden = 10, IdUnitario = _idUnitario, Cantidad = cantidad }.Insertar(_contexto, checks);
            _informe.Comprobar(_salida.Detalles<LineaDeUnaSalidaDeObraDtm>(_contexto, usarLaCache: false).Count == 1, $"tiene una línea de {cantidad:0.####} del material");
        }

        // servida: cerrada (o, sin cerrarla, sirviéndose), con la línea servida hoy al precio medio del almacén, su salida (consumo) a ese
        // precio hecha por el usuario y el stock bajado
        private void ComprobarElServicio(decimal stockAntes, bool cerrada = true)
        {
            var etapa = cerrada ? enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado : enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo;
            _informe.Comprobar(_salida.EstaEnLaEtapa(etapa), cerrada ? "la salida está servida y cerrada" : "la salida está servida y sigue sirviéndose",
                $"está en '{_salida.Estado(_contexto).Nombre}'");

            var linea = _salida.Detalles<LineaDeUnaSalidaDeObraDtm>(_contexto, usarLaCache: false).Single();
            _informe.Comprobar(linea.Servida(_contexto) && linea.FechaDelMovimiento(_contexto) == DateTime.Today && linea.Precio > 0,
                $"la línea está servida hoy a {linea.Precio:N4}, el precio medio del material en el almacén", $"servida el {linea.FechaDelMovimiento(_contexto):dd/MM/yyyy} a {linea.Precio:N4}");

            var salida = _contexto.Set<MovimientoDeAlmacenDtm>().FirstOrDefault(m => m.IdLineaDeSalidaDeObra == linea.Id);
            _informe.Comprobar(salida is not null && salida.Cantidad == linea.Cantidad && salida.Precio == linea.Precio,
                "su salida del almacén tiene su cantidad y su precio", salida is null ? "no hay salida" : $"salida de {salida.Cantidad:0.####} a {salida.Precio:N4}");
            _informe.Comprobar(salida?.TipoDeMovimiento(_contexto).Nombre == enumTiposDeMovimiento.Consumo.Descripcion(), "la salida es de tipo consumo",
                $"es '{salida?.TipoDeMovimiento(_contexto).Nombre}'");
            _informe.Comprobar(salida?.IdUsuaCrea == _usuario.Id, $"la salida la ha hecho el usuario '{_usuario.Login}'", $"la ha hecho el usuario {salida?.IdUsuaCrea}");
            _informe.Comprobar(Stock() == stockAntes - linea.Cantidad, $"el stock del almacén baja a {stockAntes - linea.Cantidad:0.####}", $"es {Stock():0.####}");
        }

        //------------------------------------------------------------------------------------------------------------ ayudas

        private SalidaDeObraDtm Releer() => _contexto.SeleccionarPorId<SalidaDeObraDtm>(_salida.Id, usarLaCache: false);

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
