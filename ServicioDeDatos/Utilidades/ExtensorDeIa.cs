using Gestor.Errores;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Gastos;
using ServicioDeDatos.Negocio;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Utilidades;

namespace ServicioDeDatos.Utilidades
{

    public static class ExtensorDeIa
    {
        /// <summary>
        /// Si el error es uno de los conocidos de las IAs (ApiKey no válida, servicio no disponible, sin crédito o cuota, demasiadas
        /// peticiones) lanza un error con un mensaje para el usuario. Si no lo reconoce no hace nada: quien llama debe relanzarlo.
        /// El texto del error de las IAs viene en el mensaje (p. ej. el json de Gemini con "UNAVAILABLE" o "RESOURCE_EXHAUSTED").
        /// </summary>
        public static void EmitirSiEsUnErrorConocido(Exception e, string nombreDeLaIa)
        {
            var texto = "";
            for (var ex = e; ex != null; ex = ex.InnerException)
                texto += ex.Message + Environment.NewLine;
            bool Contiene(params string[] claves) => claves.Any(c => texto.Contains(c, StringComparison.OrdinalIgnoreCase));

            if (Contiene("API key not valid"))
                GestorDeErrores.Emitir(ltrIa.Mensaje_ApiKey_NoDefinida.Replace("[ia]", nombreDeLaIa));
            if (Contiene("UNAVAILABLE", "high demand", "Service Unavailable", "overloaded"))
                GestorDeErrores.Emitir(ltrIa.Mensaje_No_Disponible.Replace("[ia]", nombreDeLaIa));
            if (Contiene("quota", "billing", "credit", "Payment Required", "insufficient_funds"))
                GestorDeErrores.Emitir(ltrIa.Mensaje_Sin_Credito.Replace("[ia]", nombreDeLaIa));
            if (Contiene("Too Many Request", "RESOURCE_EXHAUSTED", "rate limit"))
                GestorDeErrores.Emitir(ltrIa.Mensaje_Demasadas_Peticiones.Replace("[ia]", nombreDeLaIa));
        }

        public static IIa CrearIa(IaDeEntorno ia)
        {
            try
            {
                return ia.Enumerado switch
                {
                    enumIa.IaPerplexity => new IaPerplexity(ia.ApiKey, ia.Modelo),
                    enumIa.IaMistral => new IaMistral(ia.ApiKey, ia.Modelo),
                    enumIa.IaGeminis => new IaGeminis(ia.ApiKey, ia.Modelo),
                    enumIa.IaClaude => new IaClaude(ia.ApiKey, ia.Modelo),
                    enumIa.IaApyhub => new IaApyhub(ia.ApiKey),
                    _ => throw new Exception(IIa.IA_Seleccionada_No_Valida + $". Ias disponibles: '{nameof(IaPerplexity)}, {nameof(IaMistral)}, {nameof(IaGeminis)}, {nameof(IaApyhub)}'")
                };
            }
            catch (Exception e)
            {
                if (e.Message.StartsWith(IIa.IA_ApiKey_No_Valida) || e.Message.StartsWith(IIa.IA_Modelo_No_Valido) || e.Message.StartsWith(IIa.IA_Seleccionada_No_Valida))
                    GestorDeErrores.Emitir(e.Message);
                throw;
            }
        }

        public static string IndicePregunta(string guid, string pregunta) => $"{guid}_{pregunta.ToLower().Replace(" ", "")}";

