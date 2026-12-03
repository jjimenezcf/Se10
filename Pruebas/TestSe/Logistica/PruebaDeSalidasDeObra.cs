using System;
using System.Collections.Generic;
using System.Linq;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Inicializador.Logistica;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Expediente;
using ServicioDeDatos.Logistica;
using ServicioDeDatos.MaestrosTecnico;
using Utilidades;

namespace TestLogistica
{
    // Salidas de obra (material de un almacén a la obra de un expediente), en dos procesos:
    //  - usuario web + almacenero: el usuario de obra cumplimenta la salida (fechas a hoy, stock en cada línea, no puede pedir servicios ni
    //    fechas pasadas), no puede servir y la envía con DSO: Solicitar; ya solicitada no puede añadir líneas. El almacenero sirve una línea
    //    en parte (lo pendiente pasa a una línea nueva) y otra entera, devuelve sobrante, lo anula y lo vuelve a devolver; servir todo falla
    //    por falta de stock y la cierra a mano. Cerrada ya no se devuelve nada
    //  - empresa pequeña: quien pide es el almacenero y la sirve desde cumplimentación (sin solicitarla), devuelve sobrante y con "Servir"
    //    sirve lo pendiente y la cierra
    // El usuario web se simula con el administrador sin su rol de administrador (sin la característica de almacenero) sólo en las
    // comprobaciones de las reglas, que fallan antes de grabar nada; lo que graba lo hace el administrador. El almacén y su stock salen de
    // la prueba de compras (sin variación de existencias: las salidas a obra se preasientan). Los maestros de salidas de obra han de estar
    // inicializados en la BD (ver ComprobarLosMaestros)
    public class PruebaDeSalidasDeObra
    {
        private readonly ConfigDeLogistica _config;
        private readonly bool _elQuePideEsAlmacenero;

        public string Nombre => _elQuePideEsAlmacenero
            ? "Salida de obra en una empresa pequeña: el que pide es el almacenero y la sirve sin solicitarla"
            : "Salida de obra de un usuario web: la solicita al almacén y el almacenero la sirve en varias entregas";

        private ContextoSe _contexto;
        private Informe _informe;
        private AlmacenDtm _almacen;
        private ExpedienteDtm _expediente;
        private UnitarioDtm _material1;
        private UnitarioDtm _material2;
        private SalidaDeObraDtm _salida;

        public PruebaDeSalidasDeObra(ConfigDeLogistica config, bool elQuePideEsAlmacenero)
        {
            _config = config;
            _elQuePideEsAlmacenero = elQuePideEsAlmacenero;
        }

        public void Ejecutar(ContextoSe contexto, Informe informe)
        {
            _contexto = contexto;
            _informe = informe;

            if (!ComprobarLosMaestros())
                return;

            var compras = new PruebaDeCompras(_config, conVariacion: false);
            compras.Ejecutar(contexto, informe);
            _almacen = compras.Almacen;

            if (!ElegirElExpediente())
                return;
            ElegirLosMateriales();

            if (_elQuePideEsAlmacenero)
                EmpresaPequena();
            else
                UsuarioWebYAlmacenero();
        }

        //------------------------------------------------------------------------------------------------------------ preparación

