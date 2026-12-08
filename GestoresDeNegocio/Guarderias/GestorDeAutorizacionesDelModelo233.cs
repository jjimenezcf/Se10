using System;
using System.Collections.Generic;
using System.Linq;
using AutoMapper;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Gestor.Errores;
using Microsoft.EntityFrameworkCore;
using ModeloDeDto.Guarderias;
using ServicioDeDatos;
using ServicioDeDatos.Guarderias;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.Terceros;
using Utilidades;

namespace GestoresDeNegocio.Guarderias
{
    // Autorizaciones de las guarderías (una por sociedad) que se declaran en el modelo 233. Al ser INecesitaSerParametrizador sólo un
    // administrador parametrizador las crea, modifica o borra (ver ApiDePermisos.ValidarPermisosDePersistencia); el resto las consulta
    public class GestorDeAutorizacionesDelModelo233 : GestorDeElementos<ContextoSe, AutorizacionDelModelo233Dtm, AutorizacionDelModelo233Dto>
    {
        public class MapearAutorizacionDelModelo233 : Profile
        {
            public MapearAutorizacionDelModelo233()
            {
                CreateMap<AutorizacionDelModelo233Dtm, AutorizacionDelModelo233Dto>()
                .ForMember(dto => dto.Sociedad, x => x.Ignore());
                CreateMap<AutorizacionDelModelo233Dto, AutorizacionDelModelo233Dtm>()
                .ForMember(dtm => dtm.Sociedad, dto => dto.Ignore());
            }
        }

        public override enumNegocio Negocio => enumNegocio.No_Definido;

        public GestorDeAutorizacionesDelModelo233(ContextoSe contexto, IMapper mapeador)
        : base(contexto, mapeador)
        {
        }

        public static GestorDeAutorizacionesDelModelo233 Gestor(ContextoSe contexto, IMapper mapeador)
        {
            return new GestorDeAutorizacionesDelModelo233(contexto, mapeador);
        }

        // Tipo 1 (autoridad educativa): número de autorización y quién la expidió obligatorios. Tipo 2: no lleva ninguno de los dos
        protected override void AntesDePersistir(AutorizacionDelModelo233Dtm autorizacion, ParametrosDeNegocio parametros)
        {
            base.AntesDePersistir(autorizacion, parametros);
            if (parametros.Eliminando)
                return;

            if (string.IsNullOrWhiteSpace(autorizacion.Tipo) || !Enum.TryParse<enumTipoDeAutorizacion233>(autorizacion.Tipo, out var tipo))
                GestorDeErrores.Emitir("Indique el tipo de autorización");

            if (!string.IsNullOrWhiteSpace(autorizacion.CCAA) && !Enum.TryParse<enumCcaaDelModelo233>(autorizacion.CCAA, out _))
                GestorDeErrores.Emitir($"La comunidad '{autorizacion.CCAA}' no es válida");

            if (autorizacion.TipoDeAutorizacion == enumTipoDeAutorizacion233.AutoridadEducativa)
            {
                if (string.IsNullOrWhiteSpace(autorizacion.Autorizacion))
                    GestorDeErrores.Emitir("Con una autorización de la autoridad educativa ha de indicar el número de la autorización");
                if (string.IsNullOrWhiteSpace(autorizacion.CCAA))
                    GestorDeErrores.Emitir("Con una autorización de la autoridad educativa ha de indicar quién la expidió");
                autorizacion.Autorizacion = autorizacion.Autorizacion.Trim();
            }
            else
            {
                autorizacion.Autorizacion = null;
                autorizacion.CCAA = null;
            }

            autorizacion.NifTitular = string.IsNullOrWhiteSpace(autorizacion.NifTitular) ? null : autorizacion.NifTitular.Trim().ToUpper();

            if (Contexto.Set<AutorizacionDelModelo233Dtm>().Any(a => a.IdSociedad == autorizacion.IdSociedad && a.Id != autorizacion.Id))
                GestorDeErrores.Emitir($"La sociedad '{Contexto.SeleccionarPorId<SociedadDtm>(autorizacion.IdSociedad).Expresion}' ya tiene definida su autorización");
        }

        // Sólo el parametrizador la puede modificar; el resto la ve en consulta
        protected override void DespuesDeMapearElElemento(AutorizacionDelModelo233Dtm autorizacion, AutorizacionDelModelo233Dto elemento, ParametrosDeNegocio parametros)
        {
            base.DespuesDeMapearElElemento(autorizacion, elemento, parametros);
            elemento.Sociedad = Contexto.SeleccionarPorId<SociedadDtm>(autorizacion.IdSociedad).Expresion;
            elemento.ModoDeAcceso = Contexto.SePuedeParametrizar() ? enumModoDeAccesoDeDatos.Gestor : enumModoDeAccesoDeDatos.Consultor;
        }
    }
}
