namespace Kantoo.Models
{
    public class ComentarioModel
    {
        public int ComentarioID { get; set; }
        public string Contenido { get; set; }
        public int UsuarioID { get; set; }
        public string NombreUsuario { get; set; }
        public int TareaID { get; set; }
        public string NombreTarea { get; set; }
        public DateTime? FechaCreacion { get; set; }
        public string FechaCreacionFormateada { get; set; }
        public List<ComentarioModel> listaComentarios { get; set; }

        // Nuevos: URLs de archivos adjuntos asociados al comentario (relativas)
        public List<string> Adjuntos { get; set; } = new List<string>();
    }

    public class DTOConsultarComentariosPorTareaID
    {
        public int TareaID { get; set; }
    }
    public class DTOCrearComentario
    {
        public string Contenido { get; set; }
        public int TareaID { get; set; }
        public int UsuarioID { get; set; } = 1;
    }

    public class DTOEditarComentario
    {
        public int ComentarioID { get; set; }
        public int UsuarioID { get; set; }  // si lo usas
        public string Contenido { get; set; }
    }
}
