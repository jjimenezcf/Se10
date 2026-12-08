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
using GestorDeElementos.Extensores;
using GestoresDeNegocio.Guarderias;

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
                .ForMember(dto => dto.Unidad, x => x.MapFrom(dtm => dtm.Unidad == null ? null : dtm.Unidad.Expresion))
                .ForMember(dto => dto.IncluirEnModelo233, x => x.Ignore());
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
        // Tras persistir, si se usan guarderías y el usuario es parametrizador, incluye o quita la naturaleza de las del modelo 233
        // (parámetro GUARDERIA_NATURALEZAS_DEL_MODELO233) según lo marcado en "Incluir en el Modelo 233"
        protected override NaturalezaDto DespuesDePersistirElementoDto(NaturalezaDto elementoDto, NaturalezaDtm registro, ParametrosDeNegocio parametros)
        {
            if (ExtensorDeGuarderias.ModuloActivo(Contexto) && Contexto.SePuedeParametrizar())
                GeneradorDelModelo233.IncluirNaturalezaEnElModelo233(Contexto, registro.Id, elementoDto.IncluirEnModelo233);
            return base.DespuesDePersistirElementoDto(elementoDto, registro, parametros);
        }

        // Marca si la naturaleza está entre las del modelo 233 (sólo se muestra con el módulo de guarderías activo)
        protected override void DespuesDeMapearElElemento(NaturalezaDtm registro, NaturalezaDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(registro, elemento, parametros);
            elemento.IncluirEnModelo233 = ExtensorDeGuarderias.ModuloActivo(Contexto)
                && GeneradorDelModelo233.NaturalezasDelModelo233(Contexto, errorSiNoHay: false).Contains(registro.Id);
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
