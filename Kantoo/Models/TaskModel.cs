namespace Kantoo.Models
{
    public class TaskModel
    {
        public int TareaID { get; set; }
        public string NombreTarea { get; set; }
        public string? Descripcion { get; set; }
        public string? Estado { get; set; }
        public DateTime? FechaLimite { get; set; }
        public string FechaLimiteFormateada { get; set; }
        public int ProyectoID { get;set; }
        public string NombreProyecto { get; set; }
        public int UsuarioID { get; set; }
        public string Responsable { get; set; }
        public DateTime? FechaCreacion { get; set; }
        public string FechaCreacionFormateada { get; set; }
        public List<TaskModel> listaTareas { get; set; }
        public List<ProjectModel> listaProyectos { get; set; }
        public List<UserModel> listaUsuarios { get; set; }
        public int UsuarioModificador { get; set; }
    }
}
