using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using Utilidades;
using GestorDeElementos;
using Microsoft.EntityFrameworkCore;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using GestoresDeNegocio.Negocio;
using ModeloDeDto.Logistica;
using ServicioDeDatos.Logistica;

namespace GestoresDeNegocio.Logistica
{
    public class GestorDeTiposDeDevolucionDeObra : GestorDeTiposDeElemento<ContextoSe, TipoDeDevolucionDeObraDtm, TipoDeDevolucionDeObraDto>
    {
        public class MapearTipoDeDevolucionDeObra : MapearTipoDeElemento
        {
            public MapearTipoDeDevolucionDeObra()
            {
                ReglasDeMapeoDelDtmAlDto(CreateMap<TipoDeDevolucionDeObraDtm, TipoDeDevolucionDeObraDto>())
               .ForMember(dto => dto.Negocio, dtm => enumLiteralesDeNegocio.Plural(enumNegocio.DevolucionObra))
               .ForMember(dto => dto.Padre, dtm => dtm.MapFrom(x => x.Padre.Expresion))
               .ForMember(dto => dto.Estado, dtm => dtm.MapFrom(x => x.Estado.Nombre));

                ReglasDeMapeoDelDtoAlDtm(CreateMap<TipoDeDevolucionDeObraDto, TipoDeDevolucionDeObraDtm>())
                .ForMember(dtm => dtm.Padre, dto => dto.Ignore());
            }
        }

        public GestorDeTiposDeDevolucionDeObra(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador, enumNegocio.DevolucionObra)
        {
        }

        public static GestorDeTiposDeDevolucionDeObra Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeTiposDeDevolucionDeObra(contexto, mapeador);
        }

        public static TipoDeDevolucionDeObraDtm PersistirTipo(ContextoSe contexto, string nombre, int idEstado, enumClaseDeLibro clsLibro, string sigla, bool permiteCrear, bool editarTrasCrear)
        {
            var gestor = Gestor(contexto, contexto.Mapeador);
            var leido = gestor.LeerRegistroCacheado(nameof(TipoDeElementoDtm.Nombre), nombre, false, false, false);
            if (leido == null)
            {
                var tipo = new TipoDeDevolucionDeObraDtm();
                tipo.IdEstado = idEstado;
                tipo.ClaseDeLibro = clsLibro;
                tipo.Nombre = nombre;
                tipo.Sigla = sigla;
                tipo.PermiteCrear = permiteCrear;
                tipo.EditarTrasCrear = editarTrasCrear;
                tipo = gestor.PersistirRegistro(tipo, new ParametrosDeNegocio(enumTipoOperacion.Insertar));
                return gestor.LeerRegistroPorId(tipo.Id, false, false, false, true);
            }

            if (leido.Nombre != nombre || leido.Sigla != sigla || leido.ClaseDeLibro != clsLibro || leido.PermiteCrear != permiteCrear || leido.EditarTrasCrear != editarTrasCrear)
            {
                leido.Nombre = nombre; leido.Sigla = sigla; leido.ClaseDeLibro = clsLibro; leido.PermiteCrear = permiteCrear; leido.EditarTrasCrear = editarTrasCrear;
                gestor.PersistirRegistro(leido, new ParametrosDeNegocio(enumTipoOperacion.Modificar));
            }
            return leido;
        }

        protected override IQueryable<TipoDeDevolucionDeObraDtm> AplicarJoins(IQueryable<TipoDeDevolucionDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            return consulta.Include(x => x.Padre)
                           .Include(x => x.Estado);
        }
    }
}
