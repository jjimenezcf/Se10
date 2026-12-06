using AutoMapper;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestoresDeNegocio.Negocio;
using Microsoft.EntityFrameworkCore;
using ModeloDeDto.SistemaDocumental;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Negocio;
using ServicioDeDatos.SistemaDocumental;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestoresDeNegocio.SistemaDocumental
{
    public class GestorDeTiposDeArchivadores : GestorDeTiposDeElemento<ContextoSe, TipoDeArchivadorDtm, TipoDeArchivadorDto>
    {
        public class ltrDeUnTipoDeArchivador
        {

        }

        public class MapearTipoDeArchivador : MapearTipoDeElemento
        {
            public MapearTipoDeArchivador()
            {
                ReglasDeMapeoDelDtmAlDto(CreateMap<TipoDeArchivadorDtm, TipoDeArchivadorDto>())
                .ForMember(dto => dto.Padre, dtm => dtm.MapFrom(x => x.Padre.Expresion))
                .ForMember(dto => dto.Negocio, dtm => enumLiteralesDeNegocio.Plural(enumNegocio.Archivador));

                ReglasDeMapeoDelDtoAlDtm(CreateMap<TipoDeArchivadorDto, TipoDeArchivadorDtm>())
                .ForMember(dtm => dtm.Padre, dto => dto.Ignore());
            }
        }


        public GestorDeTiposDeArchivadores(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador, enumNegocio.Archivador)
        {

        }

        public static GestorDeTiposDeArchivadores Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeTiposDeArchivadores(contexto, mapeador);
        }

        // Tipo de archivador de copia de seguridad, que es también la papelera de los archivos eliminados de un elemento. Su id está en el
        // parámetro ARC_Tipo_Papelera del negocio de archivadores (antes era la variable Cfg_Tipo_De_Archivador_De_BackUp); si aún no se
        // ha definido (InzArchivadores) lo define
        public static int IdTipoPapelera(ContextoSe contexto)
        {
            var id = ParametrosDeArchivadores.IdTipoPapelera;
            return id > 0 ? id : DefinirTipoPapelera(contexto);
        }

        public static int DefinirTipoPapelera(ContextoSe contexto)
        {
            var idUsuario = contexto.DatosDeConexion.IdUsuario;
            contexto.AsignarUsuario(contexto.Administrador());
            try
            {
                var tipo = PersistirTipo(contexto, ltrTipoArchivador.TipoBackUp, enumClaseDeLibro.POR_CG_TIPO, ltrTipoArchivador.SiglasDeBackUp, visible: false, delSistema: true, nombreModificable: false);
                var parametro = enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.ARC_Tipo_Papelera, emitirError: false);
                if (parametro is null)
                    enumNegocio.Archivador.Parametro(enumParametrosDeArchivadores.ARC_Tipo_Papelera, crearParametro: true, valorPorDefecto: tipo.Id);
                else if (parametro.Valor.Entero() != tipo.Id)
                    enumNegocio.Archivador.Actualizar(enumParametrosDeArchivadores.ARC_Tipo_Papelera, tipo.Id);
                return tipo.Id;
            }
            finally
            {
                contexto.AsignarUsuario(contexto.SeleccionarPorId<UsuarioDtm>(idUsuario));
            }
        }

        public static int Cfg_Id_Tipo_De_Archivador_Basico(ContextoSe contexto)
        {
            var nombre = CacheDeVariable.Cfg_Tipo_De_Archivador_Basico;
            var cache = ServicioDeCaches.Obtener(CacheDe.Valores);
            if (!cache.ContainsKey(nameof(Cfg_Id_Tipo_De_Archivador_Basico)))
            {
                var idUsuario = contexto.DatosDeConexion.IdUsuario;
                contexto.AsignarUsuario(contexto.Administrador());
                try
                {
                    var tipo = PersistirTipo(contexto, CacheDeVariable.Cfg_Tipo_De_Archivador_Basico, enumClaseDeLibro.POR_CG_TIPO, "GEN", visible: false);
                    cache[nameof(Cfg_Id_Tipo_De_Archivador_Basico)] = tipo.Id;
                }
                finally
                {
                    contexto.AsignarUsuario(contexto.SeleccionarPorId<UsuarioDtm>(idUsuario));
                }
            }
            return (int)cache[nameof(Cfg_Id_Tipo_De_Archivador_Basico)];
        }

        public static int Cfg_Id_Tipo_De_Archivador_Zip(ContextoSe contexto)
        {
            var nombre = CacheDeVariable.Cfg_Tipo_De_Archivador_Zip;
            var cache = ServicioDeCaches.Obtener(CacheDe.Valores);
            if (!cache.ContainsKey(nameof(Cfg_Id_Tipo_De_Archivador_Zip)))
            {
                var idUsuario = contexto.DatosDeConexion.IdUsuario;
                contexto.AsignarUsuario(contexto.Administrador());
                try
                {
                    var tipo = PersistirTipo(contexto, CacheDeVariable.Cfg_Tipo_De_Archivador_Zip, enumClaseDeLibro.POR_CG_TIPO, "ZIP", visible: false, delSistema: true, nombreModificable: false);
                    cache[nameof(Cfg_Id_Tipo_De_Archivador_Zip)] = tipo.Id;
                }
                finally
                {
                    contexto.AsignarUsuario(contexto.SeleccionarPorId<UsuarioDtm>(idUsuario));
                }
            }
            return (int)cache[nameof(Cfg_Id_Tipo_De_Archivador_Zip)];
        }

        public static int Cfg_Id_Tipo_De_Archivador_De_Exportacion(ContextoSe contexto)
        {
            var nombre = CacheDeVariable.Cfg_Tipo_De_Archivador_De_Exportacion;
            var cache = ServicioDeCaches.Obtener(CacheDe.Valores);
            if (!cache.ContainsKey(nameof(Cfg_Id_Tipo_De_Archivador_De_Exportacion)))
            {
                var idUsuario = contexto.DatosDeConexion.IdUsuario;
                contexto.AsignarUsuario(contexto.Administrador());
                try
                {
                    var tipo = PersistirTipo(contexto, CacheDeVariable.Cfg_Tipo_De_Archivador_De_Exportacion, enumClaseDeLibro.POR_CG_TIPO, "XLS", visible: false, delSistema: true, nombreModificable: false);
                    cache[nameof(Cfg_Id_Tipo_De_Archivador_De_Exportacion)] = tipo.Id;
                }
                finally
                {
                    contexto.AsignarUsuario(contexto.SeleccionarPorId<UsuarioDtm>(idUsuario));
                }
            }
            return (int)cache[nameof(Cfg_Id_Tipo_De_Archivador_De_Exportacion)];
        }
        public static TipoDeArchivadorDtm PersistirTipo(ContextoSe contexto, string nombre, enumClaseDeLibro clase, string sigla, bool visible, bool delSistema = false, bool nombreModificable = true, int idPadre = 0, bool permiteCrear = true)
        {
            var gestor = Gestor(contexto, contexto.Mapeador);
            var leido = gestor.LeerRegistroCacheado(nameof(TipoDeElementoDtm.Nombre), nombre, false, false, false);
            if (leido == null)
            {
                var tipo = new TipoDeArchivadorDtm();
                tipo.Nombre = nombre;
                tipo.ClaseDeLibro = clase;
                tipo.Sigla = sigla;
                tipo.Visible = visible;
                tipo.DelSistema = delSistema;
                tipo.NombreModificable = nombreModificable;
                tipo.PermiteCrear = permiteCrear;
                if (idPadre > 0) tipo.IdPadre = idPadre;
                tipo = gestor.PersistirRegistro(tipo, new ParametrosDeNegocio(enumTipoOperacion.Insertar));
                return gestor.LeerRegistroPorId(tipo.Id, false, false, false, true);
            }

            if (leido.Nombre != nombre ||
                leido.Sigla != sigla ||
                leido.ClaseDeLibro != clase ||
                leido.Visible != visible ||
                idPadre != leido.IdPadre.Entero() ||
                delSistema != leido.DelSistema ||
                nombreModificable != leido.NombreModificable ||
                permiteCrear != leido.PermiteCrear)
            {
                leido.Nombre = nombre; leido.Sigla = sigla; leido.ClaseDeLibro = clase; leido.Visible = visible;
                leido.IdPadre = idPadre; leido.DelSistema = delSistema; leido.NombreModificable = nombreModificable;
                leido.PermiteCrear = permiteCrear;
                gestor.PersistirRegistro(leido, new ParametrosDeNegocio(enumTipoOperacion.Modificar));
            }
            return leido;
        }

        protected override IQueryable<TipoDeArchivadorDtm> AplicarJoins(IQueryable<TipoDeArchivadorDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            return consulta.Include(x => x.Padre);
        }

        protected override IQueryable<TipoDeArchivadorDtm> AplicarFiltros(IQueryable<TipoDeArchivadorDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarFiltros(consulta, filtros, parametros);
            consulta = consulta.FiltroDeTiposCopiables(Contexto, filtros);
            consulta = consulta.FiltroParaExcluirLosDelSistema(Contexto, parametros.CargarListaDinamica && filtros.Any(f => f.Clausula.ToLower() == ltrParametrosNeg.SoloEnAlta.ToLower() && f.Valor.EsTrue()));
            return consulta;
        }

    }
}
