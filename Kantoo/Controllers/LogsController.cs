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
using System.Threading.Tasks;

namespace Kantoo.Controllers
{
    public class LogsController : Controller
    {
        private readonly AccesoBaseDatos _db;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<LogsController> _logger;

        public LogsController(AccesoBaseDatos db, IWebHostEnvironment env, ILogger<LogsController> logger)
        {
            _db = db;
            _env = env;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var lista = _db.ObtenerErroresSlack();
            return View(lista);
        }

        // Stream CSV directly to the response to avoid buffering large content in memory
        [HttpGet]
        public async Task<IActionResult> ExportarErrores(DateTime? startDate, DateTime? endDate)
        {
            try
            {
                // Normalize dates
                if (startDate.HasValue)
                    startDate = startDate.Value.Date;
                if (endDate.HasValue)
                    endDate = endDate.Value.Date.AddDays(1).AddTicks(-1);

                Response.ContentType = "text/csv";
                var fileName = "application-logs.csv";
                Response.Headers["Content-Disposition"] = $"attachment; filename=\"{fileName}\"";

                await using var writer = new StreamWriter(Response.Body, Encoding.UTF8, 1024, leaveOpen: true);

                // Write header
                await writer.WriteLineAsync("Source,Timestamp,Level,SourceContext,Message");

                // 1) Stream Serilog files
                var logsDir = Path.Combine(_env.ContentRootPath, "logs");
                if (Directory.Exists(logsDir))
                {
                    var files = Directory.GetFiles(logsDir, "*.log", SearchOption.TopDirectoryOnly).OrderBy(f => f);
                    foreach (var file in files)
                    {
                        try
                        {
                            using var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                            using var reader = new StreamReader(fs, Encoding.UTF8);

                            string rawLine;
                            while ((rawLine = await reader.ReadLineAsync()) != null)
                            {
                                if (string.IsNullOrWhiteSpace(rawLine)) continue;

                                string timestamp = string.Empty;
                                string level = string.Empty;
                                string sourceContext = string.Empty;
                                string message = string.Empty;

                                var parts = rawLine.Split(new[] { '|' }, 4);
                                if (parts.Length >= 4)
                                {
                                    timestamp = parts[0].Trim();
                                    level = parts[1].Trim();
                                    sourceContext = parts[2].Trim();
                                    message = parts[3].Trim();
                                }
                                else
                                {
                                    message = rawLine.Trim();
                                }

                                DateTime parsedTimestamp;
                                bool hasTimestamp = DateTime.TryParse(timestamp, out parsedTimestamp);
                                if (hasTimestamp)
                                {
                                    if (startDate.HasValue && parsedTimestamp < startDate.Value) continue;
                                    if (endDate.HasValue && parsedTimestamp > endDate.Value) continue;
                                }

                                string Escape(string s) => "\"" + (s ?? string.Empty).Replace("\"", "\"\"") + "\"";

                                var line = $"File,{Escape(hasTimestamp ? parsedTimestamp.ToString("yyyy-MM-dd HH:mm:ss") : string.Empty)},{Escape(level)},{Escape(sourceContext)},{Escape(message)}";
                                await writer.WriteLineAsync(line);
                            }
                        }
                        catch (Exception fileEx)
                        {
                            _logger.LogWarning(fileEx, "Unable to read log file {File}", file);
                            // continue to next file
                        }

                        // flush periodically to send data to client progressively
                        await writer.FlushAsync();
                    }
                }

                // 2) Stream SlackErrors from DB
                var slackErrors = _db.ObtenerErroresSlack();
                if (startDate.HasValue || endDate.HasValue)
                {
                    slackErrors = slackErrors.Where(e =>
                        (!startDate.HasValue || e.CreatedAt >= startDate.Value) &&
                        (!endDate.HasValue || e.CreatedAt <= endDate.Value)).ToList();
                }

                foreach (var e in slackErrors)
                {
                    string Escape(string s) => "\"" + (s ?? string.Empty).Replace("\"", "\"\"") + "\"";
                    var msg = (e.Mensaje ?? string.Empty);
                    var det = (e.Detalle ?? string.Empty);
                    var combined = msg + " -- " + det;
                    var line = $"DB,{Escape(e.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"))},{Escape("ERR")},{Escape("SlackErrors")},{Escape(combined)}";
                    await writer.WriteLineAsync(line);
                    await writer.FlushAsync();
                }

                // ensure final flush
                await writer.FlushAsync();

                // Important: do not close Response.Body here; leave to framework
                return new EmptyResult();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting logs CSV");
                return StatusCode(500, "Error exportando errores: " + ex.Message);
            }
        }
    }
}
