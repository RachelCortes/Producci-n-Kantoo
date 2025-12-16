using Microsoft.AspNetCore.Mvc;
using Kantoo.BaseDatos;


namespace Kantoo.Controllers
{
    public class PresupuestosController : Controller
    {
        private readonly AccesoBaseDatos _db;

        public PresupuestosController(AccesoBaseDatos db)
        {
            _db = db;
        }

        public IActionResult Index()
        {
            // Obtener listas reales de la base de datos
            ViewBag.Presupuestos = new List<dynamic>(); // seguir manejando con JS si se desea
            ViewBag.ListaProyectos = _db.ObtenerListaProyectos();
            ViewBag.ListaEmpresas = _db.ObtenerEmpresas();

            return View();
        }
    }
}
