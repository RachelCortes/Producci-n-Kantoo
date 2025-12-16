using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Kantoo.Services;
using System;
using Microsoft.AspNetCore.Http;

namespace Kantoo.Services
{
    public class CriticalErrorNotifiesr
    {
        private readonly IConfiguration _configuration;
        private readonly AccesoBaseDatos _db;
        private readonly EmailService _emailService;
        private readonly ILogger<CriticalErrorNotifiesr> _logger;

        public CriticalErrorNotifiesr(IConfiguration configuration, AccesoBaseDatos db, EmailService emailService, ILogger<CriticalErrorNotifiesr> logger)
        {
            _configuration = configuration;
            _db = db;
            _emailService = emailService;
            _logger = logger;
        }

        public void NotifyCritical(Exception ex, HttpContext? context = null)
        {
            try
            {
                var requestInfo = string.Empty;
                try
                {
                    if (context != null)
                    {
                        requestInfo = $"Request: {context.Request.Method} {context.Request.Path}{context.Request.QueryString} | RemoteIP: {context.Connection.RemoteIpAddress}";
                    }
                }
                catch { /* no bloquear notificación por fallo al leer contexto */ }

                var message = $"Exception: {ex.GetType()}\nMessage: {ex.Message}\nStackTrace: {ex.StackTrace}\n{requestInfo}";

                // Intentar guardar en tabla SlackErrors si hay configuracion
                try
                {
                    var cfg = _db.ObtenerUltimaSlackConfig();
                    if (cfg != null)
                    {
                        _db.RegistrarErrorSlack(cfg.Id, "CriticalException", message);
                    }
                }
                catch (Exception dbEx)
                {
                    _logger.LogWarning(dbEx, "No se pudo registrar el error crítico en la BD");
                }

                // Enviar correo a admin si está configurado
                try
                {
                    var adminEmail = _configuration["CriticalError:AdminEmail"];
                    if (!string.IsNullOrWhiteSpace(adminEmail))
                    {
                        var subject = "[Kantoo] Error crítico detectado";
                        var body = $"<pre>{System.Net.WebUtility.HtmlEncode(message)}</pre>";
                        _emailService.EnviarCorreo(adminEmail, subject, body);
                        _logger.LogInformation("Notificación por correo enviada a {Email}", adminEmail);
                    }
                }
                catch (Exception mailEx)
                {
                    _logger.LogWarning(mailEx, "No se pudo enviar correo de notificación crítica");
                }

                // Log adicional
                _logger.LogError(ex, "CriticalErrorNotifiesr captured exception");
            }
            catch (Exception notifyEx)
            {
                // No permitir que la notificación origine nuevas excepciones
                try { _logger.LogWarning(notifyEx, "Fallo interno al notificar error crítico"); } catch { }
            }
        }
    }
}
