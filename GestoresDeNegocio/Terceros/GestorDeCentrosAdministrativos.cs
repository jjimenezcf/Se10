using AutoMapper;
using Gestor.Errores;
using ServicioDeDatos;
using GestorDeElementos;
using Utilidades;
using System.Linq;
using System.Collections.Generic;
using ServicioDeDatos.Terceros;
using ModeloDeDto.Terceros;
using ModeloDeDto.Ventas;

namespace GestoresDeNegocio.Terceros
{
    public class GestorDeCentrosAdministrativos : GestorDeElementos<ContextoSe, CentroAdministrativoDtm, CentroAdministrativoDto>
    {
        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public class ltrCentrosAdministrativo
        {
        }

        public class MapearCentrosAdministrativo : Profile
        {
            public MapearCentrosAdministrativo()
            {
                CreateMap<CentroAdministrativoDtm, CentroAdministrativoDto>()
                .ForMember(dto => dto.ValidarEnFace, x => x.Ignore());
                CreateMap<CentroAdministrativoDto, CentroAdministrativoDtm>()
                .ForMember(dtm => dtm.Elemento, x => x.Ignore())
                .ForMember(dtm => dtm.Expresion, x => x.Ignore())
                .ForMember(dtm => dtm.Contacto, x => x.Ignore());
            }
        }

        public GestorDeCentrosAdministrativos(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        protected override IQueryable<CentroAdministrativoDtm> AplicarJoins(IQueryable<CentroAdministrativoDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            consulta = base.AplicarJoins(consulta, filtros, parametros);
            //consulta = consulta.Include(x => x.Contacto);
            return consulta;
        }

        public static GestorDeCentrosAdministrativos Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeCentrosAdministrativos(contexto, mapeador);
        }

        protected override IQueryable<CentroAdministrativoDtm> AplicarFiltros(IQueryable<CentroAdministrativoDtm> consulta, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            var modo = parametros.Parametros.LeerValor("modo", "");
            if (modo == "editando")
                filtros.Add(new ClausulaDeFiltrado(nameof(CentroAdministrativoDtm.Activa), enumCriteriosDeFiltrado.igual, true));

            return base.AplicarFiltros(consulta, filtros, parametros);
        }

        // "Validar en FACe" no se guarda: sólo decide si, al crear o modificar, se comprueban los DIR3 en FACe. Si los rechaza no
        // se guarda; quien quiera usarlos igualmente desmarca el check
        protected override void DespuesDeMapearElRegistro(CentroAdministrativoDto elemento, CentroAdministrativoDtm registro, ParametrosDeNegocio opciones)
        {
            base.DespuesDeMapearElRegistro(elemento, registro, opciones);

            if (!elemento.ValidarEnFace || (opciones.Operacion != enumTipoOperacion.Insertar && opciones.Operacion != enumTipoOperacion.Modificar))
                return;

            List<string> errores;
            try
            {
                errores = ValidadorDir3EnFace.Validar(registro);
            }
            catch (System.Exception e)
            {
                GestorDeErrores.Emitir($"{e.Message}. Si quiere guardar el centro sin validarlo, desmarque 'Validar en FACe'.");
                return;
            }

            if (errores.Count > 0)
                GestorDeErrores.Emitir($"FACe no acepta los códigos DIR3 del centro administrativo:{System.Environment.NewLine}- "
                    + string.Join($"{System.Environment.NewLine}- ", errores)
                    + $"{System.Environment.NewLine}Si aun así quiere guardarlos, desmarque 'Validar en FACe'.");
        }

        protected override void AntesDePersistir(CentroAdministrativoDtm ca, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(ca, parametros);
            if (parametros.Insertando) ca.Activa = true;
            if (parametros.Operacion == enumTipoOperacion.Modificar)
            {
            }
        }

        protected override void DespuesDePersistir(CentroAdministrativoDtm ca, ParametrosDeNegocio parametros)
        {
            base.DespuesDePersistir(ca, parametros);

        }

        protected override void DespuesDeMapearElElemento(CentroAdministrativoDtm ca, CentroAdministrativoDto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(ca, elemento, parametros);

            elemento.ModoDeAcceso = ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.Cliente, ca.DetalleDe(Contexto));
            elemento.Elemento = Contexto.SeleccionarPorId<ClienteDtm>(ca.IdElemento).Expresion;
            elemento.Contacto = Contexto.SeleccionarPorId<InterlocutorDtm>(ca.IdContacto).Expresion;
        }

    }
}
