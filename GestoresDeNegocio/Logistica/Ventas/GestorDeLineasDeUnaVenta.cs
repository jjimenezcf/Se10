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
    public class GestorDeLineasDeUnaVenta : GestorDeElementos<ContextoSe, LineaDeUnaVentaDtm, LineaDeUnaVentaDto>
    {
        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public class MapearLineasDeUnaVenta : Profile
        {
            public MapearLineasDeUnaVenta()
            {
                CreateMap<LineaDeUnaVentaDtm, LineaDeUnaVentaDto>()
                .ForMember(dto => dto.Unitario, x => x.MapFrom(dtm => dtm.Unitario.Expresion))
                .ForMember(dto => dto.Importe, x => x.MapFrom(dtm => dtm.Importe))
                .ForMember(dto => dto.PrecioAlmacen, x => x.Ignore())
                .ForMember(dto => dto.Margen, x => x.Ignore())
                .ForMember(dto => dto.CantidadDevuelta, x => x.Ignore())
                .ForMember(dto => dto.Stock, x => x.Ignore())
                .ForMember(dto => dto.DarPorServido, x => x.Ignore())
                .ForMember(dto => dto.DarPorPrefacturado, x => x.Ignore());
                CreateMap<LineaDeUnaVentaDto, LineaDeUnaVentaDtm>()
                .ForMember(dtm => dtm.Unitario, dto => dto.Ignore())
                .ForMember(dtm => dtm.IdMovimientoDeAlmacen, dto => dto.Ignore())
                .ForMember(dtm => dtm.MovimientoDeAlmacen, dto => dto.Ignore());
            }
        }

        public GestorDeLineasDeUnaVenta(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeLineasDeUnaVenta Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeLineasDeUnaVenta(contexto, mapeador);
        }

        protected override IQueryable<LineaDeUnaVentaDtm> AplicarJoins(IQueryable<LineaDeUnaVentaDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            consulta = consulta.Include(x => x.Unitario);
            return consulta;
        }

        protected override void AntesDePersistir(LineaDeUnaVentaDtm linea, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(linea, parametros);

            // las líneas sólo se crean, modifican o borran mientras el documento de venta está en la etapa de solicitud: una vez servido
            // tienen su salida del almacén (y quizá su prefactura)
            if (parametros.EsUnaTransicion || parametros.EstaEjecutandoUnaAccion)
                return;
            var venta = Contexto.SeleccionarPorId<VentaDtm>(linea.IdElemento, usarLaCache: false);
            if (!venta.EstaEnLaEtapa(enumEtapasDeVenta.DSA_Etapa_Solicitud))
                GestorDeErrores.Emitir($"Las líneas del {enumNegocio.Venta.Singular(true)} '{venta.Referencia}' no se pueden {(parametros.Operacion == enumTipoOperacion.Eliminar ? "borrar" : parametros.Operacion == enumTipoOperacion.Insertar ? "añadir" : "modificar")} por no estar en la etapa de {enumEtapasDeVenta.DSA_Etapa_Solicitud.Nombre(true)}");

            // con "Dar por prefacturado" marcado, antes de grabar nada: no se prefactura sin servir
            if (parametros.Insertando && parametros.Parametros.LeerValor(ltrDeUnaVenta.PrefacturarAlCrear, false)
                && !parametros.Parametros.LeerValor(ltrDeUnaVenta.ServirAlCrear, false))
                GestorDeErrores.Emitir($"No se puede dar por prefacturado el {enumNegocio.Venta.Singular(true)} '{venta.Referencia}' sin servirlo: marque también 'Dar por servido'");

            // la salida del almacén la engancha el sistema al servir (ver IMovimientoDeAlmacen): al editarla en solicitud se conserva
            if (!parametros.Eliminando)
                linea.IdMovimientoDeAlmacen = parametros.Insertando ? null : ((LineaDeUnaVentaDtm)parametros.registroEnBd).IdMovimientoDeAlmacen;
        }

        // Checks "Dar por servido" y "Dar por prefacturado" de la modal de crear: se guardan en los parámetros para validarlos antes de grabar
        // la línea y aplicarlos después
        protected override void DespuesDeMapearElRegistro(LineaDeUnaVentaDto elemento, LineaDeUnaVentaDtm registro, ParametrosDeNegocio opciones)
        {
            base.DespuesDeMapearElRegistro(elemento, registro, opciones);
            if (opciones.Operacion != enumTipoOperacion.Insertar)
                return;
            opciones.Parametros[ltrDeUnaVenta.ServirAlCrear] = elemento.DarPorServido;
            opciones.Parametros[ltrDeUnaVenta.PrefacturarAlCrear] = elemento.DarPorPrefacturado;
        }

        // Tras crear la línea con los checks marcados, en la misma transacción que la línea: con "Dar por servido", si el documento de venta
        // está en la etapa de solicitud pasa a la de servicio (se crean las salidas del almacén de sus líneas, ver GestorDeVentas.DespuesDeTransitar)
        // y, con "Dar por prefacturado", de ahí a la de facturación (se crea la prefactura). A servicio se pasa con la transición del sistema;
        // a facturación no hay transición del sistema y se usa la del usuario (DSA: Facturar)
        protected override void DespuesDePersistir(LineaDeUnaVentaDtm linea, ParametrosDeNegocio parametros)
        {
            base.DespuesDePersistir(linea, parametros);
            if (!parametros.Insertando || parametros.EstaEjecutandoUnaAccion || parametros.EsUnaTransicion)
                return;
            if (!parametros.Parametros.LeerValor(ltrDeUnaVenta.ServirAlCrear, false))
                return;

            var venta = Contexto.SeleccionarPorId<VentaDtm>(linea.IdElemento, usarLaCache: false);
            if (!venta.EstaEnLaEtapa(enumEtapasDeVenta.DSA_Etapa_Solicitud))
                return;
            venta.TransitarALaEtapa(Contexto, enumEtapasDeVenta.DSA_Etapa_Servicio.EstadosDeLaEtapa());

            if (!parametros.Parametros.LeerValor(ltrDeUnaVenta.PrefacturarAlCrear, false))
                return;
            venta = Contexto.SeleccionarPorId<VentaDtm>(linea.IdElemento, usarLaCache: false);
            venta.TransitarALaEtapa(Contexto, enumEtapasDeVenta.DSA_Etapa_Facturacion.EstadosDeLaEtapa(), delSistema: false);
        }

        protected override void DespuesDeMapearElElemento(LineaDeUnaVentaDtm linea, LineaDeUnaVentaDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(linea, elemento, parametros);
            // el documento de venta de la línea, "(referencia) nombre", en el restrictor de la edición
            elemento.Elemento = linea.DetalleDe<VentaDtm>(Contexto).Expresion;
            elemento.PrecioAlmacen = linea.PrecioAlmacen(Contexto);
            elemento.Margen = linea.Margen(elemento.PrecioAlmacen);
            elemento.CantidadDevuelta = linea.CantidadDevuelta(Contexto);

            // las líneas sólo se editan en la etapa de solicitud del documento de venta (ver AntesDePersistir): en el resto se consultan
            if (parametros.LeerPorId && elemento.ModoDeAcceso.HayPermisosDe(enumModoDeAccesoDeDatos.Gestor)
                && !Contexto.SeleccionarPorId<VentaDtm>(linea.IdElemento).EstaEnLaEtapa(enumEtapasDeVenta.DSA_Etapa_Solicitud))
                elemento.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor;
        }
    }
}
