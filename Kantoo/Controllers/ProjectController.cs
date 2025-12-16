using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iTextSharp.text;
using iTextSharp.text.html.simpleparser;
using iTextSharp.text.pdf;
using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Xml.Serialization;
using static Kantoo.BaseDatos.AccesoBaseDatos;


namespace Kantoo.Controllers
{
    public class ProjectController : Controller
    {

        public ActionResult Index()
        {
            var proyectos = new AccesoBaseDatos().ObtenerListaProyectos();

            ViewBag.ListaEmpresas = new AccesoBaseDatos().ObtenerEmpresas(); 
            ViewBag.ListaUsuarios = new AccesoBaseDatos().ObtenerUsuarios();
            var empresas = new AccesoBaseDatos().ObtenerEmpresas();
            var usuarios = new AccesoBaseDatos().ObtenerUsuarios();
            return View(proyectos); 
        }


        [HttpPost]
        public IActionResult GuardarProyecto(ProjectModel proyecto)
        {
            if (ModelState.IsValid)
            {
                var acceso = new AccesoBaseDatos();
                if (acceso.ExisteProyecto(proyecto.NombreProyecto))
                {
                    TempData["Error"] = "Ya existe un proyecto con ese nombre.";
                    return RedirectToAction("Index");
                }

                int filas = acceso.CrearProyecto(proyecto);
                if (filas > 0)
                    TempData["Mensaje"] = "Proyecto guardado correctamente.";
            }
            else
            {
                var errores = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                var camposConError = ModelState.Where(x => x.Value.Errors.Any())
                                               .Select(x => x.Key);

                TempData["Error"] = $"Errores de validación: {string.Join(", ", errores)} en los campos: {string.Join(", ", camposConError)}";
            }

            return RedirectToAction("Index");
        }

        public IActionResult TareasProyecto(int id)
        {
            var db = new AccesoBaseDatos();

            var proyecto = db.ObtenerProyectoPorId(id);
            if (proyecto == null)
            {
                TempData["Error"] = "El proyecto no existe.";
                return RedirectToAction("Index");
            }

            var tareas = db.ObtenerTareasPorProyecto(id);

            // Filtrar tareas que vencen en las próximas 24 horas
            var tareasPorVencer = tareas
                .Where(t => t.FechaLimite.HasValue
                         && t.FechaLimite >= DateTime.Now
                         && t.FechaLimite <= DateTime.Now.AddDays(1))
                .ToList();

            // Pasar las tareas por vencer a la vista
            ViewBag.TareasPorVencer = tareasPorVencer;

            var listaUsuarios = db.ObtenerUsuarios(); 

            ViewBag.ProyectoNombre = proyecto.NombreProyecto;
            ViewBag.ProyectoID = id;
            ViewBag.ListaUsuarios = listaUsuarios;

            return View(tareas);
        }

        // Acción para obtener proyecto en formato JSON - edición
        public IActionResult ObtenerProyectoJson(int id)
        {
            var proyecto = new AccesoBaseDatos().ObtenerProyectoPorId(id);
            if (proyecto == null)
            {
                return Json(new { error = "Proyecto no encontrado" });
            }

            return Json(new
            {
                ProyectoID = proyecto.ProyectoID,
                NombreProyecto = proyecto.NombreProyecto,
                Descripcion = proyecto.Descripcion,
                EmpresaID = proyecto.EmpresaID,
                UsuarioID = proyecto.UsuarioID,
                FechaCreacion = proyecto.FechaCreacion.ToString("yyyy-MM-dd"), 
                FechaFin = proyecto.FechaFin?.ToString("yyyy-MM-dd"), 
                Estado = proyecto.Estado
            });
        }

