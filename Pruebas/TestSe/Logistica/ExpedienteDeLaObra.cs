using System;
using System.Linq;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Inicializador.Expedientes;
using ServicioDeDatos;
using ServicioDeDatos.Expediente;
using ServicioDeDatos.Logistica;
using ServicioDeDatos.Terceros;

namespace TestLogistica
{
    // Expediente de la obra a la que se sirve o de la que se devuelve material: el de config.json (Logistica.IdExpediente), el último de la
    // sociedad del almacén en una etapa en la que se le pueden asociar presupuestos o en ejecución o, si no hay ninguno, uno de obra que
    // crea el administrador en el CG del almacén con el cliente de config.json como solicitante (se deshace con la prueba)
    public static class ExpedienteDeLaObra
    {
        public static ExpedienteDtm ElegirOCrear(ContextoSe contexto, Informe informe, ConfigDeLogistica config, AlmacenDtm almacen)
        {
            informe.Paso("Elegir el expediente de la obra");
            var expediente = config.IdExpediente > 0 ? contexto.SeleccionarPorId<ExpedienteDtm>(config.IdExpediente) : Buscar(contexto, almacen);
            if (expediente is null)
            {
                informe.Dato("no hay ningún expediente de la sociedad del almacén al que servir material: se crea uno de obra");
                expediente = Crear(contexto, informe, config, almacen);
            }
            if (expediente is null)
                return null;

            informe.Dato($"expediente '{expediente.Referencia}'");
            informe.Comprobar(expediente.EstaEnAlgunaDeLasEtapa(new System.Collections.Generic.List<enumEtapasDeExpedientes> { enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos, enumEtapasDeExpedientes.EXP_Etapa_Ejecucion }),
                "el expediente admite salidas de obra (se le pueden asociar presupuestos o está en ejecución)", $"está en '{expediente.Estado(contexto).Nombre}'");
            return expediente;
        }

        private static ExpedienteDtm Buscar(ContextoSe contexto, AlmacenDtm almacen)
        {
            var estados = enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos.Lista().Concat(enumEtapasDeExpedientes.EXP_Etapa_Ejecucion.Lista()).ToList();
            var idSociedad = almacen.Sociedad(contexto).Id;
            return contexto.Set<ExpedienteDtm>().Where(e => estados.Contains(e.IdEstado)).OrderByDescending(e => e.Id).Take(200).ToList()
                .FirstOrDefault(e => e.Sociedad(contexto).Id == idSociedad);
        }

        private static ExpedienteDtm Crear(ContextoSe contexto, Informe informe, ConfigDeLogistica config, AlmacenDtm almacen)
        {
            var tipo = contexto.Set<TipoDeExpedienteDtm>().FirstOrDefault(t => t.Nombre == InzExpeditesDeObra.n_exp_tipo_expediente_obra && t.Activo);
            if (!informe.Comprobar(tipo is not null, $"existe el tipo de expediente '{InzExpeditesDeObra.n_exp_tipo_expediente_obra}'", "ejecute los maestros de expedientes de obra en la web"))
                return null;
            var cliente = contexto.Set<ClienteDtm>().FirstOrDefault(c => c.Id == config.IdCliente);
            if (!informe.Comprobar(cliente is not null, $"existe el cliente {config.IdCliente} de config.json, el solicitante del expediente", "indique uno en config.json (Logistica.IdCliente)"))
                return null;

            var expediente = new ExpedienteDtm
            {
                IdCg = almacen.IdCg,
                IdTipo = tipo.Id,
                IdSolicitante = cliente.IdInterlocutor,
                Nombre = $"Obra de prueba de logística {DateTime.Now:dd/MM/yyyy HH:mm:ss}",
                Descripcion = "Expediente de obra de la prueba de logística"
            }.Insertar(contexto);
            return contexto.SeleccionarPorId<ExpedienteDtm>(expediente.Id, usarLaCache: false);
        }
    }
}