        // El negocio, su tipo y sus etapas han de estar ya en la BD (Inicializar entorno y Maestros de salidas de obra desde la web): no se
        // pueden crear dentro de la transacción de la prueba porque los parámetros de negocio (las etapas) se leen con otra conexión, que no
        // ve lo que la prueba no ha confirmado y se queda bloqueada esperándolo
        private bool ComprobarLosMaestros()
        {
            _informe.Paso("Comprobar los maestros de salidas de obra");
            bool hayNegocio;
            using (var gestor = GestoresDeNegocio.Negocio.GestorDeNegocios.Gestor(_contexto, _contexto.Mapeador))
                hayNegocio = gestor.LeerNegocioParaModificar(enumNegocio.SalidaObra, errorSiNoHay: false) is not null;
            if (!_informe.Comprobar(hayNegocio, "está dado de alta el negocio de salidas de obra", "ejecute 'Inicializar entorno' en la web"))
                return false;
            if (!_informe.Comprobar(_contexto.Set<TipoDeSalidaDeObraDtm>().Any(t => t.Activo && t.PermiteCrear), "hay un tipo de salida de obra activo que permite crear",
                "ejecute 'Maestros de salidas de obra' en la web"))
                return false;
            return _informe.Comprobar(HayEtapas(), "están definidas las etapas (también la de solicitado)", "ejecute 'Maestros de salidas de obra' en la web");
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

        // el de config.json o el primero de la sociedad del almacén en una etapa en la que se le pueden asociar presupuestos o en ejecución
        private bool ElegirElExpediente()
        {
            _informe.Paso("Elegir el expediente de la obra");
            var estados = enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos.Lista().Concat(enumEtapasDeExpedientes.EXP_Etapa_Ejecucion.Lista()).ToList();
            var idSociedad = _almacen.Sociedad(_contexto).Id;
            _expediente = _config.IdExpediente > 0
                ? _contexto.SeleccionarPorId<ExpedienteDtm>(_config.IdExpediente)
                : _contexto.Set<ExpedienteDtm>().Where(e => estados.Contains(e.IdEstado)).OrderByDescending(e => e.Id).Take(200).ToList()
                    .FirstOrDefault(e => e.Sociedad(_contexto).Id == idSociedad);

            if (!_informe.Comprobar(_expediente is not null, "hay un expediente de la sociedad del almacén al que servir material",
                "indique uno en config.json (Logistica.IdExpediente)"))
                return false;
            _informe.Dato($"expediente '{_expediente.Referencia}'");
            return true;
        }

        private void ElegirLosMateriales()
        {
            _material1 = _contexto.SeleccionarPorId<UnitarioDtm>(_config.Lineas[0].IdUnitario, usarLaCache: false);
            _material2 = _contexto.SeleccionarPorId<UnitarioDtm>(_config.Lineas[1].IdUnitario, usarLaCache: false);
        }

        //------------------------------------------------------------------------------------------------------------ usuario web + almacenero

        private void UsuarioWebYAlmacenero()
        {
            var stock1 = Stock(_material1);
            var stock2 = Stock(_material2);

            // el usuario web pide más de lo que hay del primer material, para que haya que servirlo en parte
            CrearLaSalida("Salida de obra pedida desde la web");
            var linea1 = AnadirLinea(_material1, stock1 + 2);
            var linea2 = AnadirLinea(_material2, Math.Min(2, stock2));
            ComprobarElStockDeLasLineas(linea1, stock1, linea2, stock2);
            NoSeAdmitenServiciosNiSalidasFuturas();

            _informe.Paso("El usuario web, que no es almacenero, no puede servir");
            ComoUsuarioWeb(() =>
            {
                EsperarError("no puede servir una línea", () => ExtensorDeSalidasDeObra.ServirLinea(_contexto, linea1.Id, null, null), "DSO: Solicitar");
                EsperarError("no puede servirlo todo", () => ExtensorDeSalidasDeObra.ServirTodo(_contexto, Releer()), "almacenero");
            });

            _informe.Paso("El usuario web la envía al almacén (DSO: Solicitar)");
            _salida = Releer().TransitarALaEtapa(_contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado.EstadosDeLaEtapa(), delSistema: false);
            _salida = Releer();
            _informe.Comprobar(_salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado), "la salida está solicitada", $"está en '{_salida.Estado(_contexto).Nombre}'");
            _informe.Comprobar(_salida.SolicitadoEl?.Date == DateTime.Today, "al solicitarla sin fecha de solicitud, se solicita hoy", $"solicitado el {_salida.SolicitadoEl:dd/MM/yyyy}");

            _informe.Paso("Ya solicitada, el usuario web no puede añadir líneas");
            ComoUsuarioWeb(() => EsperarError("no puede añadir líneas",
                () => Releer().ValidarQueSePuedenCambiarLasLineas(_contexto, "añadir"), "almacenero"));

            _informe.Paso($"El almacenero sirve en parte la línea {linea1.Orden}: {stock1:0.####} de {linea1.Cantidad:0.####}");
            ExtensorDeSalidasDeObra.ServirLinea(_contexto, linea1.Id, DateTime.Today, stock1);
            _salida = Releer();
            _informe.Comprobar(_salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo), "pasa de solicitada a sirviendo", $"está en '{_salida.Estado(_contexto).Nombre}'");
            ComprobarLaSalidaDeLaLinea(linea1.Id, stock1);
            var pendiente = Lineas().FirstOrDefault(l => !l.Servida(_contexto) && l.IdUnitario == _material1.Id);
            _informe.Comprobar(pendiente is not null && pendiente.Cantidad == 2, "lo que falta (2) queda en una línea nueva pendiente",
                pendiente is null ? "no hay línea pendiente" : $"queda {pendiente.Cantidad:0.####}");
            _informe.Comprobar(Stock(_material1) == 0, "el stock del primer material queda a 0", $"queda {Stock(_material1):0.####}");

