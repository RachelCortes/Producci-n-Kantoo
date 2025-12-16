using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.AspNetCore.Mvc;

namespace Kantoo.Controllers
{
    public class NotificationController : Controller
    {
        public IActionResult Index()
        {
            new AccesoBaseDatos().CrearNotificacionesVencidas(1);
            NotificationModel notificacionModel = new NotificationModel();
            notificacionModel.listaNotificaciones = new AccesoBaseDatos().ConsultarNotificacionesPorUsuario(1);
            return View(notificacionModel);
        }

        public ActionResult Actualizar([FromBody] DTOActualizarLeida notificacionLeida)
        {
            bool leida = new AccesoBaseDatos().MarcarNotificacionComoLeida(notificacionLeida.NotificacionID);
            return Json(new { leida });
        }
    }
}
