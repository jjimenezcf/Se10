using Gestor.Errores;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestorDeElementos.Extensores.Contabilidad;
using GestoresDeNegocio.SistemaDocumental;
using GestoresDeNegocio.TrabajosSometidos;
using Microsoft.EntityFrameworkCore;
using ModeloDeDto;
using ModeloDeDto.Contabilidad;
using ModeloDeDto.SistemaDocumental;
using Newtonsoft.Json;
using ServicioDeDatos;
using ServicioDeDatos.Contabilidad;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Gastos;
using ServicioDeDatos.SistemaDocumental;
using ServicioDeDatos.Terceros;
using ServicioDeDatos.TrabajosSometidos;
using ServicioDeDatos.Ventas;
using System;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestoresDeNegocio.Contabilidad
{
    public class ExportacionesDePreasientos
    {
        public static void ContabilizarEnNcs(EntornoDeUnaAccion entorno)
        {
            var contextoDeLaAccion = entorno.Contexto;

            var entornoTrabajo = entorno.Entrada.LeerValor<EntornoDeTrabajo>(nameof(EntornoDeTrabajo), null);
            var trabajo = entornoTrabajo?.TrabajoDeUsuario ?? null; // entorno.Entrada.LeerValor<TrabajoDeUsuarioDtm>(nameof(TrabajoDeUsuarioDtm), null);
            var contextoDelTrabajo = entornoTrabajo?.ContextoDelEntorno ?? null; // entorno.Entrada.LeerValor<ContextoSe>(nameof(ContextoSe), null);

            var seleccion = SeleccionarPreasientosParaContabilizar(entorno, enumSistemaContable.NCS);
            if (seleccion is null)
                return;
            var (preasientosParaContabilizar, sociedad, ejercicio, fechaContable, respetarFechaContable) = seleccion.Value;

            var generadorNcs = new LoteContableConNcs(contextoDeLaAccion, preasientosParaContabilizar, sociedad, ejercicio,respetarFechaContable, fechaContable);
            try
            {
                generadorNcs.GenerarLoteContable();

                var nombre = entorno.Accion.Expresion + $" el {DateTime.Now.ToString("yyyy-MM-dd HH-mm")}";

                var circuito = ExtensorDePreasientos.CrearCircuitoDeLotes(contextoDeLaAccion, sociedad, nombre, ejercicio, fechaContable);
                var archivoDeAsientos = circuito.AnexarArchivo(contextoDeLaAccion, generadorNcs.DiarioXml);
                new BloqueoDeUnArchivoDtm
                {
                    IdArchivo = archivoDeAsientos.Id,
                    Bloqueado = true
                }.Insertar(contextoDeLaAccion, new Dictionary<string, object> { { nameof(AuditoriaDeUnArchivoDtm.Auditoria), ltrDeUnArchivo.Migrado } });

                entornoTrabajo?.CrearTraza($"Preasientos de la sociedad '{sociedad.Expresion}' asociados a documento de envío");
                var terceros = VincularPreasientos(contextoDeLaAccion, trabajo, contextoDelTrabajo, preasientosParaContabilizar, circuito, enumSistemaContable.NCS);

                ExportarTercerosNcs(generadorNcs, circuito, terceros);

                EnviarCircuito(entornoTrabajo, circuito, enumVistasSistemaDocumental.CrudLotesContables);
                AnotarElTrabajoEnElCircuito(entornoTrabajo, contextoDeLaAccion, circuito);
                entorno.Salida[nameof(CierreContableDtm.IdLote)] = circuito.Id;
            }
            finally
            {
                generadorNcs.Deshacer();
            }

        }

        // Como ContabilizarEnNcs, pero genera un zip con los ficheros de importación de ContaSol (APU, IVS, IVR, PRO y CLI)
        // Se configura en el parámetro SPR_Contabilizar_En de la sociedad: {"IdSociedad": n, "Metodo": "ContabilizarEnContasol", "Nombre": "...", "Digitos": 8}
        public static void ContabilizarEnContasol(EntornoDeUnaAccion entorno)
        {
            var contextoDeLaAccion = entorno.Contexto;

            var entornoTrabajo = entorno.Entrada.LeerValor<EntornoDeTrabajo>(nameof(EntornoDeTrabajo), null);
            var trabajo = entornoTrabajo?.TrabajoDeUsuario ?? null;
            var contextoDelTrabajo = entornoTrabajo?.ContextoDelEntorno ?? null;

            var seleccion = SeleccionarPreasientosParaContabilizar(entorno, enumSistemaContable.ContaSol);
            if (seleccion is null)
                return;
            var (preasientosParaContabilizar, sociedad, ejercicio, fechaContable, respetarFechaContable) = seleccion.Value;
            sociedad.ValidarCuentasDeTesoreria(contextoDeLaAccion);

            var generador = new LoteContableConContasol(contextoDeLaAccion, preasientosParaContabilizar, sociedad, ejercicio, respetarFechaContable, fechaContable);
            try
            {
                var nombre = entorno.Accion.Expresion + $" el {DateTime.Now.ToString("yyyy-MM-dd HH-mm")}";
                var circuito = ExtensorDePreasientos.CrearCircuitoDeLotes(contextoDeLaAccion, sociedad, nombre, ejercicio, fechaContable);

                entornoTrabajo?.CrearTraza($"Preasientos de la sociedad '{sociedad.Expresion}' asociados a documento de envío");
                var terceros = VincularPreasientos(contextoDeLaAccion, trabajo, contextoDelTrabajo, preasientosParaContabilizar, circuito, enumSistemaContable.ContaSol);

                generador.GenerarLoteContable(terceros);
                AnexarLote(contextoDeLaAccion, circuito, generador.LoteZip, generador.Sociedad, terceros, enumSistemaContable.ContaSol);

                EnviarCircuito(entornoTrabajo, circuito, enumVistasSistemaDocumental.CrudLotesContables);
                AnotarElTrabajoEnElCircuito(entornoTrabajo, contextoDeLaAccion, circuito);
                entorno.Salida[nameof(CierreContableDtm.IdLote)] = circuito.Id;
            }
            finally
            {
                generador.Deshacer();
            }
        }

        // Como ContabilizarEnContasol, pero genera un zip con los ficheros para el importador estándar de Odoo (clientes, proveedores,
        // facturas y asientos, ver LoteContableConOdoo). Se configura en el parámetro SPR_Contabilizar_En de la sociedad:
        // {"IdSociedad": n, "Metodo": "ContabilizarEnOdoo", "Nombre": "...", "Digitos": 6}
        public static void ContabilizarEnOdoo(EntornoDeUnaAccion entorno)
        {
            var contextoDeLaAccion = entorno.Contexto;

            var entornoTrabajo = entorno.Entrada.LeerValor<EntornoDeTrabajo>(nameof(EntornoDeTrabajo), null);
            var trabajo = entornoTrabajo?.TrabajoDeUsuario ?? null;
            var contextoDelTrabajo = entornoTrabajo?.ContextoDelEntorno ?? null;

            var seleccion = SeleccionarPreasientosParaContabilizar(entorno, enumSistemaContable.Odoo);
            if (seleccion is null)
                return;
            var (preasientosParaContabilizar, sociedad, ejercicio, fechaContable, respetarFechaContable) = seleccion.Value;
            sociedad.ValidarCuentasDeTesoreria(contextoDeLaAccion);

            var generador = new LoteContableConOdoo(contextoDeLaAccion, preasientosParaContabilizar, sociedad, ejercicio, respetarFechaContable, fechaContable);
            try
            {
                var nombre = entorno.Accion.Expresion + $" el {DateTime.Now.ToString("yyyy-MM-dd HH-mm")}";
                var circuito = ExtensorDePreasientos.CrearCircuitoDeLotes(contextoDeLaAccion, sociedad, nombre, ejercicio, fechaContable);

                entornoTrabajo?.CrearTraza($"Preasientos de la sociedad '{sociedad.Expresion}' asociados a documento de envío");
                var terceros = VincularPreasientos(contextoDeLaAccion, trabajo, contextoDelTrabajo, preasientosParaContabilizar, circuito, enumSistemaContable.Odoo);

                generador.GenerarLoteContable();
                AnexarLote(contextoDeLaAccion, circuito, generador.LoteZip, sociedad, terceros, enumSistemaContable.Odoo);

                EnviarCircuito(entornoTrabajo, circuito, enumVistasSistemaDocumental.CrudLotesContables);
                AnotarElTrabajoEnElCircuito(entornoTrabajo, contextoDeLaAccion, circuito);
                entorno.Salida[nameof(CierreContableDtm.IdLote)] = circuito.Id;
            }
            finally
            {
                generador.Deshacer();
            }
        }

        // Se configura en el parámetro SPR_RegenerarLote_Para de la sociedad: {"IdSociedad": n, "Metodo": "RegenerarLoteOdoo", "Nombre": "..."}
        public static void RegenerarLoteOdoo(EntornoDeUnaAccion entorno)
        {
            var contexto = entorno.Contexto;
            var idLote = entorno.Entrada.LeerValor<int>(ltrDeUnLoteContable.IdLoteContable);
            var lote = contexto.SeleccionarPorId<CircuitoDocDtm>(idLote);
            var preasientos = lote.Vinculados<PreasientoDtm>(contexto);
            if (preasientos.Count == 0)
                GestorDeErrores.Emitir($"El lote contable '{lote.Referencia}' no tiene preasientos asociados, no se puede regenerar el lote contable");

            var sociedad = preasientos.First().Sociedad(contexto);
            sociedad.ValidarCuentasDeTesoreria(contexto);
            lote.MarcarArchivosComoCancelados(contexto);
            var generador = new LoteContableConOdoo(contexto, preasientos, sociedad, ejercicio: DateTime.Now.Year, respetarFechaContable: true, fechaContable: null);
            try
            {
                // el lote siempre incluye todos sus terceros: Odoo los actualiza por su identificador externo
                generador.GenerarLoteContable();
                AnexarLote(contexto, lote, generador.LoteZip, sociedad, (new List<ProveedorDtm>(), new List<ClienteDtm>()), enumSistemaContable.Odoo);
                lote.CrearTraza(contexto, nombre: ltrTrazasDeUnLoteContable.RegenerarlLote, descripción: $"El lote ha sido regenerado por el usuario '{contexto.Usuario.Login}'");
            }
            finally
            {
                generador.Deshacer();
            }
        }

        public static void RegenerarLoteContasol(EntornoDeUnaAccion entorno)
        {
            var contexto = entorno.Contexto;
            var idLote = entorno.Entrada.LeerValor<int>(ltrDeUnLoteContable.IdLoteContable);
            var lote = contexto.SeleccionarPorId<CircuitoDocDtm>(idLote);
            var preasientos = lote.Vinculados<PreasientoDtm>(contexto);
            if (preasientos.Count == 0)
                GestorDeErrores.Emitir($"El lote contable '{lote.Referencia}' no tiene preasientos asociados, no se puede regenerar el lote contable");

            preasientos.First().Sociedad(contexto).ValidarCuentasDeTesoreria(contexto);
            lote.MarcarArchivosComoCancelados(contexto);
            var generador = new LoteContableConContasol(contexto, preasientos, preasientos.First().Sociedad(contexto), ejercicio: DateTime.Now.Year, respetarFechaContable: true, fechaContable: null);
            try
            {
                // al regenerar se vuelven a incluir todos los terceros del lote, ContaSol sustituye los que ya existan si se marca el chequeo de duplicados
                var proveedores = preasientos.Select(p => p.Proveedor(contexto, errorSiNoHay: false)).Where(p => p is not null).GroupBy(p => p.Id).Select(g => g.First()).ToList();
                var clientes = preasientos.Select(p => p.Cliente(contexto, errorSiNoHay: false)).Where(c => c is not null).GroupBy(c => c.Id).Select(g => g.First()).ToList();
                generador.GenerarLoteContable((proveedores, clientes));
                AnexarLote(contexto, lote, generador.LoteZip, generador.Sociedad, (proveedores, clientes), enumSistemaContable.ContaSol);
                lote.CrearTraza(contexto, nombre: ltrTrazasDeUnLoteContable.RegenerarlLote, descripción: $"El lote ha sido regenerado por el usuario '{contexto.Usuario.Login}'");
            }
            finally
            {
                generador.Deshacer();
            }
        }

        // Como ContabilizarEnContasol, pero genera un zip con el libro diario para la plantilla de importación de Holded (ver LoteContableConHolded).
        // Se configura en el parámetro SPR_Contabilizar_En de la sociedad: {"IdSociedad": n, "Metodo": "ContabilizarEnHolded", "Nombre": "...", "Digitos": 8}
        public static void ContabilizarEnHolded(EntornoDeUnaAccion entorno)
        {
            var contextoDeLaAccion = entorno.Contexto;

            var entornoTrabajo = entorno.Entrada.LeerValor<EntornoDeTrabajo>(nameof(EntornoDeTrabajo), null);
            var trabajo = entornoTrabajo?.TrabajoDeUsuario ?? null;
            var contextoDelTrabajo = entornoTrabajo?.ContextoDelEntorno ?? null;

            var seleccion = SeleccionarPreasientosParaContabilizar(entorno, enumSistemaContable.Holded);
            if (seleccion is null)
                return;
            var (preasientosParaContabilizar, sociedad, ejercicio, fechaContable, respetarFechaContable) = seleccion.Value;
            sociedad.ValidarCuentasDeTesoreria(contextoDeLaAccion);

            var generador = new LoteContableConHolded(contextoDeLaAccion, preasientosParaContabilizar, sociedad, ejercicio, respetarFechaContable, fechaContable);
            try
            {
                var nombre = entorno.Accion.Expresion + $" el {DateTime.Now.ToString("yyyy-MM-dd HH-mm")}";
                var circuito = ExtensorDePreasientos.CrearCircuitoDeLotes(contextoDeLaAccion, sociedad, nombre, ejercicio, fechaContable);

                entornoTrabajo?.CrearTraza($"Preasientos de la sociedad '{sociedad.Expresion}' asociados a documento de envío");
                var terceros = VincularPreasientos(contextoDeLaAccion, trabajo, contextoDelTrabajo, preasientosParaContabilizar, circuito, enumSistemaContable.Holded);

                generador.GenerarLoteContable(terceros);
                AnexarLote(contextoDeLaAccion, circuito, generador.LoteZip, sociedad, terceros, enumSistemaContable.Holded);

                EnviarCircuito(entornoTrabajo, circuito, enumVistasSistemaDocumental.CrudLotesContables);
                AnotarElTrabajoEnElCircuito(entornoTrabajo, contextoDeLaAccion, circuito);
                entorno.Salida[nameof(CierreContableDtm.IdLote)] = circuito.Id;
            }
            finally
            {
                generador.Deshacer();
            }
        }

        // Se configura en el parámetro SPR_RegenerarLote_Para de la sociedad: {"IdSociedad": n, "Metodo": "RegenerarLoteHolded", "Nombre": "..."}.
        // Holded no detecta duplicados: antes de importar el lote regenerado hay que borrar en Holded los asientos del anterior (ver su LEEME)
        public static void RegenerarLoteHolded(EntornoDeUnaAccion entorno)
        {
            var contexto = entorno.Contexto;
            var idLote = entorno.Entrada.LeerValor<int>(ltrDeUnLoteContable.IdLoteContable);
            var lote = contexto.SeleccionarPorId<CircuitoDocDtm>(idLote);
            var preasientos = lote.Vinculados<PreasientoDtm>(contexto);
            if (preasientos.Count == 0)
                GestorDeErrores.Emitir($"El lote contable '{lote.Referencia}' no tiene preasientos asociados, no se puede regenerar el lote contable");

            var sociedad = preasientos.First().Sociedad(contexto);
            sociedad.ValidarCuentasDeTesoreria(contexto);
            lote.MarcarArchivosComoCancelados(contexto);
            var generador = new LoteContableConHolded(contexto, preasientos, sociedad, ejercicio: DateTime.Now.Year, respetarFechaContable: true, fechaContable: null);
            try
            {
                var proveedores = preasientos.Select(p => p.Proveedor(contexto, errorSiNoHay: false)).Where(p => p is not null).GroupBy(p => p.Id).Select(g => g.First()).ToList();
                var clientes = preasientos.Select(p => p.Cliente(contexto, errorSiNoHay: false)).Where(c => c is not null).GroupBy(c => c.Id).Select(g => g.First()).ToList();
                generador.GenerarLoteContable((proveedores, clientes));
                AnexarLote(contexto, lote, generador.LoteZip, sociedad, (proveedores, clientes), enumSistemaContable.Holded);
                lote.CrearTraza(contexto, nombre: ltrTrazasDeUnLoteContable.RegenerarlLote, descripción: $"El lote ha sido regenerado por el usuario '{contexto.Usuario.Login}'");
            }
            finally
            {
                generador.Deshacer();
            }
        }

        // Anexa al lote el zip generado (bloqueado) y marca los terceros como migrados al sistema contable
        private static void AnexarLote(ContextoSe contexto, CircuitoDocDtm circuito, string loteZip, SociedadDtm sociedad, (List<ProveedorDtm> proveedores, List<ClienteDtm> clientes) terceros, enumSistemaContable sistema)
        {
            var archivo = circuito.AnexarArchivo(contexto, loteZip);
            new BloqueoDeUnArchivoDtm
            {
                IdArchivo = archivo.Id,
                Bloqueado = true
            }.Insertar(contexto, new Dictionary<string, object> { { nameof(AuditoriaDeUnArchivoDtm.Auditoria), ltrDeUnArchivo.Migrado } });

            var planContable = sociedad.PlanContable().IdPlanContable;
            foreach (var proveedor in terceros.proveedores.Where(p => !p.Migrado(contexto, sistema, planContable)))
                proveedor.MarcarComoMigrado(contexto, sistema, planContable);
            foreach (var cliente in terceros.clientes.Where(c => !c.Migrado(contexto, sistema, planContable)))
                cliente.MarcarComoMigrado(contexto, sistema, planContable);
        }

        // Selecciona los preasientos pendientes de la sociedad que cumplen los filtros y los transita a contabilizados;
        // devuelve null si no hay nada que contabilizar y se está ejecutando como trabajo (ya se ha anotado el motivo)
        private static (List<PreasientoDtm> preasientos, SociedadDtm sociedad, int ejercicio, DateTime? fechaContable, bool respetarFechaContable)? SeleccionarPreasientosParaContabilizar(EntornoDeUnaAccion entorno, enumSistemaContable sistema)
        {
            var contextoDeLaAccion = entorno.Contexto;

            var entornoTrabajo = entorno.Entrada.LeerValor<EntornoDeTrabajo>(nameof(EntornoDeTrabajo), null);
            var trabajo = entornoTrabajo?.TrabajoDeUsuario ?? null;


            var filtrosJson = entorno.Entrada.LeerValor(ltrFiltros.filtro, "");
            var filtros = filtrosJson.IsNullOrEmpty() ? new List<ClausulaDeFiltrado>() : JsonConvert.DeserializeObject<List<ClausulaDeFiltrado>>(filtrosJson);

            if (filtros.Any(f => f.Clausula.ToLower() == ltrFiltros.IdsDeEstado.ToLower()))
                GestorDeErrores.Emitir($"Está intentando contabilizar y ha filtrado por estados, esto no está permitido");

            var descontabilizar = entorno.Entrada.LeerValor<bool>(nameof(CrearLoteContableDto.Descontabilizar), false);
            var respetarFechaContable = entorno.Entrada.LeerValor<bool>(nameof(CrearLoteContableDto.RespetarFechaContable), false);
            var idSociedad = entorno.Entrada.LeerValor<int>(nameof(SociedadDtm.Id));
            filtros.Add(new ClausulaDeFiltrado
            {
                Clausula = ltrDeSociedad.FiltroPorIdSociedad,
                Criterio = enumCriteriosDeFiltrado.igual,
                Valor = idSociedad.ToString()
            });
            filtros.Add(new ClausulaDeFiltrado
            {
                Clausula = ltrFiltros.IdsDeEstado,
                Criterio = enumCriteriosDeFiltrado.igual,
                Valor = VariablesDePreasiento.Estados(enumEtapasDePreasiento.SPR_Etapa_Pendiente) + $"{(descontabilizar ? $",{VariablesDePreasiento.Estados(enumEtapasDePreasiento.SPR_Etapa_Contabilizado)}" : "")}"
            });
            var preasientos = contextoDeLaAccion.SeleccionarTodos<PreasientoDtm>(filtros).OrderBy(x => x.NegocioReferenciado).ThenBy(x => x.IdReferenciado).ToList();

            // en un cierre contable solo se traspasan los preasientos con fecha contable desde el último cierre (incluida) hasta la fecha de cierre (no incluida)
            var cerrarHasta = entorno.Entrada.LeerValor<DateTime?>(nameof(CrearCierreContableDto.CerrarHasta), null);
            if (cerrarHasta is not null)
                preasientos = preasientos.Where(p => p.FechaContable.Date < ((DateTime)cerrarHasta).Date).ToList();
            var cerrarDesde = entorno.Entrada.LeerValor<DateTime?>(nameof(CierreContableDto.Desde), null);
            if (cerrarDesde is not null)
                preasientos = preasientos.Where(p => p.FechaContable.Date >= ((DateTime)cerrarDesde).Date).ToList();
            var preasientosParaTransitar = new List<PreasientoDtm>();

            if (descontabilizar)
            {
                foreach (var preasiento in preasientos)
                {
                    if (preasiento.EstaEnLaEtapa(enumEtapasDePreasiento.SPR_Etapa_Contabilizado))
                    {
                        preasiento.AnularContabilizacion(contextoDeLaAccion);
                    }
                }
            }

            foreach (var preasiento in preasientos)
            {
                var mensaje = "";
                if (!preasiento.EstaEnLaEtapa(enumEtapasDePreasiento.SPR_Etapa_Pendiente))
                {
                    mensaje = $"El preasiento '{preasiento.Referencia}' no se puede enviar a {sistema} por no estar pendiente";
                    if (trabajo is null)
                        GestorDeErrores.Emitir(mensaje);
                }
                else
                {
                    var circuitos = preasiento.Vinculados<CircuitoDocDtm>(contextoDeLaAccion);
                    if (circuitos.Count > 0)
                    {
                        mensaje = $"El preasiento '{preasiento.Referencia}' no se puede enviar a {sistema} por estar vinculado al lote contable '{circuitos[0].Referencia}'";
                        if (trabajo is null)
                            GestorDeErrores.Emitir(mensaje);
                    }
                }

                mensaje = preasiento.DimeSiEstaBien(contextoDeLaAccion);
                if (mensaje.IsNullOrEmpty())
                    preasientosParaTransitar.Add(preasiento);
                else
                {
                    if (entornoTrabajo is not null)
                        entornoTrabajo.AnotarError($"{preasiento.NegocioReferenciado.Singular()}: {preasiento.Referencia}", mensaje);

                    preasiento.CrearTraza(contextoDeLaAccion, $"No se pudo enviar a {sistema}", $"El envío a {sistema} no se pudo realizar: " + mensaje);
                }
            }

            var sociedad = contextoDeLaAccion.SeleccionarPorId<SociedadDtm>(idSociedad);
            if (preasientosParaTransitar.Count == 0)
            {
                var m = $"No hay preasientos para enviar a {sistema} para la sociedad '{sociedad.Expresion}'";
                if (entornoTrabajo is not null)
                {
                    entornoTrabajo.CrearTraza(m);
                    return null;
                }
                else
                    GestorDeErrores.Emitir(m);
            }

            var fechaContable = entorno.Entrada.LeerValor<DateTime?>(nameof(PreasientoDtm.FechaContable));
            var procesarElEjercicio = entorno.Entrada.LeerValor(nameof(CrearLoteContableDto.Ejercicio), DateTime.Now.Year);
            int ejercicio = fechaContable is null ? procesarElEjercicio : ((DateTime)fechaContable).Year;

            if (ejercicio > DateTime.Now.Year)
            {
                var m = $"No se puede procesar el ejercicio '{ejercicio}' porque es mayor que el ejercicio actual '{DateTime.Now.Year}'";
                if (entornoTrabajo is not null)
                {
                    entornoTrabajo.CrearTraza(m);
                    return null;
                }
                else
                    GestorDeErrores.Emitir(m);
            }

            if (ejercicio+1 < DateTime.Now.Year)
            {
                var m = $"No se puede procesar el ejercicio '{ejercicio}' porque es anterior a dos años al ejercicio actual '{DateTime.Now.Year}'";
                if (entornoTrabajo is not null)
                {
                    entornoTrabajo.CrearTraza(m);
                    return null;
                }
                else
                    GestorDeErrores.Emitir(m);
            }

            var preasientosParaContabilizar = new List<PreasientoDtm>();
            foreach (var preasiento in preasientosParaTransitar)
            {
                try
                {
                    if (preasiento.Ejercicio != ejercicio)
                    {
                        if (entornoTrabajo is null)
                            GestorDeErrores.Emitir($"El preasiento '{preasiento.Referencia}' es del ejercio '{preasiento.Ejercicio}' y el ejercicio contable seleccionado es '{ejercicio}'");
                        else
                        {
                            entornoTrabajo.CrearTraza($"El preasiento '{preasiento.Referencia}' es del ejercio '{preasiento.Ejercicio}' y el ejercicio contable seleccionado es '{ejercicio}'");
                            continue;
                        }
                    }

                    if (preasiento.HayQueCancelarlo(contextoDeLaAccion))
                    {
                        preasiento.CancelarPreasientoPorEstarloSuReferenciado(contextoDeLaAccion);
                        continue;
                    }

                    preasiento.TransitarALaEtapa(contextoDeLaAccion,
                        enumEtapasDePreasiento.SPR_Etapa_Contabilizado.EstadosDeLaEtapa(),
                        new Dictionary<string, object> { { ltrParametrosNeg.EstaEjecutandoUnaAccion, true } },
                        delSistema: true);
                    preasientosParaContabilizar.Add(preasiento);
                }
                catch (Exception e)
                {
                    if (entornoTrabajo is not null)
                        entornoTrabajo.AnotarError($"preasiento {preasiento.Referencia}", e.Message);
                    else
                    {
                        if (preasientosParaTransitar.Count == 1)
                            throw;
                    }
                    preasiento.CrearTraza(contextoDeLaAccion, $"No se pudo enviar a {sistema}", $"El envío de preasiento a {sistema} falló por: " + e.Message);
                }
            }

            if (preasientosParaContabilizar.Count != preasientosParaTransitar.Count)
            {
                if (entornoTrabajo is null)
                    GestorDeErrores.Emitir($"No hay preasientos a transitar a la etapa '{enumEtapasDePreasiento.SPR_Etapa_Contabilizado.Nombre()}', consulte los motivos");

                if (preasientosParaContabilizar.Count == 0)
                    return null;
            }

            return (preasientosParaContabilizar, sociedad, ejercicio, fechaContable, respetarFechaContable);
        }

        public static void EstimacionDirectaEnNcs(EntornoDeUnaAccion entorno)
        {
            var contexto = entorno.Contexto;

            var entornoTrabajo = entorno.Entrada.LeerValor<EntornoDeTrabajo>(nameof(EntornoDeTrabajo), null);
            var trabajo = entornoTrabajo?.TrabajoDeUsuario ?? null; // entorno.Entrada.LeerValor<TrabajoDeUsuarioDtm>(nameof(TrabajoDeUsuarioDtm), null);
            var contextoDelTrabajo = entornoTrabajo?.ContextoDelEntorno ?? null; // entorno.Entrada.LeerValor<ContextoSe>(nameof(ContextoSe), null);


            var ejercicio = entorno.Entrada.LeerValor(nameof(CrearLoteContableDto.Ejercicio), DateTime.Now.Year);

            var idSociedad = entorno.Entrada.LeerValor<int>(nameof(SociedadDtm.Id));
            var sociedad = contexto.SeleccionarPorId<SociedadDtm>(idSociedad);
            var actEdDeLaSociedad = sociedad.ActividadesDeEstimacionDirecto();
            var actividades = actEdDeLaSociedad.Select(a => a.Actividad).Distinct();
            foreach (var actividad in actividades)
            {
                var tran = contexto.IniciarTransaccion();
                try
                {
                    GenerarEstimacionDirecta(entorno, entornoTrabajo, sociedad, actEdDeLaSociedad, actividad, ejercicio);
                    entornoTrabajo?.CrearTraza($"Actividad '{actividad}' procesada para la sociedad '{sociedad.RazonSocial}' en el ejercicio '{ejercicio}'");
                    contexto.Commit(tran);
                }
                catch (Exception ex)
                {
                    entornoTrabajo?.AnotarError(ex);
                    contexto.Rollback(tran);

                    if (entornoTrabajo == null) throw;
                }
            }

        }

        public static void ExportarTodosLosTercerosNcs(EntornoDeUnaAccion entorno)
        {
            var idSociedad = entorno.Entrada.LeerValor<int>(nameof(SociedadDtm.Id));
            var sociedad = entorno.Contexto.SeleccionarPorId<SociedadDtm>(idSociedad);
            var generadorDelote = new LoteContableConNcs(entorno.Contexto, new List<PreasientoDtm>(), sociedad, ejercicio: DateTime.Now.Year,respetarFechaContable: true, fechaContable: null);
            var proveedores = entorno.Contexto.Set<ProveedorDtm>().Where(p => p.Baja == false).ToList();
            var clientes = entorno.Contexto.Set<ClienteDtm>().Where(c => c.Baja == false).ToList();

            var circuito = ExtensorDePreasientos.CrearCircuitoDeLotesDeTerceros(entorno.Contexto, sociedad, $"Lote de todos los terceros '{DateTime.Now.ToString()}'", DateTime.Now.Year);

            ExportarTercerosNcs(generadorDelote, circuito, (proveedores, clientes));

            var entornoTrabajo = entorno.Entrada.LeerValor<EntornoDeTrabajo>(nameof(EntornoDeTrabajo), null);
            entornoTrabajo.Enlaces.Add(TipoDtoElmento.Crear<CircuitoDocDto>(circuito));
        }

        public static void RegenerarLoteContable(EntornoDeUnaAccion entorno)
        {
            var contexto = entorno.Contexto;
            var idLote = entorno.Entrada.LeerValor<int>(ltrDeUnLoteContable.IdLoteContable);
            var lote = entorno.Contexto.SeleccionarPorId<CircuitoDocDtm>(idLote);
            var preasientos = lote.Vinculados<PreasientoDtm>(entorno.Contexto);
            if (preasientos.Count == 0)
            {
                GestorDeErrores.Emitir($"El lote contable '{lote.Referencia}' no tiene preasientos asociados, no se puede regenerar el lote contable");
            }

            lote.MarcarArchivosComoCancelados(contexto);
            var generadorNcs = new LoteContableConNcs(entorno.Contexto, preasientos, preasientos.First().Sociedad(contexto), ejercicio: DateTime.Now.Year, respetarFechaContable: true, fechaContable: null);
            try
            {
                generadorNcs.GenerarLoteContable();
                var nombre = entorno.Accion.Expresion + $" el {DateTime.Now.ToString("yyyy-MM-dd HH-mm")}";
                var archivoDeAsientos = lote.AnexarArchivo(entorno.Contexto, generadorNcs.DiarioXml);
                new BloqueoDeUnArchivoDtm
                {
                    IdArchivo = archivoDeAsientos.Id,
                    Bloqueado = true
                }.Insertar(entorno.Contexto, new Dictionary<string, object> { { nameof(AuditoriaDeUnArchivoDtm.Auditoria), ltrDeUnArchivo.Migrado } });
                lote.CrearTraza(contexto, nombre: ltrTrazasDeUnLoteContable.RegenerarlLote, descripción: $"El lote ha sido regenerado por el usuario '{contexto.Usuario.Login}'");
            }
            finally
            {
                generadorNcs.Deshacer();
            }
        }

        private static (List<ProveedorDtm> proveedoresContables, List<ClienteDtm> clientesContables) VincularPreasientos(ContextoSe contextoDeLaAccion, TrabajoDeUsuarioDtm trabajo, ContextoSe contextoDelTrabajo, List<PreasientoDtm> contabilizarEnNcs, CircuitoDocDtm circuito, enumSistemaContable sistema)
        {
            var proveedoresContables = new List<ProveedorDtm>();
            var clientesContables = new List<ClienteDtm>();

            foreach (var preasiento in contabilizarEnNcs)
            {
                if (trabajo is not null && contextoDelTrabajo is not null)
                    GestorDeTrazasDeUnTrabajo.AnotarTraza(contextoDelTrabajo, trabajo, $"preasiento '{preasiento.Referencia}' enviado a Ncs");

                if (circuito is not null)
                {
                    GestorDeVinculos.Vincular(contextoDeLaAccion, preasiento, circuito);
                }

                var proveedor = preasiento.Proveedor(contextoDeLaAccion, errorSiNoHay: false);
                if (proveedor is not null && !proveedoresContables.Any(p => p.Id == proveedor.Id))
                {
                    if (!proveedor.Migrado(contextoDeLaAccion, sistema, preasiento.Cg(contextoDeLaAccion).Sociedad(contextoDeLaAccion).PlanContable().IdPlanContable))
                    {
                        proveedoresContables.Add(proveedor);
                    }
                }

                var cliente = preasiento.Cliente(contextoDeLaAccion, errorSiNoHay: false);
                if (cliente is not null && !clientesContables.Any(c => c.Id == cliente.Id))
                {
                    if (!cliente.Migrado(contextoDeLaAccion, sistema, preasiento.Cg(contextoDeLaAccion).Sociedad(contextoDeLaAccion).PlanContable().IdPlanContable))
                    {
                        clientesContables.Add(cliente);
                    }
                }
            }

            return (proveedoresContables, clientesContables);
        }

        private static void EnviarCircuito(EntornoDeTrabajo entornoTrabajo, CircuitoDocDtm circuito, string vista)
        {
            if (entornoTrabajo == null) { return; }

            var contextoDeLaAccion = entornoTrabajo.contextoDelProceso;

            var enlace = TipoDtoElmento.Crear<CircuitoDocDto>(circuito, vista);
            entornoTrabajo.Enlaces.Add(enlace);

            GestorDeCorreos.CrearCorreoPara(contextoDeLaAccion
                , new List<string> { contextoDeLaAccion.SeleccionarPorId<UsuarioDtm>(entornoTrabajo.TrabajoDeUsuario.IdEjecutor).eMail }
                , "Preasientos a importar en Ncs"
                , "Se adjunta el enlaces a los xmls de los preasientos a importar en Ncs"
                , new List<TipoDtoElmento> { enlace }
                , new List<string>()
                );
        }

        // Al final del proceso: observación de administrador en el lote (o estimación) con la url del trabajo sometido que lo generó.
        // Es informativa: si falla no afecta al lote generado
        private static void AnotarElTrabajoEnElCircuito(EntornoDeTrabajo entornoTrabajo, ContextoSe contexto, CircuitoDocDtm circuito)
        {
            if (entornoTrabajo?.TrabajoDeUsuario is null) return;

            try
            {
                var urlDelTrabajo = new UriBuilder(CacheDeVariable.Cfg_UrlBase)
                {
                    Path = $"/{enumControladoresEntorno.TrabajosDeUsuario}/{enumVistasEntorno.CrudDeTrabajosDeUsuario}",
                    Query = $"id={entornoTrabajo.TrabajoDeUsuario.Id}"
                }.Uri.ToString();
                circuito.CrearObservacion(contexto, ltrDeUnPreasiento.ObservacionTrabajoQueGeneroElLote, urlDelTrabajo,
                    new Dictionary<string, object> { { ltrDeObservaciones.CreadaPorAdminSe, true } });
            }
            catch (Exception e)
            {
                entornoTrabajo.CrearTraza($"No se ha podido crear la observación '{ltrDeUnPreasiento.ObservacionTrabajoQueGeneroElLote}' en '{circuito.Referencia}': {e.Message}");
            }
        }

        private static void ExportarTercerosNcs(LoteContableConNcs generadorDeLote, CircuitoDocDtm circuito, (List<ProveedorDtm> proveedores, List<ClienteDtm> clientes) terceros)
        {
            ContextoSe contextoDeLaAccion = generadorDeLote.Contexto;
            if (terceros.proveedores.Any() || terceros.clientes.Any())
            {
                ArchivoDtm archivoAsociado = null;

                generadorDeLote.GenerarTerceros(terceros);
                foreach (var proveedor in terceros.proveedores)
                {
                    if (archivoAsociado is null)
                        archivoAsociado = ServidorDocumental.AnexarArchivo(contextoDeLaAccion, enumNegocio.Proveedor, proveedor.Id, generadorDeLote.TercerosXml, sanitizar: false);
                    else
                        GestorDeVinculos.Vincular(contextoDeLaAccion, proveedor, archivoAsociado);
                    proveedor.MarcarComoMigrado(contextoDeLaAccion, enumSistemaContable.NCS, generadorDeLote.Sociedad.PlanContable().IdPlanContable);
                }

                foreach (var cliente in terceros.clientes)
                {
                    if (archivoAsociado is null)
                        archivoAsociado = ServidorDocumental.AnexarArchivo(contextoDeLaAccion, enumNegocio.Cliente, cliente.Id, generadorDeLote.TercerosXml, sanitizar: false);
                    else
                        GestorDeVinculos.Vincular(contextoDeLaAccion, cliente, archivoAsociado);
                    cliente.MarcarComoMigrado(contextoDeLaAccion, enumSistemaContable.NCS, generadorDeLote.Sociedad.PlanContable().IdPlanContable);
                }

                circuito.Vincular(contextoDeLaAccion, archivoAsociado);
                new BloqueoDeUnArchivoDtm
                {
                    IdArchivo = archivoAsociado.Id,
                    Bloqueado = true
                }.Insertar(contextoDeLaAccion, new Dictionary<string, object> { { nameof(AuditoriaDeUnArchivoDtm.Auditoria), ltrDeUnArchivo.Migrado } });

            }

        }

        private static void GenerarEstimacionDirecta(EntornoDeUnaAccion entorno, EntornoDeTrabajo entornoTrabajo, SociedadDtm sociedad, List<ActividadesEstimacionDirecta> actividades, string actividad, int ejercicio)
        {
            ContextoSe contexto = entorno.Contexto;

            var filtrosJson = entorno.Entrada.LeerValor(ltrFiltros.filtro, "");
            var filtros = filtrosJson.IsNullOrEmpty() ? new List<ClausulaDeFiltrado>() : JsonConvert.DeserializeObject<List<ClausulaDeFiltrado>>(filtrosJson);
            List<FacturaEmtDtm> emitidas = FacturasEmitidasParaEstimar(sociedad, actividades, actividad, ejercicio, contexto, filtros);
            List<FacturaRecDtm> recibidas = FacturasRecibidasParaEstimar(sociedad, actividades, actividad, ejercicio, contexto, filtros);
            List<PagoDtm> pagos = PagosParaEstimar(sociedad, actividades, actividad, ejercicio, contexto, filtros);

            var ed = new EstimacionDirectaNcs(contexto, sociedad, ejercicio, actividad);
            try
            {
                ed.GenerarAsientosEd(emitidas, recibidas, pagos);
                var hoy = DateTime.Now;
                var nombre = entorno.Accion.Expresion + $" el {hoy.ToString("yyyy-MM-dd HH-mm")}";
                var circuito = ExtensorDePreasientos.CrearCircuitoDeLotes(contexto, sociedad, nombre, ejercicio, null);
                var archivoDeAsientos = circuito.AnexarArchivoConBloqueo(contexto, ed.DiarioXml, ltrDeUnArchivo.Migrado);
                if (ed.HayTerceros)
                {
                    var archivosDeTerceros = circuito.AnexarArchivoConBloqueo(contexto, ed.TercerosXml, ltrDeUnArchivo.Migrado);
                }
                foreach (var emitida in emitidas) GestorDeVinculos.Vincular(contexto, emitida, circuito);
                foreach (var recibida in recibidas) GestorDeVinculos.Vincular(contexto, recibida, circuito);
                foreach (var pago in pagos) GestorDeVinculos.Vincular(contexto, pago, circuito);
                EnviarCircuito(entornoTrabajo, circuito, enumVistasSistemaDocumental.CrudEstimacionesDirectas);
                AnotarElTrabajoEnElCircuito(entornoTrabajo, contexto, circuito);
            }
            finally
            {
                ed.Deshacer();
            }
        }

        //------------------------------------------------------------------------ estimación directa de un cierre contable

        // Facturas y pagos de cada actividad de estimación directa del autónomo que entran en un cierre hasta la fecha indicada: los del
        // ejercicio de esa fecha, anteriores a ella (no incluida, como los preasientos de un cierre) y que no están en ninguna estimación
        // (o solo en estimaciones canceladas). Las actividades sin nada que estimar no aparecen
        private static List<(string actividad, List<FacturaEmtDtm> emitidas, List<FacturaRecDtm> recibidas, List<PagoDtm> pagos)> ParaEstimarEnElCierre(ContextoSe contexto, SociedadDtm sociedad, DateTime cerrarHasta)
        {
            var ejercicio = cerrarHasta.Year;
            var hasta = cerrarHasta.Date;
            var sinFiltros = new List<ClausulaDeFiltrado>();
            var actividades = sociedad.ActividadesDeEstimacionDirecto();
            var resultado = new List<(string, List<FacturaEmtDtm>, List<FacturaRecDtm>, List<PagoDtm>)>();
            foreach (var actividad in actividades.Select(a => a.Actividad).Distinct())
            {
                var emitidas = FacturasEmitidasParaEstimar(sociedad, actividades, actividad, ejercicio, contexto, sinFiltros, hasta);
                var recibidas = FacturasRecibidasParaEstimar(sociedad, actividades, actividad, ejercicio, contexto, sinFiltros, hasta);
                var pagos = PagosParaEstimar(sociedad, actividades, actividad, ejercicio, contexto, sinFiltros, hasta);
                if (emitidas.Count > 0 || recibidas.Count > 0 || pagos.Count > 0)
                    resultado.Add((actividad, emitidas, recibidas, pagos));
            }
            return resultado;
        }

        // Motivo por el que no se puede cerrar el autónomo hasta la fecha indicada, o null si hay algo que estimar
        public static string MotivoSinNadaQueEstimar(ContextoSe contexto, SociedadDtm sociedad, DateTime cerrarHasta)
        {
            if (sociedad.ActividadesDeEstimacionDirecto().Count == 0)
                return $"El autónomo '{sociedad.Expresion}' no tiene definidas actividades de estimación directa";

            if (ParaEstimarEnElCierre(contexto, sociedad, cerrarHasta).Count == 0)
                return $"No hay facturas ni pagos del autónomo '{sociedad.Expresion}' para estimar en el ejercicio '{cerrarHasta.Year}' anteriores al '{cerrarHasta:dd/MM/yyyy}'";

            return null;
        }

        // Cierre contable de un autónomo: genera un único circuito de estimación directa con un diario de Ncs por actividad y un fichero con
        // los terceros de todas ellas, y le vincula las facturas y pagos estimados. Devuelve el circuito, o null si no hay nada que estimar.
        // No gestiona la transacción, lo hace quien lo llama (TrabajosContables.CrearCierreContable)
        public static CircuitoDocDtm EstimacionDirectaDelCierre(EntornoDeTrabajo entornoTrabajo, ContextoSe contexto, SociedadDtm sociedad, DateTime cerrarHasta)
        {
            var ejercicio = cerrarHasta.Year;
            var paraEstimar = ParaEstimarEnElCierre(contexto, sociedad, cerrarHasta);
            if (paraEstimar.Count == 0)
                return null;

            var generadores = new List<EstimacionDirectaNcs>();
            try
            {
                foreach (var (actividad, emitidas, recibidas, pagos) in paraEstimar)
                {
                    var ed = new EstimacionDirectaNcs(contexto, sociedad, ejercicio, actividad);
                    generadores.Add(ed);
                    ed.GenerarAsientosEd(emitidas, recibidas, pagos, generarTerceros: false);
                    entornoTrabajo?.CrearTraza($"Actividad '{actividad}': {emitidas.Count} facturas emitidas, {recibidas.Count} facturas recibidas y {pagos.Count} pagos");
                }

                var nombre = $"Estimación directa en Ncs hasta el {cerrarHasta:yyyy-MM-dd} el {DateTime.Now:yyyy-MM-dd HH-mm}";
                var circuito = ExtensorDePreasientos.CrearCircuitoDeLotes(contexto, sociedad, nombre, ejercicio, null);
                foreach (var ed in generadores)
                    circuito.AnexarArchivoConBloqueo(contexto, ed.DiarioXml, ltrDeUnArchivo.Migrado);

                // los terceros de todas las actividades en un solo fichero y sin repetir
                var clientes = paraEstimar.SelectMany(p => p.emitidas).Select(emt => emt.Cliente(contexto)).GroupBy(c => c.Id).Select(g => g.First()).ToList();
                var proveedores = paraEstimar.SelectMany(p => p.recibidas).Select(rec => rec.Proveedor(contexto)).GroupBy(p => p.Id).Select(g => g.First()).ToList();
                generadores[0].GenerarTerceros(proveedores, clientes);
                if (generadores[0].HayTerceros)
                    circuito.AnexarArchivoConBloqueo(contexto, generadores[0].TercerosXml, ltrDeUnArchivo.Migrado);

                foreach (var (_, emitidas, recibidas, pagos) in paraEstimar)
                {
                    foreach (var emitida in emitidas) GestorDeVinculos.Vincular(contexto, emitida, circuito);
                    foreach (var recibida in recibidas) GestorDeVinculos.Vincular(contexto, recibida, circuito);
                    foreach (var pago in pagos) GestorDeVinculos.Vincular(contexto, pago, circuito);
                }

                EnviarCircuito(entornoTrabajo, circuito, enumVistasSistemaDocumental.CrudEstimacionesDirectas);
                AnotarElTrabajoEnElCircuito(entornoTrabajo, contexto, circuito);
                return circuito;
            }
            finally
            {
                foreach (var ed in generadores)
                    ed.Deshacer();
            }
        }

        // hasta: solo en los cierres contables, facturas y pagos con fecha anterior a ella
        private static List<FacturaEmtDtm> FacturasEmitidasParaEstimar(SociedadDtm sociedad, List<ActividadesEstimacionDirecta> actividades, string actividad, int ejercicio, ContextoSe contexto, List<ClausulaDeFiltrado> filtros, DateTime? hasta = null)
        {
            List<FacturaEmtDtm> emitidas;

            if (filtros.Count == 1 && (filtros.Any(f => f.Clausula == ltrDeUnPreasiento.IdFacturaRecibida) || filtros.Any(f => f.Clausula == ltrDeUnPreasiento.IdPago)))
                return new List<FacturaEmtDtm>();

            var filtro = filtros.FirstOrDefault(f => f.Clausula == nameof(ltrDeUnPreasiento.IdFacturaEmitida));
            if (filtro != null)
            {
                filtro.Clausula = nameof(RegistroDtm.Id);
                emitidas = contexto.SeleccionarTodos<FacturaEmtDtm>(filtros, aplicarJoin: true);
            }
            else
            {
                var tipos = actividades.Where(act => act.Actividad == actividad && act.IdNegocio == enumNegocio.FacturaEmitida.IdNegocio()).Select(act => act.IdTipo).Distinct();
                var estadosDeFacturasNoContabilizables = (enumEtapasDeFacturasEmt.FAE_Etapa_Prefactura.Estados() + "," + enumEtapasDeFacturasEmt.FAE_Etapa_Anulada.Estados()).ToLista<int>(separador: ",");
                var circuitosCancelados = enumEtapasDeCircuitosDoc.CAD_Etapa_Cancelado.Estados().ToLista<int>();

                var consulta = contexto.Set<FacturaEmtDtm>().Include(emt => emt.Cliente).Where(emt =>
                       sociedad.CentrosGestores(contexto).Any(cg => cg.Id == emt.IdCg) &&
                       tipos.Contains(emt.IdTipo) &&
                       !estadosDeFacturasNoContabilizables.Contains(emt.IdEstado) &&
                       emt.Ano != null && emt.Ano == ejercicio &&
                       (hasta == null || emt.FacturadaEl < hasta) &&
                       (
                        //La factura no está en ningún circuito
                        !contexto.Set<CircuitoDocDeUnaFacturaEmtDtm>().Any(cir => cir.idElemento1 == emt.Id)
                          ||
                        //o si lo está, en todos los que esté, están cancelados
                        contexto.Set<CircuitoDocDeUnaFacturaEmtDtm>().Where(cir => cir.idElemento1 == emt.Id)
                        .All(cir => contexto.Set<CircuitoDocDtm>().Any(fc => fc.Id == cir.idElemento2 && circuitosCancelados.Contains(fc.IdEstado)))
                       )
                );

                emitidas = consulta.ToList();
            }

            return emitidas;
        }

        private static List<FacturaRecDtm> FacturasRecibidasParaEstimar(SociedadDtm sociedad, List<ActividadesEstimacionDirecta> actividades, string actividad, int ejercicio, ContextoSe contexto, List<ClausulaDeFiltrado> filtros, DateTime? hasta = null)
        {
            List<FacturaRecDtm> recibidas;
            if (filtros.Count == 1 && (filtros.Any(f => f.Clausula == ltrDeUnPreasiento.IdFacturaEmitida) || filtros.Any(f => f.Clausula == ltrDeUnPreasiento.IdPago)))
                return new List<FacturaRecDtm>();

            var filtro = filtros.FirstOrDefault(f => f.Clausula == nameof(ltrDeUnPreasiento.IdFacturaRecibida));
            if (filtro != null)
            {
                filtro.Clausula = nameof(RegistroDtm.Id);
                recibidas = contexto.SeleccionarTodos<FacturaRecDtm>(filtros, aplicarJoin: true);
            }
            else
            {
                var tipos = actividades.Where(act => act.Actividad == actividad && act.IdNegocio == enumNegocio.FacturaRecibida.IdNegocio()).Select(act => act.IdTipo).Distinct();
                var estadosDeFacturas = (enumEtapasDeFacturasRec.FAR_Etapa_De_Pago.Estados() + "," + enumEtapasDeFacturasRec.FAR_Etapa_Pagada.Estados()).ToLista<int>(separador: Simbolos.Coma);
                var circuitosCancelados = enumEtapasDeCircuitosDoc.CAD_Etapa_Cancelado.Estados().ToLista<int>();

                var consulta = contexto.Set<FacturaRecDtm>().Include(rec => rec.Proveedor).Where(rec =>
                       sociedad.CentrosGestores(contexto).Any(cg => cg.Id == rec.IdCg) &&
                       tipos.Contains(rec.IdTipo) &&
                       estadosDeFacturas.Contains(rec.IdEstado) &&
                       rec.ContabilizadaEl != null && ((DateTime)rec.FacturadaEl).Year == ejercicio &&
                       (hasta == null || rec.FacturadaEl < hasta) &&
                       (
                         // La factura no está en ningún circuito
                         !contexto.Set<CircuitoDocDeUnaFacturaRecDtm>().Any(cir => cir.idElemento1 == rec.Id)
                            ||
                         //o si lo está , entonces todos los circuitos donde está la factura están cancelados
                         contexto.Set<CircuitoDocDeUnaFacturaRecDtm>().Where(cir => cir.idElemento1 == rec.Id)
                        .All(cir => contexto.Set<CircuitoDocDtm>().Any(fc => fc.Id == cir.idElemento2 && circuitosCancelados.Contains(fc.IdEstado)))
                      )
                 );

                recibidas = consulta.ToList();
            }

            return recibidas;
        }

        private static List<PagoDtm> PagosParaEstimar(SociedadDtm sociedad, List<ActividadesEstimacionDirecta> actividades, string actividad, int ejercicio, ContextoSe contexto, List<ClausulaDeFiltrado> filtros, DateTime? hasta = null)
        {
            List<PagoDtm> pagos;
            if (filtros.Count == 1 && (filtros.Any(f => f.Clausula == ltrDeUnPreasiento.IdFacturaEmitida) || filtros.Any(f => f.Clausula == ltrDeUnPreasiento.IdFacturaRecibida)))
                return new List<PagoDtm>();

            var filtro = filtros.FirstOrDefault(f => f.Clausula == nameof(ltrDeUnPreasiento.IdPago));
            if (filtro != null)
            {
                filtro.Clausula = nameof(RegistroDtm.Id);
                pagos = contexto.SeleccionarTodos<PagoDtm>(filtros, aplicarJoin: true);
            }
            else
            {
                var tipos = actividades.Where(act => act.Actividad == actividad && act.IdNegocio == enumNegocio.Pago.IdNegocio()).Select(act => act.IdTipo).Distinct();
                var estados = enumEtapasDePagos.PAG_Etapa_Pagado.Estados().ToLista<int>(separador: ",");
                var circuitosCancelados = enumEtapasDeCircuitosDoc.CAD_Etapa_Cancelado.Estados().ToLista<int>();


                pagos = contexto.Set<PagoDtm>().Where(pag =>
                       sociedad.CentrosGestores(contexto).Any(cg => cg.Id == pag.IdCg) &&
                       pag.IdNaturaleza != null &&
                       tipos.Contains(pag.IdTipo) &&
                       estados.Contains(pag.IdEstado) &&
                       pag.PagadoEl != null && ((DateTime)pag.PagadoEl).Year == ejercicio &&
                       (hasta == null || pag.PagadoEl < hasta) &&
                       (
                            // El pago no está en ningún circuito
                            !contexto.Set<CircuitoDocDeUnPagoDtm>().Any(cir => cir.idElemento1 == pag.Id)
                            ||
                            //o si lo está, entonces todos los circuitos donde está el pago están cancelados
                            contexto.Set<CircuitoDocDeUnPagoDtm>().Where(cir => cir.idElemento1 == pag.Id)
                            .All(cir => contexto.Set<CircuitoDocDtm>().Any(fc => fc.Id == cir.idElemento2 && circuitosCancelados.Contains(fc.IdEstado)))
                       )
                       ).ToList();
            }

            return pagos;
        }
    }
}
