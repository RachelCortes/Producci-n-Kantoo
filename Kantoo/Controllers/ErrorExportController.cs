using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text;

namespace Kantoo.Controllers
{
    public class ErrorExportController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<ErrorExportController> _logger;

        public ErrorExportController(IConfiguration configuration, ILogger<ErrorExportController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        // GET: /ErrorExport/ExportCsv?dateFrom=2025-11-01&dateTo=2025-11-05
        [HttpGet]
        public IActionResult ExportCsv([FromQuery] string? dateFrom, [FromQuery] string? dateTo)
        {
            var (dir, searchPattern) = ResolveLogDirectoryAndPattern();

            if (!Directory.Exists(dir))
                return NotFound(new { message = $"Directorio de logs no encontrado: {dir}" });

            var files = FilterFilesByDateRange(dir, searchPattern, dateFrom, dateTo);

            if (!files.Any())
                return NotFound(new { message = "No se encontraron archivos de log para el rango seleccionado." });

            var sb = new StringBuilder();
            sb.AppendLine("Archivo;Linea");

            foreach (var file in files.OrderBy(f => f))
            {
                var anyLine = false;
                foreach (var line in ReadAllLinesShared(file, Encoding.UTF8))
                {
                    anyLine = true;
                    var safe = line.Replace("\"", "\"\"");
                    sb.AppendLine($"\"{Path.GetFileName(file)}\";\"{safe}\"");
                }

                if (!anyLine)
                {
                    _logger.LogWarning("No se pudieron leer líneas del fichero {File}", file);
                    // opcional: añadir una línea indicativa en el CSV
                    // sb.AppendLine($"\"{Path.GetFileName(file)}\";\"<archivo inaccesible>\"");
                }
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            string fileName = $"errores_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        // GET: /ErrorExport/DownloadPlain?dateFrom=2025-11-01&dateTo=2025-11-05
        [HttpGet]
        public IActionResult DownloadPlain([FromQuery] string? dateFrom, [FromQuery] string? dateTo)
        {
            var (dir, searchPattern) = ResolveLogDirectoryAndPattern();

            if (!Directory.Exists(dir))
                return NotFound(new { message = $"Directorio de logs no encontrado: {dir}" });

            var files = FilterFilesByDateRange(dir, searchPattern, dateFrom, dateTo);

            if (!files.Any())
                return NotFound(new { message = "No se encontraron archivos de log para el rango seleccionado." });

            using var ms = new MemoryStream();
            foreach (var file in files.OrderBy(f => f))
            {
                var bytes = ReadAllBytesShared(file);
                if (bytes.Length == 0)
                {
                    _logger.LogWarning("Fichero {File} inaccesible al intentar descargar en bruto.", file);
                    continue;
                }

                ms.Write(bytes, 0, bytes.Length);
                var sep = Encoding.UTF8.GetBytes(Environment.NewLine + "----" + Path.GetFileName(file) + "----" + Environment.NewLine);
                ms.Write(sep, 0, sep.Length);
            }

            var resultBytes = ms.ToArray();
            string fileName = $"errores_{DateTime.Now:yyyyMMdd_HHmmss}.log";
            return File(resultBytes, "text/plain; charset=utf-8", fileName);
        }

        // Helpers
        private (string dir, string searchPattern) ResolveLogDirectoryAndPattern()
        {
            string logTemplate = _configuration["ErrorLogging:LogFilePath"] ?? "Logs/AppLogs/errors-.log";
            var dirPart = Path.GetDirectoryName(logTemplate) ?? "Logs/AppLogs";
            var baseName = Path.GetFileName(logTemplate) ?? "errors-.log";

            string physicalDir = Path.IsPathRooted(dirPart) ? dirPart : Path.Combine(Directory.GetCurrentDirectory(), dirPart);
            // Construir patrón de búsqueda: si plantilla es "errors-.log" => "errors-*.log"
            var searchPattern = Path.GetFileNameWithoutExtension(baseName) + "*.log";
            return (physicalDir, searchPattern);
        }

        private string[] FilterFilesByDateRange(string dir, string searchPattern, string? dateFromStr, string? dateToStr)
        {
            DateTime? dateFrom = TryParseDate(dateFromStr);
            DateTime? dateTo = TryParseDate(dateToStr);

            var allFiles = Directory.GetFiles(dir, searchPattern, SearchOption.TopDirectoryOnly);

            var matchingFiles = allFiles.Where(f =>
            {
                // Intentar extraer la parte de fecha después del último '-' en el nombre sin extensión
                var name = Path.GetFileNameWithoutExtension(f);
                var lastDash = name.LastIndexOf('-');
                if (lastDash >= 0 && lastDash + 1 < name.Length)
                {
                    var datePart = name.Substring(lastDash + 1);
                    if (DateTime.TryParseExact(datePart, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fileDate))
                    {
                        if (dateFrom.HasValue && fileDate < dateFrom.Value.Date) return false;
                        if (dateTo.HasValue && fileDate > dateTo.Value.Date) return false;
                        return true;
                    }
                }
                // Si no pudo parsear fecha en nombre, incluir solo si no se aplicó rango (fallback)
                return !dateFrom.HasValue && !dateTo.HasValue;
            }).ToArray();

            return matchingFiles;
        }

        private DateTime? TryParseDate(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt))
                return dt.Date;
            return null;
        }

        // Lectura tolerante con FileShare
        private IEnumerable<string> ReadAllLinesShared(string path, Encoding encoding)
        {
            FileStream? fs = null;
            StreamReader? sr = null;
            try
            {
                fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                sr = new StreamReader(fs, encoding);
            }
            catch (IOException ex)
            {
                _logger.LogDebug(ex, "IOException al leer líneas de {File} con FileShare.ReadWrite", path);
                yield break;
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Acceso denegado a {File}", path);
                yield break;
            }

            string? line;
            while ((line = sr!.ReadLine()) != null)
                yield return line;

            sr.Dispose();
            fs.Dispose();
        }

        private byte[] ReadAllBytesShared(string path)
        {
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var ms = new MemoryStream();
                fs.CopyTo(ms);
                return ms.ToArray();
            }
            catch (IOException ex)
            {
                _logger.LogDebug(ex, "IOException al leer bytes de {File} con FileShare.ReadWrite", path);
                // fallback: intentar copiar a temporal y leer desde ahí
                try
                {
                    var temp = Path.GetTempFileName();
                    //File.Copy(path, temp, overwrite: true);
                    var data = System.IO.File.ReadAllBytes(temp);
                    //File.Delete(temp);
                    return data;
                }
                catch (Exception inner)
                {
                    _logger.LogWarning(inner, "Fallback fallido al copiar {File} a temporal", path);
                    return Array.Empty<byte>();
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(ex, "Acceso denegado a {File}", path);
                return Array.Empty<byte>();
            }
        }
    }
}