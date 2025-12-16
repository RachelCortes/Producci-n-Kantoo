using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Kantoo.Services
{
    public class SlackService
    {
        private readonly AccesoBaseDatos _db;
        private readonly ILogger<SlackService> _logger;
        private readonly HttpClient _http;

        public SlackService(AccesoBaseDatos db, ILogger<SlackService> logger, IHttpClientFactory httpFactory)
        {
            _db = db;
            _logger = logger;
            _http = httpFactory.CreateClient("slack");
            _http.Timeout = TimeSpan.FromSeconds(10);
        }

        public bool TestConnection(SlackConfig cfg)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(cfg.WebhookUrl))
                {
                    var payload = new { text = "Prueba de conexión desde Kantoo" };
                    var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                    var resp = _http.PostAsync(cfg.WebhookUrl, content).GetAwaiter().GetResult();
                    var body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    _logger.LogInformation("Slack webhook test status: {Status} body={Body}", resp.StatusCode, body);
                    return resp.IsSuccessStatusCode;
                }
                else if (!string.IsNullOrWhiteSpace(cfg.BotToken))
                {
                    var url = "https://slack.com/api/auth.test";
                    _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cfg.BotToken);
                    var resp = _http.PostAsync(url, null).GetAwaiter().GetResult();
                    var body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    _logger.LogInformation("Slack auth.test status: {Status} body={Body}", resp.StatusCode, body);
                    if (!resp.IsSuccessStatusCode) return false;
                    using var doc = JsonDocument.Parse(body);
                    return doc.RootElement.TryGetProperty("ok", out var ok) && ok.GetBoolean();
                }
                else
                {
                    _logger.LogWarning("No webhook ni bot token proporcionado para TestConnection");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error probando conexión a Slack");
                return false;
            }
        }

        public void ValidateAndSave(SlackConfig cfg)
        {
            if (!TestConnection(cfg))
                throw new InvalidOperationException("No se pudo validar la conexión con Slack");

            cfg.CreatedAt = DateTime.Now;
            _db.GuardarSlackConfig(cfg);
        }

        public void SendTaskNotification(TaskModel task)
        {
            var cfg = _db.ObtenerUltimaSlackConfig();
            if (cfg == null)
            {
                _logger.LogWarning("No hay configuración de Slack, se omite notificación");
                return;
            }

            try
            {
                var message = BuildMessage(task);

                if (!string.IsNullOrWhiteSpace(cfg.WebhookUrl))
                {
                    var payload = new { text = message, channel = cfg.Channel };
                    var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                    var resp = _http.PostAsync(cfg.WebhookUrl, content).GetAwaiter().GetResult();
                    if (!resp.IsSuccessStatusCode)
                    {
                        var detalle = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                        _logger.LogError("Error enviando webhook a Slack: {Status} {Detalle}", resp.StatusCode, detalle);
                        _db.RegistrarErrorSlack(cfg.Id, "WebhookSendFailed", detalle);
                    }
                    else
                    {
                        _logger.LogInformation("Notificación enviada a Slack via webhook para tarea {TareaID}", task.TareaID);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(cfg.BotToken))
                {
                    var url = "https://slack.com/api/chat.postMessage";
                    var body = new { channel = cfg.Channel, text = message, mrkdwn = true };
                    var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                    _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cfg.BotToken);
                    var resp = _http.PostAsync(url, content).GetAwaiter().GetResult();
                    var respBody = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    if (!resp.IsSuccessStatusCode)
                    {
                        _logger.LogError("Error enviando chat.postMessage a Slack: {Status} {Body}", resp.StatusCode, respBody);
                        _db.RegistrarErrorSlack(cfg.Id, "ChatPostMessageFailed", respBody);
                    }
                    else
                    {
                        using var doc = JsonDocument.Parse(respBody);
                        if (doc.RootElement.TryGetProperty("ok", out var ok) && ok.GetBoolean())
                        {
                            _logger.LogInformation("Notificación enviada a Slack via API para tarea {TareaID}", task.TareaID);
                        }
                        else
                        {
                            _logger.LogError("Slack API responded with error: {Body}", respBody);
                            _db.RegistrarErrorSlack(cfg.Id, "ChatPostMessageError", respBody);
                        }
                    }
                }
                else
                {
                    _logger.LogWarning("No hay credenciales de Slack configuradas");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Excepción enviando notificación a Slack para tarea {TareaID}", task.TareaID);
                if (cfg != null)
                    _db.RegistrarErrorSlack(cfg.Id, "Exception", ex.Message + " | " + ex.StackTrace);
            }
        }

        private string BuildMessage(TaskModel task)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("?? Nueva tarea asignada:");
            sb.AppendLine($"- Proyecto: {task.NombreProyecto}");
            sb.AppendLine($"- Tarea: {task.NombreTarea}");
            sb.AppendLine($"- Asignado a: {task.Responsable}");
            sb.AppendLine($"- Estado: {task.Estado}");
            sb.AppendLine($"- Fecha límite: {(task.FechaLimite.HasValue ? task.FechaLimite.Value.ToString("yyyy-MM-dd") : "N/A")}");
            // Intentar crear enlace (ajustar URL base según la aplicación)
            var baseUrl = "https://miapp.local"; // TODO: mover a configuración
            sb.AppendLine();
            sb.AppendLine($"<{baseUrl}/Task/Details/{task.TareaID}|Ver detalle de la tarea>");
            return sb.ToString();
        }
    }
}