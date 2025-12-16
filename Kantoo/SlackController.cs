using Kantoo.Models;
using Kantoo.Services;
using Microsoft.AspNetCore.Mvc;

namespace Kantoo.Controllers
{
    [Route("slack")]
    public class SlackController : Controller
    {
        private readonly SlackService _slackService;
        private readonly Kantoo.BaseDatos.AccesoBaseDatos _db;

        public SlackController(SlackService slackService, Kantoo.BaseDatos.AccesoBaseDatos db)
        {
            _slackService = slackService;
            _db = db;
        }

        [HttpPost("connect")]
        public IActionResult Connect([FromBody] SlackConfig cfg)
        {
            try
            {
                _slackService.ValidateAndSave(cfg);
                return Ok(new { success = true, message = "Configuración guardada y validada" });
            }
            catch (System.InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error guardando configuración" });
            }
        }

        [HttpPost("test")]
        public IActionResult Test([FromBody] SlackConfig cfg)
        {
            var ok = _slackService.TestConnection(cfg);
            if (ok) return Ok(new { success = true, message = "Conexión válida" });
            return BadRequest(new { success = false, message = "Conexión inválida" });
        }

        [HttpGet("manifest")]
        public IActionResult Manifest()
        {
            // Return the Slack app manifest provided by the user
            var manifest = new
            {
                display_information = new { name = "Demo App" },
                settings = new
                {
                    org_deploy_enabled = false,
                    socket_mode_enabled = false,
                    is_hosted = false,
                    token_rotation_enabled = false
                }
            };

            return Ok(manifest);
        }
    }
}