            _informe.Paso($"El almacenero sirve entera la línea {linea2.Orden}");
            ExtensorDeSalidasDeObra.ServirLinea(_contexto, linea2.Id, null, null);
            ComprobarLaSalidaDeLaLinea(linea2.Id, linea2.Cantidad);
            _informe.Comprobar(Stock(_material2) == stock2 - linea2.Cantidad, $"el stock del segundo material baja a {stock2 - linea2.Cantidad:0.####}", $"es {Stock(_material2):0.####}");
            var stockDeLaServida = Lineas().First(l => l.Id == linea2.Id).StockALaEntrega(_contexto, Releer());
            _informe.Comprobar(stockDeLaServida == stock2 - linea2.Cantidad, "la línea servida muestra el stock a su fecha de servida", $"muestra {stockDeLaServida:0.####}");

            _informe.Paso("El usuario web no puede devolver sobrante");
            ComoUsuarioWeb(() => EsperarError("no puede devolver", () => ExtensorDeSalidasDeObra.DevolverSobrante(_contexto, linea2.Id, null, 1), "almacenero"));

            _informe.Paso("El almacenero devuelve 1 de sobrante, lo anula y lo vuelve a devolver");
            var sobrante = ExtensorDeSalidasDeObra.DevolverSobrante(_contexto, linea2.Id, null, 1);
            ComprobarElSobrante(sobrante, linea2.Id);
            _informe.Comprobar(Stock(_material2) == stock2 - linea2.Cantidad + 1, "el sobrante vuelve al almacén", $"stock {Stock(_material2):0.####}");
            ExtensorDeSalidasDeObra.AnularSobrante(_contexto, sobrante.Id);
            _informe.Comprobar(!_contexto.Set<SobranteDeObraDtm>().Any(s => s.Id == sobrante.Id), "el sobrante anulado se borra");
            _informe.Comprobar(!_contexto.Set<MovimientoDeAlmacenDtm>().Any(m => m.IdSobranteDeObra == sobrante.Id), "y su entrada en el almacén");
            _informe.Comprobar(Stock(_material2) == stock2 - linea2.Cantidad, "el stock vuelve a lo que había", $"stock {Stock(_material2):0.####}");
            ExtensorDeSalidasDeObra.DevolverSobrante(_contexto, linea2.Id, null, 1);

            ComprobarLasCifras(solicitado: stock1 + 2 + linea2.Cantidad, servido: stock1 + linea2.Cantidad, devuelto: 1, pendienteEsperado: 2);

            _informe.Paso("Servir lo pendiente falla: no queda stock del primer material");
            EsperarError("no se puede servir todo", () => ExtensorDeSalidasDeObra.ServirTodo(_contexto, Releer()), "stock");
            _informe.Comprobar(Releer().EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo), "la salida sigue sirviéndose");

