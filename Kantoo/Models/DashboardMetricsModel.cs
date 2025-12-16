namespace Kantoo.Models
{
    public class DashboardMetricsModel
    {
        // Clientes
        public int TotalClientes { get; set; }

        // Usuarios
        public int TotalUsuarios { get; set; }
        public int UsuariosActivos { get; set; } // Definir "activo" como no eliminado

        // Proyectos
        public int ProyectosAbiertos { get; set; }   // Estado = "Planeado"
        public int ProyectosEnProgreso { get; set; } // Estado = "En progreso"
        public int ProyectosCerrados { get; set; }   // Estado = "Finalizado"

        // Tareas
        public int TareasPendientes { get; set; }     // Estado = "Pendiente"
        public int TareasEnProgreso { get; set; }     // Estado = "En progreso"
        public int TareasCompletadas { get; set; }    // Estado = "Completada"

        // Presupuestos 
        public decimal PresupuestosAprobados { get; set; }
        public decimal PresupuestosPendientes { get; set; }
        public decimal PresupuestosRechazados { get; set; }
        public decimal TotalPresupuestos { get; set; }

        // Datos para gráficos
        public List<string> NombresUsuarios { get; set; } = new List<string>();
        public List<int> TareasCompletadasPorUsuario { get; set; } = new List<int>();

        public List<string> DiasSemana { get; set; } = new List<string> { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" };
        public List<int> ActividadSemanal { get; set; } = new List<int> { 0, 0, 0, 0, 0, 0, 0 };

        // Para Gantt 
        public List<GanttTask> GanttTasks { get; set; } = new List<GanttTask>();
    }

    public class GanttTask
    {
        public string Project { get; set; }
        public string Task { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
}