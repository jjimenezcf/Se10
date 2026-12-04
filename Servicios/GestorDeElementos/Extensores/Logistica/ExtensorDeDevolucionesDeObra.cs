using Gestor.Errores;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Expediente;
using ServicioDeDatos.Logistica;
using ServicioDeDatos.MaestrosTecnico;
using ServicioDeDatos.Seguridad;
using System;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestorDeElementos.Extensores
{
    // Lógica de las devoluciones de obra (negocio DevolucionObra, prefijo DDO): material que vuelve de la obra de un expediente a un almacén,
    // al revés que la salida de obra (ver ExtensorDeSalidasDeObra).
    //   DDO: En cumplimentación --(DDO: Cancelar)--> DDO: Cancelado
    //   DDO: En cumplimentación --(DDO: Enviar)--> DDO: Enviado --(DDO: Rechazar)--> DDO: Cancelado
    //   DDO: Recibiendo --(DDO: Cerrar)--> DDO: Cerrado
    // y, del sistema, una por cada cambio de etapa (sus nombres sólo están en InzDevolucionesDeObra; aquí se transita por etapas, ver
    // PasarARecibiendo):
    //   DDO_Etapa_Cumplimentacion --> DDO_Etapa_Enviado --> DDO_Etapa_Recibiendo --> DDO_Etapa_Cerrado
    // Recibir, añadir líneas una vez enviada y anular recepciones lo hace sólo quien tiene la característica de almacenero (ver
    // ExtensorDeCaracteristicas); quien no la tiene cumplimenta la devolución y la envía al almacén con DDO: Enviar.
    // Cada línea recibida tiene su entrada en el almacén (tipo de movimiento Devolución de consumo) valorada al precio medio ponderado del
    // material en la obra (ver PrecioMedioEnObra), con su preasiento si procede (ver ExtensorDePreasientos.PreasentarDevolucionDeObra) y el
    // barrido de los movimientos posteriores. Lo recibido se descuenta de los gastos del expediente (ver DevueltoDesdeLaObra)
    public static class ExtensorDeDevolucionesDeObra
    {
        // Al empezar a recibir (todo o una línea) la devolución ha de estar recibiéndose: desde cumplimentación pasa por enviado y de ahí a
        // recibiendo, cada paso con la transición del sistema que cambia de etapa (TransitarALaEtapa, nunca por el nombre de la transición: los
        // nombres se definen en el inicializador y pueden cambiar); si ya se está recibiendo no transita
        private static DevolucionDeObraDtm PasarARecibiendo(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
        {
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion))
                devolucion = devolucion.TransitarALaEtapa(contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado.EstadosDeLaEtapa());
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado))
                devolucion = devolucion.TransitarALaEtapa(contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo.EstadosDeLaEtapa());
            return devolucion;
        }

        // Recibido todo, la devolución se cierra con la transición del sistema de recibiendo a cerrado
        private static DevolucionDeObraDtm Cerrar(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
            => devolucion.TransitarALaEtapa(contexto, enumEtapasDeDevolucionDeObra.DDO_Etapa_Cerrado.EstadosDeLaEtapa());

        // Sólo el almacenero recibe y anula recepciones; a quien no lo es se le dice por qué y, si la devolución está en cumplimentación, que
        // la envíe al almacén
        public static void ValidarQueEsAlmacenero(this DevolucionDeObraDtm devolucion, ContextoSe contexto, string accion)
        {
            if (contexto.EsAlmacenero())
                return;
            var motivo = $"No puede {accion}: sólo lo puede hacer quien tiene la característica de almacenero ('{enumCaracteristica.Almacenero.NombreDelPermiso()}')";
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion))
                motivo += ". Cuando termine de cumplimentarla, envíela al almacén con la transición 'DDO: Enviar'";
            GestorDeErrores.Emitir(motivo);
        }

        public static int IncrementarOrdenEn(ContextoSe contexto)
        {
            var incremento = enumNegocio.DevolucionObra.LeerCrearParametro(contexto, enumParametrosDeDevolucionesDeObra.DDO_IncrementarOrdenEn, "10");
            if (incremento is null || incremento.Valor.Entero() == 0)
                GestorDeErrores.Emitir($"Ha de definir el parámetro '{enumParametrosDeDevolucionesDeObra.DDO_IncrementarOrdenEn}' del negocio de '{enumNegocio.DevolucionObra.Singular()}' con un valor mayor de 0");
            return incremento.Valor.Entero();
        }

        //------------------------------------------------------------------------------------------------------------- accesores

        public static AlmacenDtm Almacen(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
        {
            if (devolucion.Almacen is not null && devolucion.IdAlmacen == devolucion.Almacen.Id)
                return devolucion.Almacen;
            return devolucion.Almacen = contexto.SeleccionarPorId<AlmacenDtm>(devolucion.IdAlmacen);
        }

        public static ExpedienteDtm Expediente(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
        {
            if (devolucion.IdExpediente is null)
                GestorDeErrores.Emitir($"La {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' no tiene expediente");
            if (devolucion.Expediente is not null && devolucion.IdExpediente == devolucion.Expediente.Id)
                return devolucion.Expediente;
            return devolucion.Expediente = contexto.SeleccionarPorId<ExpedienteDtm>((int)devolucion.IdExpediente);
        }

        public static DevolucionDeObraDtm DevolucionDeObra(this LineaDeUnaDevolucionDeObraDtm linea, ContextoSe contexto) => linea.DetalleDe<DevolucionDeObraDtm>(contexto);

        public static UnitarioDtm Unitario(this LineaDeUnaDevolucionDeObraDtm linea, ContextoSe contexto)
        {
            if (linea.Unitario is not null && linea.IdUnitario == linea.Unitario.Id)
                return linea.Unitario;
            return linea.Unitario = contexto.SeleccionarPorId<UnitarioDtm>(linea.IdUnitario);
        }

        public static string Expresion(this LineaDeUnaDevolucionDeObraDtm linea, ContextoSe contexto) => $"{linea.Orden}: {linea.Unitario(contexto).Expresion}";

        // Entrada en el almacén de la línea recibida, o null
        public static MovimientoDeAlmacenDtm EntradaEnElAlmacen(this LineaDeUnaDevolucionDeObraDtm linea, ContextoSe contexto)
            => contexto.Set<MovimientoDeAlmacenDtm>().FirstOrDefault(m => m.IdLineaDeDevolucionDeObra == linea.Id);

        //------------------------------------------------------------------------------------------------------------- cifras de la cabecera

        public static decimal ADevolver(this DevolucionDeObraDtm devolucion, ContextoSe contexto) => devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto).Sum(l => l.Cantidad);
        public static decimal Recibido(this DevolucionDeObraDtm devolucion, ContextoSe contexto) => devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto).Where(l => l.Recibida).Sum(l => l.Cantidad);
        public static decimal Pendiente(this DevolucionDeObraDtm devolucion, ContextoSe contexto) => devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto).Where(l => !l.Recibida).Sum(l => l.Cantidad);

        // valor de lo recibido en el almacén, al precio de cada línea
        public static decimal ValorDevuelto(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
            => Math.Round(devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto).Where(l => l.Recibida).Sum(l => l.Importe), 2);

        // Cifras de la cabecera en euros: lo recibido a su precio de entrada en el almacén, lo pendiente al precio medio del material en la
        // obra hoy (al que entraría) y lo que se devuelve (recibido + pendiente)
        public static (decimal aDevolver, decimal recibido, decimal pendiente) ValoresDeLaCabecera(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
        {
            var lineas = devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto);
            var recibido = lineas.Where(l => l.Recibida).Sum(l => l.Importe);
            var idExpediente = devolucion.IdExpediente ?? 0;
            var pendiente = lineas.Where(l => !l.Recibida)
                .Sum(l => l.Cantidad * (idExpediente > 0 ? PrecioMedioEnObra(contexto, idExpediente, l.IdUnitario, DateTime.Today) ?? 0 : 0));
            return (recibido + pendiente, recibido, pendiente);
        }

        // Lo devuelto desde la obra del expediente a los almacenes (lo recibido, a su precio): resta de sus gastos (ver ExtensorDeExpedientes.Gastos)
        public static decimal DevueltoDesdeLaObra(this ExpedienteDtm expediente, ContextoSe contexto)
        {
            var devuelto = contexto.Set<LineaDeUnaDevolucionDeObraDtm>()
                .Where(l => l.IdMovimientoDeAlmacen != null && contexto.Set<DevolucionDeObraDtm>().Any(d => d.Id == l.IdElemento && d.IdExpediente == expediente.Id))
                .Sum(l => (decimal?)(l.Cantidad * l.Precio)) ?? 0;
            return Math.Round(devuelto, 2);
        }

        private static void OlvidarGastosDelExpediente(this DevolucionDeObraDtm devolucion)
        {
            if (devolucion.IdExpediente is not null)
                ServicioDeCaches.EliminarElemento(CacheDe.Exp_Gastos, devolucion.IdExpediente.ToString());
        }

        //------------------------------------------------------------------------------------------------------------- material en la obra

        // Lo que ha entrado de un material en la obra de un expediente hasta una fecha (incluida), en cantidad e importe:
        //  - desde los almacenes: lo servido en las salidas de obra a su precio de salida, menos sus sobrantes devueltos
        //  - por compras directas: lo recepcionado de los pedidos en el expediente a su precio y descuento, menos lo devuelto al proveedor
        private static (decimal cantidad, decimal importe) EntradasEnObra(ContextoSe contexto, int idExpediente, int idUnitario, DateTime fecha)
        {
            var entradas = EntradasEnObraPorOrigen(contexto, idExpediente, idUnitario, fecha);
            return (entradas.recepcionado + entradas.entregado, entradas.importe);
        }

        // Como EntradasEnObra, separando lo recepcionado de los pedidos (menos lo devuelto al proveedor) de lo entregado desde los almacenes
        // (menos sus sobrantes)
        private static (decimal recepcionado, decimal entregado, decimal importe) EntradasEnObraPorOrigen(ContextoSe contexto, int idExpediente, int idUnitario, DateTime fecha)
        {
            var hasta = fecha.Date.AddDays(1).AddTicks(-1);

            var servidas = contexto.Set<LineaDeUnaSalidaDeObraDtm>()
                .Where(l => l.IdUnitario == idUnitario && l.IdMovimientoDeAlmacen != null && l.MovimientoDeAlmacen.RealizadoEl <= hasta
                         && contexto.Set<SalidaDeObraDtm>().Any(s => s.Id == l.IdElemento && s.IdExpediente == idExpediente))
                .Select(l => new { l.Cantidad, l.Precio })
                .ToList();

            var sobrantes = contexto.Set<SobranteDeObraDtm>()
                .Where(s => s.DevueltoEl <= hasta
                         && contexto.Set<LineaDeUnaSalidaDeObraDtm>().Any(l => l.Id == s.IdLinea && l.IdUnitario == idUnitario)
                         && contexto.Set<SalidaDeObraDtm>().Any(x => x.Id == s.IdElemento && x.IdExpediente == idExpediente))
                .Select(s => new { s.Cantidad, s.Precio })
                .ToList();

            var recepciones = contexto.Set<RecepcionDeLineaDtm>()
                .Where(r => r.IdExpediente == idExpediente && r.RecepcionadaEl <= hasta
                         && contexto.Set<LineaDeUnPedidoDtm>().Any(l => l.Id == r.IdLinea && l.IdUnitario == idUnitario))
                .Select(r => new { r.Id, r.Cantidad, r.Precio, r.Descuento })
                .ToList();

            var idsDeRecepcion = recepciones.Select(r => r.Id).ToList();
            var devueltoAlProveedor = idsDeRecepcion.Count == 0
                ? new Dictionary<int, decimal>()
                : contexto.Set<DevolucionDeEntregaDtm>()
                    .Where(d => idsDeRecepcion.Contains(d.IdLineaDeRecepcion) && d.DevueltaEl <= hasta)
                    .GroupBy(d => d.IdLineaDeRecepcion)
                    .Select(g => new { IdRecepcion = g.Key, Cantidad = g.Sum(d => d.Cantidad) })
                    .ToDictionary(x => x.IdRecepcion, x => x.Cantidad);

            var entregado = servidas.Sum(l => l.Cantidad) - sobrantes.Sum(s => s.Cantidad);
            var importe = servidas.Sum(l => l.Cantidad * l.Precio) - sobrantes.Sum(s => s.Cantidad * s.Precio);
            decimal recepcionado = 0;
            foreach (var recepcion in recepciones)
            {
                var neta = recepcion.Cantidad - (devueltoAlProveedor.TryGetValue(recepcion.Id, out var devuelta) ? devuelta : 0);
                recepcionado += neta;
                importe += neta * recepcion.Precio * (1 - (recepcion.Descuento ?? 0) / 100);
            }
            return (recepcionado, entregado, importe);
        }

        // Lo ya devuelto de un material desde la obra de un expediente a los almacenes con devoluciones de obra hasta una fecha (lo recibido,
        // sin contar la línea indicada)
        private static decimal DevueltoConDevolucionesDeObra(ContextoSe contexto, int idExpediente, int idUnitario, DateTime fecha, int idLineaExcluida)
        {
            var hasta = fecha.Date.AddDays(1).AddTicks(-1);
            return contexto.Set<LineaDeUnaDevolucionDeObraDtm>()
                .Where(l => l.Id != idLineaExcluida && l.IdUnitario == idUnitario && l.IdMovimientoDeAlmacen != null && l.MovimientoDeAlmacen.RealizadoEl <= hasta
                         && contexto.Set<DevolucionDeObraDtm>().Any(d => d.Id == l.IdElemento && d.IdExpediente == idExpediente))
                .Sum(l => (decimal?)l.Cantidad) ?? 0;
        }

        // Precio medio ponderado de un material en la obra de un expediente a una fecha: el importe de lo que ha entrado en ella entre la
        // cantidad (ver EntradasEnObra). Lo devuelto desde la obra con devoluciones de obra sale a ese mismo precio, así que no lo cambia.
        // null si no ha entrado nada
        public static decimal? PrecioMedioEnObra(ContextoSe contexto, int idExpediente, int idUnitario, DateTime fecha)
        {
            var (cantidad, importe) = EntradasEnObra(contexto, idExpediente, idUnitario, fecha);
            return cantidad <= 0 ? null : Math.Round(importe / cantidad, 6);
        }

        // Cantidad de un material en la obra de un expediente a una fecha: lo que ha entrado (ver EntradasEnObra) menos lo recibido en los
        // almacenes con devoluciones de obra hasta esa fecha (sin contar la línea que se está recibiendo)
        public static decimal CantidadEnObra(ContextoSe contexto, int idExpediente, int idUnitario, DateTime fecha, int idLineaExcluida = 0)
        {
            var (entrado, _) = EntradasEnObra(contexto, idExpediente, idUnitario, fecha);
            return entrado - DevueltoConDevolucionesDeObra(contexto, idExpediente, idUnitario, fecha, idLineaExcluida);
        }

        /// <summary>
        /// Nunca se devuelve de la obra de un expediente más de lo que hay en ella: la cantidad a devolver de un material no puede superar lo
        /// recepcionado de los pedidos en el expediente (menos lo devuelto al proveedor) más lo entregado desde los almacenes (menos los
        /// sobrantes) menos lo ya devuelto con devoluciones de obra, todo hasta la fecha de la devolución. Lo usan las líneas al guardarse (con
        /// su cantidad) y la recepción (con lo que se devuelve del material en todas las líneas pendientes)
        /// </summary>
        public static void ValidarCantidadDevuelta(ContextoSe contexto, DevolucionDeObraDtm devolucion, int idUnitario, decimal cantidad, DateTime fecha, int idLineaExcluida = 0)
        {
            var idExpediente = (int)devolucion.IdExpediente;
            var (recepcionado, entregado, _) = EntradasEnObraPorOrigen(contexto, idExpediente, idUnitario, fecha);
            var devuelto = DevueltoConDevolucionesDeObra(contexto, idExpediente, idUnitario, fecha, idLineaExcluida);
            var enObra = recepcionado + entregado - devuelto;
            if (cantidad <= enObra)
                return;

            var formato = ExtensorDeAlmacenes.FormatoDeCantidad(cantidad);
            var unitario = contexto.SeleccionarPorId<UnitarioDtm>(idUnitario);
            GestorDeErrores.Emitir($"No se pueden devolver {cantidad.ToString(formato)} de '{unitario.Expresion}' de la obra del expediente '{devolucion.Expediente(contexto).Referencia}': " +
                $"el {fecha:dd/MM/yyyy} hay {enObra.ToString(formato)} (recepcionado de pedidos {recepcionado.ToString(formato)} + entregado desde almacenes {entregado.ToString(formato)} " +
                $"- ya devuelto {devuelto.ToString(formato)})");
        }

        // De una línea: a su fecha de recepción si está recibida, si no a la fecha a la que se recibiría
        public static decimal? EnObra(this LineaDeUnaDevolucionDeObraDtm linea, ContextoSe contexto, DevolucionDeObraDtm devolucion)
            => devolucion.IdExpediente is null ? null
             : CantidadEnObra(contexto, (int)devolucion.IdExpediente, linea.IdUnitario, linea.FechaDelMovimiento(contexto) ?? devolucion.FechaDeRecepcion(), linea.Id);

        public static decimal? PrecioPrevisto(this LineaDeUnaDevolucionDeObraDtm linea, ContextoSe contexto, DevolucionDeObraDtm devolucion)
            => linea.Recibida ? linea.Precio
             : devolucion.IdExpediente is null ? null
             : PrecioMedioEnObra(contexto, (int)devolucion.IdExpediente, linea.IdUnitario, devolucion.FechaDeRecepcion());

        /// <summary>
        /// Lo que hay de un material en la obra de un expediente a una fecha (lo que ha entrado, por compras directas y desde los almacenes,
        /// menos lo devuelto) y el precio medio ponderado al que está, que es al que entraría en el almacén si se devolviera ese día (null si no
        /// ha entrado nada). Lo usa la modal de las líneas para proponer la cantidad y mostrar el precio de entrada (ver
        /// GestorDeDevolucionesDeObra.ObtenerStockyPmp)
        /// </summary>
        public static (decimal stock, decimal? pmp) StockYPmpEnObra(ContextoSe contexto, int idExpediente, int idUnitario, DateTime fecha)
            => (CantidadEnObra(contexto, idExpediente, idUnitario, fecha), PrecioMedioEnObra(contexto, idExpediente, idUnitario, fecha));

        //------------------------------------------------------------------------------------------------------------- validaciones

        // El expediente ha de estar en la etapa en la que se le pueden asociar presupuestos o en ejecución
        public static void ValidarExpediente(this DevolucionDeObraDtm devolucion, ContextoSe contexto, string accion)
        {
            var expediente = devolucion.Expediente(contexto);
            if (!expediente.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeExpedientes> { enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos, enumEtapasDeExpedientes.EXP_Etapa_Ejecucion }))
                GestorDeErrores.Emitir($"No se puede {accion}: el expediente '{expediente.Referencia}' no está en una etapa en la que se le puedan asociar presupuestos ni en ejecución");
        }

        // El expediente y el almacén han de ser de la misma sociedad: la entrada se preasienta en la sociedad del almacén contra la cuenta de
        // consumo del tipo del expediente
        public static void ValidarSociedad(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
        {
            var sociedadDelAlmacen = devolucion.Almacen(contexto).Sociedad(contexto);
            var sociedadDelExpediente = devolucion.Expediente(contexto).Sociedad(contexto);
            if (sociedadDelAlmacen.Id != sociedadDelExpediente.Id)
                GestorDeErrores.Emitir($"El almacén '{devolucion.Almacen(contexto).Expresion}' es de la sociedad '{sociedadDelAlmacen.Expresion}' y el expediente '{devolucion.Expediente(contexto).Referencia}' de '{sociedadDelExpediente.Expresion}': han de ser de la misma sociedad");
        }

        // Fecha en la que entran en el almacén las líneas que se reciben: la "Devuelto el" de la cabecera (una devolución tiene una sola fecha)
        // si no es posterior a hoy, si no hoy
        public static DateTime FechaDeRecepcion(this DevolucionDeObraDtm devolucion)
        {
            var hoy = DateTime.Today;
            var devueltoEl = devolucion.DevueltoEl?.Date;
            return devueltoEl is not null && devueltoEl <= hoy ? (DateTime)devueltoEl : hoy;
        }

        // "Devuelto el" no puede ser anterior o igual al último cierre contable de la sociedad del almacén (al crear o cuando cambia)
        public static void ValidarFechaDeDevolucion(this DevolucionDeObraDtm devolucion, ContextoSe contexto, DevolucionDeObraDtm enBd)
        {
            var devueltoEl = devolucion.DevueltoEl?.Date;
            if (devueltoEl is null || (enBd is not null && enBd.DevueltoEl?.Date == devueltoEl))
                return;
            var cierre = devolucion.Almacen(contexto).FechaDelUltimoCierreContable(contexto);
            if (cierre is not null && devueltoEl <= cierre)
                GestorDeErrores.Emitir($"La fecha de devolución ({devueltoEl:dd/MM/yyyy}) no puede ser anterior al último cierre contable de la sociedad del almacén ({cierre:dd/MM/yyyy})");
        }

        // La entrada de una línea sólo se crea o se anula si es posterior al último cierre contable de la sociedad del almacén y su preasiento
        // no está contabilizado; si no, hay que hacer una nueva salida o devolución de obra
        private static void ValidarPeriodoAbierto(DevolucionDeObraDtm devolucion, ContextoSe contexto, DateTime fecha, MovimientoDeAlmacenDtm movimiento, string accion)
        {
            var cierre = devolucion.Almacen(contexto).FechaDelUltimoCierreContable(contexto);
            if (cierre is not null && fecha.Date <= cierre.Value)
                GestorDeErrores.Emitir($"No se puede {accion}: hay un cierre contable el {cierre.Value:dd/MM/yyyy} posterior o igual a la fecha del movimiento ({fecha:dd/MM/yyyy})");

            var contabilizado = movimiento?.PreasientoContabilizado(contexto);
            if (contabilizado is not null)
                GestorDeErrores.Emitir($"No se puede {accion}: el preasiento '{contabilizado.Referencia}' del movimiento de almacén '{movimiento.Referencia(contexto)}' está contabilizado. " +
                    $"Haga una nueva {enumNegocio.SalidaObra.Singular(true)}");
        }

        // Sólo se devuelve material (unitarios cuya naturaleza es de la clase Material): los servicios no entran en el almacén
        public static void ValidarQueEsUnMaterial(this LineaDeUnaDevolucionDeObraDtm linea, ContextoSe contexto)
        {
            var unitario = contexto.SeleccionarPorId<UnitarioDtm>(linea.IdUnitario);
            var clase = contexto.SeleccionarPorId<NaturalezaDtm>(unitario.IdNaturaleza).Clase;
            if (clase != enumClaseUnitario.Material)
                GestorDeErrores.Emitir($"El unitario '{unitario.Expresion}' no es un material (su naturaleza es de la clase '{clase.Descripcion()}'): en una {enumNegocio.DevolucionObra.Singular(true)} sólo se devuelve material, no servicios");
        }

        // Como mucho se devuelve lo que hay del material en la obra a la fecha (ver ValidarCantidadDevuelta)
        public static void ValidarCantidadDevuelta(this LineaDeUnaDevolucionDeObraDtm linea, ContextoSe contexto, DevolucionDeObraDtm devolucion, DateTime fecha)
            => ValidarCantidadDevuelta(contexto, devolucion, linea.IdUnitario, linea.Cantidad, fecha, linea.Id);

        // Las líneas pendientes se añaden, modifican o borran en cumplimentación (quien la cumplimenta) y, una vez enviada y mientras se
        // recibe, sólo el almacenero
        public static void ValidarQueSePuedenCambiarLasLineas(this DevolucionDeObraDtm devolucion, ContextoSe contexto, string operacion)
        {
            if (devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion))
                return;
            if (!devolucion.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeDevolucionDeObra> { enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado, enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo }))
                GestorDeErrores.Emitir($"Las líneas de la {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' no se pueden {operacion}: no está en cumplimentación, enviada ni recibiéndose");
            devolucion.ValidarQueEsAlmacenero(contexto, $"{operacion} líneas de la {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' una vez enviada");
        }

        // Check "Dar por devuelto" al crear una línea: la recepción la da sólo el almacenero que además puede gestionar la devolución recibiéndose
        // (quien crea la línea puede tener permiso al estado inicial y no al de recibiendo). Se valida antes de grabar la línea
        public static void ValidarQuePuedeDarLaRecepcion(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
        {
            if (!contexto.EsAlmacenero())
                GestorDeErrores.Emitir($"Ha de ser almacenero (característica '{enumCaracteristica.Almacenero.NombreDelPermiso()}') para poder dar la recepción de la línea en el almacén: créela sin marcar 'Dar por devuelto'");
            if (contexto.DatosDeConexion.EsAdministrador)
                return;
            var negocio = enumNegocio.DevolucionObra;
            var gestionaRecibiendo = enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo.Lista()
                .Any(idEstado => ApiDePermisos.HayPermisosDeEstado(contexto, negocio, negocio.Estado(contexto, idEstado)));
            if (!gestionaRecibiendo)
                GestorDeErrores.Emitir($"Para poder dar la recepción de la línea ha de ser almacenero y gestionar la {negocio.Singular(true)} '{devolucion.Referencia}' cuando se está recibiendo (permiso al estado de la etapa '{enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo.Nombre()}')");
        }

        // Se recibe en cumplimentación, enviada o recibiéndose (cerrado o cancelado no se toca), y sólo el almacenero
        private static void ValidarQueSePuedeRecibir(DevolucionDeObraDtm devolucion, ContextoSe contexto, string accion)
        {
            if (!devolucion.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeDevolucionDeObra> { enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion, enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado, enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo }))
                GestorDeErrores.Emitir($"No se puede {accion}: la {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' no está en cumplimentación, enviada ni recibiéndose");
            devolucion.ValidarQueEsAlmacenero(contexto, accion);
        }

        //------------------------------------------------------------------------------------------------------------- recibir

        /// <summary>
        /// Opción "Recibir" del menú de edición (sólo el almacenero): recibe todas las líneas pendientes a la fecha de recepción (ver
        /// FechaDeRecepcion) y cierra el documento: pasa a recibiendo (ver PasarARecibiendo) y, recibido todo, de recibiendo a cerrado, siempre
        /// con las transiciones del sistema que cambian de etapa. Si ya se está recibiendo sólo recibe lo pendiente y lo cierra. Si de algún
        /// material se devuelve más de lo que hay en la obra no se recibe nada. Devuelve la devolución releída
        /// </summary>
        public static DevolucionDeObraDtm RecibirTodo(ContextoSe contexto, DevolucionDeObraDtm devolucion)
        {
            ValidarQueSePuedeRecibir(devolucion, contexto, "recibir");
            var pendientes = devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto, usarLaCache: false).Where(l => !l.Recibida).OrderBy(l => l.Orden).ToList();
            if (pendientes.Count == 0 && devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto).Count == 0)
                GestorDeErrores.Emitir($"La {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' no tiene líneas, no se puede recibir");
            devolucion.ValidarExpediente(contexto, "recibir");
            devolucion.ValidarSociedad(contexto);

            // todas las líneas entran a la fecha de la devolución (ver FechaDeRecepcion)
            var fecha = devolucion.FechaDeRecepcion();
            ValidarPeriodoAbierto(devolucion, contexto, fecha, null, $"recibir el {fecha:dd/MM/yyyy}");

            // lo que hay en la obra se valida por material, acumulando lo que se devuelve de él en varias líneas
            foreach (var grupo in pendientes.GroupBy(l => l.IdUnitario))
                ValidarCantidadDevuelta(contexto, devolucion, grupo.Key, grupo.Sum(l => l.Cantidad), fecha);

            devolucion = devolucion.PasarARecibiendo(contexto);

            var entradas = new List<string>();
            foreach (var linea in pendientes)
                entradas.Add(RecibirLaLinea(contexto, devolucion, linea, fecha));

            if (entradas.Count > 0)
                devolucion.CrearTraza(contexto, "Devolución recibida", $"{contexto.Usuario.Expresion} ha recibido el {fecha:dd/MM/yyyy} en el almacén '{devolucion.Almacen(contexto).Expresion}' desde la obra del expediente '{devolucion.Expediente(contexto).Referencia}':{Environment.NewLine}{string.Join(Environment.NewLine, entradas)}");

            devolucion = contexto.SeleccionarPorId<DevolucionDeObraDtm>(devolucion.Id, usarLaCache: false);
            devolucion = devolucion.Cerrar(contexto);
            devolucion.OlvidarGastosDelExpediente();
            return contexto.SeleccionarPorId<DevolucionDeObraDtm>(devolucion.Id, usarLaCache: false);
        }

        /// <summary>
        /// Check "Recibir" de una línea: entra toda la línea en el almacén a la fecha de recepción. Si la devolución está en cumplimentación o
        /// enviada pasa a recibiendo (ver PasarARecibiendo). Devuelve la devolución releída
        /// </summary>
        public static DevolucionDeObraDtm RecibirLinea(ContextoSe contexto, int idLinea)
        {
            var linea = contexto.SeleccionarPorId<LineaDeUnaDevolucionDeObraDtm>(idLinea, usarLaCache: false);
            var devolucion = contexto.SeleccionarPorId<DevolucionDeObraDtm>(linea.IdElemento, usarLaCache: false);
            ValidarQueSePuedeRecibir(devolucion, contexto, "recibir la línea");
            if (linea.Recibida)
                GestorDeErrores.Emitir($"La línea {linea.Orden} ya se recibió el {linea.FechaDelMovimiento(contexto):dd/MM/yyyy}");
            devolucion.ValidarExpediente(contexto, "recibir la línea");
            devolucion.ValidarSociedad(contexto);

            var fecha = devolucion.FechaDeRecepcion();
            ValidarPeriodoAbierto(devolucion, contexto, fecha, null, $"recibir el {fecha:dd/MM/yyyy}");
            linea.ValidarCantidadDevuelta(contexto, devolucion, fecha);

            devolucion = devolucion.PasarARecibiendo(contexto);

            var traza = RecibirLaLinea(contexto, devolucion, linea, fecha);
            devolucion.CrearTraza(contexto, "Línea recibida", $"{contexto.Usuario.Expresion} ha recibido el {fecha:dd/MM/yyyy}: {traza}");
            devolucion.OlvidarGastosDelExpediente();
            return contexto.SeleccionarPorId<DevolucionDeObraDtm>(devolucion.Id, usarLaCache: false);
        }

        // Crea la entrada en el almacén de la línea (devolución de consumo) a la fecha indicada, valorada al precio medio del material en la obra
        // (el gestor de movimientos la preasienta y barre los posteriores), y guarda en la línea la fecha y el precio
        private static string RecibirLaLinea(ContextoSe contexto, DevolucionDeObraDtm devolucion, LineaDeUnaDevolucionDeObraDtm linea, DateTime fecha)
        {
            var precio = PrecioMedioEnObra(contexto, (int)devolucion.IdExpediente, linea.IdUnitario, fecha);
            if (precio is null)
                GestorDeErrores.Emitir($"No ha entrado '{linea.Unitario(contexto).Expresion}' en la obra del expediente '{devolucion.Expediente(contexto).Referencia}' hasta el {fecha:dd/MM/yyyy}: no se puede devolver");

            var movimiento = new MovimientoDeAlmacenDtm
            {
                IdAlmacen = devolucion.IdAlmacen,
                IdUnitario = linea.IdUnitario,
                IdTipoMovimiento = enumTiposDeMovimiento.DevConsumo.LeerTipoDeMovimiento(contexto).Id,
                Cantidad = linea.Cantidad,
                Precio = (decimal)precio,
                RealizadoEl = fecha.Date,
                IdLineaDeDevolucionDeObra = linea.Id
            }.InsertarComoAdministrador(contexto);

            // creada y barrida la entrada, la línea queda enganchada a ella (ver IMovimientoDeAlmacen)
            linea.IdMovimientoDeAlmacen = movimiento.Id;
            linea.MovimientoDeAlmacen = null;
            linea.Precio = (decimal)precio;
            linea.Unitario = null;
            linea.Modificar(contexto, esUnaAccion: true);
            return $"línea {linea.Orden} {linea.Unitario(contexto).Expresion}: {linea.Cantidad:0.####} a {precio:N4} ({movimiento.Referencia(contexto)})";
        }

        /// <summary>
        /// Anular la recepción de una línea recibida (acción del grid de líneas): se borra su entrada en el almacén (el gestor de movimientos
        /// cancela su preasiento y barre los posteriores, que fallan si el stock no lo permite) y la línea vuelve a estar pendiente. No se puede
        /// si hay un cierre contable en o después de la fecha de recepción o si su preasiento está contabilizado. Devuelve la devolución releída
        /// </summary>
        public static DevolucionDeObraDtm AnularRecepcionDeLinea(ContextoSe contexto, int idLinea)
        {
            var linea = contexto.SeleccionarPorId<LineaDeUnaDevolucionDeObraDtm>(idLinea, usarLaCache: false);
            var devolucion = contexto.SeleccionarPorId<DevolucionDeObraDtm>(linea.IdElemento, usarLaCache: false);
            devolucion.ValidarQueEsAlmacenero(contexto, "anular la recepción de la línea");
            if (!devolucion.EstaEnLaEtapa(enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo))
                GestorDeErrores.Emitir($"Sólo se puede anular lo recibido de una {enumNegocio.DevolucionObra.Singular(true)} que se está recibiendo");
            if (!linea.Recibida)
                GestorDeErrores.Emitir($"La línea {linea.Orden} no se ha recibido");

            var movimiento = linea.EntradaEnElAlmacen(contexto);
            var fecha = movimiento.RealizadoEl.Date;
            ValidarPeriodoAbierto(devolucion, contexto, fecha, movimiento, $"anular la recepción de la línea {linea.Orden}");

            var referencia = movimiento.Referencia(contexto);
            // el gestor de movimientos desengancha la línea antes de borrar su entrada: se relee
            movimiento.EliminarComoAdministrador(contexto, accionEjecutada: ltrDeUnMovimientoDeAlmacen.Accion_AnularDevolucionDeObra);

            linea = contexto.SeleccionarPorId<LineaDeUnaDevolucionDeObraDtm>(idLinea, usarLaCache: false);
            linea.Precio = 0;
            linea.Modificar(contexto, esUnaAccion: true);
            devolucion.CrearTraza(contexto, "Recepción anulada", $"{contexto.Usuario.Expresion} ha anulado la recepción del {fecha:dd/MM/yyyy} de la línea {linea.Expresion(contexto)}" +
                $" (movimiento '{referencia}'), que vuelve a estar pendiente de recibir");
            devolucion.OlvidarGastosDelExpediente();
            return contexto.SeleccionarPorId<DevolucionDeObraDtm>(devolucion.Id, usarLaCache: false);
        }

        //------------------------------------------------------------------------------------------------------------- transiciones

        // DDO: En cumplimentación --> DDO: Cancelar --> DDO: Cancelado: no puede tener nada recibido (en cumplimentación nunca lo tiene)
        public static void AntesDeCancelar(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
        {
            if (devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto, usarLaCache: false).Any(l => l.Recibida))
                GestorDeErrores.Emitir($"La {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' tiene líneas recibidas, no se puede cancelar");
        }

        // DDO: Recibiendo --> DDO: Cerrar --> DDO: Cerrado: ha de tener algo recibido; lo pendiente se queda sin recibir. Cerrarla es cosa del almacenero,
        // como recibirla (la transición del sistema que la cierra al recibirlo todo también pasa por aquí, y la aplica siempre el almacenero)
        public static void AntesDeCerrar(this DevolucionDeObraDtm devolucion, ContextoSe contexto)
        {
            devolucion.ValidarQueEsAlmacenero(contexto, $"cerrar la {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}'");
            if (!devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(contexto, usarLaCache: false).Any(l => l.Recibida))
                GestorDeErrores.Emitir($"La {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}' no tiene nada recibido, no se puede cerrar: cancélela");
        }

        //------------------------------------------------------------------------------------------------------------- movimientos

        // Devolución de obra y línea del movimiento de almacén (origen del movimiento y concepto de su preasiento); null si el movimiento no es
        // de una devolución de obra
        public static (DevolucionDeObraDtm devolucion, LineaDeUnaDevolucionDeObraDtm linea)? OrigenEnDevolucionDeObra(this MovimientoDeAlmacenDtm movimiento, ContextoSe contexto)
        {
            if (movimiento.IdLineaDeDevolucionDeObra is null)
                return null;
            var linea = contexto.SeleccionarPorId<LineaDeUnaDevolucionDeObraDtm>((int)movimiento.IdLineaDeDevolucionDeObra);
            return (linea.DevolucionDeObra(contexto), linea);
        }
    }
}