        // Acción para guardar la edición
        [HttpPost]
        public IActionResult GuardarEdicion(ProjectModel proyecto)
        {
            // Si por alguna razón el ProyectoID vino vacío desde el formulario,
            // intentar recuperarlo directamente del Request.Form antes de validar.
            if ((proyecto == null || proyecto.ProyectoID == 0) && Request?.Form != null)
            {
                var idStr = Request.Form["ProyectoID"].FirstOrDefault();
                if (!string.IsNullOrEmpty(idStr) && int.TryParse(idStr, out var parsedId))
                {
                    if (proyecto == null) proyecto = new ProjectModel();
                    proyecto.ProyectoID = parsedId;
                    // Quitar error de ModelState si existía por ProyectoID vacío
                    ModelState.Remove("ProyectoID");
                }
            }

            if (ModelState.IsValid)
            {
                var acceso = new AccesoBaseDatos();

                // Verificar duplicidad
                if (acceso.ExisteProyectoConNombreDiferenteId(proyecto.NombreProyecto, proyecto.ProyectoID))
                {
                    TempData["Error"] = "Ya existe otro proyecto con ese nombre.";
                    return RedirectToAction("Index");
                }

                try
                {
                    int filas = acceso.ActualizarProyecto(proyecto);
                    if (filas > 0)
                    {
                        var usuarioActual = User.Identity.Name;
                        acceso.RegistrarHistorial(
                            proyecto.ProyectoID,
                            "Editado",
                            usuarioActual ?? "Sistema"
                        );

                        TempData["Mensaje"] = "Proyecto actualizado correctamente.";
                    }
                    else
                    {
                        // Proveer información adicional para depuración en caso de fallo
                        //var errores = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                        //var valoresProyecto = $"ID={proyecto.ProyectoID}, Nombre='{proyecto.NombreProyecto}', EmpresaID={proyecto.EmpresaID}, UsuarioID={proyecto.UsuarioID}, FechaCreacion={proyecto.FechaCreacion}, FechaFin={proyecto.FechaFin}, Estado='{proyecto.Estado}'";
                    }
                }
                catch (Exception ex)
                {
                    // Capturar excepción y mostrar detalles para depuración temporal
                    TempData["Error"] = "Excepción al actualizar proyecto: " + ex.Message + " - " + ex.StackTrace;
                }
            }
            else
            {
                var errores = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();

                // Incluir valores crudos del formulario para depuración
                var formValues = Request?.Form?.Keys?.Select(k => k + "=" + Request.Form[k]) ?? Enumerable.Empty<string>();
                TempData["Error"] = $"Errores de validación: {string.Join(", ", errores)}. Form values: {string.Join("; ", formValues)}";

                // Registrar en archivo de logs para depuración adicional
                try
                {
                    var logDir = "logs";
                    System.IO.Directory.CreateDirectory(logDir);
                    var logPath = System.IO.Path.Combine(logDir, "modelstate.log");
                    var sb = new StringBuilder();
                    sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] GuardarEdicion - ModelState inválido");
                    sb.AppendLine("Errores:");
                    foreach (var kv in ModelState)
                    {
                        if (kv.Value.Errors.Any())
                        {
                            sb.AppendLine($"  {kv.Key}: {string.Join(" | ", kv.Value.Errors.Select(er => er.ErrorMessage))}");
                        }
                    }
                    sb.AppendLine("Form values:");
                    foreach (var kvp in Request.Form.Keys)
                    {
                        sb.AppendLine($"  {kvp} = {Request.Form[kvp]}");
                    }
                    System.IO.File.AppendAllText(logPath, sb.ToString());
                }
                catch { }
            }

            return RedirectToAction("Index");
        }

        // Acción para eliminar
        [HttpPost]
        public IActionResult Eliminar(int id)
        {
            int filas = new AccesoBaseDatos().EliminarProyecto(id);
            if (filas > 0)
            {
                var usuarioActual = User.Identity.Name;
                new AccesoBaseDatos().RegistrarHistorial(
                    id,
                    "Eliminado",
                    usuarioActual ?? "Sistema"
                );

                TempData["Mensaje"] = "Proyecto eliminado correctamente.";
            }
            else
            {
            }

            return RedirectToAction("Index");
        }

        // Acción para exportar proyectos 
        [HttpGet]
        public IActionResult ExportarProyectosJson(DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            var db = new AccesoBaseDatos();
            var proyectos = db.ObtenerListaProyectos(); 

            // Si se pasan fechas, filtramos
            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                proyectos = proyectos
                    .Where(p => p.FechaCreacion >= fechaInicio.Value
                             && p.FechaCreacion <= fechaFin.Value)
                    .ToList();
            }

            if (!proyectos.Any())
            {
                return Json(new { success = false, message = "No hay proyectos para exportar." });
            }

            var empresas = db.ObtenerEmpresas().ToDictionary(e => e.EmpresaID, e => e.NombreEmpresa);
            var usuarios = db.ObtenerUsuarios().ToDictionary(u => u.UsuarioID, u => u.NombreUsuario);

