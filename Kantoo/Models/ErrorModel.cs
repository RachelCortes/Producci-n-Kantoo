namespace Kantoo.Models
{
    public class ErrorModel
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string Nivel { get; set; }
        public string Mensaje { get; set; }
        public string Detalle { get; set; }
        public string Usuario { get; set; }
        public string Origen { get; set; }
    }
}
