using AutoMapper;
using ServicioDeDatos;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Utilidades;
using ServicioDeDatos.Logistica;
using ModeloDeDto.Logistica;
using System.Linq;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Gestor.Errores;

namespace GestoresDeNegocio.Logistica
{
    public class GestorDeLineasDeUnaRegularizacion : GestorDeElementos<ContextoSe, LineasDeUnaRegularizacionDtm, LineasDeUnaRegularizacionDto>
    {
        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public class MapearLineasDeUnaRegularizacion : Profile
        {
            public MapearLineasDeUnaRegularizacion()
            {
                CreateMap<LineasDeUnaRegularizacionDtm, LineasDeUnaRegularizacionDto>()
                .ForMember(dto => dto.Unitario, x => x.MapFrom(dtm => dtm.Unitario.Expresion));
                CreateMap<LineasDeUnaRegularizacionDto, LineasDeUnaRegularizacionDtm>()
                .ForMember(dtm => dtm.Unitario, dto => dto.Ignore())
                .ForMember(dtm => dtm.IdMovimientoDeAlmacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.MovimientoDeAlmacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.IdSegundoMovimiento, dto => dto.Ignore())
                .ForMember(dtm => dtm.SegundoMovimiento, dto => dto.Ignore());
            }
        }

        public GestorDeLineasDeUnaRegularizacion(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeLineasDeUnaRegularizacion Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeLineasDeUnaRegularizacion(contexto, mapeador);
        }

        protected override IQueryable<LineasDeUnaRegularizacionDtm> AplicarJoins(IQueryable<LineasDeUnaRegularizacionDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            consulta = consulta.Include(x => x.Unitario);
            return consulta;
        }

        // la regularización de la línea, "(referencia) nombre", en el restrictor de la edición
        protected override void DespuesDeMapearElElemento(LineasDeUnaRegularizacionDtm linea, LineasDeUnaRegularizacionDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(linea, elemento, parametros);
            elemento.Elemento = linea.DetalleDe<RegularizacionDtm>(Contexto).Expresion;
        }

        protected override void AntesDePersistir(LineasDeUnaRegularizacionDtm linea, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(linea, parametros);

            // las líneas del recuento (lo contado) las mete el almacenero
            if (!parametros.EstaEjecutandoUnaAccion)
                Contexto.ValidarQueEsAlmacenero("cambiar las líneas de un recuento del almacén");

            // los movimientos los engancha el sistema al aplicar el recuento (ver IDosMovimientosDeAlmacen): al editarla se conservan, y una
            // línea aplicada no se borra (sus movimientos apuntan a ella)
            if (!parametros.EstaEjecutandoUnaAccion && !parametros.Insertando)
            {
                var enBd = (LineasDeUnaRegularizacionDtm)parametros.registroEnBd;
                if (parametros.Eliminando && enBd.IdMovimientoDeAlmacen is not null)
                    GestorDeErrores.Emitir($"La línea {enBd.Orden} ya ha generado movimientos en el almacén, no se puede borrar");
                linea.IdMovimientoDeAlmacen = enBd.IdMovimientoDeAlmacen;
                linea.IdSegundoMovimiento = enBd.IdSegundoMovimiento;
            }
            else if (parametros.Insertando)
            {
                linea.IdMovimientoDeAlmacen = null;
                linea.IdSegundoMovimiento = null;
            }

            if (parametros.Eliminando)
                return;

            // la fecha es sólo el día: los movimientos que genera la línea se hacen a las 00:00
            linea.Fecha = linea.Fecha.Date;
            linea.DetalleDe<RegularizacionDtm>(Contexto).ValidarLaFechaDelRecuento(Contexto, linea.Fecha);
        }
    }
}
