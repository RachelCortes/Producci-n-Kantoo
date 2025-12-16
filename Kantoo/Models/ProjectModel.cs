
using System.ComponentModel.DataAnnotations;

namespace Kantoo.Models
{
    public class ProjectModel
    {
        public int ProyectoID { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [Display(Name = "NombreProyecto")]
        public string NombreProyecto { get; set; }

        [Required(ErrorMessage = "La descripcion es obligatoria")]
        [Display(Name = "Descripcion")]
        public string Descripcion { get; set; }

        public int EmpresaID { get; set; }
        public int UsuarioID { get; set; }

        public DateTime FechaCreacion { get; set; }
        public string? FechaCreacionFormateada { get; set; }
        public DateTime? FechaFin { get; set; }
        public string? FechaFinFormateada { get; set; }

        [Required(ErrorMessage = "El Estado es obligatorio")]
        [Display(Name = "Estado")]
        public String Estado { get; set; }

        public List<ProjectModel>? listaProyectos { get; set; }
    }

    public class EmpresaModel
    {
        public int EmpresaID { get; set; }
        public string NombreEmpresa { get; set; }
    }
    public class UsuarioModel
    {
        public int UsuarioID { get; set; }
        public string NombreUsuario { get; set; }
    }

}
