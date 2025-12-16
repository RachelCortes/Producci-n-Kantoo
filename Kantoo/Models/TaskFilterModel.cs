using System;

namespace Kantoo.Models
{
    public class TaskFilterModel
    {
        public int? ProyectoID { get; set; }
        public int? UsuarioID { get; set; }
        public string Estado { get; set; }

        // Rango por fecha de creación
        public DateTime? FechaCreacionDesde { get; set; }
        public DateTime? FechaCreacionHasta { get; set; }

        // Rango por fecha límite
        public DateTime? FechaLimiteDesde { get; set; }
        public DateTime? FechaLimiteHasta { get; set; }

        // Texto libre para buscar en título o descripción
        public string Termino { get; set; }

        // Límite de resultados (por defecto 100)
        public int Limite { get; set; } = 100;
    }
}
