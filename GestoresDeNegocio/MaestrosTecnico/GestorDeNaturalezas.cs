using AutoMapper;
using GestorDeElementos;
using Microsoft.EntityFrameworkCore;
using ModeloDeDto.MaestrosTecnico;
using ServicioDeDatos;
using ServicioDeDatos.MaestrosTecnico;
using System.Collections.Generic;
using System.Linq;
using Gestor.Errores;
using ServicioDeDatos.Logistica;
using Utilidades;

namespace GestoresDeNegocio.MaestrosTecnico
{

    public class GestorDeNaturalezas : GestorDeElementos<ContextoSe, NaturalezaDtm, NaturalezaDto>
    {

        public class ltrDeUnNaturalezaContable
        {

        }

        public class MapearNaturalezaContable : Profile
        {
            public MapearNaturalezaContable()
            {
                CreateMap<NaturalezaDtm, NaturalezaDto>()
                .ForMember(dto => dto.CuentaDeGasto, x => x.MapFrom(dtm => dtm.CuentaDeGasto.Expresion))
                .ForMember(dto => dto.CuentaDeIngreso, x => x.MapFrom(dtm => dtm.CuentaDeIngreso.Expresion))
                .ForMember(dto => dto.Unidad, x => x.MapFrom(dtm => dtm.Unidad == null ? null : dtm.Unidad.Expresion));
                CreateMap<NaturalezaDto, NaturalezaDtm>()
                .ForMember(dtm => dtm.CuentaDeIngreso, dto => dto.Ignore())
                .ForMember(dtm => dtm.CuentaDeGasto, dto => dto.Ignore())
                .ForMember(dtm => dtm.Unidad, dto => dto.Ignore());
            }
        }

        public GestorDeNaturalezas(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {

        }

        public static GestorDeNaturalezas Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeNaturalezas(contexto, mapeador); ;
        }


        // Una naturaleza de la clase Material no puede pasar a otra clase si alguno de sus unitarios tiene movimientos de almacén: dejarían de
        // ser material los unitarios que ya han entrado o salido de un almacén (y sus preasientos de existencias)
        protected override void AntesDePersistir(NaturalezaDtm naturaleza, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(naturaleza, parametros);
            if (!parametros.Modificando)
                return;

            var enBd = (NaturalezaDtm)parametros.registroEnBd;
            if (enBd.Clase != enumClaseUnitario.Material || naturaleza.Clase == enumClaseUnitario.Material)
                return;

            var conMovimientos = Contexto.Set<UnitarioDtm>()
                .Where(u => u.IdNaturaleza == naturaleza.Id && Contexto.Set<MovimientoDeAlmacenDtm>().Any(m => m.IdUnitario == u.Id))
                .Select(u => u.Referencia)
                .Take(6)
                .ToList();
            if (conMovimientos.Count == 0)
                return;

            var lista = string.Join(", ", conMovimientos.Take(5).Select(r => $"'{r}'")) + (conMovimientos.Count > 5 ? "..." : "");
            GestorDeErrores.Emitir($"La naturaleza '{enBd.Expresion}' no puede dejar de ser de la clase '{enumClaseUnitario.Material.Descripcion()}': " +
                $"tiene unitarios con movimientos de almacén ({lista})");
        }
        protected override IQueryable<NaturalezaDtm> AplicarJoins(IQueryable<NaturalezaDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta  = base.AplicarJoins(consulta, filtros, parametros);
            consulta = consulta.Include(x => x.CuentaDeGasto);
            consulta = consulta.Include(x => x.CuentaDeIngreso);
            consulta = consulta.Include(x => x.Unidad);
            return consulta;
        }

    }
}
