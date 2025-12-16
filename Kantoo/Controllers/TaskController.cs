using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.Data.SqlClient;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using Kantoo.Services;
using Microsoft.AspNetCore.StaticFiles;


namespace Kantoo.Controllers
{


    public class TaskController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly SlackService _slackService;

        public TaskController(IWebHostEnvironment env, SlackService slackService)
        {
            _env = env;
            _slackService = slackService;
        }

        [HttpGet]
        public IActionResult DescargarAdjunto(int comentarioId, string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return BadRequest();

            var safeName = Path.GetFileName(fileName);
            var uploadsFolder = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "comments", comentarioId.ToString());
            var filePath = Path.Combine(uploadsFolder, safeName);

            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var provider = new FileExtensionContentTypeProvider();
            if (!provider.TryGetContentType(filePath, out var contentType))
            {
                contentType = "application/octet-stream";
            }

            // Return file with content-disposition attachment to force download
            return PhysicalFile(filePath, contentType, safeName);
        }

        [HttpPost]
        public IActionResult FiltrarTareas([FromBody] Kantoo.Models.TaskFilterModel filtro)
        {
            try
            {
                var db = new AccesoBaseDatos();
                var lista = db.FiltrarTareas(filtro ?? new TaskFilterModel());
                return Json(new { success = true, items = lista });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public IActionResult Index()
        {
            TaskModel tareaModel = new TaskModel();
            tareaModel.listaTareas = new AccesoBaseDatos().ConsultarTareas() ?? new List<TaskModel>();
            tareaModel.listaProyectos = new AccesoBaseDatos().ObtenerListaProyectos() ?? new List<ProjectModel>();
            tareaModel.listaUsuarios = new AccesoBaseDatos().ObtenerListaUsuarios() ?? new List<UserModel>();

            var tareasPorVencer = tareaModel.listaTareas
                   .Where(t => t.FechaLimite.HasValue
                            && t.FechaLimite >= DateTime.Now
                            && t.FechaLimite <= DateTime.Now.AddDays(1))
                   .ToList();

            ViewBag.TareasPorVencer = tareasPorVencer;

            // ✅ DEPURACIÓN: Verificar si hay datos
            System.Diagnostics.Debug.WriteLine($"Tareas cargadas: {tareaModel.listaTareas.Count}");
            System.Diagnostics.Debug.WriteLine($"Proyectos cargados: {tareaModel.listaProyectos.Count}");
            System.Diagnostics.Debug.WriteLine($"Usuarios cargados: {tareaModel.listaUsuarios.Count}");

            tareaModel.listaTareas = new AccesoBaseDatos().ConsultarTareas();
            tareaModel.listaProyectos = new AccesoBaseDatos().ObtenerListaProyectos();
            tareaModel.listaUsuarios = new AccesoBaseDatos().ObtenerListaUsuarios();
            return View(tareaModel);
        }

        [HttpPost]
        public IActionResult Crear([FromBody] TaskModel tarea)
        {
            int resultado = new AccesoBaseDatos().CrearTarea(tarea);
            if (resultado > 0)
            {
                // Enviar notificación a Slack
                try { _slackService.SendTaskNotification(tarea); } catch { /* registrar internamente en SlackService */ }

                TempData["Success"] = "Tarea creada correctamente";
                return Json(new { success = true, message = "Tarea creada correctamente" });
            }
            else if (resultado == -2)
            {
                TempData["Warning"] = "Advertencia: Se detectó tarea duplicada en el proyecto, se sugiere cambiar el nombre";
                return Json(new { success = false, message = "Advertencia: Se detectó tarea duplicada en el proyecto, se sugiere cambiar el nombre" });
            }
            else
            {
                TempData["Error"] = "No se pudo crear la tarea";
                return Json(new { success = false, message = "No se pudo crear la tarea" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CrearComentario([FromForm] DTOCrearComentario comentario, List<IFormFile> files)
        {
            // 1) Crear el comentario en BD (usa el método existente que retorna id o filas afectadas)
            int resultado = new AccesoBaseDatos().CrearComentario(comentario);

            if (resultado <= 0)
            {
                TempData["Error"] = "No se pudo crear el comentario";
                return Json(new { success = false, message = "No se pudo crear el comentario" });
            }

            int comentarioId = resultado; // asumiendo que CrearComentario devuelve el nuevo ID

            // 2) Guardar archivos (si existen)
            var savedUrls = new List<string>();
            if (files != null && files.Count > 0)
            {
                try
                {
                    // Carpeta relativa dentro de wwwroot
                    var uploadsFolder = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "comments", comentarioId.ToString());
                    Directory.CreateDirectory(uploadsFolder);

                    foreach (var file in files)
                    {
                        if (file == null || file.Length == 0) continue;
                        // Nombre seguro: prefijar con timestamp para evitar colisiones
                        var safeFileName = $"{DateTime.UtcNow.Ticks}_{Path.GetFileName(file.FileName)}";
                        var filePath = Path.Combine(uploadsFolder, safeFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await file.CopyToAsync(stream);
                        }

                        // URL relativa que puede usarse desde el cliente
                        var relativeUrl = $"/uploads/comments/{comentarioId}/{safeFileName}";
                        savedUrls.Add(relativeUrl);
                    }
                }
                catch (System.Exception ex)
                {
                    // Log; no fallar la creación del comentario si falla el adjunto
                    System.Diagnostics.Debug.WriteLine("Error guardando adjuntos: " + ex.Message);
                }
            }

            // Intentar notificar al responsable de la tarea (opcional)
            try
            {
                var db = new AccesoBaseDatos();
                var tarea = db.ConsultarTareas().FirstOrDefault(t => t.TareaID == comentario.TareaID);

                if (tarea != null && tarea.UsuarioID > 0)
                {
                    // Aquí podrías enviar notificación real; por ahora devolvemos mensaje adicional
                    // Ejemplo: enviar Slack/email
                }
            }
            catch
            {
                // No bloquear si falla la notificación
            }

            TempData["Success"] = "Comentario agregado correctamente.";
            return Json(new { success = true, message = "Comentario agregado correctamente.", comentarioId = comentarioId, attachments = savedUrls });
        }

        public ActionResult ConsultarComentarios([FromBody] DTOConsultarComentariosPorTareaID tareaIDModel)
        {
            ComentarioModel comentariosModel = new ComentarioModel();
            comentariosModel.listaComentarios = new AccesoBaseDatos().ConsultarComentarios(tareaIDModel.TareaID) ?? new List<ComentarioModel>();

            // Para cada comentario, buscar archivos en wwwroot/uploads/comments/{ComentarioID}/
            foreach (var c in comentariosModel.listaComentarios)
            {
                try
                {
                    var uploadsFolder = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "comments", c.ComentarioID.ToString());
                    if (Directory.Exists(uploadsFolder))
                    {
                        var files = Directory.GetFiles(uploadsFolder);
                        c.Adjuntos = files.Select(f =>
                        {
                            var name = Path.GetFileName(f);
                            return $"/uploads/comments/{c.ComentarioID}/{name}";
                        }).ToList();
                    }
                    else
                    {
                        c.Adjuntos = new List<string>();
                    }
                }
                catch (System.Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Error leyendo adjuntos: " + ex.Message);
                    c.Adjuntos = new List<string>();
                }
            }

            // Devolver con nombre claro y la lista con adjuntos ya cargada
            return Json(new { listaComentarios = comentariosModel.listaComentarios });
        }

        [HttpPost]
        public IActionResult EditarComentario([FromBody] DTOEditarComentario comentario)
        {
            int resultado = new AccesoBaseDatos().EditarComentario(comentario);

            if (resultado > 0)
                return Json(new { success = true, message = "Comentario editado correctamente." });
            else
                return Json(new { success = false, message = "No se encontró el comentario o ocurrió un error." });
        }

        [HttpPost]
        public IActionResult EliminarComentario([FromBody] dynamic payload)
        {
            try
            {
                int comentarioId = 0;
                if (payload == null) return Json(new { success = false, message = "Payload vacío" });
                try { comentarioId = (int)payload.ComentarioID; } catch { try { comentarioId = (int)payload.comentarioID; } catch { comentarioId = 0; } }
                if (comentarioId <= 0) return Json(new { success = false, message = "ID de comentario inválido" });

                var db = new AccesoBaseDatos();
                int rows = db.EliminarComentario(comentarioId);

                if (rows > 0) return Json(new { success = true, message = "Comentario eliminado." });
                else return Json(new { success = false, message = "No se pudo eliminar el comentario (no afectó filas)." });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }





        [HttpPost]
        public IActionResult Actualizar([FromBody] TaskModel tarea)
        {
            tarea.UsuarioModificador = 1; // Conseguir usuario logeado
            int resultado = new AccesoBaseDatos().ActualizarTarea(tarea);
            if (resultado > 0)
            {
                // Enviar notificación a Slack
                try { _slackService.SendTaskNotification(tarea); } catch { }

                TempData["Success"] = "Tarea actualizada correctamente";
                return Json(new { success = true, message = "Tarea actualizada correctamente" });
            }
            else if (resultado == -2)
            {
                TempData["Warning"] = "Advertencia: Se detectó tarea duplicada en el proyecto, se sugiere cambiar el nombre";
                return Json(new { success = false, message = "Advertencia: Se detectó tarea duplicada en el proyecto, se sugiere cambiar el nombre" });
            }
            else
            {
                TempData["Error"] = "No se pudo actualizar la tarea";
                return Json(new { success = false, message = "No se pudo actualizar la tarea" });
            }
        }

        public IActionResult ObtenerTareaPorId(int id)
        {
            var db = new AccesoBaseDatos();
            var tarea = db.ConsultarTareas().FirstOrDefault(t => t.TareaID == id);

            if (tarea == null)
                return Json(new { success = false, message = "Tarea no encontrada" });

            return Json(new
            {
                tareaID = tarea.TareaID,
                nombreTarea = tarea.NombreTarea,
                descripcion = tarea.Descripcion,
                estado = tarea.Estado,
                fechaLimite = tarea.FechaLimite,
                usuarioID = tarea.UsuarioID,
                proyectoID = tarea.ProyectoID
            });
        }


        [HttpPost]
        public IActionResult CrearEnProyecto(TaskModel tarea, int proyectoId)
        {
            // Asegurar que la tarea pertenezca al proyecto
            tarea.ProyectoID = proyectoId;

            int resultado = new AccesoBaseDatos().CrearTarea(tarea);
            if (resultado > 0)
            {
                try { _slackService.SendTaskNotification(tarea); } catch { }
                TempData["Mensaje"] = "Tarea creada correctamente.";
            }
            else if (resultado == -2)
            {
                TempData["Warning"] = "Advertencia: Se detectó tarea duplicada en el proyecto, se sugiere cambiar el nombre.";
            }
            else
            {
                TempData["Error"] = "No se pudo crear la tarea.";
            }

            return RedirectToAction("TareasProyecto", "Project", new { id = proyectoId });
        }

        [HttpPost]
        public IActionResult ActualizarEnProyecto(TaskModel tarea, int proyectoId)
        {
            tarea.UsuarioModificador = 1;
            tarea.ProyectoID = proyectoId;

            int resultado = new AccesoBaseDatos().ActualizarTarea(tarea);
            if (resultado > 0)
            {
                try { _slackService.SendTaskNotification(tarea); } catch { }
                TempData["Mensaje"] = "Tarea actualizada correctamente.";
            }
            else if (resultado == -2)
            {
                TempData["Warning"] = "Advertencia: Se detectó tarea duplicada en el proyecto, se sugiere cambiar el nombre.";
            }
            else
            {
                TempData["Error"] = "No se pudo actualizar la tarea.";
            }

            return RedirectToAction("TareasProyecto", "Project", new { id = proyectoId });
        }

        // ===========================
        // Predicciones de descripción
        // ===========================

        [HttpGet]
        public IActionResult ObtenerPredicciones(string q, int? proyectoId = null, int? usuarioId = null)
        {
            try
            {
                var bd = new AccesoBaseDatos();
                var lista = bd.ObtenerPredicciones(q ?? string.Empty, proyectoId, usuarioId, 10);
                return Json(new { success = true, items = lista });
            }
            catch (System.Exception ex)
            {
                // Opcional: registrar en logs
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public IActionResult RegistrarPrediccion([FromBody] PrediccionRegistroModel model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.Descripcion))
                return Json(new { success = false, message = "Datos inválidos" });

            try
            {
                var bd = new AccesoBaseDatos();
                bd.GuardarOActualizarPrediccion(model.Descripcion.Trim(), model.ProyectoID, model.UsuarioID);
                return Json(new { success = true });
            }
            catch (System.Exception ex)
            {
                // Opcional: registrar en logs
                return Json(new { success = false, message = ex.Message });
            }
        }

        private void EnviarRecordatorioVencimiento(TaskModel tarea, string correoResponsable)
        {
            try
            {
                string cuerpo = $@"
            <h3>🔔 Recordatorio: Tarea próximamente vencerá</h3>
            <p>Hola {tarea.Responsable},</p>
            <p>La siguiente tarea está próxima a su fecha límite:</p>
            <ul>
                <li><b>Proyecto:</b> {tarea.NombreProyecto}</li>
                <li><b>Tarea:</b> {tarea.NombreTarea}</li>
                <li><b>Descripción:</b> {tarea.Descripcion ?? "Sin descripción"}</li>
                <li><b>Fecha límite:</b> {tarea.FechaLimiteFormateada}</li>
                <li><b>Estado actual:</b> {tarea.Estado ?? "Sin estado"}</li>
            </ul>
            <p>Por favor, asegúrate de completarla a tiempo.</p>
            <p><a href='https://localhost:7190/Project/TareasProyecto/{tarea.ProyectoID}' style='color:#007bff;'>Ver tarea en Kantoo</a></p>
        ";

                var emailService = new EmailService();
                emailService.EnviarCorreo(
                    correoResponsable,
                    $"[Kantoo] Recordatorio: Tarea '{tarea.NombreTarea}' vence pronto",
                    cuerpo
                );
            }
            catch (Exception ex)
            {
                // Registrar el error (no mostrar al usuario en este caso)
                Console.WriteLine($"Error al enviar recordatorio para tarea {tarea.TareaID}: {ex.Message}");
            }
        }

        [HttpGet]
        public IActionResult ProbarRecordatorioVencimiento()
        {
            var acceso = new AccesoBaseDatos();

            // Obtener todas las tareas
            var tareas = acceso.ConsultarTareas();

            // Filtrar tareas que vencen en las próximas 24 horas
            var tareasProximas = tareas.Where(t =>
                t.FechaLimite.HasValue &&
                t.FechaLimite >= DateTime.Now &&
                t.FechaLimite <= DateTime.Now.AddDays(1)
            ).ToList();

            foreach (var tarea in tareasProximas)
            {
                // Obtener el usuario responsable
                var usuarios = acceso.ObtenerListaUsuarios();
                var responsable = usuarios.FirstOrDefault(u => u.UsuarioID == tarea.UsuarioID);

                if (responsable?.Correo != null)
                {
                    try
                    {
                        string cuerpo = $@"
                    <h3>🔔 PRUEBA: Tarea vence pronto</h3>
                    <p><b>Tarea:</b> {tarea.NombreTarea}</p>
                    <p><b>Fecha límite:</b> {tarea.FechaLimiteFormateada}</p>
                    <p><b>Responsable:</b> {responsable.NombreUsuario} ({responsable.Correo})</p>
                ";

                        var emailService = new EmailService();
                        emailService.EnviarCorreo(
                            responsable.Correo,
                            "[PRUEBA] Recordatorio de tarea próxima a vencer",
                            cuerpo
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error al enviar correo de prueba: {ex.Message}");
                        TempData["Error"] = "Error al enviar correo: " + ex.Message;
                        return View("Error");
                    }
                }
            }

            TempData["Mensaje"] = $"✅ Se enviaron {tareasProximas.Count} correos de prueba.";
            return RedirectToAction("Index"); // o a la vista de tareas
        }

        [HttpGet]
        public IActionResult EnviarRecordatoriosVencimiento()
        {
            var acceso = new AccesoBaseDatos();
            var todasLasTareas = acceso.ConsultarTareas(); // Obtiene todas las tareas

            // Filtrar tareas que vencen en las próximas 24 horas
            var tareasProximasAVencer = todasLasTareas
                .Where(t => t.FechaLimite.HasValue
                         && t.FechaLimite >= DateTime.Now
                         && t.FechaLimite <= DateTime.Now.AddDays(1))
                .ToList();

            foreach (var tarea in tareasProximasAVencer)
            {
                // Obtener el correo del responsable
                var usuarioResponsable = acceso.ObtenerListaUsuarios()
                    .FirstOrDefault(u => u.UsuarioID == tarea.UsuarioID);

                if (usuarioResponsable != null && !string.IsNullOrWhiteSpace(usuarioResponsable.Correo))
                {
                    EnviarRecordatorioVencimiento(tarea, usuarioResponsable.Correo);
                }
            }

            TempData["Mensaje"] = $"Se enviaron {tareasProximasAVencer.Count} recordatorios de vencimiento.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult ResumenSemanal()
        {
            var db = new AccesoBaseDatos();
            var todasLasTareas = db.ConsultarTareas();
            var usuarioLogueadoId = 1;
            usuarioLogueadoId = 1; // ⚠️ Quitar esta línea en prod

            // 1. Filtrar tareas que me pertenecen, están completadas y tienen ambas fechas
            var tareasCompletadasDelUsuario = todasLasTareas
                .Where(t => t.UsuarioID == usuarioLogueadoId
                         && t.Estado == "Completada"
                         && t.FechaCreacion.HasValue
                         && t.FechaLimite.HasValue)
                .ToList();

            // 2. Calcular la duración de cada tarea (en días)
            var tareasConDuracion = tareasCompletadasDelUsuario
                .Select(t => new
                {
                    Tarea = t,
                    DuracionDias = (t.FechaLimite.Value - t.FechaCreacion.Value).TotalDays
                })
                .ToList();

            // 3. Filtrar solo las tareas de la última semana
            var fechaInicioSemana = DateTime.Today.AddDays(-7);
            var tareasDeEstaSemana = tareasConDuracion
                .Where(t => t.Tarea.FechaLimite.Value >= fechaInicioSemana)
                .ToList();

            // 4. Calcular totales
            var totalTareas = tareasDeEstaSemana.Count;
            var totalHoras = tareasDeEstaSemana.Sum(t => t.DuracionDias * 6);

            var resumen = new WeeklySummaryModel
{
    TotalTareasCompletadas = totalTareas,
    TotalHorasTrabajadas = Math.Round(totalHoras, 2),
    TareasCompletadas = tareasDeEstaSemana.Select(t => t.Tarea).ToList()
};

            return View(resumen);
        }
        [HttpGet]
        public IActionResult ObtenerResumenSemanal()
        {
            var db = new AccesoBaseDatos();
            var todasLasTareas = db.ConsultarTareas();

            var usuarioLogueadoId = HttpContext.Session.GetInt32("UsuarioID") ?? 1;

            // Filtrar tareas completadas del usuario en los últimos 7 días
            var fechaInicioSemana = DateTime.Today.AddDays(-7);
            var tareasCompletadas = todasLasTareas
                .Where(t => t.UsuarioID == usuarioLogueadoId
                         && t.Estado == "Completada"
                         && t.FechaCreacion.HasValue
                         && t.FechaLimite.HasValue
                         && t.FechaLimite.Value >= fechaInicioSemana)
                .ToList();

            // Calcular totales
            var totalTareas = tareasCompletadas.Count;
            var totalHoras = tareasCompletadas
                .Sum(t => (t.FechaLimite.Value - t.FechaCreacion.Value).TotalDays * 8);

            return Json(new
            {
                totalTareasCompletadas = totalTareas,
                totalHorasTrabajadas = Math.Round(totalHoras, 2),
                tareas = tareasCompletadas.Select(t => new
                {
                    nombreTarea = t.NombreTarea,
                    nombreProyecto = t.NombreProyecto,
                    fechaInicio = t.FechaCreacionFormateada,
                    fechaLimite = t.FechaLimiteFormateada,
                    duracionDias = Math.Round((t.FechaLimite.Value - t.FechaCreacion.Value).TotalDays, 1)
                }).ToList()
            });
        }

        [HttpGet]
        public IActionResult ObtenerMetricasUsuarios()
        {
            var db = new AccesoBaseDatos();
            var tareas = db.ConsultarTareas();
            var usuarios = db.ObtenerListaUsuarios();

            // Rango de últimos 7 días (incluye hoy)
            var inicioSemana = DateTime.Today.AddDays(-6);
            var labels = Enumerable.Range(0, 7)
                .Select(i => inicioSemana.AddDays(i).ToString("ddd", new System.Globalization.CultureInfo("es-ES")))
                .ToList();

            var usuariosMetrics = usuarios.Select(u =>
            {
                var tareasUsuario = tareas.Where(t => t.UsuarioID == u.UsuarioID).ToList();
                var completadas = tareasUsuario.Count(t => string.Equals(t.Estado, "Completada", StringComparison.OrdinalIgnoreCase));

                var weeklyCounts = Enumerable.Range(0, 7)
                    .Select(i =>
                    {
                        var dia = inicioSemana.AddDays(i).Date;
                        return tareasUsuario.Count(t => t.FechaCreacion.HasValue && t.FechaCreacion.Value.Date == dia);
                    })
                    .ToList();

                return new
                {
                    usuarioID = u.UsuarioID,
                    nombre = u.NombreUsuario,
                    completadas,
                    weeklyCounts
                };
            }).ToList();

            return Json(new { success = true, labels, usuarios = usuariosMetrics });
        }

        /// <summary>
        /// Obtiene sugerencias de tareas basadas en el historial del usuario y proyecto
        /// </summary>
        public List<TaskModel> ObtenerSugerenciasTareas(int? usuarioID = null, int? proyectoID = null, string terminoBusqueda = "", int limite = 5)
        {
            // Reutilizar el connectionString y la lógica de acceso a BD definida en AccesoBaseDatos
            var acceso = new AccesoBaseDatos();
            return acceso.ObtenerSugerenciasTareas(usuarioID, proyectoID, terminoBusqueda, limite);
        }

        /// <summary>
        /// Obtiene plantillas de tareas frecuentes del usuario (completadas con éxito)
        /// </summary>
        public List<TaskModel> ObtenerPlantillasTareasFrequentes(int usuarioID, int limite = 10)
        {
            var plantillas = new List<TaskModel>();
            var acceso = new AccesoBaseDatos();
            var todasLasTareas = acceso.ConsultarTareas();

            // Filtrar tareas completadas del usuario
            var tareasCompletadas = todasLasTareas
                .Where(t => t.UsuarioID == usuarioID && t.Estado == "Completada")
                .ToList();

            // Agrupar por similitud de nombre (palabras clave comunes)
            var gruposTareas = new Dictionary<string, List<TaskModel>>();

            foreach (var tarea in tareasCompletadas)
            {
                var palabrasClave = ExtraerPalabrasClave(tarea.NombreTarea);
                
                foreach (var palabra in palabrasClave)
                {
                    if (!gruposTareas.ContainsKey(palabra))
                    {
                        gruposTareas[palabra] = new List<TaskModel>();
                    }
                    gruposTareas[palabra].Add(tarea);
                }
            }

            // Ordenar grupos por frecuencia y tomar las más comunes
            var tareasFrequentes = gruposTareas
                .Where(g => g.Value.Count > 1) // Solo tareas que se repiten
                .OrderByDescending(g => g.Value.Count)
                .Take(limite)
                .SelectMany(g => g.Value.Take(1)) // Tomar un ejemplo de cada grupo
                .Distinct()
                .ToList();

            return tareasFrequentes;
        }

        /// <summary>
        /// Extrae palabras clave relevantes de un texto
        /// </summary>
        private List<string> ExtraerPalabrasClave(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return new List<string>();

            var textoNormalizado = NormalizarTexto(texto);
            var palabras = textoNormalizado.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            // Filtrar palabras muy cortas o comunes
            var palabrasIrrelevantes = new HashSet<string> { "el", "la", "los", "las", "de", "del", "en", "con", "para", "por", "un", "una" };
            
            return palabras
                .Where(p => p.Length > 3 && !palabrasIrrelevantes.Contains(p))
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// Normaliza un texto eliminando tildes, convirtiendo a minúsculas y quitando caracteres especiales.
        /// </summary>
        private string NormalizarTexto(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

            var textoSinTildes = texto.Normalize(System.Text.NormalizationForm.FormD);
            var chars = textoSinTildes.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray();
            var limpio = new string(chars);

            // Convertir a minúsculas y eliminar caracteres no alfabéticos
            limpio = new string(limpio.Where(c => char.IsLetter(c) || char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();

            return limpio;
        }

        /// <summary>
        /// Calcula el score de similitud entre una tarea candidata y el historial
        /// </summary>
        public double CalcularScoreSimilitud(TaskModel candidata, List<TaskModel> historial)
        {
            double scoreTotal = 0;
            int count = 0;

            foreach (var tareaHistorica in historial.Take(20)) // Limitar a las 20 más recientes
            {
                var scoreTitulo = JaccardTokens(candidata.NombreTarea ?? "", tareaHistorica.NombreTarea ?? "");
                var scoreDesc = JaccardTokens(candidata.Descripcion ?? "", tareaHistorica.Descripcion ?? "");
                
                // Peso: título 70%, descripción 30%
                var scoreCombinado = (scoreTitulo * 0.7) + (scoreDesc * 0.3);
                
                // Bonus si es del mismo proyecto
                if (candidata.ProyectoID == tareaHistorica.ProyectoID)
                {
                    scoreCombinado *= 1.2;
                }

                scoreTotal += scoreCombinado;
                count++;
            }

            return count > 0 ? scoreTotal / count : 0;
        }

        /// <summary>
        /// Calcula el índice de Jaccard entre dos textos usando tokens de palabras
        /// </summary>
        private double JaccardTokens(string textoA, string textoB)
        {
            var tokensA = NormalizarTexto(textoA).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct();
            var tokensB = NormalizarTexto(textoB).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct();

            var interseccion = tokensA.Intersect(tokensB).Count();
            var union = tokensA.Union(tokensB).Count();

            return union == 0 ? 0 : (double)interseccion / union;
        }
    }

    // Modelo auxiliar para recibir la petición de registro de predicción
    public class PrediccionRegistroModel
    {
        public string Descripcion { get; set; }
        public int? ProyectoID { get; set; }
        public int? UsuarioID { get; set; }
    }

    // Modelo auxiliar para crear tarea desde plantilla
    public class CrearDesdePlantillaModel
    {
        public string NombreTarea { get; set; }
        public string Descripcion { get; set; }
        public int ProyectoID { get; set; }
        public int? UsuarioID { get; set; }
        public DateTime? FechaLimite { get; set; }
    }

}
