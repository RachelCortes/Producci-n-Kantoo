using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Threading.Tasks;

namespace Kantoo.Controllers
{
    public class AccountController : Controller
    {
        private readonly AccesoBaseDatos _db;

        public AccountController(AccesoBaseDatos db)
        {
            _db = db;
        }

        // GET: /Account/Login
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Debe ingresar email y contraseña.";
                return View();
            }

            UserModel usuario = _db.ValidarUsuario(email, password);

            if (usuario != null)
            {
                // Verificar estado del usuario
                if (usuario.Estado.HasValue && usuario.Estado.Value == false)
                {
                    ViewBag.Error = "Usuario deshabilitado.";
                    return View();
                }

                // Crear claims y autenticar con cookie
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.UsuarioID.ToString()),
                    new Claim(ClaimTypes.Name, string.IsNullOrWhiteSpace(usuario.NombreUsuario) ? usuario.Correo : usuario.NombreUsuario),
                };

                // Añadir rol si existe
                if (!string.IsNullOrWhiteSpace(usuario.NombreRol))
                {
                    claims.Add(new Claim(ClaimTypes.Role, usuario.NombreRol));
                }
                // Añadir RolID como claim para permitir comprobaciones basadas en ID en las vistas
                claims.Add(new Claim("RolID", usuario.RolID.ToString()));

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Email o contraseña incorrectos";
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult OlvideContrasena()
        {
            return View();
        }

        [HttpPost]
        public IActionResult OlvideContrasena(string correo)
        {
            if (string.IsNullOrEmpty(correo))
            {
                ViewBag.Error = "Debe ingresar un correo electrónico.";
                return View();
            }

            bool existeUsuario = _db.SolicitarRestablecerContrasena(correo);

            if (existeUsuario)
            {
                // Implementar servicio de correo
                ViewBag.Success = "Se ha enviado un correo con las instrucciones para restablecer tu contraseña.";
            }
            else
            {
                ViewBag.Error = "No existe una cuenta asociada a este correo electrónico.";
            }

            return View();
        }
    }
}
