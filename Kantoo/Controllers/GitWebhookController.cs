using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Kantoo.BaseDatos;
using System.Text.RegularExpressions;

namespace Kantoo.Controllers
{
    [ApiController]
    [Route("api/integrations/git")]
    public class GitWebhookController : ControllerBase
    {
        private readonly AccesoBaseDatos _db = new AccesoBaseDatos();

        // POST api/integrations/git/push
        [HttpPost("push")]
        public IActionResult Push([FromBody] JsonElement payload)
        {
            try
            {
                // Intentar extraer commits (compatible con GitHub/GitLab generic payload)
                if (payload.ValueKind != JsonValueKind.Object)
                    return BadRequest();

                // Extraer lista de commits si existe
                if (!payload.TryGetProperty("commits", out var commits))
                {
                    // GitHub/GitLab pueden enviar "commits" en root, si no existe, intentar array "push" etc.
                    return Ok(new { success = false, message = "No commits found in payload" });
                }

                // Buscar patrones de referencia a tareas en mensajes de commit
                var regex = new Regex(@"(#(?<id>\d+))|(?<key>TAREA-|TASK-)(?<id2>\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

                foreach (var c in commits.EnumerateArray())
                {
                    string message = c.GetProperty("message").GetString() ?? string.Empty;
                    string idEncontrado = null;

                    var m = regex.Match(message);
                    if (m.Success)
                    {
                        if (m.Groups["id"].Success)
                            idEncontrado = m.Groups["id"].Value;
                        else if (m.Groups["id2"].Success)
                            idEncontrado = m.Groups["id2"].Value;
                    }

                    if (!string.IsNullOrEmpty(idEncontrado) && int.TryParse(idEncontrado, out int tareaId))
                    {
                        string commitHash = c.GetProperty("id").GetString() ?? (c.GetProperty("sha").GetString() ?? string.Empty);
                        string url = c.TryGetProperty("url", out var urlProp) ? urlProp.GetString() ?? string.Empty : string.Empty;
                        string author = string.Empty;
                        if (c.TryGetProperty("author", out var authorProp))
                        {
                            if (authorProp.ValueKind == JsonValueKind.Object && authorProp.TryGetProperty("name", out var nameProp))
                                author = nameProp.GetString() ?? string.Empty;
                            else if (authorProp.ValueKind == JsonValueKind.String)
                                author = authorProp.GetString() ?? string.Empty;
                        }

                        // Registrar en BD (no bloquear si falla)
                        _db.RegistrarCommitTarea(tareaId, commitHash, message, url, author);
                    }
                }

                return Ok(new { success = true });
            }
            catch (System.Exception ex)
            {
                // Log simple
                try { System.IO.File.AppendAllText("logs/git-webhook.log", $"[{System.DateTime.Now}] Error processing webhook: {ex.Message}\n{ex.StackTrace}\n"); } catch { }
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
