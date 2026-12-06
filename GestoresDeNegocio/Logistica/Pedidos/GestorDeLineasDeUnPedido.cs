using AutoMapper;
using ServicioDeDatos;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Utilidades;
using ServicioDeDatos.Logistica;
using ModeloDeDto.Logistica;
using Gestor.Errores;
using ServicioDeDatos.MaestrosTecnico;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.Expediente;
using System.Linq;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using static ServicioDeDatos.Elemento.Enumerados;

namespace GestoresDeNegocio.Logistica
{
    public class GestorDeLineasDeUnPedido : GestorDeElementos<ContextoSe, LineaDeUnPedidoDtm, LineaDeUnPedidoDto>
    {
        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public class ltrLineasDeUnPedido
        {
        }

        public class MapearLineasDeUnPedido : Profile
        {
            public MapearLineasDeUnPedido()
            {
                CreateMap<LineaDeUnPedidoDtm, LineaDeUnPedidoDto>()
                .ForMember(dto => dto.Unitario, x => x.MapFrom(dtm => dtm.Unitario.Expresion))
                .ForMember(dto => dto.Unidad, x => x.MapFrom(dtm => dtm.Unidad.Expresion))
                .ForMember(dto => dto.Clase, x => x.Ignore())
                .ForMember(dto => dto.CantidadRecibida, x => x.Ignore())
                .ForMember(dto => dto.CantidadPendiente, x => x.Ignore());
                CreateMap<LineaDeUnPedidoDto, LineaDeUnPedidoDtm>()
                .ForMember(dtm => dtm.Unitario, dto => dto.Ignore())
                .ForMember(dtm => dtm.Naturaleza, dto => dto.Ignore())
                .ForMember(dtm => dtm.Unidad, dto => dto.Ignore());
            }
        }

        public GestorDeLineasDeUnPedido(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        protected override IQueryable<LineaDeUnPedidoDtm> AplicarJoins(IQueryable<LineaDeUnPedidoDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            consulta = consulta.Include(x => x.Unitario);
            consulta = consulta.Include(x => x.Naturaleza);
            consulta = consulta.Include(x => x.Unidad);
            return consulta;
        }

        public static GestorDeLineasDeUnPedido Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeLineasDeUnPedido(contexto, mapeador);
        }

        protected override void AntesDePersistir(LineaDeUnPedidoDtm linea, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(linea, parametros);
            var pedido = Contexto.SeleccionarPorId<PedidoDtm>(linea.IdElemento);

            if (!pedido.EstaEnLaEtapa(enumEtapasDePedido.PED_Etapa_De_Cumplimentacion))
                GestorDeErrores.Emitir($"El pedido {pedido.Referencia} no se puede modificar por no estar en la etapa de {enumEtapasDePedido.PED_Etapa_De_Cumplimentacion.Nombre(true)}");

            linea.Negocio.ValidarUsaDetalleDe(Contexto, pedido.IdTipo, typeof(LineaDeUnPedidoDtm));

            if (linea.TipoDeLinea == enumTipoDeLinea.Unitario || linea.TipoDeLinea == enumTipoDeLinea.Alzada)
            {
                if (linea.Cantidad == null || linea.Precio == null) GestorDeErrores.Emitir("La cantidad y el precio por línea han de ser distintos de nulos");
                if (linea.Cantidad * linea.Precio <= 0) GestorDeErrores.Emitir("El precio por línea ha de ser mayor de cero");
                if (linea.ImporteDeLinea <= 0) GestorDeErrores.Emitir("El importe de la línea con el descuento e iva ha de ser mayor de cero");
                if (linea.Descuento != null && (decimal)linea.Descuento <= 0 && (decimal)linea.Descuento > 100) GestorDeErrores.Emitir("El descuento a aplicar ha de ser mayor de cero y menor de 100");
            }

            if (linea.TipoDeLinea == enumTipoDeLinea.Unitario)
            {
                if (linea.IdUnitario.Entero() == 0) GestorDeErrores.Emitir("El tipo de línea seleccionado exige indicar el unitario");
                if (parametros.Insertando)
                {
                    var unitario = Contexto.SeleccionarPorId<UnitarioDtm>((int)linea.IdUnitario, aplicarJoin: true);
                    var tarifa = Contexto.SeleccionarPorAk<TarifaDtm>(new Dictionary<string, object> {
                                     { nameof(TarifaDtm.IdElemento), unitario.Id },
                                     { nameof(TarifaDtm.IdProveedor), pedido.IdProveedor }
                                 }, errorSiNoHay: false);
                    linea.Precio = tarifa?.Tarifa ?? unitario.Coste;
                    linea.Concepto = tarifa != null && !tarifa.Referencia.IsNullOrEmpty()
                        ? $"({tarifa.Referencia}) {unitario.Nombre}"
                        : unitario.Expresion;
                    linea.IdNaturaleza = unitario.IdNaturaleza;
                    linea.IdUnidad = unitario.IdUnidad;
                }
                if (parametros.Modificando)
                {
                    linea.Precio = ((LineaDeUnPedidoDtm)parametros.registroEnBd).Precio;
                    linea.Concepto = ((LineaDeUnPedidoDtm)parametros.registroEnBd).Concepto;
                    linea.IdNaturaleza = ((LineaDeUnPedidoDtm)parametros.registroEnBd).IdNaturaleza;
                    linea.IdUnidad = ((LineaDeUnPedidoDtm)parametros.registroEnBd).IdUnidad;
                }
            }
            if (linea.TipoDeLinea != enumTipoDeLinea.Unitario && linea.IdUnitario.Entero() > 0)
                GestorDeErrores.Emitir("El tipo de línea seleccionado no permite seleccionar unitario");

            if (linea.TipoDeLinea == enumTipoDeLinea.Alzada)
            {
                if (linea.Concepto.IsNullOrEmpty()) GestorDeErrores.Emitir("El tipo de línea exige un concepto");
                if (linea.IdNaturaleza.Entero() == 0) GestorDeErrores.Emitir("El tipo de línea exige una naturaleza");
                if (linea.IdUnidad.Entero() == 0) GestorDeErrores.Emitir("El tipo de línea exige una unidad de medida");
            }

            if (linea.TipoDeLinea == enumTipoDeLinea.Comentario)
            {
                if (linea.Concepto.IsNullOrEmpty()) GestorDeErrores.Emitir($"Un comentario exige una desripción breve  ({nameof(LineaDeUnPedidoDtm.Concepto)})");
                linea.Cantidad = null;
                linea.Precio = null;
                linea.Descuento = null;
                linea.IdNaturaleza = null;
            }

            // Al almacén sólo van materiales del catálogo: con almacén en la cabecera (destino por defecto de las entregas) no se piden
            // partidas alzadas, servicios ni mano de obra
            if (pedido.IdAlmacen is not null && linea.TipoDeLinea == enumTipoDeLinea.Alzada)
                GestorDeErrores.Emitir($"El pedido {pedido.Referencia} va a un almacén, no se pueden pedir partidas alzadas, seleccione un material del catálogo");
            if (pedido.IdAlmacen is not null && linea.TipoDeLinea != enumTipoDeLinea.Comentario && linea.Clase(Contexto) != enumClaseUnitario.Material)
                GestorDeErrores.Emitir($"El pedido {pedido.Referencia} va a un almacén, sólo se pueden pedir materiales y la línea {linea.Orden} es de {(linea.Clase(Contexto)?.ToString() ?? "una naturaleza sin clase")}");
        }