            var proyectosDto = proyectos.Select(p => new
            {
                p.ProyectoID,
                p.NombreProyecto,
                EmpresaNombre = empresas.ContainsKey(p.EmpresaID) ? empresas[p.EmpresaID] : "N/A",
                UsuarioNombre = usuarios.ContainsKey(p.UsuarioID) ? usuarios[p.UsuarioID] : "N/A",
                FechaCreacion = p.FechaCreacion.ToString("yyyy-MM-dd"),
                FechaFin = p.FechaFin?.ToString("yyyy-MM-dd") ?? "",
                p.Estado,
                p.Descripcion
            }).ToList();

            return Json(new { success = true, proyectos = proyectosDto });
        }

        // Nuevo: exportar directamente CSV (incluye BOM UTF-8 para compatibilidad con Excel)
        [HttpGet]
        public IActionResult ExportarProyectosCsv(DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            var db = new AccesoBaseDatos();
            var proyectos = db.ObtenerListaProyectos();

            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                proyectos = proyectos
                    .Where(p => p.FechaCreacion >= fechaInicio.Value && p.FechaCreacion <= fechaFin.Value)
                    .ToList();
            }

            if (!proyectos.Any())
            {
                TempData["Error"] = "No hay proyectos para exportar.";
                return RedirectToAction("Index");
            }

            var empresas = db.ObtenerEmpresas().ToDictionary(e => e.EmpresaID, e => e.NombreEmpresa);
            var usuarios = db.ObtenerUsuarios().ToDictionary(u => u.UsuarioID, u => u.NombreUsuario);

            var sb = new StringBuilder();
            // Cabecera (acentos intencionales — UTF-8 BOM incluido en el archivo)
            sb.AppendLine("ID,Nombre,Empresa,Responsable,Fecha Creacion,Fecha Fin,Estado,Descripcion");

            string Escape(string s)
            {
                if (string.IsNullOrEmpty(s)) return "\"\"";
                return '"' + s.Replace("\"", "\"\"") + '"';
            }

            foreach (var p in proyectos)
            {
                var empresa = empresas.ContainsKey(p.EmpresaID) ? empresas[p.EmpresaID] : string.Empty;
                var usuario = usuarios.ContainsKey(p.UsuarioID) ? usuarios[p.UsuarioID] : string.Empty;
                var fechaC = p.FechaCreacion.ToString("yyyy-MM-dd");
                var fechaF = p.FechaFin?.ToString("yyyy-MM-dd") ?? string.Empty;

                var row = string.Join(",",
                    p.ProyectoID.ToString(),
                    Escape(p.NombreProyecto),
                    Escape(empresa),
                    Escape(usuario),
                    Escape(fechaC),
                    Escape(fechaF),
                    Escape(p.Estado),
                    Escape(p.Descripcion)
                );
                sb.AppendLine(row);
            }

            var csv = sb.ToString();
            var utf8 = System.Text.Encoding.UTF8;
            var bom = utf8.GetPreamble();
            var bytes = utf8.GetBytes(csv);
            var data = bom.Concat(bytes).ToArray();

            var filename = fechaInicio.HasValue && fechaFin.HasValue
                ? $"Proyectos_{fechaInicio.Value:yyyy-MM-dd}_a_{fechaFin.Value:yyyy-MM-dd}.csv"
                : "Proyectos_Todos.csv";

            return File(data, "text/csv; charset=utf-8", filename);
        }
        public IActionResult VerHistorial(int id)
        {
            var db = new AccesoBaseDatos();
            var historial = db.ObtenerHistorialPorProyecto(id);
            ViewBag.ProyectoID = id;

            return View(historial);
        }
        [HttpGet]
        public IActionResult ObtenerHistorialJson(int proyectoId)
        {
            try
            {
                var db = new AccesoBaseDatos();
                var historial = db.ObtenerHistorialPorProyecto(proyectoId);
                return Json(new { success = true, historial = historial });
            }
            catch (Exception ex)
            {
                // Registrar en logs para depuración
                try
                {
                    var logDir = "logs";
                    System.IO.Directory.CreateDirectory(logDir);
                    var logPath = System.IO.Path.Combine(logDir, "historial-errors.log");
                    var sb = new StringBuilder();
                    sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Error ObtenerHistorialJson para proyectoId={proyectoId}");
                    sb.AppendLine(ex.ToString());
                    System.IO.File.AppendAllText(logPath, sb.ToString());
                }
                catch { }

                // Devolver JSON con estado de fallo y mensaje para que el cliente lo maneje
                return Json(new { success = false, message = "Error al obtener historial: " + ex.Message });
            }
        }

    }


}
