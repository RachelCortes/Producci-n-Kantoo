using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using System.Text;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System;

namespace Kantoo.Controllers
{
    public class ErrorController : Controller
    {
        private readonly AccesoBaseDatos _db;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ErrorController> _logger;

        public ErrorController(AccesoBaseDatos db, IWebHostEnvironment env, ILogger<ErrorController> logger)
        {
            _db = db;
            _env = env;
            _logger = logger;
        }

        // GET: /Error/Index
        public IActionResult Index(DateTime? startDate, DateTime? endDate)
        {
            try
            {
                var list = new List<ErrorModel>();

                // 1) Parse Serilog file logs (if present)
                var logsDir = Path.Combine(_env.ContentRootPath ?? Directory.GetCurrentDirectory(), "logs");
                if (Directory.Exists(logsDir))
                {
                    var files = Directory.GetFiles(logsDir, "*.log", SearchOption.TopDirectoryOnly).OrderByDescending(f => f);
                    foreach (var file in files)
                    {
                        try
                        {
                            using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                            using var reader = new StreamReader(fs, Encoding.UTF8);
                            string rawLine;
                            while ((rawLine = reader.ReadLine()) != null)
                            {
                                if (string.IsNullOrWhiteSpace(rawLine)) continue;

                                // Expected format: Timestamp|Level|SourceContext|Message
                                var parts = rawLine.Split(new[] { '|' }, 4);
                                DateTime fecha = DateTime.MinValue;
                                string nivel = string.Empty;
                                string origen = string.Empty;
                                string mensaje = string.Empty;
                                string detalle = string.Empty;

                                if (parts.Length >= 4)
                                {
                                    DateTime.TryParse(parts[0].Trim(), out fecha);
                                    nivel = parts[1].Trim();
                                    origen = parts[2].Trim();
                                    var rest = parts[3].Trim();
                                    mensaje = rest;
                                }
                                else
                                {
                                    mensaje = rawLine.Trim();
                                }

                                // Apply optional date filters
                                if (startDate.HasValue && fecha != DateTime.MinValue && fecha < startDate.Value.Date) continue;
                                if (endDate.HasValue && fecha != DateTime.MinValue && fecha > endDate.Value.Date.AddDays(1).AddTicks(-1)) continue;

                                list.Add(new ErrorModel
                                {
                                    Id = list.Count + 1,
                                    Fecha = fecha == DateTime.MinValue ? DateTime.Now : fecha,
                                    Nivel = nivel,
                                    Mensaje = mensaje,
                                    Detalle = detalle,
                                    Usuario = string.Empty,
                                    Origen = origen
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "No se pudo leer fichero de logs {File}", file);
                        }
                    }
                }

                // 2) Append Slack errors from DB
                try
                {
                    var slack = _db.ObtenerErroresSlack();
                    foreach (var e in slack)
                    {
                        if (startDate.HasValue && e.CreatedAt < startDate.Value.Date) continue;
                        if (endDate.HasValue && e.CreatedAt > endDate.Value.Date.AddDays(1).AddTicks(-1)) continue;

                        list.Add(new ErrorModel
                        {
                            Id = list.Count + 1,
                            Fecha = e.CreatedAt,
                            Nivel = "ERR",
                            Mensaje = e.Mensaje,
                            Detalle = e.Detalle,
                            Usuario = string.Empty,
                            Origen = "SlackErrors"
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "No se pudieron obtener errores desde la base de datos");
                }

                // Order by Fecha desc
                var ordered = list.OrderByDescending(x => x.Fecha).ToList();
                return View(ordered);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al construir la lista de errores");
                return StatusCode(500, "Error interno al obtener errores: " + ex.Message);
            }
        }
    }
}
