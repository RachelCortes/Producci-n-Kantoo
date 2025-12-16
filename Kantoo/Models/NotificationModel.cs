namespace Kantoo.Models
{
    public class NotificationModel
    {
        public int NotificacionID { get; set; }
        public int UsuarioID { get; set; }
        public string NombreUsuario { get; set; }
        public string Mensaje { get; set; }
        public bool Leida { get; set; }
        public DateTime FechaCreacion { get; set; }
        public string FechaCreacionFormateada { get; set; }

        public List<NotificationModel> listaNotificaciones { get; set; }
    }

    public class DTOActualizarLeida
    {
        public int NotificacionID { get; set; }
    }
}