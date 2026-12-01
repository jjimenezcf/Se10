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
    public class GestorDeLineasDeUnaSalidaDeObra : GestorDeElementos<ContextoSe, LineaDeUnaSalidaDeObraDtm, LineaDeUnaSalidaDeObraDto>
    {
        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public class MapearLineasDeUnaSalidaDeObra : Profile
        {
            public MapearLineasDeUnaSalidaDeObra()
            {
                CreateMap<LineaDeUnaSalidaDeObraDtm, LineaDeUnaSalidaDeObraDto>()
                .ForMember(dto => dto.Unitario, x => x.MapFrom(dtm => dtm.Unitario.Expresion))
                .ForMember(dto => dto.Importe, x => x.MapFrom(dtm => dtm.Importe))
                .ForMember(dto => dto.Servida, x => x.MapFrom(dtm => dtm.ServidaEl != null))
                .ForMember(dto => dto.Devuelto, x => x.Ignore())
                .ForMember(dto => dto.DevueltoEl, x => x.Ignore())
                .ForMember(dto => dto.SalidaDeObra, x => x.Ignore())
                .ForMember(dto => dto.Almacen, x => x.Ignore())
                .ForMember(dto => dto.IdExpediente, x => x.Ignore())
                .ForMember(dto => dto.Stock, x => x.Ignore());
                CreateMap<LineaDeUnaSalidaDeObraDto, LineaDeUnaSalidaDeObraDtm>()
                .ForMember(dtm => dtm.Unitario, dto => dto.Ignore())
                .ForMember(dtm => dtm.Precio, dto => dto.Ignore())
                .ForMember(dtm => dtm.ServidaEl, dto => dto.Ignore());
            }
        }

        public GestorDeLineasDeUnaSalidaDeObra(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeLineasDeUnaSalidaDeObra Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeLineasDeUnaSalidaDeObra(contexto, mapeador);
        }

        protected override IQueryable<LineaDeUnaSalidaDeObraDtm> AplicarJoins(IQueryable<LineaDeUnaSalidaDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            return consulta.Include(x => x.Unitario);
        }

        protected override IQueryable<LineaDeUnaSalidaDeObraDtm> AplicarFiltros(IQueryable<LineaDeUnaSalidaDeObraDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarFiltros(consulta, filtros, parametros);
            consulta = consulta.FiltroPorExpediente(Contexto, filtros, parametros);
            return consulta;
        }

        // Las líneas pendientes se añaden, modifican o borran en cumplimentación y, una vez solicitada la salida o mientras se sirve, sólo el
        // almacenero (ver ExtensorDeSalidasDeObra.ValidarQueSePuedenCambiarLasLineas); una línea servida no se toca (se anula su salida o se
        // devuelve sobrante desde sus acciones). El precio y la fecha de salida los pone el sistema al servir. La fecha de entrega se propone
        // la de la cabecera y no puede ser anterior a hoy
        protected override void AntesDePersistir(LineaDeUnaSalidaDeObraDtm linea, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(linea, parametros);
            if (parametros.EsUnaTransicion || parametros.EstaEjecutandoUnaAccion)
                return;

            var salida = Contexto.SeleccionarPorId<SalidaDeObraDtm>(linea.IdElemento, usarLaCache: false);
            var operacion = parametros.Eliminando ? "borrar" : parametros.Insertando ? "añadir" : "modificar";
            salida.ValidarQueSePuedenCambiarLasLineas(Contexto, operacion);

            System.DateTime? entregaAnterior = null;
            if (parametros.Insertando)
            {
                linea.Precio = 0;
                linea.ServidaEl = null;
            }
            else
            {
                var enBd = (LineaDeUnaSalidaDeObraDtm)parametros.registroEnBd;
                if (enBd.Servida)
                    GestorDeErrores.Emitir($"La línea {enBd.Orden} ya se ha servido, no se puede {operacion}: anule su salida o devuelva el sobrante");
                linea.Precio = enBd.Precio;
                linea.ServidaEl = enBd.ServidaEl;
                entregaAnterior = enBd.EntregarEl?.Date;
            }

            if (parametros.Eliminando)
                return;

            if (linea.Cantidad <= 0)
                GestorDeErrores.Emitir("La cantidad pedida ha de ser mayor que 0");
            linea.ValidarQueEsUnMaterial(Contexto);

            linea.EntregarEl = (linea.EntregarEl ?? salida.EntregarlaEl ?? System.DateTime.Today).Date;
            if (parametros.Insertando || entregaAnterior != linea.EntregarEl)
                ExtensorDeSalidasDeObra.ValidarFechaDeEntrega((System.DateTime)linea.EntregarEl, $"de la línea {linea.Orden}");
        }

        protected override void DespuesDeMapearElElemento(LineaDeUnaSalidaDeObraDtm linea, LineaDeUnaSalidaDeObraDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(linea, elemento, parametros);
            var sobrantes = linea.Sobrantes(Contexto);
            elemento.Devuelto = sobrantes.Sum(s => s.Cantidad);
            elemento.DevueltoEl = sobrantes.Max(s => (System.DateTime?)s.DevueltoEl);

            var salida = linea.SalidaDeObra(Contexto);
            elemento.SalidaDeObra = salida.Referencia;
            elemento.Almacen = salida.Almacen(Contexto).Expresion;
            elemento.IdExpediente = salida.IdExpediente ?? 0;
            // stock a la fecha de entrega de lo pendiente: si es menor que lo pedido no se podrá servir sin una compra previa
            elemento.Stock = linea.StockALaEntrega(Contexto, salida);

            // una línea servida se consulta; una pendiente sólo se edita en cumplimentación o, solicitada o sirviéndose, por el almacenero
            if (parametros.LeerPorId && elemento.ModoDeAcceso.HayPermisosDe(enumModoDeAccesoDeDatos.Gestor)
                && (linea.Servida || !salida.EstaEnLaEtapa(enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion) && (!Contexto.EsAlmacenero()
                    || !salida.EstaEnAlgunaDeLasEtapa(new List<enumEtapasDeSalidaDeObra> { enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo }))))
                elemento.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor;
        }
    }
}
