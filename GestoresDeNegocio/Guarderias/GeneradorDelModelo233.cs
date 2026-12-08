using Gestor.Errores;
using GestorDeElementos;
using Newtonsoft.Json;
using ServicioDeDatos;
using ServicioDeDatos.Guarderias;
using ServicioDeDatos.Juridico;
using ServicioDeDatos.Negocio;
using ServicioDeDatos.Terceros;
using ServicioDeDatos.Ventas;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Utilidades;

namespace GestoresDeNegocio.Guarderias
{
    // Lo que declara el modelo 233 por cada niño: sus datos, los de sus progenitores, los meses completos que ha estado en la guardería y
    // lo que se ha pagado por él en el ejercicio
    public class RegistroDelModelo233
    {
        public InfanteDtm Infante { get; set; }
        public PersonaDtm Madre { get; set; }
        public PersonaDtm OtroProgenitor { get; set; }
        public bool[] Meses { get; } = new bool[12];
        public decimal Gastos { get; set; }
        public decimal Subvencionado { get; set; }
        public List<FacturaEmtDtm> Facturas { get; } = new List<FacturaEmtDtm>();
    }

    // Compone la declaración informativa del modelo 233 (gastos en guarderías o centros de educación infantil autorizados) de una sociedad para
    // un ejercicio a partir de sus facturas emitidas: de cada factura del ejercicio (ni prefactura ni anulada) sólo cuentan las líneas cuya
    // naturaleza está en el parámetro GUARDERIA_NATURALEZAS_DEL_MODELO233. La factura se atribuye al niño de la matrícula de su contrato o, si
    // no tiene, al niño de la guardería del que el cliente es padre o madre. El fichero es el CSV que se importa en el formulario de la sede
    // de la AEAT: separado por ';', sin cabecera, un registro (tipo 2) por niño; los datos del declarante se teclean en el formulario
    public class GeneradorDelModelo233
    {
        private readonly ContextoSe _contexto;
        private readonly SociedadDtm _sociedad;
        private readonly int _ejercicio;
        private readonly Action<string> _traza;

        public GeneradorDelModelo233(ContextoSe contexto, SociedadDtm sociedad, int ejercicio, Action<string> traza = null)
        {
            _contexto = contexto;
            _sociedad = sociedad;
            _ejercicio = ejercicio;
            _traza = traza ?? (_ => { });
        }

        //------------------------------------------------------------------------------------ parámetros

        public static List<int> NaturalezasDelModelo233(ContextoSe contexto, bool errorSiNoHay = true)
        {
            var valor = enumNegocio.FacturaEmitida.Parametro(enumParametrosDeFacturasEmt.GUARDERIA_NATURALEZAS_DEL_MODELO233, crearParametro: true, valorPorDefecto: "").Valor ?? "";
            var ids = valor.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => int.TryParse(x.Trim(), out var id) ? id : 0)
                .Where(id => id > 0)
                .Distinct()
                .ToList();
            if (errorSiNoHay && ids.Count == 0)
                GestorDeErrores.Emitir($"Ha de indicar en el parámetro '{enumParametrosDeFacturasEmt.GUARDERIA_NATURALEZAS_DEL_MODELO233}' de facturas emitidas los ids de las naturalezas que se declaran en el modelo 233");
            return ids;
        }

        // Incluye o quita una naturaleza del parámetro GUARDERIA_NATURALEZAS_DEL_MODELO233 (desde la edición de naturalezas, ver GestorDeNaturalezas)
        public static void IncluirNaturalezaEnElModelo233(ContextoSe contexto, int idNaturaleza, bool incluir)
        {
            var naturalezas = NaturalezasDelModelo233(contexto, errorSiNoHay: false);
            if (naturalezas.Contains(idNaturaleza) == incluir)
                return;

            if (incluir)
                naturalezas.Add(idNaturaleza);
            else
                naturalezas.Remove(idNaturaleza);
            enumNegocio.FacturaEmitida.Resetear(enumParametrosDeFacturasEmt.GUARDERIA_NATURALEZAS_DEL_MODELO233, string.Join(",", naturalezas.OrderBy(id => id)));
        }

        // Autorización de la guardería (sociedad) como centro de educación infantil, definida en el crud "Autorizaciones Modelo 233"
        public static AutorizacionDelModelo233Dtm Autorizacion(ContextoSe contexto, SociedadDtm sociedad)
        {
            var autorizacion = contexto.Set<AutorizacionDelModelo233Dtm>().FirstOrDefault(a => a.IdSociedad == sociedad.Id);
            if (autorizacion is null)
                GestorDeErrores.Emitir($"La guardería '{sociedad.Expresion}' no tiene definida su autorización para el modelo 233: un administrador parametrizador ha de definirla en el menú 'Guarderías → Autorizaciones Modelo 233'");
            if (autorizacion.TipoDeAutorizacion == enumTipoDeAutorizacion233.AutoridadEducativa && (autorizacion.Autorizacion.IsNullOrEmpty() || autorizacion.Comunidad is null))
                GestorDeErrores.Emitir($"La autorización de la guardería '{sociedad.Expresion}' es de la autoridad educativa: ha de indicar en 'Autorizaciones Modelo 233' su número y quién la expidió");
            return autorizacion;
        }

