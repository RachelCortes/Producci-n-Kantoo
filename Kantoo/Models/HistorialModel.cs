namespace Kantoo.Models
{
    public class HistorialModel
    {
        public int HistorialID { get; set; }
        public int UsuarioID { get; set; }
        public int ProyectoID { get; set; }
        public string NombreProyecto { get; set; } // <-- corregido a string

        public string NombreUsuario { get; set; }
        public string Accion { get; set; }
        public DateTime FechaAccion { get; set; }
        public string FechaAccionFormateada { get; set; }

        public List<HistorialModel> listaHistorial { get; set; }


    }
}
