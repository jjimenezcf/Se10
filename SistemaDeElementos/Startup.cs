using AutoMapper;
using Gestor.Errores;
using GestoresDeNegocio;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MVCSistemaDeElementos.ColaDeTrabajosSometidos;
using MVCSistemaDeElementos.Controllers;
using QuestPDF.Infrastructure;
using ServicioDeCorreos;
using ServicioDeDatos;
using SistemaDeElementos.Extensions;
using SistemaDeElementos.Middleware;
using System;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using Utilidades;
using WebOptimizer.Processors;

namespace MVCSistemaDeElementos;

public class Startup
{
    public IConfiguration Configuracion { get; }

    private readonly IWebHostEnvironment _env;

    public Startup(IConfiguration configuracion, IWebHostEnvironment env)
    {
        Configuracion = configuracion;
        _env = env;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        services.Configure<CookiePolicyOptions>(options =>
        {
            // This lambda determines whether user consent for non-essential cookies is needed for a given request.
            options.CheckConsentNeeded = _ => false;
            options.MinimumSameSitePolicy = SameSiteMode.None;
        });

        services.AddRazorPages().AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        });

        var cadenaDeConexion = Configuracion.GetConnectionString(Literal.CadenaDeConexion);
        services.AddDbContext<ContextoSe>((serviceProvider, options) =>
        {
            options.UseSqlServer(cadenaDeConexion);
        }, ServiceLifetime.Scoped);

        services.AddSingleton<IConfiguration>(Configuracion);

        services.AddCookieAuthentication();
        services.AddAuthorizationPolicies();

        services.ConfigureErrors();
        services.ConfigureGestoresDeNegocio();
        services.Configure<IISServerOptions>(options =>
        {
            options.AllowSynchronousIO = true;
        });
        services.Configure<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>(options =>
        {
            options.AllowSynchronousIO = true;
        });


        services.AddHttpClient<IPdfServerClient, PdfServerApiClient>();

        services.AddHttpClient<IGraphClient, HttpGraphClient>();
        ContextoSe.IncluirServiciosParaElCorreo(services);

        // Servicios de mensajes web: el que se usa lo decide la variable CFG_Mensajeria_Canal (ver ExtensorDeMensajesWeb.EnviarMensajeWeb)
        services.AddHttpClient<ServicioWhatsapp>();
        services.AddHttpClient<ServicioTelegram>();
        services.AddHttpClient<ServicioSMS>();
        services.AddTransient<IServicioDeMensajesWeb>(sp => sp.GetRequiredService<ServicioWhatsapp>());
        services.AddTransient<IServicioDeMensajesWeb>(sp => sp.GetRequiredService<ServicioTelegram>());
        services.AddTransient<IServicioDeMensajesWeb>(sp => sp.GetRequiredService<ServicioSMS>());

        services.AddAutoMapper(cfg =>
        {
            // Forzar la carga de todos los ensamblados referenciados
            var ensamblados = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic)
                .Where(a => a.GetTypes()
                    .Any(t => t.IsClass && !t.IsAbstract && typeof(Profile).IsAssignableFrom(t)))
                .ToArray();

            foreach (var ensamblado in ensamblados)
                cfg.AddMaps(ensamblado);
        });


        services.AddCorsPolicy(Configuracion);
        services.AddControllersWithViews().AddRazorRuntimeCompilation();
        services.AddHostedService<BackgroundCola_II>();
        //services.AddHostedService<MonitorBackgroundCola>();

        services.AddHttpContextAccessor(); // Esto es opcional en versiones recientes de ASP.NET Core

        // Otros servicios...
        services.AddControllersWithViews(); // o services.AddControllers();

        if (bool.TryParse(Configuracion[ltrAppSetting.UsarBundle], out bool usarBundle) && usarBundle)
        {
            services.AddWebOptimizer(pipeline =>
            {
                var rutaJs = Path.Combine(_env.WebRootPath, "js", Path.DirectorySeparatorChar.ToString());
                // la lista de scripts está en ListaDeScripts.cs (la misma que usa _Layout.cshtml cuando no se usa el bundle)
                var sourceFiles = ListaDeScripts.Comunes
                    .Select(ruta => $"{rutaJs}{ruta.Replace('/', Path.DirectorySeparatorChar)}")
                    .ToArray();
                var bundle = $"{rutaJs}bundle.js";
                pipeline.AddJavaScriptBundle(bundle, new JsSettings(), sourceFiles);
                GenerarBundleManualmente(_env, bundle, sourceFiles);
            });
        }

    }


    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        // Sin esto, tras un proxy inverso HttpContext.Connection.RemoteIpAddress da la IP del proxy
        // para todas las peticiones en lugar de la del cliente real (afecta, entre otros, al 2FA por IP de confianza).
        // Se limpian KnownNetworks/KnownProxies porque no se conoce de antemano la IP del proxy (nube/contenedor);
        // esto hace que la cabecera X-Forwarded-For sea de confianza para cualquier origen, así que Kestrel no debe
        // quedar expuesto directamente a Internet.
        // ForwardLimit a null porque en producción hay más de un proxy interno entre el cliente y Kestrel
        // (la cadena real observada es "cliente, gateway-interno"); con el límite por defecto (1) se quedaba
        // con la IP del gateway en lugar de la del cliente.
        var opcionesDeForwardedHeaders = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = null
        };
        opcionesDeForwardedHeaders.KnownIPNetworks.Clear();
        opcionesDeForwardedHeaders.KnownProxies.Clear();
        app.UseForwardedHeaders(opcionesDeForwardedHeaders);

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Error");
            app.UseHsts();
        }

        app.UseCors("Dev");


        app.UseHttpsRedirection();

        if (bool.TryParse(Configuracion[ltrAppSetting.UsarBundle], out bool usarBundle) && usarBundle)
        {
            app.UseWebOptimizer();
        }
        // los manuales (.md de wwwroot/ayuda) no se descargan como ficheros, que sería sin usuario: sólo los sirven los controladores
        // (BaseController.epManual y epManualDeLaVista), que lo exigen. Tampoco las copias comprimidas (.md.gz y .md.br) que deja la publicación
        app.Use(async (context, siguiente) =>
        {
            string[] extensionesVetadas = [".md", ".gz", ".br"];
            if (context.Request.Path.StartsWithSegments("/ayuda") &&
                extensionesVetadas.Any(extension => context.Request.Path.Value.TrimEnd('.', ' ', '/').EndsWith(extension, StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            await siguiente();
        });
        app.UseStaticFiles();

        app.UseRouting();

        app.UseCookiePolicy();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseMobileMiddleware(env);
        app.UseMiddleware<ValidadorDeModuloMiddelware>();
        app.UseMiddleware<EliminarFicherosMiddelware>();
        //app.UseMiddleware<ManejadorDeExcepcionesMiddleware>();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
        });

    }
    private void GenerarBundleManualmente(IWebHostEnvironment env, string route, string[] sourceFiles)
    {
        try
        {
            var rutaBase = Path.Combine(env.WebRootPath, "js");
            var bundlePath = Path.Combine(rutaBase, "bundle.js");
            
            if (File.Exists(bundlePath))
            {
                File.Delete(bundlePath);
            }
            using (var writer = new StreamWriter(bundlePath))
            {
                writer.WriteLine($"// Generado el: {DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}");

                foreach (var file in sourceFiles)
                {
                    var fichero = file.Replace(@"~\js", "");
                    var filePath = rutaBase + fichero;
                    if (File.Exists(filePath))
                    {
                        writer.WriteLine($"// ***************************** {fichero} *************************************");
                        var content = File.ReadAllText(filePath);
                        writer.WriteLine(content);
                        writer.WriteLine("// *******************************************************************************");
                    }
                    else
                    {
                        throw new Exception($"No existe el fichero {filePath}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            throw new Exception($"Error al generar el bundle manualmente: {ex.Message}");
        }
    }



}