        //------------------------------------------------------------------------------------ composición

        // Facturas emitidas de la sociedad con fecha en el ejercicio, emitidas (ni prefactura ni anulada) y con alguna línea de una naturaleza
        // del modelo 233
        public List<FacturaEmtDtm> FacturasDelEjercicio(List<int> naturalezas)
        {
            var desde = new DateTime(_ejercicio, 1, 1);
            var hasta = desde.AddYears(1);
            var cgs = _contexto.Set<CentroGestorDtm>().Where(cg => cg.IdSociedad == _sociedad.Id).Select(cg => cg.Id).ToList();
            var facturas = _contexto.Set<FacturaEmtDtm>()
                .Where(f => cgs.Contains(f.IdCg) && f.FacturadaEl >= desde && f.FacturadaEl < hasta)
                .Where(f => _contexto.Set<LineaDeUnaFaeDtm>().Any(l => l.IdElemento == f.Id && l.IdNaturaleza != null && naturalezas.Contains((int)l.IdNaturaleza)))
                .ToList();
            return facturas
                .Where(f => !f.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeFacturasEmt> { enumEtapasDeFacturasEmt.FAE_Etapa_Prefactura, enumEtapasDeFacturasEmt.FAE_Etapa_Anulada }))
                .ToList();
        }

        // Niños de la guardería de la sociedad: los matriculados en algún curso de un aula de sus centros gestores
        private List<InfanteDtm> InfantesDeLaSociedad()
        {
            var cgs = _contexto.Set<CentroGestorDtm>().Where(cg => cg.IdSociedad == _sociedad.Id).Select(cg => cg.Id).ToList();
            var aulas = _contexto.Set<AulaDeGuarderiaDtm>().Where(a => cgs.Contains(a.IdCg)).Select(a => a.Id).ToList();
            var cursos = _contexto.Set<CursoDeGuarderiaDtm>().Where(c => aulas.Contains(c.IdAula)).Select(c => c.Id).ToList();
            var idsInfantes = _contexto.Set<InfanteDeUnCursoDtm>().Where(i => cursos.Contains(i.IdElemento)).Select(i => i.IdInfante).Distinct().ToList();
            return _contexto.Set<InfanteDtm>().Where(i => idsInfantes.Contains(i.Id)).ToList();
        }

        // Compone un registro por niño con las facturas que se le atribuyen; las que no se pueden atribuir se anotan en la traza
        public List<RegistroDelModelo233> Componer()
        {
            var naturalezas = NaturalezasDelModelo233(_contexto);
            var facturas = FacturasDelEjercicio(naturalezas);
            var infantes = InfantesDeLaSociedad();
            var registros = new Dictionary<int, RegistroDelModelo233>();

            foreach (var factura in facturas)
            {
                var infante = InfanteDeLaFactura(factura, infantes);
                if (infante is null)
                    continue;

                if (!registros.TryGetValue(infante.Id, out var registro))
                {
                    registro = NuevoRegistro(infante);
                    registros.Add(infante.Id, registro);
                }

                var lineas = _contexto.Set<LineaDeUnaFaeDtm>().Where(l => l.IdElemento == factura.Id && l.IdNaturaleza != null && naturalezas.Contains((int)l.IdNaturaleza)).ToList();
                registro.Gastos += lineas.Sum(l => l.ImporteDeLinea ?? 0);
                registro.Facturas.Add(factura);
            }

            foreach (var registro in registros.Values.ToList())
            {
                if (registro.Gastos <= 0)
                {
                    _traza($"El niño '{registro.Infante.Nombre}' no se declara: sus facturas del ejercicio suman {registro.Gastos:0.00}");
                    registros.Remove(registro.Infante.Id);
                    continue;
                }
                CalcularMeses(registro);
            }

            return registros.Values.OrderBy(r => r.Infante.Nombre).ToList();
        }

        private RegistroDelModelo233 NuevoRegistro(InfanteDtm infante)
        {
            var madre = infante.IdMadre is null ? null : _contexto.SeleccionarPorId<PersonaDtm>((int)infante.IdMadre);
            var padre = infante.IdPadre is null ? null : _contexto.SeleccionarPorId<PersonaDtm>((int)infante.IdPadre);
            // si no hay madre, el padre es quien tiene atribuida la guarda y custodia
            return new RegistroDelModelo233
            {
                Infante = infante,
                Madre = madre ?? padre,
                OtroProgenitor = madre is null ? null : padre
            };
        }

        // El niño de la matrícula del contrato de la factura o, si no la tiene, el único niño de la guardería del que el cliente es padre o madre
        private InfanteDtm InfanteDeLaFactura(FacturaEmtDtm factura, List<InfanteDtm> infantes)
        {
            if (factura.IdContrato is not null)
            {
                var matricula = _contexto.Set<MatriculaDeGuarderiaDtm>().FirstOrDefault(m => m.IdElemento == factura.IdContrato && m.IdInfante != null);
                if (matricula is not null)
                {
                    var matriculado = infantes.FirstOrDefault(i => i.Id == matricula.IdInfante) ?? _contexto.SeleccionarPorId<InfanteDtm>((int)matricula.IdInfante);
                    return matriculado;
                }
            }

            var cliente = _contexto.SeleccionarPorId<ClienteDtm>(factura.IdCliente);
            var interlocutor = _contexto.SeleccionarPorId<InterlocutorDtm>(cliente.IdInterlocutor);
            if (interlocutor.IdPersona is null)
            {
                _traza($"La factura '{factura.Referencia}' no se declara: su cliente no es una persona ni tiene matrícula de guardería");
                return null;
            }

            var hijos = infantes.Where(i => i.IdPadre == interlocutor.IdPersona || i.IdMadre == interlocutor.IdPersona).ToList();
            if (hijos.Count == 1)
                return hijos[0];

            _traza(hijos.Count == 0
                ? $"La factura '{factura.Referencia}' no se declara: su cliente no es padre ni madre de ningún niño de la guardería"
                : $"La factura '{factura.Referencia}' no se declara: su cliente tiene {hijos.Count} hijos en la guardería y la factura no tiene contrato de matrícula que indique de cuál es");
            return null;
        }

        // Un mes se marca si el niño ha estado el mes completo en algún curso de la guardería y había nacido antes de que empezara
        private void CalcularMeses(RegistroDelModelo233 registro)
        {
            var cursos = _contexto.Set<InfanteDeUnCursoDtm>().Where(i => i.IdInfante == registro.Infante.Id).Select(i => i.IdElemento).ToList();
            var periodos = _contexto.Set<CursoDeGuarderiaDtm>().Where(c => cursos.Contains(c.Id)).Select(c => new { c.Inicio, c.Fin }).ToList();
            for (var mes = 1; mes <= 12; mes++)
            {
                var primero = new DateTime(_ejercicio, mes, 1);
                var ultimo = primero.AddMonths(1).AddDays(-1);
                registro.Meses[mes - 1] = registro.Infante.NacidoEl.Date < primero && periodos.Any(p => p.Inicio.Date <= primero && p.Fin.Date >= ultimo);
            }
        }

        //------------------------------------------------------------------------------------ fichero

        // Columnas del formulario de la AEAT (ejercicio 2025 y siguientes): tipo de registro, modelo, ejercicio, identificador, madre (NIF,
        // apellidos y nombre), otro progenitor, menor, fecha de nacimiento, meses de enero a diciembre (S/N), gastos anuales, importe
        // subvencionado, tipo de autorización, autorización, CCAA, fecha fin de la autorización y NIF del titular de la autorización
        public string Fichero(List<RegistroDelModelo233> registros, AutorizacionDelModelo233Dtm autorizacion, string carpeta)
        {
            var lineas = new List<string>();
            foreach (var registro in registros)
            {
                var (ap1M, ap2M, nombreM) = ApellidosYNombre(registro.Madre);
                var (ap1O, ap2O, nombreO) = ApellidosYNombre(registro.OtroProgenitor);
                var (ap1m, ap2m, nombrem) = ApellidosYNombreDelMenor(registro.Infante, registro.Madre, registro.OtroProgenitor);

                var campos = new List<string>
                {
                    "2",
                    ltrDelModelo233.Modelo,
                    _ejercicio.ToString(),
                    $"{_ejercicio}-{registro.Infante.Id}",
                    registro.Madre?.NIFSinIsoEs ?? "", ap1M, ap2M, nombreM,
                    registro.OtroProgenitor?.NIFSinIsoEs ?? "", ap1O, ap2O, nombreO,
                    "", ap1m, ap2m, nombrem,
                    registro.Infante.NacidoEl.ToString("yyyyMMdd")
                };
                campos.AddRange(registro.Meses.Select(m => m ? "S" : "N"));
                campos.Add(Importe(registro.Gastos));
                campos.Add(Importe(registro.Subvencionado));
                var deLaAutoridadEducativa = autorizacion.TipoDeAutorizacion == enumTipoDeAutorizacion233.AutoridadEducativa;
                campos.Add(((int)autorizacion.TipoDeAutorizacion).ToString());
                campos.Add(deLaAutoridadEducativa ? Texto(autorizacion.Autorizacion, 60) : "");
                campos.Add(deLaAutoridadEducativa ? ((int)autorizacion.Comunidad).ToString("00") : "");
                campos.Add(autorizacion.FechaFin?.ToString("yyyyMMdd") ?? "");
                campos.Add(autorizacion.NifTitular?.Trim().ToUpper() ?? "");
                lineas.Add(string.Join(";", campos));
            }

            Directory.CreateDirectory(carpeta);
            var nif = _sociedad.NIF.Trim().ToUpper();
            var ruta = ApiDeArchivos.ObtenerNombreUnico(Path.Combine(carpeta, $"Modelo233_{nif}_{_ejercicio}.csv"));
            // la sede de la AEAT trabaja en ISO-8859-1
            File.WriteAllLines(ruta, lineas, Encoding.Latin1);
            return ruta;
        }

        private static string Importe(decimal importe) => Math.Round(importe, 2).ToString("0.00", CultureInfo.InvariantCulture);

        // sin ';' (separador del fichero), en mayúsculas, sin vocales acentuadas ni diéresis (la AEAT sólo admite A-Z, 0-9, blanco, Ñ y Ç de la
        // tabla ISO-8859-1, en la que se escribe el fichero) y recortado a la longitud del campo
        private static string Texto(string texto, int longitud = 40)
        {
            var limpio = SinTildes((texto ?? "").Replace(";", " ").Trim().ToUpper());
            return limpio.Length > longitud ? limpio.Substring(0, longitud) : limpio;
        }

        private static string SinTildes(string texto)
        {
            var resultado = new StringBuilder(texto.Length);
            foreach (var caracter in texto)
            {
                if (caracter is 'Ñ' or 'Ç')
                {
                    resultado.Append(caracter);
                    continue;
                }
                foreach (var parte in caracter.ToString().Normalize(NormalizationForm.FormD))
                    if (CharUnicodeInfo.GetUnicodeCategory(parte) != UnicodeCategory.NonSpacingMark)
                        resultado.Append(parte);
            }
            return resultado.ToString().Normalize(NormalizationForm.FormC);
        }

        // Los apellidos de la persona van en un único campo: el primero es la primera palabra y el segundo el resto
        private static (string, string, string) ApellidosYNombre(PersonaDtm persona)
        {
            if (persona is null)
                return ("", "", "");
            var (ap1, ap2) = PartirApellidos(persona.Apellidos);
            return (Texto(ap1), Texto(ap2), Texto(persona.Nombre));
        }

        private static (string, string) PartirApellidos(string apellidos)
        {
            var partes = (apellidos ?? "").Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            return (partes.Length > 0 ? partes[0] : "", partes.Length > 1 ? partes[1] : "");
        }

        // El niño sólo tiene nombre: si viene como 'Apellidos, Nombre' se parte por la coma; si no, sus apellidos son el primero de cada
        // progenitor (el del otro progenitor primero, como en el registro civil) y se quitan del nombre si ya los lleva
        private static (string, string, string) ApellidosYNombreDelMenor(InfanteDtm infante, PersonaDtm madre, PersonaDtm otro)
        {
            var nombre = (infante.Nombre ?? "").Trim();
            var coma = nombre.IndexOf(',');
            if (coma > 0)
            {
                var (a1, a2) = PartirApellidos(nombre.Substring(0, coma));
                return (Texto(a1), Texto(a2), Texto(nombre.Substring(coma + 1)));
            }

            var apellidoMadre = PartirApellidos(madre?.Apellidos).Item1;
            var apellidoOtro = PartirApellidos(otro?.Apellidos).Item1;
            var ap1 = otro is null ? apellidoMadre : apellidoOtro;
            var ap2 = otro is null ? "" : apellidoMadre;

            // si el nombre del niño ya lleva el primer apellido conocido ('CELIA JIMÉNEZ-CERVANTES FUSTER'), lo que va delante es el nombre y
            // desde ahí sus apellidos (así se toma también el segundo aunque el otro progenitor no esté en el sistema)
            if (!ap1.IsNullOrEmpty())
            {
                var posicion = nombre.IndexOf(" " + ap1, StringComparison.CurrentCultureIgnoreCase);
                if (posicion > 0)
                {
                    var (a1, a2) = PartirApellidos(nombre.Substring(posicion + 1));
                    return (Texto(a1), Texto(a2), Texto(nombre.Substring(0, posicion)));
                }
            }

            foreach (var apellido in new[] { ap2, ap1 }.Where(a => !a.IsNullOrEmpty()))
                if (nombre.EndsWith(" " + apellido, StringComparison.CurrentCultureIgnoreCase))
                    nombre = nombre.Substring(0, nombre.Length - apellido.Length - 1).Trim();
            return (Texto(ap1), Texto(ap2), Texto(nombre));
        }
    }
}
