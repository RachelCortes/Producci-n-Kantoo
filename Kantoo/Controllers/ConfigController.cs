using Microsoft.AspNetCore.Mvc;

namespace Kantoo.Controllers
{
    public class ConfigController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