            _informe.Paso("El almacenero la cierra (DSO: Cerrar) con lo pendiente sin servir");
            _salida = Releer().TransitarALaEtapa(_contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado.EstadosDeLaEtapa(), delSistema: false);
            _salida = Releer();
            _informe.Comprobar(_salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado), "la salida está cerrada", $"está en '{_salida.Estado(_contexto).Nombre}'");
            EsperarError("cerrada no se devuelve sobrante", () => ExtensorDeSalidasDeObra.DevolverSobrante(_contexto, linea2.Id, null, 1), "devolución de obra");
        }

        //------------------------------------------------------------------------------------------------------------ empresa pequeña

        private void EmpresaPequena()
        {
            var stock1 = Stock(_material1);
            var stock2 = Stock(_material2);

            CrearLaSalida("Salida de obra del propio almacenero");
            var linea1 = AnadirLinea(_material1, Math.Min(2, stock1));
            var linea2 = AnadirLinea(_material2, Math.Min(1, stock2));
            ComprobarElStockDeLasLineas(linea1, stock1, linea2, stock2);

            _informe.Paso($"El almacenero sirve la línea {linea1.Orden} sin solicitarla");
            ExtensorDeSalidasDeObra.ServirLinea(_contexto, linea1.Id, null, null);
            _salida = Releer();
            _informe.Comprobar(_salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo), "pasa de cumplimentación a sirviendo", $"está en '{_salida.Estado(_contexto).Nombre}'");
            _informe.Comprobar(_salida.SolicitadoEl?.Date == DateTime.Today, "al empezar a servirla sin fecha de solicitud, se le asigna la de hoy", $"solicitado el {_salida.SolicitadoEl:dd/MM/yyyy}");
            ComprobarLaSalidaDeLaLinea(linea1.Id, linea1.Cantidad);

            _informe.Paso("Devuelve 1 de sobrante de esa línea");
            var sobrante = ExtensorDeSalidasDeObra.DevolverSobrante(_contexto, linea1.Id, null, 1);
            ComprobarElSobrante(sobrante, linea1.Id);
            _informe.Comprobar(Stock(_material1) == stock1 - linea1.Cantidad + 1, "el sobrante vuelve al almacén", $"stock {Stock(_material1):0.####}");

            _informe.Paso("Con la opción Servir sirve lo pendiente y la cierra");
            _salida = ExtensorDeSalidasDeObra.ServirTodo(_contexto, Releer());
            _informe.Comprobar(_salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado), "la salida queda cerrada", $"está en '{_salida.Estado(_contexto).Nombre}'");
            ComprobarLaSalidaDeLaLinea(linea2.Id, linea2.Cantidad);
            _informe.Comprobar(Lineas().All(l => l.Servida(_contexto)), "todas las líneas están servidas");

            ComprobarLasCifras(solicitado: linea1.Cantidad + linea2.Cantidad, servido: linea1.Cantidad + linea2.Cantidad, devuelto: 1, pendienteEsperado: 0);
        }

        //------------------------------------------------------------------------------------------------------------ pasos comunes

        private void CrearLaSalida(string nombre)
        {
            _informe.Paso($"Crear la salida de obra del almacén '{_almacen.Referencia}' a la obra del expediente '{_expediente.Referencia}'");
            var tipo = _contexto.Set<TipoDeSalidaDeObraDtm>().Where(t => t.Activo && t.PermiteCrear).OrderBy(t => t.Id).First();
            _salida = new SalidaDeObraDtm
            {
                IdCg = _almacen.IdCg,
                IdTipo = tipo.Id,
                IdEstado = 0,
                Nombre = nombre,
                IdAlmacen = _almacen.Id,
                IdExpediente = _expediente.Id
            }.Insertar(_contexto);
            _salida = Releer();

            _informe.Dato($"salida de obra '{_salida.Referencia}' (id {_salida.Id})");
            _informe.Comprobar(_salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion), "la salida está en cumplimentación", $"está en '{_salida.Estado(_contexto).Nombre}'");
            _informe.Comprobar(_salida.SolicitadoEl is null && _salida.EntregarlaEl is null,
                "sin indicar fechas, quedan vacías (la de solicitud se asigna al solicitarla o al empezar a servirla)", $"solicitado el {_salida.SolicitadoEl:dd/MM/yyyy}, entregarla el {_salida.EntregarlaEl:dd/MM/yyyy}");
        }

        private LineaDeUnaSalidaDeObraDtm AnadirLinea(UnitarioDtm material, decimal cantidad)
        {
            _informe.Paso($"Añadir {cantidad:0.####} de '{material.Nombre}'");
            var orden = (Lineas().Max(l => (int?)l.Orden) ?? 0) + ExtensorDeSalidasDeObra.IncrementarOrdenEn(_contexto);
            var linea = new LineaDeUnaSalidaDeObraDtm
            {
                IdElemento = _salida.Id,
                Orden = orden,
                IdUnitario = material.Id,
                Cantidad = cantidad
            }.Insertar(_contexto);
            linea = _contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(linea.Id, usarLaCache: false);
            _informe.Comprobar(linea.ServidaEl is null, "sin fecha de servida: se servirá el día en que se sirva", $"servida el {linea.ServidaEl:dd/MM/yyyy}");
            _informe.Comprobar(!linea.Servida(_contexto) && linea.Precio == 0, "la línea está pendiente y sin precio de salida");
            return linea;
        }

        private void ComprobarElStockDeLasLineas(LineaDeUnaSalidaDeObraDtm linea1, decimal stock1, LineaDeUnaSalidaDeObraDtm linea2, decimal stock2)
        {
            _informe.Paso("Cada línea muestra el stock del material a la fecha en que sale (hoy si no tiene fecha de servida)");
            var salida = Releer();
            _informe.Comprobar(linea1.StockALaEntrega(_contexto, salida) == stock1, $"línea {linea1.Orden}: stock {stock1:0.####}", $"muestra {linea1.StockALaEntrega(_contexto, salida):0.####}");
            _informe.Comprobar(linea2.StockALaEntrega(_contexto, salida) == stock2, $"línea {linea2.Orden}: stock {stock2:0.####}", $"muestra {linea2.StockALaEntrega(_contexto, salida):0.####}");
            if (linea1.Cantidad > stock1)
                _informe.Dato($"en la línea {linea1.Orden} se pide más de lo que hay: no se podrá servir entera sin una compra previa");
        }

        private void NoSeAdmitenServiciosNiSalidasFuturas()
        {
            _informe.Paso("No se pueden pedir servicios ni fijar una salida posterior a hoy");
            EsperarError("una línea que sale mañana", () => new LineaDeUnaSalidaDeObraDtm
            {
                IdElemento = _salida.Id,
                Orden = 900,
                IdUnitario = _material1.Id,
                Cantidad = 1,
                ServidaEl = DateTime.Today.AddDays(1)
            }.Insertar(_contexto), "posterior a hoy");

            var servicio = _contexto.Set<UnitarioDtm>()
                .FirstOrDefault(u => _contexto.Set<NaturalezaDtm>().Any(n => n.Id == u.IdNaturaleza && n.Clase != enumClaseUnitario.Material));
            if (servicio is null)
            {
                _informe.Dato("no hay ningún unitario que no sea material para comprobarlo");
                return;
            }
            EsperarError($"una línea del servicio '{servicio.Nombre}'", () => new LineaDeUnaSalidaDeObraDtm
            {
                IdElemento = _salida.Id,
                Orden = 910,
                IdUnitario = servicio.Id,
                Cantidad = 1
            }.Insertar(_contexto), "no es un material");
        }

        // la salida del almacén de la línea (consumo) y, si se preasienta, su preasiento; la línea guarda la fecha y el precio de salida
        private void ComprobarLaSalidaDeLaLinea(int idLinea, decimal cantidad)
        {
            var linea = _contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(idLinea, usarLaCache: false);
            var salidas = _contexto.Set<MovimientoDeAlmacenDtm>().Where(m => m.IdLineaDeSalidaDeObra == idLinea).ToList();
            if (!_informe.Comprobar(salidas.Count == 1, $"línea {linea.Orden}: una salida del almacén", $"hay {salidas.Count}"))
                return;

            var movimiento = salidas[0];
            _informe.Comprobar(movimiento.TipoDeMovimiento(_contexto).Nombre == enumTiposDeMovimiento.Consumo.Descripcion(), "la salida es de tipo consumo", $"es '{movimiento.TipoDeMovimiento(_contexto).Nombre}'");
            _informe.Comprobar(movimiento.Cantidad == cantidad, $"salen {cantidad:0.####}", $"salen {movimiento.Cantidad:0.####}");
            _informe.Comprobar(linea.Servida(_contexto) && linea.ServidaEl?.Date == movimiento.RealizadoEl.Date, "la línea guarda la fecha de salida");
            _informe.Comprobar(linea.Precio == movimiento.Precio, "la línea guarda el precio de salida (el precio medio)", $"línea {linea.Precio:N4}, movimiento {movimiento.Precio:N4}");
            _informe.Dato(movimiento.IdPreasiento is null ? "sin preasiento (la sociedad no los usa o el almacén usa la variación)" : $"preasiento {movimiento.IdPreasiento}");
        }

        private void ComprobarElSobrante(SobranteDeObraDtm sobrante, int idLinea)
        {
            var linea = _contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(idLinea, usarLaCache: false);
            _informe.Comprobar(sobrante.DevueltoEl.Date == linea.ServidaEl?.Date, "se devuelve por defecto en la fecha de salida");
            _informe.Comprobar(sobrante.Precio == linea.Precio, "al precio de salida de la línea", $"sobrante {sobrante.Precio:N4}, línea {linea.Precio:N4}");
            var entradas = _contexto.Set<MovimientoDeAlmacenDtm>().Where(m => m.IdSobranteDeObra == sobrante.Id).ToList();
            _informe.Comprobar(entradas.Count == 1 && entradas[0].TipoDeMovimiento(_contexto).Nombre == enumTiposDeMovimiento.DevConsumo.Descripcion(),
                "una entrada en el almacén de tipo devolución de consumo", $"hay {entradas.Count}");
        }

        private void ComprobarLasCifras(decimal solicitado, decimal servido, decimal devuelto, decimal pendienteEsperado)
        {
            _informe.Paso("Cifras de la cabecera y gastos del expediente");
            ServicioDeCaches.EliminarTodas();
            var salida = Releer();
            _informe.Comprobar(salida.Solicitado(_contexto) == solicitado, $"solicitado {solicitado:0.####}", $"es {salida.Solicitado(_contexto):0.####}");
            _informe.Comprobar(salida.Servido(_contexto) == servido, $"servido {servido:0.####}", $"es {salida.Servido(_contexto):0.####}");
            _informe.Comprobar(salida.Devuelto(_contexto) == devuelto, $"devuelto {devuelto:0.####}", $"es {salida.Devuelto(_contexto):0.####}");
            _informe.Comprobar(salida.Pendiente(_contexto) == pendienteEsperado, $"pendiente {pendienteEsperado:0.####}", $"es {salida.Pendiente(_contexto):0.####}");

            var enObra = salida.ValorEnObra(_contexto);
            var entregado = _expediente.EntregadoDesdeAlmacenes(_contexto);
            _informe.Comprobar(entregado >= enObra, $"el expediente suma en sus gastos lo que está en la obra ({enObra:N2})", $"entregado desde almacenes {entregado:N2}");
        }

        //------------------------------------------------------------------------------------------------------------ ayudas

        // Lo que hace el usuario web: el administrador sin su rol (sin la característica de almacenero). Sólo para comprobar reglas que
        // fallan antes de grabar
        private void ComoUsuarioWeb(Action comprobaciones)
        {
            var quitado = _contexto.QuitarRolDeAdministrador();
            ExtensorDeCaracteristicas.EliminarCacheDeCaracteristicas();
            try
            {
                if (_contexto.EsAlmacenero())
                {
                    _informe.Comprobar(false, "el usuario de la prueba no ha de tener la característica de almacenero",
                        $"el usuario {_contexto.DatosDeConexion.Login} tiene '{ServicioDeDatos.Seguridad.ClaseDePermiso.NombreDelPermiso(ServicioDeDatos.Seguridad.enumCaracteristica.Almacenero)}' por un puesto: no se pueden comprobar las reglas del usuario web");
                    return;
                }
                comprobaciones();
            }
            finally
            {
                if (quitado) _contexto.AsignarRolDeAdministrador();
                ExtensorDeCaracteristicas.EliminarCacheDeCaracteristicas();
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
                _informe.Comprobar(mensaje.Contains(contiene, StringComparison.CurrentCultureIgnoreCase), $"{que}: da error", $"error inesperado: {e.Message}");
            }
        }

        private List<LineaDeUnaSalidaDeObraDtm> Lineas() => _contexto.Set<LineaDeUnaSalidaDeObraDtm>().Where(l => l.IdElemento == _salida.Id).ToList();

        private decimal Stock(UnitarioDtm material) =>
            ExtensorDeAlmacenes.UltimoMovimientoHasta(_contexto, _almacen.Id, material.Id, DateTime.MaxValue)?.Stock ?? 0;

        private SalidaDeObraDtm Releer() => _contexto.SeleccionarPorId<SalidaDeObraDtm>(_salida.Id, usarLaCache: false);
    }
}