        // El prompt de filtros pide un array de ClausulaDeFiltrado, pero la IA a veces lo envuelve en un objeto ({"filtros": [...]}, el formato del
        // prompt de conteo, que puede estar en el historial de la sesión) o devuelve una única cláusula: se aceptan esas formas y se devuelve
        // también el json normalizado (el array), que es el que se guarda como respuesta para no arrastrar el formato incorrecto al historial
        public static (List<ClausulaDeFiltrado> filtros, string json) LeerFiltrosDeIa(string json)
        {
            var token = Newtonsoft.Json.Linq.JToken.Parse(string.IsNullOrWhiteSpace(json) ? "[]" : json);
            if (token is Newtonsoft.Json.Linq.JObject objeto)
            {
                var propiedadConFiltros = objeto.Properties().FirstOrDefault(p => p.Name.Equals("filtros", StringComparison.OrdinalIgnoreCase) && p.Value is Newtonsoft.Json.Linq.JArray)
                                       ?? objeto.Properties().FirstOrDefault(p => p.Value is Newtonsoft.Json.Linq.JArray);
                if (propiedadConFiltros != null)
                    token = propiedadConFiltros.Value;
                else if (objeto.Properties().Any(p => p.Name.Equals(nameof(ClausulaDeFiltrado.Clausula), StringComparison.OrdinalIgnoreCase)))
                    token = new Newtonsoft.Json.Linq.JArray(objeto);
                else
                    GestorDeErrores.Emitir($"La IA no ha devuelto los filtros en el formato esperado (un array de cláusulas): {json}");
            }

            var filtros = token.ToObject<List<ClausulaDeFiltrado>>() ?? new List<ClausulaDeFiltrado>();
            return (filtros, token.ToString(Newtonsoft.Json.Formatting.None));
        }

