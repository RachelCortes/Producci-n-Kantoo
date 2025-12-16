namespace Kantoo.Models
{
    public class SlackErrorModel
    {
        public int Id { get; set; }
        public int? SlackConfigId { get; set; }
        public string Mensaje { get; set; }
        public string Detalle { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}