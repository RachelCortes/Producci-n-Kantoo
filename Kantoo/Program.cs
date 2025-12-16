using System;
using System.Diagnostics;
using Serilog;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Authentication.Cookies;
using Kantoo.Models;
using Kantoo.BaseDatos;


var builder = WebApplication.CreateBuilder(args);

// Crear bootstrap logger para capturar logs durante el arranque
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .CreateLogger();

try
{
    Log.Debug("Inicializando aplicaci�n");

    Log.Logger = new LoggerConfiguration()
        .MinimumLevel.Debug()
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File(
            path: "logs/log-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 14,
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}|{Level:u3}|{SourceContext}|{Message:lj} {Exception}{NewLine}")
        .CreateLogger();

    // Servicios
    builder.Services.AddRazorPages();
    builder.Services.AddControllersWithViews();
    builder.Services.AddHealthChecks();

    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
        options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "application/octet-stream" });
    });

    builder.Services.AddHsts(options =>
    {
        options.Preload = true;
        options.IncludeSubDomains = true;
        options.MaxAge = TimeSpan.FromDays(365);
    });

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();
    });

    // Registrar AccesoBaseDatos como singleton (ajustar seg�n preferencia)
    builder.Services.AddSingleton<Kantoo.BaseDatos.AccesoBaseDatos>();
    // Registrar SlackService
    builder.Services.AddScoped<Kantoo.Services.SlackService>();
    // Registrar EmailService y CriticalError notifier
    builder.Services.AddSingleton<Kantoo.Services.EmailService>();
    builder.Services.AddScoped<Kantoo.Services.CriticalErrorNotifiesr>();
    // HttpClient para Slack
    builder.Services.AddHttpClient("slack").ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(10));

    // Autenticaci�n por cookies para login
    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
        });

    var app = builder.Build();

      // Middleware simple de logging de solicitudes cuando Serilog.AspNetCore no est� disponible
    app.Use(async (context, next) =>
    {
        var sw = Stopwatch.StartNew();
        try
        {
            await next();
            sw.Stop();
            Log.Information("{Method} {Path} responded {StatusCode} in {Elapsed}ms",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            Log.Error(ex, "{Method} {Path} failed after {Elapsed}ms",
                context.Request.Method,
                context.Request.Path,
                sw.ElapsedMilliseconds);
            throw;
        }
    });

    app.UseForwardedHeaders();
    app.UseResponseCompression();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }
    else
    {
        app.UseDeveloperExceptionPage();
    }

    app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");

    app.UseHttpsRedirection();
    app.UseStaticFiles();

    app.UseRouting();

    // Autenticaci�n y autorizaci�n
    app.UseAuthentication();
    app.UseAuthorization();

    // Endpoints: Razor Pages primero (si es proyecto Razor Pages)
    app.MapRazorPages();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Account}/{action=Login}/{id?}");

    app.MapHealthChecks("/healthz");

    try
    {
        var urls = app.Urls != null && app.Urls.Any() ? string.Join(", ", app.Urls) : "(no expl�cito)";
        Log.Information("Aplicaci�n iniciada en {Environment}. URLs: {Urls}", app.Environment.EnvironmentName, urls);
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "No se pudo obtener las URLs del host durante el arranque");
    }

    // Seed default Slack webhook if no configuration exists
    try
    {
        var db = app.Services.GetRequiredService<Kantoo.BaseDatos.AccesoBaseDatos>();
        var existing = db.ObtenerUltimaSlackConfig();
        if (existing == null)
        {
            var cfg = new Kantoo.Models.SlackConfig
            {
                Name = "Default webhook",
                WebhookUrl = "https://hooks.slack.com/services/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",
                Channel = null,
                CreatedAt = DateTime.Now
            };
            db.GuardarSlackConfig(cfg);
            Log.Information("Slack webhook por defecto a�adido a la base de datos");
        }
    }
    catch (Exception ex)
    {
        Log.Warning(ex, "No se pudo insertar configuraci�n de Slack por defecto");
    }

    app.Run();
}
catch (Exception ex)
{
    try
    {
        // Intentar notificar el error crítico mediante el servicio registrado
        try
        {
            var sp = builder.Services.BuildServiceProvider();
            var notifier = sp.GetService<Kantoo.Services.CriticalErrorNotifiesr>();
            notifier?.NotifyCritical(ex, null);
        }
        catch (Exception notifyEx)
        {
            Log.Warning(notifyEx, "Fallo intentando notificar error crítico");
        }
    }
    finally
    {
        Log.Fatal(ex, "La aplicaci�n se detuvo por una excepci�n");
    }
    throw;
}
finally
{
    Log.CloseAndFlush();
}

