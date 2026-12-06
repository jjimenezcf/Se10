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
    // Lógica de las salidas de obra (negocio SalidaObra, prefijo DSO): material que sale de un almacén a la obra de un expediente.
    //   DSO: En cumplimentación --(DSO: Cancelar)--> DSO: Cancelado
    //   DSO: En cumplimentación --(DSO: Solicitar)--> DSO: Solicitado --(DSO: Rechazar)--> DSO: Cancelado
    //   DSO: Sirviendo --(DSO: Cerrar)--> DSO: Cerrado
    // y, del sistema, una por cada cambio de etapa (sus nombres sólo están en InzSalidasDeObra; aquí se transita por etapas, ver PasarASirviendo):
    //   DSO_Etapa_Cumplimentacion --> DSO_Etapa_Solicitado --> DSO_Etapa_Sirviendo --> DSO_Etapa_Cerrado
    // Servir, añadir líneas una vez solicitada, anular salidas y devolver o anular sobrantes lo hace sólo quien tiene la característica de
    // almacenero (ver ExtensorDeCaracteristicas); quien no la tiene cumplimenta la salida y la envía al almacén con DSO: Solicitar.
    // Cada línea servida tiene su salida del almacén (tipo de movimiento Consumo) y cada sobrante su entrada (Devolución de consumo), con su
    // preasiento si procede (ver ExtensorDePreasientos.PreasentarConsumoEnObra) y el barrido de los movimientos posteriores
    public static class ExtensorDeSalidasDeObra
    {
        // Al empezar a servir (todo o una línea) la salida ha de estar sirviéndose: desde cumplimentación pasa por solicitado y de ahí a
        // sirviendo, cada paso con la transición del sistema que cambia de etapa (TransitarALaEtapa, nunca por el nombre de la transición:
        // los nombres se definen en el inicializador y pueden cambiar); si ya se está sirviendo no transita
        private static SalidaDeObraDtm PasarASirviendo(this SalidaDeObraDtm salida, ContextoSe contexto)
        {
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion))
                salida = salida.TransitarALaEtapa(contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado.EstadosDeLaEtapa());
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado))
                salida = salida.TransitarALaEtapa(contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo.EstadosDeLaEtapa());
            return salida;
        }

        // Al servirlo todo la salida se cierra con la transición del sistema de sirviendo a cerrado
        private static SalidaDeObraDtm Cerrar(this SalidaDeObraDtm salida, ContextoSe contexto)
            => salida.TransitarALaEtapa(contexto, enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado.EstadosDeLaEtapa());

        // Sólo el almacenero sirve, anula salidas y devuelve o anula sobrantes; a quien no lo es se le dice por qué y, si la salida está en
        // cumplimentación, que la envíe al almacén
        public static void ValidarQueEsAlmacenero(this SalidaDeObraDtm salida, ContextoSe contexto, string accion)
        {
            if (contexto.EsAlmacenero())
                return;
            var motivo = $"No puede {accion}: sólo lo puede hacer quien tiene la característica de almacenero ('{enumCaracteristica.Almacenero.NombreDelPermiso()}')";
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion))
                motivo += ". Cuando termine de cumplimentarla, envíela al almacén con la transición 'DSO: Solicitar'";
            GestorDeErrores.Emitir(motivo);
        }

        public static int IncrementarOrdenEn(ContextoSe contexto)
        {
            var incremento = enumNegocio.SalidaObra.LeerCrearParametro(contexto, enumParametrosDeSalidasDeObra.DSO_IncrementarOrdenEn, "10");
            if (incremento is null || incremento.Valor.Entero() == 0)
                GestorDeErrores.Emitir($"Ha de definir el parámetro '{enumParametrosDeSalidasDeObra.DSO_IncrementarOrdenEn}' del negocio de '{enumNegocio.SalidaObra.Singular()}' con un valor mayor de 0");
            return incremento.Valor.Entero();
        }

        //------------------------------------------------------------------------------------------------------------- accesores

        public static AlmacenDtm Almacen(this SalidaDeObraDtm salida, ContextoSe contexto)
        {
            if (salida.Almacen is not null && salida.IdAlmacen == salida.Almacen.Id)
                return salida.Almacen;
            return salida.Almacen = contexto.SeleccionarPorId<AlmacenDtm>(salida.IdAlmacen);
        }

        public static ExpedienteDtm Expediente(this SalidaDeObraDtm salida, ContextoSe contexto)
        {
            if (salida.IdExpediente is null)
                GestorDeErrores.Emitir($"La {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' no tiene expediente");
            if (salida.Expediente is not null && salida.IdExpediente == salida.Expediente.Id)
                return salida.Expediente;
            return salida.Expediente = contexto.SeleccionarPorId<ExpedienteDtm>((int)salida.IdExpediente);
        }

        public static SalidaDeObraDtm SalidaDeObra(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto) => linea.DetalleDe<SalidaDeObraDtm>(contexto);

        public static UnitarioDtm Unitario(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto)
        {
            if (linea.Unitario is not null && linea.IdUnitario == linea.Unitario.Id)
                return linea.Unitario;
            return linea.Unitario = contexto.SeleccionarPorId<UnitarioDtm>(linea.IdUnitario);
        }

        public static string Expresion(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto) => $"{linea.Orden}: {linea.Unitario(contexto).Expresion}";

        // Sobrantes de la línea (no es "los detalles de esta cabecera", se filtra por línea)
        public static List<SobranteDeObraDtm> Sobrantes(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto)
            => contexto.Set<SobranteDeObraDtm>().Where(s => s.IdLinea == linea.Id).ToList();

        public static decimal CantidadDevuelta(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto) => linea.Sobrantes(contexto).Sum(s => s.Cantidad);

        public static DateTime? DevueltoEl(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto) => linea.Sobrantes(contexto).Max(s => (DateTime?)s.DevueltoEl);

        // Salida del almacén de la línea servida, o null
        public static MovimientoDeAlmacenDtm SalidaDelAlmacen(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto)
            => contexto.Set<MovimientoDeAlmacenDtm>().FirstOrDefault(m => m.IdLineaDeSalidaDeObra == linea.Id);

        // Una línea está servida si tiene su salida del almacén (movimiento que la referencia); se guarda en la caché Dso_Servida por id de
        // línea. Dentro de una transacción se consulta pero no se guarda: lo leído podría deshacerse (ver OlvidarSiEstaServida)
        public static bool Servida(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto)
        {
            if (linea.Id <= 0)
                return false;
            var cache = ServicioDeCaches.Obtener(CacheDe.Dso_Servida);
            var indice = linea.Id.ToString();
            if (cache.TryGetValue(indice, out var enCache))
                return (bool)enCache;
            var servida = contexto.Set<MovimientoDeAlmacenDtm>().Any(m => m.IdLineaDeSalidaDeObra == linea.Id);
            if (!contexto.HayTransaccion)
                cache[indice] = servida;
            return servida;
        }

        // Tras crear o anular la salida del almacén de una línea (ver GestorDeMovimientosDeAlmacen.DespuesDePersistir) se quita la línea de
        // la caché Dso_Servida, y otra vez al terminar la transacción, se confirme o se deshaga: así no queda lo que otra petición haya leído
        // mientras tanto ni un valor que se haya deshecho; la siguiente consulta lo lee del almacén
        public static void OlvidarSiEstaServida(ContextoSe contexto, int idLinea)
        {
            void Olvidar() => ServicioDeCaches.EliminarElemento(CacheDe.Dso_Servida, idLinea.ToString());
            Olvidar();
            contexto.AlTerminarLaTransaccion(Olvidar);
        }

        // Entrada en el almacén del sobrante, o null
        public static MovimientoDeAlmacenDtm EntradaEnElAlmacen(this SobranteDeObraDtm sobrante, ContextoSe contexto)
            => contexto.Set<MovimientoDeAlmacenDtm>().FirstOrDefault(m => m.IdSobranteDeObra == sobrante.Id);

        //------------------------------------------------------------------------------------------------------------- cifras de la cabecera

        public static decimal Solicitado(this SalidaDeObraDtm salida, ContextoSe contexto) => salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto).Sum(l => l.Cantidad);
        public static decimal Servido(this SalidaDeObraDtm salida, ContextoSe contexto) => salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto).Where(l => l.Servida(contexto)).Sum(l => l.Cantidad);
        public static decimal Devuelto(this SalidaDeObraDtm salida, ContextoSe contexto) => salida.Detalles<SobranteDeObraDtm>(contexto).Sum(s => s.Cantidad);
        public static decimal Pendiente(this SalidaDeObraDtm salida, ContextoSe contexto) => salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto).Where(l => !l.Servida(contexto)).Sum(l => l.Cantidad);

        // valor de lo que está en la obra: lo servido menos lo devuelto, al precio de salida
        public static decimal ValorEnObra(this SalidaDeObraDtm salida, ContextoSe contexto)
            => salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto).Where(l => l.Servida(contexto)).Sum(l => l.Importe)
                        - salida.Detalles<SobranteDeObraDtm>(contexto).Sum(s => s.Importe);

        // Cifras de la cabecera en euros: lo servido a su precio de salida, lo pendiente al precio medio del almacén hoy (al que saldría),
        // lo solicitado (servido + pendiente) y lo devuelto (sobrantes) a su precio de devolución
        public static (decimal solicitado, decimal servido, decimal devuelto, decimal pendiente) ValoresDeLaCabecera(this SalidaDeObraDtm salida, ContextoSe contexto)
        {
            var lineas = salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto);
            var servido = lineas.Where(l => l.Servida(contexto)).Sum(l => l.Importe);
            var pendiente = lineas.Where(l => !l.Servida(contexto)).Sum(l => l.Cantidad * CosteEnElAlmacen(contexto, salida.IdAlmacen, l.IdUnitario, DateTime.Today));
            var devuelto = salida.Detalles<SobranteDeObraDtm>(contexto).Sum(s => s.Importe);
            return (servido + pendiente, servido, devuelto, pendiente);
        }

        // Lo entregado desde los almacenes en la obra del expediente (lo servido menos lo devuelto, al precio de salida): suma en sus gastos
        // (ver ExtensorDeExpedientes.Gastos)
        public static decimal EntregadoDesdeAlmacenes(this ExpedienteDtm expediente, ContextoSe contexto)
        {
            var servido = contexto.Set<LineaDeUnaSalidaDeObraDtm>()
                .Where(l => contexto.Set<MovimientoDeAlmacenDtm>().Any(m => m.IdLineaDeSalidaDeObra == l.Id) && contexto.Set<SalidaDeObraDtm>().Any(s => s.Id == l.IdElemento && s.IdExpediente == expediente.Id))
                .Sum(l => (decimal?)(l.Cantidad * l.Precio)) ?? 0;
            var devuelto = contexto.Set<SobranteDeObraDtm>()
                .Where(d => contexto.Set<SalidaDeObraDtm>().Any(s => s.Id == d.IdElemento && s.IdExpediente == expediente.Id))
                .Sum(d => (decimal?)(d.Cantidad * d.Precio)) ?? 0;
            return Math.Round(servido - devuelto, 2);
        }

        private static void OlvidarGastosDelExpediente(this SalidaDeObraDtm salida)
        {
            if (salida.IdExpediente is not null)
                ServicioDeCaches.EliminarElemento(CacheDe.Exp_Gastos, salida.IdExpediente.ToString());
        }

        //------------------------------------------------------------------------------------------------------------- validaciones

        // El expediente ha de estar en la etapa en la que se le pueden asociar presupuestos o en ejecución
        public static void ValidarExpediente(this SalidaDeObraDtm salida, ContextoSe contexto, string accion)
        {
            var expediente = salida.Expediente(contexto);
            if (!expediente.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeExpedientes> { enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos, enumEtapasDeExpedientes.EXP_Etapa_Ejecucion }))
                GestorDeErrores.Emitir($"No se puede {accion}: el expediente '{expediente.Referencia}' no está en una etapa en la que se le puedan asociar presupuestos ni en ejecución");
        }

        // El expediente y el almacén han de ser de la misma sociedad: la salida se preasienta en la sociedad del almacén con la cuenta de
        // consumo del tipo del expediente
        public static void ValidarSociedad(this SalidaDeObraDtm salida, ContextoSe contexto)
        {
            var sociedadDelAlmacen = salida.Almacen(contexto).Sociedad(contexto);
            var sociedadDelExpediente = salida.Expediente(contexto).Sociedad(contexto);
            if (sociedadDelAlmacen.Id != sociedadDelExpediente.Id)
                GestorDeErrores.Emitir($"El almacén '{salida.Almacen(contexto).Expresion}' es de la sociedad '{sociedadDelAlmacen.Expresion}' y el expediente '{salida.Expediente(contexto).Referencia}' de '{sociedadDelExpediente.Expresion}': han de ser de la misma sociedad");
        }

        // Fecha en la que sale una línea: la de su salida del almacén si está servida; si no (opción Servir, check de servir la línea y fecha
        // propuesta en la entrega parcial) la "Entregarla el" de la cabecera o, si no la tiene o es posterior, hoy
        public static DateTime FechaDeServicio(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto, SalidaDeObraDtm salida)
            => linea.FechaDelMovimiento(contexto) ?? salida.FechaDeServicioPrevista();

        // Fecha a la que se sirve lo pendiente: la "Entregarla el" de la cabecera o, si no la tiene o es posterior, hoy
        public static DateTime FechaDeServicioPrevista(this SalidaDeObraDtm salida)
            => salida.EntregarlaEl is DateTime entregarla && entregarla.Date <= DateTime.Today ? entregarla.Date : DateTime.Today;

        // Un movimiento de la salida de obra (una salida o un sobrante) sólo se crea, se modifica o se borra si es posterior al último cierre
        // contable de la sociedad del almacén y su preasiento no está contabilizado; si no, hay que hacer una nueva salida de obra o una
        // devolución de obra
        private static void ValidarPeriodoAbierto(SalidaDeObraDtm salida, ContextoSe contexto, DateTime fecha, MovimientoDeAlmacenDtm movimiento, string accion)
        {
            var cierre = salida.Almacen(contexto).FechaDelUltimoCierreContable(contexto);
            if (cierre is not null && fecha.Date <= cierre.Value)
                GestorDeErrores.Emitir($"No se puede {accion}: hay un cierre contable el {cierre.Value:dd/MM/yyyy} posterior o igual a la fecha del movimiento ({fecha:dd/MM/yyyy}). " +
                    $"Haga una nueva {enumNegocio.SalidaObra.Singular(true)} o un documento de devolución de obra");

            var contabilizado = movimiento?.PreasientoContabilizado(contexto);
            if (contabilizado is not null)
                GestorDeErrores.Emitir($"No se puede {accion}: el preasiento '{contabilizado.Referencia}' del movimiento de almacén '{movimiento.Referencia(contexto)}' está contabilizado. " +
                    $"Haga una nueva {enumNegocio.SalidaObra.Singular(true)} o un documento de devolución de obra");
        }

        // Al crear la salida (o al cambiar sus fechas), con las fechas indicadas, que pueden venir vacías:
        //  - "Solicitado el" no puede ser anterior o igual al último cierre contable de la sociedad del almacén
        //  - "Solicitado el" no puede ser posterior a "Entregarla el"
        public static void ValidarFechasDeLaSolicitud(this SalidaDeObraDtm salida, ContextoSe contexto, SalidaDeObraDtm enBd)
        {
            var solicitadoEl = salida.SolicitadoEl?.Date;
            var entregarlaEl = salida.EntregarlaEl?.Date;
            var cambian = enBd is null || enBd.SolicitadoEl?.Date != solicitadoEl || enBd.EntregarlaEl?.Date != entregarlaEl;
            if (!cambian || solicitadoEl is null)
                return;

            var cierre = salida.Almacen(contexto).FechaDelUltimoCierreContable(contexto);
            if (cierre is not null && solicitadoEl <= cierre)
                GestorDeErrores.Emitir($"La fecha de solicitud ({solicitadoEl:dd/MM/yyyy}) no puede ser anterior al último cierre contable de la sociedad del almacén ({cierre:dd/MM/yyyy})");

            if (entregarlaEl is not null && solicitadoEl > entregarlaEl)
                GestorDeErrores.Emitir($"La fecha de solicitud ({solicitadoEl:dd/MM/yyyy}) no puede ser posterior a la de entrega ({entregarlaEl:dd/MM/yyyy})");
        }

        // "Solicitado el" es obligatoria a partir de solicitado: al pasar a solicitado, o a sirviendo, si no tiene se le asigna la de hoy.
        // Al solicitarla se valida siempre; al pasar a sirviendo, sólo si se le asigna
        public static void AsignarLaFechaDeSolicitud(this SalidaDeObraDtm salida, ContextoSe contexto, bool validar)
        {
            if (salida.SolicitadoEl is null)
            {
                salida.SolicitadoEl = DateTime.Today;
                validar = true;
            }
            if (validar)
                salida.ValidarFechasDeLaSolicitud(contexto, enBd: null);
        }

        // "Servida el" de una línea pendiente: la fecha en la que se sirve, que será la del movimiento de salida del almacén. No puede ser
        // posterior a hoy y ha de ser posterior al último cierre contable de la sociedad del almacén, si lo hay
        public static void ValidarFechaDeSalida(this SalidaDeObraDtm salida, ContextoSe contexto, DateTime fecha, string que)
        {
            ValidarFecha(fecha, $"salida {que}");
            var cierre = salida.Almacen(contexto).FechaDelUltimoCierreContable(contexto);
            if (cierre is not null && fecha.Date <= cierre.Value)
                GestorDeErrores.Emitir($"La fecha de salida {que} ({fecha:dd/MM/yyyy}) ha de ser posterior al último cierre contable de la sociedad del almacén ({cierre.Value:dd/MM/yyyy})");
        }

        // Sólo se pide material (unitarios cuya naturaleza es de la clase Material): los servicios no salen del almacén
        public static void ValidarQueEsUnMaterial(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto)
        {
            var unitario = contexto.SeleccionarPorId<UnitarioDtm>(linea.IdUnitario);
            var clase = contexto.SeleccionarPorId<NaturalezaDtm>(unitario.IdNaturaleza).Clase;
            if (clase != enumClaseUnitario.Material)
                GestorDeErrores.Emitir($"El unitario '{unitario.Expresion}' no es un material (su naturaleza es de la clase '{clase.Descripcion()}'): en una {enumNegocio.SalidaObra.Singular(true)} sólo se pide material del almacén, no servicios");
        }

        // Stock del material en el almacén a la fecha en la que la línea sale (ver FechaDeServicio): la de servida (la del movimiento si se ha
        // servido; si no, la "Entregarla el" de la cabecera, nunca posterior a hoy): no se sabe lo que habrá en el futuro. Es la fecha a la que
        // se valida el stock al servir: en una pendiente, quien la pide sabe si se le podrá servir sin una compra previa
        public static decimal? StockALaEntrega(this LineaDeUnaSalidaDeObraDtm linea, ContextoSe contexto, SalidaDeObraDtm salida)
            => salida.StockA(contexto, linea.IdUnitario, linea.FechaDeServicio(contexto, salida));

        // Las líneas pendientes se añaden, modifican o borran en cumplimentación (quien la cumplimenta) y, una vez solicitada y mientras se
        // sirve, sólo el almacenero
        public static void ValidarQueSePuedenCambiarLasLineas(this SalidaDeObraDtm salida, ContextoSe contexto, string operacion)
        {
            if (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion))
                return;
            if (!salida.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeSalidaDeObra> { enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo }))
                GestorDeErrores.Emitir($"Las líneas de la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' no se pueden {operacion}: no está en cumplimentación, solicitada ni sirviéndose");
            salida.ValidarQueEsAlmacenero(contexto, $"{operacion} líneas de la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' una vez solicitada");
        }

        private static void ValidarFecha(DateTime fecha, string que)
        {
            if (fecha.Date > DateTime.Today)
                GestorDeErrores.Emitir($"La fecha de {que} ({fecha:dd/MM/yyyy}) no puede ser posterior a hoy");
        }

        // Se sirve en cumplimentación, solicitada o sirviéndose (cerrado o cancelado no se toca), y sólo el almacenero
        private static void ValidarQueSePuedeServir(SalidaDeObraDtm salida, ContextoSe contexto, string accion)
        {
            if (!salida.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeSalidaDeObra> { enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion, enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo }))
                GestorDeErrores.Emitir($"No se puede {accion}: la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' no está en cumplimentación, solicitada ni sirviéndose");
            salida.ValidarQueEsAlmacenero(contexto, accion);
        }

        public static decimal StockA(this SalidaDeObraDtm salida, ContextoSe contexto, int idUnitario, DateTime fecha)
            => ExtensorDeAlmacenes.UltimoMovimientoHasta(contexto, salida.IdAlmacen, idUnitario, fecha.Date.AddDays(1).AddTicks(-1))?.Stock ?? 0;

        // Stock y precio medio (al que saldría) del material en el almacén de la salida a una fecha, con un solo acceso al último movimiento
        // hasta ese día; sin movimientos, 0 y 0
        public static (decimal stock, decimal precio) StockYPrecioDeSalida(this SalidaDeObraDtm salida, ContextoSe contexto, int idUnitario, DateTime fecha)
        {
            if (idUnitario <= 0)
                GestorDeErrores.Emitir("Ha de indicar el material");
            var ultimo = ExtensorDeAlmacenes.UltimoMovimientoHasta(contexto, salida.IdAlmacen, idUnitario, fecha.Date.AddDays(1).AddTicks(-1));
            return (ultimo?.Stock ?? 0, ultimo?.Valor ?? 0);
        }

        //------------------------------------------------------------------------------------------------------------- servir

        /// <summary>
        /// Opción "Servir" del menú de edición (sólo el almacenero): sirve todas las líneas pendientes, cada una a su fecha de servicio (ver
        /// FechaDeServicio), y cierra el documento: pasa a sirviendo (ver PasarASirviendo) y, servido todo, de sirviendo a cerrado, siempre con
        /// las transiciones del sistema que cambian de etapa. Si ya se está sirviendo sólo sirve lo pendiente y lo cierra. Si no hay stock para
        /// alguna línea no se sirve nada. Con cerrar a false (al crear una línea con "Dar por servido" sin "Cerrar documento") se queda
        /// sirviéndose. Devuelve la salida releída
        /// </summary>
        public static SalidaDeObraDtm ServirTodo(ContextoSe contexto, SalidaDeObraDtm salida, bool cerrar = true)
        {
            ValidarQueSePuedeServir(salida, contexto, "servir");
            var pendientes = salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto, usarLaCache: false).Where(l => !l.Servida(contexto)).OrderBy(l => l.Orden).ToList();
            if (pendientes.Count == 0 && salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto).Count == 0)
                GestorDeErrores.Emitir($"La {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' no tiene líneas, no se puede servir");
            salida.ValidarExpediente(contexto, "servir");
            salida.ValidarSociedad(contexto);

            foreach (var fechaDeLinea in pendientes.Select(l => l.FechaDeServicio(contexto, salida)).Distinct())
            {
                ValidarFecha(fechaDeLinea, "salida");
                ValidarPeriodoAbierto(salida, contexto, fechaDeLinea, null, $"servir el {fechaDeLinea:dd/MM/yyyy}");
            }

            // el stock se valida por material, acumulando por fecha lo que se sirve de él en varias líneas
            foreach (var grupo in pendientes.GroupBy(l => l.IdUnitario))
            {
                decimal acumulado = 0;
                foreach (var porFecha in grupo.GroupBy(l => l.FechaDeServicio(contexto, salida)).OrderBy(g => g.Key))
                {
                    acumulado += porFecha.Sum(l => l.Cantidad);
                    var stock = salida.StockA(contexto, grupo.Key, porFecha.Key);
                    if (stock < acumulado)
                    {
                        var formato = ExtensorDeAlmacenes.FormatoDeCantidad(stock);
                        var unitario = contexto.SeleccionarPorId<UnitarioDtm>(grupo.Key);
                        GestorDeErrores.Emitir($"No hay stock suficiente de '{unitario.Expresion}' en el almacén el {porFecha.Key:dd/MM/yyyy}: quedan {stock.ToString(formato)} y se piden {acumulado.ToString(formato)}. Use la entrega parcial de la línea");
                    }
                }
            }

            salida = salida.PasarASirviendo(contexto);

            var salidas = new List<string>();
            foreach (var linea in pendientes)
            {
                var fecha = linea.FechaDeServicio(contexto, salida);
                salidas.Add($"{fecha:dd/MM/yyyy} {ServirLaLinea(contexto, salida, linea, fecha, linea.Cantidad)}");
            }

            if (salidas.Count > 0)
                salida.CrearTraza(contexto, "Salida servida", $"{contexto.Usuario.Expresion} ha servido desde el almacén '{salida.Almacen(contexto).Expresion}' a la obra del expediente '{salida.Expediente(contexto).Referencia}':{Environment.NewLine}{string.Join(Environment.NewLine, salidas)}");

            salida = contexto.SeleccionarPorId<SalidaDeObraDtm>(salida.Id, usarLaCache: false);
            if (cerrar)
                salida = salida.Cerrar(contexto);
            salida.OlvidarGastosDelExpediente();
            return contexto.SeleccionarPorId<SalidaDeObraDtm>(salida.Id, usarLaCache: false);
        }

        /// <summary>
        /// Check "Servir" de una línea (cantidad null: toda la línea, a la fecha de servicio) o entrega parcial (ServicioParcialDto: la fecha y
        /// la cantidad indicadas). Si se sirve menos de lo pedido, la línea se queda con lo servido y lo que falta pasa a una línea nueva
        /// pendiente. Si la salida está en cumplimentación o solicitada pasa a sirviendo (ver PasarASirviendo).
        /// Devuelve la salida releída
        /// </summary>
        public static SalidaDeObraDtm ServirLinea(ContextoSe contexto, int idLinea, DateTime? fecha, decimal? cantidad)
        {
            var linea = contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(idLinea, usarLaCache: false);
            var salida = contexto.SeleccionarPorId<SalidaDeObraDtm>(linea.IdElemento, usarLaCache: false);
            ValidarQueSePuedeServir(salida, contexto, "servir la línea");
            if (linea.Servida(contexto))
                GestorDeErrores.Emitir($"La línea {linea.Orden} ya se sirvió el {linea.FechaDelMovimiento(contexto):dd/MM/yyyy}");
            salida.ValidarExpediente(contexto, "servir la línea");
            salida.ValidarSociedad(contexto);

            var fechaDeSalida = (fecha ?? linea.FechaDeServicio(contexto, salida)).Date;
            ValidarFecha(fechaDeSalida, "salida");
            ValidarPeriodoAbierto(salida, contexto, fechaDeSalida, null, $"servir el {fechaDeSalida:dd/MM/yyyy}");

            var aServir = cantidad ?? linea.Cantidad;
            if (aServir <= 0)
                GestorDeErrores.Emitir("La cantidad servida ha de ser mayor que 0");
            if (aServir > linea.Cantidad)
                GestorDeErrores.Emitir($"No se puede servir más de lo pedido en la línea {linea.Orden} ({linea.Cantidad:0.####})");

            var stock = salida.StockA(contexto, linea.IdUnitario, fechaDeSalida);
            if (stock < aServir)
            {
                var formato = ExtensorDeAlmacenes.FormatoDeCantidad(stock);
                GestorDeErrores.Emitir($"No hay stock suficiente de '{linea.Unitario(contexto).Expresion}' en el almacén el {fechaDeSalida:dd/MM/yyyy}: quedan {stock.ToString(formato)} y se piden {aServir.ToString(formato)}" +
                    (cantidad is null ? ". Use la entrega parcial de la línea" : ""));
            }

            salida = salida.PasarASirviendo(contexto);

            var detalle = new List<string>();
            var pendiente = linea.Cantidad - aServir;
            if (pendiente > 0)
            {
                // lo que no se sirve pasa a una línea nueva, detrás de la última
                var ultimo = salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto, usarLaCache: false).Max(l => l.Orden);
                var nueva = new LineaDeUnaSalidaDeObraDtm
                {
                    IdElemento = salida.Id,
                    Orden = ultimo + IncrementarOrdenEn(contexto),
                    IdUnitario = linea.IdUnitario,
                    Cantidad = pendiente,
                    Precio = 0
                }.Insertar(contexto, parametros: new Dictionary<string, object> { { ltrParametrosNeg.EstaEjecutandoUnaAccion, true } });
                linea.Cantidad = aServir;
                detalle.Add($"quedan pendientes {pendiente:0.####} en la línea {nueva.Orden}");
            }

            var traza = ServirLaLinea(contexto, salida, linea, fechaDeSalida, aServir);
            salida.CrearTraza(contexto, pendiente > 0 ? "Entrega parcial" : "Línea servida",
                $"{contexto.Usuario.Expresion} ha servido el {fechaDeSalida:dd/MM/yyyy}: {traza}{(detalle.Count == 0 ? "" : $"; {string.Join(", ", detalle)}")}");
            salida.OlvidarGastosDelExpediente();
            return contexto.SeleccionarPorId<SalidaDeObraDtm>(salida.Id, usarLaCache: false);
        }

        // Crea la salida del almacén de la línea (consumo en la obra) a la fecha indicada, valorada al precio medio vigente (lo calcula el
        // gestor de movimientos, que valida el stock, la preasienta y barre los posteriores), y guarda en la línea la fecha y el precio de salida
        private static string ServirLaLinea(ContextoSe contexto, SalidaDeObraDtm salida, LineaDeUnaSalidaDeObraDtm linea, DateTime fecha, decimal cantidad)
        {
            var movimiento = new MovimientoDeAlmacenDtm
            {
                IdAlmacen = salida.IdAlmacen,
                IdUnitario = linea.IdUnitario,
                IdTipoMovimiento = enumTiposDeMovimiento.Consumo.LeerTipoDeMovimiento(contexto).Id,
                Cantidad = cantidad,
                Precio = 0,
                RealizadoEl = fecha.Date,
                IdLineaDeSalidaDeObra = linea.Id
            }.InsertarComoAdministrador(contexto);

            linea.Cantidad = cantidad;
            // creada y barrida la salida, la línea queda enganchada a ella (ver IMovimientoDeAlmacen)
            linea.IdMovimientoDeAlmacen = movimiento.Id;
            linea.MovimientoDeAlmacen = null;
            linea.Precio = movimiento.Precio;
            linea.Unitario = null;
            linea.Modificar(contexto, esUnaAccion: true);
            return $"línea {linea.Orden} {linea.Unitario(contexto).Expresion}: {cantidad:0.####} a {movimiento.Precio:N4} ({movimiento.Referencia(contexto)})";
        }

        /// <summary>
        /// Anular la salida de una línea servida (acción del grid de líneas): se borra su salida del almacén (el gestor de movimientos cancela
        /// su preasiento y barre los posteriores) y la línea vuelve a estar pendiente. No se puede si tiene sobrantes, si hay un cierre contable
        /// en o después de la fecha de salida o si su preasiento está contabilizado. Devuelve la salida releída
        /// </summary>
        public static SalidaDeObraDtm AnularSalidaDeLinea(ContextoSe contexto, int idLinea)
        {
            var linea = contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(idLinea, usarLaCache: false);
            var salida = contexto.SeleccionarPorId<SalidaDeObraDtm>(linea.IdElemento, usarLaCache: false);
            salida.ValidarQueEsAlmacenero(contexto, "anular la salida de la línea");
            if (!salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo))
                GestorDeErrores.Emitir($"Sólo se puede anular lo servido de una {enumNegocio.SalidaObra.Singular(true)} que se está sirviendo");
            if (!linea.Servida(contexto))
                GestorDeErrores.Emitir($"La línea {linea.Orden} no se ha servido");
            if (linea.Sobrantes(contexto).Count > 0)
                GestorDeErrores.Emitir($"La línea {linea.Orden} tiene sobrantes devueltos: anúlelos antes de anular su salida");

            var movimiento = linea.SalidaDelAlmacen(contexto);
            var fecha = movimiento.RealizadoEl.Date;
            ValidarPeriodoAbierto(salida, contexto, fecha, movimiento, $"anular la salida de la línea {linea.Orden}");

            var referencia = movimiento.Referencia(contexto);
            // el gestor de movimientos desengancha la línea antes de borrar su salida: se relee
            movimiento.EliminarComoAdministrador(contexto, accionEjecutada: ltrDeUnMovimientoDeAlmacen.Accion_AnularSalidaDeObra);

            linea = contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(idLinea, usarLaCache: false);
            linea.Precio = 0;
            linea.Modificar(contexto, esUnaAccion: true);
            salida.CrearTraza(contexto, "Salida anulada", $"{contexto.Usuario.Expresion} ha anulado la salida del {fecha:dd/MM/yyyy} de la línea {linea.Expresion(contexto)}" +
                $" (movimiento '{referencia}'), que vuelve a estar pendiente de servir");
            salida.OlvidarGastosDelExpediente();
            return contexto.SeleccionarPorId<SalidaDeObraDtm>(salida.Id, usarLaCache: false);
        }

        //------------------------------------------------------------------------------------------------------------- desde el inventario

        // Precio medio del material en el almacén a una fecha (el del último movimiento hasta ese día): es el precio al que saldría; 0 si no
        // hay movimientos
        public static decimal CosteEnElAlmacen(ContextoSe contexto, int idAlmacen, int idUnitario, DateTime fecha)
            => ExtensorDeAlmacenes.UltimoMovimientoHasta(contexto, idAlmacen, idUnitario, fecha.Date.AddDays(1).AddTicks(-1))?.Valor ?? 0;

        /// <summary>
        /// Salida a obra desde la consulta de inventario (modal CrearSalidaDeObraDto), como la venta de material: crea la salida de obra con
        /// una línea del material, la sirve a la fecha indicada (salida del almacén al precio medio vigente, con su preasiento y el barrido) y
        /// la cierra. Sólo el almacenero (ver ServirLinea). La fecha no puede ser posterior a hoy ni anterior o igual al último cierre contable.
        /// Devuelve la salida releída
        /// </summary>
        public static SalidaDeObraDtm CrearSalidaDeMaterial(ContextoSe contexto, int idAlmacen, int idUnitario, int idExpediente, DateTime fecha, decimal cantidad)
        {
            fecha = fecha.Date;
            if (idAlmacen == 0) GestorDeErrores.Emitir("Ha de indicar el almacén");
            if (idUnitario == 0) GestorDeErrores.Emitir("Ha de indicar el material");
            if (idExpediente == 0) GestorDeErrores.Emitir("Ha de indicar el expediente a cuya obra va el material");
            if (cantidad <= 0) GestorDeErrores.Emitir("La cantidad de salida ha de ser mayor que 0");
            ValidarFecha(fecha, "salida");
            if (!contexto.EsAlmacenero())
                GestorDeErrores.Emitir($"No puede sacar material del almacén a la obra: sólo lo puede hacer quien tiene la característica de almacenero ('{enumCaracteristica.Almacenero.NombreDelPermiso()}')");

            var almacen = contexto.SeleccionarPorId<AlmacenDtm>(idAlmacen);
            var unitario = contexto.SeleccionarPorId<UnitarioDtm>(idUnitario);
            var tipo = contexto.Set<TipoDeSalidaDeObraDtm>().Where(t => t.Activo && t.PermiteCrear).OrderBy(t => t.Id).FirstOrDefault();
            if (tipo is null)
                GestorDeErrores.Emitir($"No hay definido ningún tipo de {enumNegocio.SalidaObra.Singular(true)} activo que permita crear, no se puede sacar el material a la obra");

            var transaccion = contexto.IniciarTransaccion();
            try
            {
                // la cabecera valida el expediente (etapa y sociedad) y que la fecha de solicitud sea posterior al último cierre contable
                var salida = new SalidaDeObraDtm
                {
                    IdCg = almacen.IdCg,
                    IdTipo = tipo.Id,
                    IdEstado = 0,
                    Nombre = $"Salida de {unitario.Nombre}".Left(IDominio.Longitud(IDominio.VARCHAR_250) - 1),
                    IdAlmacen = idAlmacen,
                    IdExpediente = idExpediente,
                    SolicitadoEl = fecha,
                    EntregarlaEl = fecha
                }.Insertar(contexto);

                // la línea se graba como acción (ver GestorDeLineasDeUnaSalidaDeObra.AntesDePersistir) y se sirve a la fecha indicada (ver
                // ServirLinea); el material sí se valida
                var linea = new LineaDeUnaSalidaDeObraDtm
                {
                    IdElemento = salida.Id,
                    Orden = IncrementarOrdenEn(contexto),
                    IdUnitario = idUnitario,
                    Cantidad = cantidad,
                    Precio = 0
                };
                linea.ValidarQueEsUnMaterial(contexto);
                linea = linea.Insertar(contexto, parametros: new Dictionary<string, object> { { ltrParametrosNeg.EstaEjecutandoUnaAccion, true } });

                salida.CrearTraza(contexto, "Salida a obra desde el inventario",
                    $"Salida realizada por {contexto.Usuario.Expresion} desde el inventario del almacén '{almacen.Expresion}'{Environment.NewLine}" +
                    $"Material: {unitario.Expresion}{Environment.NewLine}" +
                    $"Expediente: {salida.Expediente(contexto).Expresion}{Environment.NewLine}" +
                    $"Fecha: {fecha:dd/MM/yyyy}, cantidad: {cantidad:0.####}");

                // sirve la línea (valida el stock, el periodo abierto y que sea almacenero) y cierra la salida
                salida = ServirLinea(contexto, linea.Id, fecha, cantidad);
                salida = salida.Cerrar(contexto);

                contexto.Commit(transaccion);
                return contexto.SeleccionarPorId<SalidaDeObraDtm>(salida.Id, usarLaCache: false);
            }
            catch
            {
                contexto.Rollback(transaccion);
                throw;
            }
        }

        //------------------------------------------------------------------------------------------------------------- sobrantes

        /// <summary>
        /// Acción "Devolver" de una línea servida (DevolverSobranteDto): registra el sobrante que vuelve de la obra al almacén a la fecha
        /// indicada (por defecto la de salida) y al precio de salida de la línea, y crea su entrada en el almacén (Devolución de consumo).
        /// Como mucho se devuelve lo servido menos lo ya devuelto. Devuelve el sobrante creado
        /// </summary>
        public static SobranteDeObraDtm DevolverSobrante(ContextoSe contexto, int idLinea, DateTime? fecha, decimal cantidad)
        {
            var linea = contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(idLinea, usarLaCache: false);
            var salida = contexto.SeleccionarPorId<SalidaDeObraDtm>(linea.IdElemento, usarLaCache: false);
            salida.ValidarQueEsAlmacenero(contexto, "devolver sobrante al almacén");
            if (!salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo))
                GestorDeErrores.Emitir($"Sólo se puede devolver sobrante de una {enumNegocio.SalidaObra.Singular(true)} que se está sirviendo; si está cerrada haga un documento de devolución de obra");
            if (!linea.Servida(contexto))
                GestorDeErrores.Emitir($"La línea {linea.Orden} no se ha servido, no se puede devolver sobrante");
            var servidaEl = linea.FechaDelMovimiento(contexto) ?? DateTime.Today;
            salida.ValidarExpediente(contexto, "devolver sobrante");

            var devueltoEl = (fecha ?? servidaEl).Date;
            ValidarFecha(devueltoEl, "devolución");
            if (devueltoEl < servidaEl)
                GestorDeErrores.Emitir($"La fecha de devolución ({devueltoEl:dd/MM/yyyy}) no puede ser anterior a la de salida de la línea ({servidaEl:dd/MM/yyyy})");
            ValidarPeriodoAbierto(salida, contexto, devueltoEl, null, $"devolver sobrante el {devueltoEl:dd/MM/yyyy}");

            if (cantidad <= 0)
                GestorDeErrores.Emitir("La cantidad devuelta ha de ser mayor que 0");
            var enObra = linea.Cantidad - linea.CantidadDevuelta(contexto);
            if (cantidad > enObra)
                GestorDeErrores.Emitir($"Como mucho se pueden devolver {enObra:0.####} de la línea {linea.Orden}: se sirvieron {linea.Cantidad:0.####} y ya se han devuelto {linea.Cantidad - enObra:0.####}");

            var sobrante = new SobranteDeObraDtm
            {
                IdElemento = salida.Id,
                IdLinea = linea.Id,
                DevueltoEl = devueltoEl,
                Cantidad = cantidad,
                Precio = linea.Precio
            }.Insertar(contexto, parametros: new Dictionary<string, object> { { ltrParametrosNeg.EstaEjecutandoUnaAccion, true } });

            var movimiento = new MovimientoDeAlmacenDtm
            {
                IdAlmacen = salida.IdAlmacen,
                IdUnitario = linea.IdUnitario,
                IdTipoMovimiento = enumTiposDeMovimiento.DevConsumo.LeerTipoDeMovimiento(contexto).Id,
                Cantidad = cantidad,
                Precio = linea.Precio,
                RealizadoEl = devueltoEl,
                IdSobranteDeObra = sobrante.Id
            }.InsertarComoAdministrador(contexto);
            // el sobrante queda enganchado a su entrada (ver IMovimientoDeAlmacen)
            sobrante.EngancharMovimiento(contexto, movimiento);

            salida.CrearTraza(contexto, "Sobrante devuelto", $"{contexto.Usuario.Expresion} ha devuelto el {devueltoEl:dd/MM/yyyy} al almacén '{salida.Almacen(contexto).Expresion}' {cantidad:0.####} de la línea {linea.Expresion(contexto)} a {linea.Precio:N4} ({movimiento.Referencia(contexto)})");
            salida.OlvidarGastosDelExpediente();
            return sobrante;
        }

        /// <summary>
        /// Anular un sobrante (acción del grid de sobrantes): se borra su entrada en el almacén (el gestor de movimientos cancela su preasiento
        /// y barre los posteriores) y el sobrante. Sólo si no hay un cierre contable en o después de la fecha en la que se devolvió y su
        /// preasiento no está contabilizado. Devuelve la salida releída
        /// </summary>
        public static SalidaDeObraDtm AnularSobrante(ContextoSe contexto, int idSobrante)
        {
            var sobrante = contexto.SeleccionarPorId<SobranteDeObraDtm>(idSobrante, usarLaCache: false);
            var salida = contexto.SeleccionarPorId<SalidaDeObraDtm>(sobrante.IdElemento, usarLaCache: false);
            salida.ValidarQueEsAlmacenero(contexto, "anular el sobrante");
            if (!salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo))
                GestorDeErrores.Emitir($"Sólo se pueden anular los sobrantes de una {enumNegocio.SalidaObra.Singular(true)} que se está sirviendo");

            var movimiento = sobrante.EntradaEnElAlmacen(contexto);
            ValidarPeriodoAbierto(salida, contexto, sobrante.DevueltoEl, movimiento, "anular el sobrante");

            var linea = contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(sobrante.IdLinea);
            var referencia = movimiento?.Referencia(contexto);
            // el sobrante apunta a su entrada: se desengancha antes de borrarla, y así el sobrante queda con su nueva versión para borrarlo
            sobrante.DesengancharMovimiento(contexto);
            movimiento?.EliminarComoAdministrador(contexto, accionEjecutada: ltrDeUnMovimientoDeAlmacen.Accion_AnularSobranteDeObra);
            sobrante.Eliminar(contexto, parametros: new Dictionary<string, object> { { ltrParametrosNeg.EstaEjecutandoUnaAccion, true } });

            salida.CrearTraza(contexto, "Sobrante anulado", $"{contexto.Usuario.Expresion} ha anulado el sobrante del {sobrante.DevueltoEl:dd/MM/yyyy} de {sobrante.Cantidad:0.####} de la línea {linea.Expresion(contexto)}" +
                (referencia is null ? "" : $" (movimiento '{referencia}')"));
            salida.OlvidarGastosDelExpediente();
            return contexto.SeleccionarPorId<SalidaDeObraDtm>(salida.Id, usarLaCache: false);
        }

        //------------------------------------------------------------------------------------------------------------- transiciones

        // DSO: En cumplimentación --> DSO: Cancelar --> DSO: Cancelado: no puede tener nada servido (en cumplimentación nunca lo tiene)
        public static void AntesDeCancelar(this SalidaDeObraDtm salida, ContextoSe contexto)
        {
            if (salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto, usarLaCache: false).Any(l => l.Servida(contexto)))
                GestorDeErrores.Emitir($"La {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' tiene líneas servidas, no se puede cancelar");
        }

        // DSO: Sirviendo --> DSO: Cerrar --> DSO: Cerrado: ha de tener algo servido; lo pendiente se queda sin servir. Cerrarla es cosa del almacenero,
        // como servirla (la transición del sistema que la cierra al servirlo todo también pasa por aquí, y la aplica siempre el almacenero)
        public static void AntesDeCerrar(this SalidaDeObraDtm salida, ContextoSe contexto)
        {
            salida.ValidarQueEsAlmacenero(contexto, $"cerrar la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}'");
            if (!salida.Detalles<LineaDeUnaSalidaDeObraDtm>(contexto, usarLaCache: false).Any(l => l.Servida(contexto)))
                GestorDeErrores.Emitir($"La {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' no tiene nada servido, no se puede cerrar: cancélela");
        }

        //------------------------------------------------------------------------------------------------------------- movimientos

        // Concepto del movimiento de almacén de una salida de obra o de un sobrante (origen del movimiento y concepto de su preasiento); null
        // si el movimiento no es de una salida de obra
        public static (SalidaDeObraDtm salida, LineaDeUnaSalidaDeObraDtm linea, bool esSobrante)? OrigenEnSalidaDeObra(this MovimientoDeAlmacenDtm movimiento, ContextoSe contexto)
        {
            if (movimiento.IdLineaDeSalidaDeObra is not null)
            {
                var linea = contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>((int)movimiento.IdLineaDeSalidaDeObra);
                return (linea.SalidaDeObra(contexto), linea, false);
            }
            if (movimiento.IdSobranteDeObra is not null)
            {
                var sobrante = contexto.SeleccionarPorId<SobranteDeObraDtm>((int)movimiento.IdSobranteDeObra);
                var linea = contexto.SeleccionarPorId<LineaDeUnaSalidaDeObraDtm>(sobrante.IdLinea);
                return (linea.SalidaDeObra(contexto), linea, true);
            }
            return null;
        }
    }
}
