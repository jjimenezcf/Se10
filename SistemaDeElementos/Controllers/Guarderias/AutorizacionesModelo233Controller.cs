using System.Collections.Generic;
using ServicioDeDatos;
using Gestor.Errores;
using Microsoft.AspNetCore.Mvc;
using MVCSistemaDeElementos.Descriptores;
using ServicioDeDatos.Guarderias;
using ModeloDeDto;
using ModeloDeDto.Guarderias;
using GestoresDeNegocio.Guarderias;
using GestorDeElementos.Extensores;
using Utilidades;
using static Gestor.Errores.GestorDeErrores;

namespace MVCSistemaDeElementos.Controllers
{
    public class AutorizacionesModelo233Controller : EntidadController<ContextoSe, AutorizacionDelModelo233Dtm, AutorizacionDelModelo233Dto>
    {
        public AutorizacionesModelo233Controller(GestorDeAutorizacionesDelModelo233 gestor, GestorDeErrores gestorDeErrores)
         : base(gestor, gestorDeErrores)
        {
            if (!ExtensorDeGuarderias.ModuloActivo(Contexto))
                Emitir(ltrDeGuarderias.ModuloNoActivo, enumCodigoDeError.ModuloNoActivo);
        }

        public IActionResult CrudAutorizacionesModelo233()
        {
            ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Contexto.Mapeador, HttpContext);
            return ViewCrud(new DescriptorDeAutorizacionesModelo233(Contexto, ModoDescriptor.Mantenimiento));
        }

        // Quien no es administrador parametrizador sólo consulta las autorizaciones
        protected override Dictionary<string, object> IndicadoresParaInicializarLaVistaMnt(ContextoSe contexto, Dictionary<string, object> parametros)
        {
            var indicadores = base.IndicadoresParaInicializarLaVistaMnt(contexto, parametros);
            indicadores[IndCrud.SiempreEnConsulta] = !contexto.SePuedeParametrizar();
            return indicadores;
        }
    }
}