        public async static Task<string> AnalizarTextoParaFiltros(ContextoSe contexto, enumNegocio negocio, IIa ia, string texto, string listaDeCg, string listaDeTipos, string listaDeEstados,
            string listaDeTransiciones, string etapas, string guid, bool nuevaPregunta)
        {
            if (!ApiDeEnsamblados.ImplementaInterface(ia.GetType(), typeof(IIaPromptFiltrar).FullName))
                GestorDeErrores.Emitir($"La Ia {ia.GetType().Name} no implementa la interfaz necesaria para analizar el texto para filtros ({nameof(IIaPromptFiltrar)})");



            var reglasEspecificas = CacheDeVariable.IA_Resetera_Filtros
            ? negocio.Resetear(enumParametrosDeNegocio.IA_Prompt_Filtro, negocio.FiltoPorDefecto())
            : negocio.Parametro(enumParametrosDeNegocio.IA_Prompt_Filtro, crearParametro: true, valorPorDefecto: negocio.FiltoPorDefecto()).Valor;


            var cabecera = $"{nameof(UsuarioDtm.Id)}| {nameof(UsuarioDtm.Nombre)}|{nameof(UsuarioDtm.Apellido)}|{nameof(UsuarioDtm.Login)}";
            var filas = string.Join(Environment.NewLine,
                contexto.Set<UsuarioDtm>()
                        .Select(x => new { x.Id, x.Nombre, x.Apellido, x.Login })
                        .ToList()
                        .Select(x => $"{x.Id}|{x.Nombre}|{x.Apellido}|{x.Login}"));

            var listaUsuarios = $"{cabecera}{Environment.NewLine}{filas}";


            var historial = string.Empty;
            if (!nuevaPregunta)
            {
                var cache = ServicioDeCaches.Obtener(CacheDe.Ia_Filtros);
                var preguntas = IaPreguntaSql.LeerPreguntasDelGuid(contexto, guid).ToList();
                foreach (var registro in preguntas)
                {
                    var pregunta = cache.Keys.FirstOrDefault(key => key.Equals(IndicePregunta(guid, registro.Pregunta)));
                    if (pregunta != null)
                    {
                        historial = historial + $"Pregunta: \"{registro.Pregunta}\"\nRespuesta: {registro.Respuesta}";
                    }
                }
            }

            ((IIaPromptFiltrar)ia).PromptFiltrar = IIaPromptFiltrar.Prompt.Replace(IIaPromptFiltrar.Texto, texto)
                .Replace(IIaPromptFiltrar.ListaDeCentrosGestores, Environment.NewLine + listaDeCg)
                .Replace(IIaPromptFiltrar.ListaDeTipos, Environment.NewLine + listaDeTipos)
                .Replace(IIaPromptFiltrar.ListaDeEstados, Environment.NewLine + listaDeEstados)
                .Replace(IIaPromptFiltrar.ListaDeTransiciones, Environment.NewLine + listaDeTransiciones)
                .Replace(IIaPromptFiltrar.ReglasEspecíficas, Environment.NewLine + reglasEspecificas)
                .Replace(IIaPromptFiltrar.NegocioTratado, Environment.NewLine + negocio.Plural())
                .Replace(IIaPromptFiltrar.ListaDeUsuarios, Environment.NewLine + listaUsuarios)
                .Replace(IIaPromptFiltrar.UsuarioConectado, UsuarioConectadoParaIa(contexto))
                .Replace(IIaPromptFiltrar.FechaDeHoy, ExtensorDeFechas.FechaFormatoIso8601(DateTime.Now))
                .Replace(IIaPromptFiltrar.ListaDeEtapas, Environment.NewLine + etapas)
                .Replace(IIaPromptFiltrar.HistorialDeSesion, historial);

            contexto.IniciarTraza($"{negocio}-prompt-{contexto.Usuario.Login}", debugar: true);
            try
            {
                contexto.AnotarTraza($"Prompt: {texto}", ((IIaPromptFiltrar)ia).PromptFiltrar);
                var json = await ((IIaPromptFiltrar)ia).AnalizarTextoParaFiltros(texto);
                contexto.AnotarTraza($"Json de respuesta: {texto}", json);
                return json;
            }
            catch (Exception ex) when (!ex.Data.Contains(GestorDeErrores.Datos.Mostrar))
            {
                EmitirErrorLegibleDeIa(ia, ex);
                throw;
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }

        private static string UsuarioConectadoParaIa(ContextoSe contexto)
        {
            var u = contexto.Usuario;
            return $"{u.Id}|{u.Nombre}|{u.Apellido}|{u.Login}";
        }

        public async static Task<string> AnalizarPreguntaDeConteo(ContextoSe contexto, enumNegocio negocio, IIa ia, string texto, string listaDeCg, string listaDeTipos, string listaDeEstados, string etapas, string listaDePropiedades, string listaDeTransiciones, string historial = null)
        {
            if (!ApiDeEnsamblados.ImplementaInterface(ia.GetType(), typeof(IIaPromptConteo).FullName))
                GestorDeErrores.Emitir($"La IA {ia.GetType().Name} no implementa {nameof(IIaPromptConteo)}");

            var reglasEspecificas = CacheDeVariable.IA_Resetera_Filtros
                ? negocio.Resetear(enumParametrosDeNegocio.IA_Prompt_Filtro, negocio.FiltoPorDefecto())
                : negocio.Parametro(enumParametrosDeNegocio.IA_Prompt_Filtro, crearParametro: true, valorPorDefecto: IIaPromptConteo.SinReglas).Valor;

            var modeloDeDatos = negocio.Parametro(enumParametrosDeNegocio.IA_Prompt_Modelo, crearParametro: true, valorPorDefecto: negocio.ModeloDeDatosDefault()).Valor;

            // Construir la lista de usuarios (igual que en AnalizarTextoParaFiltros)
            var cabecera = $"{nameof(UsuarioDtm.Id)}| {nameof(UsuarioDtm.Nombre)}|{nameof(UsuarioDtm.Apellido)}|{nameof(UsuarioDtm.Login)}";
            var filas = string.Join(Environment.NewLine,
                contexto.Set<UsuarioDtm>()
                        .Select(x => new { x.Id, x.Nombre, x.Apellido, x.Login })
                        .ToList()
                        .Select(x => $"{x.Id}|{x.Nombre}|{x.Apellido}|{x.Login}"));
            var listaUsuarios = $"{cabecera}{Environment.NewLine}{filas}";

            // Componer el prompt de filtros completo (R1-R11 + datos) para usarlo como reglas de filtrado conocidas
            var promptFiltroCompleto = IIaPromptFiltrar.Prompt
                .Replace(IIaPromptFiltrar.Texto,                  texto)
                .Replace(IIaPromptFiltrar.NegocioTratado,         negocio.Plural())
                .Replace(IIaPromptFiltrar.FechaDeHoy,             ExtensorDeFechas.FechaFormatoIso8601(DateTime.Now))
                .Replace(IIaPromptFiltrar.ListaDeCentrosGestores, Environment.NewLine + listaDeCg)
                .Replace(IIaPromptFiltrar.ListaDeTipos,           Environment.NewLine + listaDeTipos)
                .Replace(IIaPromptFiltrar.ListaDeEstados,         Environment.NewLine + listaDeEstados)
                .Replace(IIaPromptFiltrar.ListaDeTransiciones,    Environment.NewLine + listaDeTransiciones)
                .Replace(IIaPromptFiltrar.ListaDeUsuarios,        Environment.NewLine + listaUsuarios)
                .Replace(IIaPromptFiltrar.UsuarioConectado,       UsuarioConectadoParaIa(contexto))
                .Replace(IIaPromptFiltrar.ListaDeEtapas,          Environment.NewLine + etapas)
                .Replace(IIaPromptFiltrar.ReglasEspecíficas,      Environment.NewLine + reglasEspecificas)
                .Replace(IIaPromptFiltrar.HistorialDeSesion,      string.Empty);

            ((IIaPromptConteo)ia).PromptConteo = IIaPromptConteo.Prompt
                .Replace(IIaPromptConteo.Texto,                  texto)
                .Replace(IIaPromptConteo.NegocioTratado,         negocio.Plural())
                .Replace(IIaPromptConteo.FechaDeHoy,             ExtensorDeFechas.FechaFormatoIso8601(DateTime.Now))
                .Replace(IIaPromptConteo.ListaDeCentrosGestores, Environment.NewLine + listaDeCg)
                .Replace(IIaPromptConteo.ListaDeTipos,           Environment.NewLine + listaDeTipos)
                .Replace(IIaPromptConteo.ListaDeEstados,         Environment.NewLine + listaDeEstados)
                .Replace(IIaPromptConteo.ListaDeEtapas,          Environment.NewLine + etapas)
                .Replace(IIaPromptConteo.ListaDePropiedades,     Environment.NewLine + listaDePropiedades)
                .Replace(IIaPromptConteo.ModeloDeDatos,          Environment.NewLine + modeloDeDatos)
                .Replace(IIaPromptConteo.ReglasEspecíficas,      Environment.NewLine + promptFiltroCompleto)
                .Replace(IIaPromptConteo.HistorialDeSesion,      string.IsNullOrEmpty(historial) ? "(Sin preguntas anteriores)" : historial);

                contexto.AnotarTraza($"Prompt conteo: {texto}", ((IIaPromptConteo)ia).PromptConteo);
            try
            {
                var json = await  ((IIaPromptConteo)ia).AnalizarPreguntaDeConteo(texto);
                contexto.AnotarTraza($"Json de conteo: {texto}", json);
                return json;
            }
            catch (Exception ex) when (!ex.Data.Contains(GestorDeErrores.Datos.Mostrar))
            {
                EmitirErrorLegibleDeIa(ia, ex);
                throw;
            }
        }

        // Traduce los errores HTTP de los proveedores de IA (clave bloqueada, sin cuota, servicio caído...) a un mensaje comprensible.
        // Si no reconoce el error no hace nada y el llamador relanza la excepción original.
        private static void EmitirErrorLegibleDeIa(IIa ia, Exception ex)
        {
            var nombreIa = ia.GetType().Name;
            if (nombreIa.StartsWith("Ia") && nombreIa.Length > 2) nombreIa = nombreIa.Substring(2);

            System.Net.HttpStatusCode? codigo = null;
            for (var e = ex; e != null && codigo == null; e = e.InnerException)
                if (e is System.Net.Http.HttpRequestException h) codigo = h.StatusCode;

            var texto = ex.ToString();
            bool Contiene(System.Net.HttpStatusCode c) =>
                codigo == c
                || texto.Contains(c.ToString(), StringComparison.OrdinalIgnoreCase)
                || System.Text.RegularExpressions.Regex.IsMatch(texto, $@"\b{(int)c}\b");

            string mensaje = null;
            if (Contiene(System.Net.HttpStatusCode.Forbidden))
                mensaje = $"La API key asociada a la IA '{nombreIa}' está bloqueada o no tiene permisos para realizar la consulta (403). Revise las restricciones de la clave en el proveedor (sitio web/IP autorizados, cuota o facturación) o seleccione otra IA.";
            else if (Contiene(System.Net.HttpStatusCode.Unauthorized))
                mensaje = $"La API key asociada a la IA '{nombreIa}' no es válida o ha caducado (401). Revise la clave configurada o seleccione otra IA.";
            else if (Contiene(System.Net.HttpStatusCode.TooManyRequests))
                mensaje = $"La IA '{nombreIa}' ha rechazado la consulta por exceso de peticiones o cuota agotada (429). Inténtelo de nuevo más tarde o seleccione otra IA.";
            else if (Contiene(System.Net.HttpStatusCode.ServiceUnavailable) || Contiene(System.Net.HttpStatusCode.BadGateway) || Contiene(System.Net.HttpStatusCode.GatewayTimeout) || Contiene(System.Net.HttpStatusCode.InternalServerError))
                mensaje = $"El servicio de la IA '{nombreIa}' no está disponible en este momento. Inténtelo de nuevo más tarde o seleccione otra IA.";

            if (mensaje != null)
                GestorDeErrores.Emitir(mensaje, ex);
        }

        public async static Task<string> ProcesarFactura(int idArchivo, string rutaArchivo, IIa ia, ProcesadorOcr.ProcesadorOcr procesadorOcr)
        {
            if (ExtensorDeJson.EsArchivoJsonValido(rutaArchivo))
            {
                return null;
            }

            try
            {
                if (ApiDeEnsamblados.ImplementaInterface(ia.GetType(), typeof(IIaPromptFactura).FullName))
                {
                    var reglasEspecificas = enumNegocio.FacturaRecibida.Parametro(enumParametrosDeFacturasRec.IA_Prompt, crearParametro: true, valorPorDefecto: IIaPromptFactura.SinReglas).Valor;
                    ((IIaPromptFactura)ia).PromptFactura = IIaPromptFactura.Prompt.Replace(IIaPromptFactura.ReglasEspecificas, reglasEspecificas);
                }

                if (ia is IaPerplexity)
                {
                    return await ia.AnalizarFactura(await procesadorOcr.ProcesarFichero(idArchivo, rutaArchivo));
                }
                else if (ApiDeEnsamblados.ImplementaInterface(ia.GetType(), typeof(IIaTiposMimesAdmitidos).FullName))
                {
                    return await AnalizarFactura((IIaTiposMimesAdmitidos)ia, idArchivo, rutaArchivo, procesadorOcr);
                }

                throw Excepciones.Emitir($"Falta por implementar como usar la Ia de {ia.GetType().Name}");
            }
            catch (Exception e)
            {
                if (e.Message.Contains("Forbidden"))
                {
                    GestorDeErrores.Emitir(ltrIa.Mensaje_Prohibido.Replace("[ia]", ia.GetType().Name));
                }
                if (e.Message.Contains("blocked"))
                {
                    GestorDeErrores.Emitir(ltrIa.Mensaje_Bloqueado.Replace("[ia]", ia.GetType().Name));
                }
                throw;
            }
        }

        public async static Task<string> AnalizarFactura(IIaTiposMimesAdmitidos ia, int idArchivo, string rutaArchivo, ProcesadorOcr.ProcesadorOcr procesadorOcr)
        {
            string mimeType = MimeTypeMap.GetMimeType(Path.GetExtension(rutaArchivo));
            bool esTipoMimeAdmitido = ia.TiposMimeAdmitidosParaFacturas.Contains(mimeType);

            if (esTipoMimeAdmitido)
            {
                return await ia.AnalizarFacturaConOcr(rutaArchivo);
            }

            return await ((IIa)ia).AnalizarFactura(await procesadorOcr.ProcesarFichero(idArchivo, rutaArchivo));
        }

        public async static Task<string> ResumirFichero(IIaTiposMimesAdmitidos ia, enumNegocio negocio, string rutaArchivo)
        {
            var valorPorDefecto = negocio == enumNegocio.Pago ? IIaPromptResumen.PromptDePago : IIaPromptResumen.PromptDeResumen;
            ((IIaPromptResumen)ia).PromptResumen = negocio.Parametro(enumParametrosDeNegocio.IA_Prompt_Resumen, crearParametro: true, valorPorDefecto: valorPorDefecto).Valor;
            return await ia.ResumirConOcr(rutaArchivo);
        }

        public async static Task<string> ResumirContenido(IIa ia, enumNegocio negocio, string contenido)
        {
            if (ApiDeEnsamblados.ImplementaInterface(ia.GetType(), typeof(IIaPromptResumen).FullName))
            {
                var valorPorDefecto = negocio == enumNegocio.Pago ? IIaPromptResumen.PromptDePago : IIaPromptResumen.PromptDeResumen;

                ((IIaPromptResumen)ia).PromptResumen = negocio.Parametro(enumParametrosDeNegocio.IA_Prompt_Resumen, crearParametro: true, valorPorDefecto: valorPorDefecto)
                    .Valor.Replace("[CONTENIDO]", contenido);
            }

            return await ia.Resumir(contenido);
        }

        /// <summary>
        /// Envía a la IA un prompt ya montado y devuelve su respuesta en texto. Usa Resumir, que es lo que implementan todas:
        /// Géminis sustituye [CONTENIDO] en PromptResumen por lo que recibe (por eso se deja PromptResumen = "[CONTENIDO]"),
        /// Mistral y Perplexity envían tal cual lo que reciben.
        /// </summary>
        public async static Task<string> Preguntar(IIa ia, string prompt)
        {
            if (ApiDeEnsamblados.ImplementaInterface(ia.GetType(), typeof(IIaPromptResumen).FullName))
                ((IIaPromptResumen)ia).PromptResumen = "[CONTENIDO]";

            return await ia.Resumir(prompt);
        }


    }

    public static class IaPreguntaSql
    {
        /// <summary>
        /// Graba una pregunta de IA en la base de datos.
        /// </summary>
        public static void GrabarPregunta(ContextoSe contexto, IaPreguntaDtm pregunta)
        {
            pregunta.Fecha = DateTime.Now;
            contexto.Set<IaPreguntaDtm>().Add(pregunta);
            contexto.SaveChanges();
        }

        /// <summary>
        /// Lee todas las preguntas asociadas a un guid de sesión, ordenadas por fecha ascendente,
        /// para poder encadenarlas como historial de conversación.
        /// </summary>
        public static List<IaPreguntaDtm> LeerPreguntasDelGuid(ContextoSe contexto, string guid)
        {
            return contexto.Set<IaPreguntaDtm>()
                           .Where(p => p.Guid == guid)
                           .OrderBy(p => p.Fecha)
                           .ToList();
        }

        public static IaPreguntaDtm BuscarPregunta(ContextoSe contexto, string pregunta)
        {
            return contexto.Set<IaPreguntaDtm>()
                           .FirstOrDefault(p => p.Pregunta == pregunta);
        }
    }
}
