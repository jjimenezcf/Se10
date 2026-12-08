using AutoMapper;
using Gestor.Errores;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Microsoft.EntityFrameworkCore;
using ModeloDeDto.Guarderias;
using ServicioDeDatos;
using ServicioDeDatos.Guarderias;
using ServicioDeDatos.Terceros;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestoresDeNegocio.Guarderias
{
    public class GestorDelModelo233 : GestorDeElementos<ContextoSe, Modelo233Dtm, Modelo233Dto>
    {
        public class MapearModelo233 : Profile
        {
            public MapearModelo233()
            {
                CreateMap<Modelo233Dtm, Modelo233Dto>()
                .ForMember(dto => dto.Nombre, x => x.Ignore())
                .ForMember(dto => dto.Sociedad, x => x.Ignore())
                .ForMember(dto => dto.Facturas, x => x.Ignore())
                .ForMember(dto => dto.EsInterventor, x => x.Ignore());

                CreateMap<Modelo233Dto, Modelo233Dtm>()
                .ForMember(dtm => dtm.Sociedad, x => x.Ignore())
                .ForMember(dtm => dtm.Archivo, x => x.Ignore())
                .ForMember(dtm => dtm.Justificante, x => x.Ignore())
                .ForMember(dtm => dtm.UsuarioCreador, x => x.Ignore())
                .ForMember(dtm => dtm.UsuarioModificador, x => x.Ignore());
            }
        }

        public override enumNegocio Negocio => enumNegocio.No_Definido;

        // Sociedades que el usuario puede consultar y en las que interviene, calculadas una vez por petición
        private List<int> _consultables;
        private readonly Dictionary<int, bool> _interviene = new();

        public GestorDelModelo233(ContextoSe contexto, IMapper mapeador) : base(contexto, mapeador)
        {
        }

        public static GestorDelModelo233 Gestor(ContextoSe contexto, IMapper mapeador) => new GestorDelModelo233(contexto, mapeador);

        public static string Nombre(SociedadDtm sociedad, int ejercicio) => $"Modelo 233 de la sociedad: {sociedad.NIF} Ejercicio: {ejercicio}";

        // Sociedades gestionadas (con centros gestores) que el usuario puede consultar
        public static List<SociedadDtm> SociedadesGestionadasConsultables(ContextoSe contexto) =>
            contexto.Set<SociedadDtm>().Where(soc => contexto.Set<CentroGestorDtm>().Any(cg => cg.IdSociedad == soc.Id)).ToList()
            .Where(s => s.EsConsultor(contexto))
            .OrderBy(s => s.NIF)
            .ToList();

        public static void ValidarInterventor(ContextoSe contexto, SociedadDtm sociedad)
        {
            if (!sociedad.EsInterventor(contexto))
                GestorDeErrores.Emitir($"No es interventor de la sociedad '{sociedad.Expresion}'");
        }

        public static void ValidarConsultor(ContextoSe contexto, SociedadDtm sociedad)
        {
            if (!sociedad.EsConsultor(contexto))
                GestorDeErrores.Emitir($"No tiene acceso a la sociedad '{sociedad.Expresion}'");
        }

        // Deja constancia de la presentación en la AEAT: asocia el CSV y el justificante a la declaración. Se persiste con el gestor para que
        // se validen los permisos (interventor de la sociedad) y se registre la auditoría (usuario y fecha de modificación)
        public Modelo233Dtm AsociarCsvYJustificante(int id, string csv, int idJustificante)
        {
            csv = csv?.Trim();
            if (csv.IsNullOrEmpty())
                GestorDeErrores.Emitir("Ha de indicar el CSV de la presentación");
            if (csv.Length > 50)
                GestorDeErrores.Emitir("El CSV no puede tener más de 50 caracteres");
            if (idJustificante <= 0)
                GestorDeErrores.Emitir("Ha de subir el justificante de la presentación");

            var modelo = Contexto.SeleccionarPorId<Modelo233Dtm>(id, usarLaCache: false);
            modelo.CSV = csv;
            modelo.IdJustificante = idJustificante;
            return PersistirRegistro(modelo, new ParametrosDeNegocio(enumTipoOperacion.Modificar));
        }

        // Sólo el interventor de la sociedad modifica su declaración (el trabajo de crear el modelo 233 ya lo valida al someterse)
        protected override void ValidarPermisosDePersistencia(Modelo233Dtm modelo, ParametrosDeNegocio parametros)
        {
            base.ValidarPermisosDePersistencia(modelo, parametros);
            if (parametros.Modificando)
                ValidarInterventor(Contexto, Contexto.SeleccionarPorId<SociedadDtm>(modelo.IdSociedad));
        }

        private bool Interviene(int idSociedad)
        {
            if (!_interviene.TryGetValue(idSociedad, out var interviene))
                _interviene[idSociedad] = interviene = Contexto.SeleccionarPorId<SociedadDtm>(idSociedad).EsInterventor(Contexto);
            return interviene;
        }

        protected override IQueryable<Modelo233Dtm> AplicarFiltros(IQueryable<Modelo233Dtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarFiltros(consulta, filtros, parametros);
            consulta = consulta.FiltroPorSociedad(filtros);
            consulta = consulta.FiltroPorEjercicio(filtros);
            return consulta;
        }

        // Sólo las declaraciones de las sociedades que el usuario puede consultar
        protected override IQueryable<Modelo233Dtm> AplicarSeguridad(IQueryable<Modelo233Dtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarSeguridad(consulta, filtros, parametros);
            if (Contexto.DatosDeConexion.EsAdministrador)
                return consulta;

            _consultables ??= Contexto.Set<Modelo233Dtm>().Select(x => x.IdSociedad).Distinct().ToList()
                .Where(id => Contexto.SeleccionarPorId<SociedadDtm>(id).EsConsultor(Contexto))
                .ToList();
            return consulta.Where(x => _consultables.Contains(x.IdSociedad));
        }

        protected override void DespuesDeMapearElElemento(Modelo233Dtm modelo, Modelo233Dto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(modelo, elemento, parametros);
            var sociedad = Contexto.SeleccionarPorId<SociedadDtm>(modelo.IdSociedad);
            elemento.Nombre = Nombre(sociedad, modelo.Ejercicio);
            elemento.Sociedad = sociedad.Expresion;
            elemento.Presentado = modelo.Presentado;
            elemento.Facturas = Contexto.Set<FacturaDelModelo233Dtm>().Count(f => f.IdModelo233 == modelo.Id);
            elemento.EsInterventor = Interviene(modelo.IdSociedad);
        }
    }
}
