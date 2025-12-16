using System.ComponentModel.DataAnnotations;

namespace Kantoo.Models
{
    public class CompanyModel
    {
        public int EmpresaID { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [Display(Name = "NombreEmpresa")]
        public string NombreEmpresa { get; set; }

        [Display(Name = "Contacto")]
        public string Contacto { get; set; }

        // Campo nuevo: FK al usuario
        public int? UsuarioID { get; set; } // Puede ser nulo si no se asigna aún

        // Propiedad para la fecha de creación
        public DateTime? FechaCreacion { get; set; } // ¡Importante: debe ser nullable!
    }
}