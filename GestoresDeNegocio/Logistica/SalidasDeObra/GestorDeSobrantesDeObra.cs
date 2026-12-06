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
using ServicioDeDatos.Seguridad;

namespace GestoresDeNegocio.Logistica
{
    // Sobrantes de una salida de obra: sólo se crean y se anulan desde las acciones de la edición (ver ExtensorDeSalidasDeObra.DevolverSobrante y
    // AnularSobrante), que crean y borran a la vez su entrada en el almacén
    public class GestorDeSobrantesDeObra : GestorDeElementos<ContextoSe, SobranteDeObraDtm, SobranteDeObraDto>
    {
        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public class MapearSobrantesDeObra : Profile
        {
            public MapearSobrantesDeObra()
            {
                CreateMap<SobranteDeObraDtm, SobranteDeObraDto>()
                .ForMember(dto => dto.Linea, x => x.MapFrom(dtm => dtm.Linea.Orden + ": " + dtm.Linea.Unitario.Expresion))
                .ForMember(dto => dto.Importe, x => x.MapFrom(dtm => dtm.Importe));
                CreateMap<SobranteDeObraDto, SobranteDeObraDtm>()
                .ForMember(dtm => dtm.Linea, dto => dto.Ignore())
                .ForMember(dtm => dtm.IdMovimientoDeAlmacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.MovimientoDeAlmacen, dto => dto.Ignore());
            }
        }

        public GestorDeSobrantesDeObra(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeSobrantesDeObra Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeSobrantesDeObra(contexto, mapeador);
        }

        protected override IQueryable<SobranteDeObraDtm> AplicarJoins(IQueryable<SobranteDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            return consulta.Include(x => x.Linea).ThenInclude(l => l.Unitario);
        }

        // Lo que vuelve de la obra entra en el almacén: sólo lo devuelve (o lo anula) el almacenero y sólo con la salida sirviéndose (en
        // cumplimentación o solicitada no hay nada servido que devolver, y una salida cerrada se devuelve con un documento de devolución de obra)
        protected override void AntesDePersistir(SobranteDeObraDtm sobrante, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(sobrante, parametros);

            var salida = Contexto.SeleccionarPorId<SalidaDeObraDtm>(sobrante.IdElemento, usarLaCache: false);
            var operacion = parametros.Eliminando ? "anular el sobrante" : parametros.Insertando ? "devolver sobrante al almacén" : "modificar el sobrante";
            if (!salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo))
                GestorDeErrores.Emitir($"No se puede {operacion}: la {enumNegocio.SalidaObra.Singular(true)} '{salida.Referencia}' no se está sirviendo" +
                    (salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado) ? "; si está cerrada haga un documento de devolución de obra" : ""));
            salida.ValidarQueEsAlmacenero(Contexto, operacion);

            if (!parametros.EstaEjecutandoUnaAccion)
                GestorDeErrores.Emitir("Los sobrantes se devuelven con la acción Devolver de la línea servida y se anulan desde su grid");
        }

        // Se gestiona (se anula) sólo con la salida sirviéndose y por el almacenero; en el resto, consulta
        protected override void DespuesDeMapearElElemento(SobranteDeObraDtm sobrante, SobranteDeObraDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(sobrante, elemento, parametros);
            // la salida de obra, "(referencia) nombre", en el restrictor de la edición
            var salida = sobrante.DetalleDe<SalidaDeObraDtm>(Contexto);
            elemento.Elemento = salida.Expresion;
            if (!parametros.LeerPorId || !elemento.ModoDeAcceso.HayPermisosDe(enumModoDeAccesoDeDatos.Gestor))
                return;

            if (!salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo) || !Contexto.EsAlmacenero())
                elemento.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor;
        }
    }
}