        // Si el pedido está imputado a un contrato, lo planificado varía en lo que cambia el importe de la línea: al añadirla se suma, al
        // borrarla se resta y al modificarla la diferencia (ver ExtensorDePedidos.VariarLoPlanificado)
        protected override void DespuesDePersistir(LineaDeUnPedidoDtm linea, ParametrosDeNegocio parametros)
        {
            base.DespuesDePersistir(linea, parametros);

            var anterior = parametros.Insertando ? 0m : ((LineaDeUnPedidoDtm)parametros.registroEnBd ?? linea).ImporteDeLinea;
            var nuevo = parametros.Eliminando ? 0m : linea.ImporteDeLinea;
            Contexto.SeleccionarPorId<PedidoDtm>(linea.IdElemento).VariarLoPlanificado(Contexto, nuevo - anterior);
        }

        protected override void EliminarCaches(LineaDeUnPedidoDtm linea, ParametrosDeNegocio parametros)
        {
            base.EliminarCaches(linea, parametros);
            ServicioDeCaches.EliminarElemento(CacheDe.Pedido_Total, linea.IdElemento.ToString());
            ExtensorDeRecepciones.OlvidarRecepcion(linea);
            ExtensorDeRecepciones.OlvidarRecepciones(linea.IdElemento);

            foreach (var recepcion in linea.Recepciones(Contexto))
                ServicioDeCaches.EliminarElemento(CacheDe.Pedido_LineaPedidoPorRecepcion, recepcion.Id.ToString());
        }

        protected override void DespuesDeMapearElElemento(LineaDeUnPedidoDtm linea, LineaDeUnPedidoDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(linea, elemento, parametros);
            // el pedido de la línea, "(referencia) nombre", en el restrictor de la edición
            elemento.Elemento = linea.DetalleDe<PedidoDtm>(Contexto).Expresion;
            elemento.Clase = linea.Clase(Contexto)?.ToString();

            // lo recibido (neto de devoluciones) y lo que queda por entregar; las entregas se ven en su grid
            elemento.CantidadRecibida = linea.CantidadRecibida(Contexto) - linea.CantidadDevuelta(Contexto);
            elemento.CantidadPendiente = linea.TipoDeLinea == enumTipoDeLinea.Comentario ? 0 : linea.CantidadPendienteDeEntregar(Contexto);

            // Las líneas sólo se modifican mientras el pedido se cumplimenta (ver AntesDePersistir), en el resto de etapas se consultan
            if (parametros.LeerPorId && elemento.ModoDeAcceso.HayPermisosDe(enumModoDeAccesoDeDatos.Gestor)
                && !Contexto.SeleccionarPorId<PedidoDtm>(linea.IdElemento).EstaEnLaEtapa(enumEtapasDePedido.PED_Etapa_De_Cumplimentacion))
                elemento.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor;
        }

    }
}
