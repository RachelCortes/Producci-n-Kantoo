using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Kantoo.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }


        public IActionResult Index()
        {
            var db = new AccesoBaseDatos();
            var metrics = new DashboardMetricsModel();

            // Clientes
            metrics.TotalClientes = db.ObtenerEmpresas().Count;

            // Usuarios
            var usuarios = db.ObtenerListaUsuarios();
            metrics.TotalUsuarios = usuarios.Count;
            metrics.UsuariosActivos = usuarios.Count(u => u.Estado.HasValue && u.Estado.Value == true);


            // Proyectos
            var proyectos = db.ObtenerListaProyectos();
            metrics.ProyectosAbiertos = proyectos.Count(p => p.Estado == "Planeado");
            metrics.ProyectosEnProgreso = proyectos.Count(p => p.Estado == "En progreso");
            metrics.ProyectosCerrados = proyectos.Count(p => p.Estado == "Finalizado");

            // Tareas
            var tareas = db.ObtenerTodasLasTareas(); 
            metrics.TareasPendientes = tareas.Count(t => t.Estado == "Pendiente");
            metrics.TareasEnProgreso = tareas.Count(t => t.Estado == "En progreso");
            metrics.TareasCompletadas = tareas.Count(t => t.Estado == "Completada");


            // Datos para gráfico de tareas completadas por usuario
            var tareasCompletadas = tareas.Where(t => t.Estado == "Completada").ToList();
            var usuariosConTareas = tareasCompletadas.GroupBy(t => t.UsuarioID)
                                                    .Select(g => new
                                                    {
                                                        UsuarioID = g.Key,
                                                        Cantidad = g.Count()
                                                    })
                                                    .ToList();

            foreach (var item in usuariosConTareas)
            {
                var usuario = usuarios.FirstOrDefault(u => u.UsuarioID == item.UsuarioID);
                metrics.NombresUsuarios.Add(usuario?.NombreUsuario ?? "Desconocido");
                metrics.TareasCompletadasPorUsuario.Add(item.Cantidad);
            }

            // Datos para actividad semanal (últimos 7 días)
            var hoy = DateTime.Today;
            for (int i = 0; i < 7; i++)
            {
                var dia = hoy.AddDays(-i);
                var tareasDelDia = tareasCompletadas.Count(t => t.FechaCreacion.HasValue &&
                                                              t.FechaCreacion.Value.Date == dia.Date);
                metrics.ActividadSemanal[6 - i] = tareasDelDia; // Invertir para que Lunes sea el primero
            }

            // Gantt (opcional)
            foreach (var proyecto in proyectos.Take(5)) 
            {
                metrics.GanttTasks.Add(new GanttTask
                {
                    Project = proyecto.NombreProyecto,
                    Task = "Fase 1",
                    StartDate = proyecto.FechaCreacion,
                    EndDate = proyecto.FechaFin ?? proyecto.FechaCreacion.AddDays(10)
                });
            }

            return View(metrics);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
