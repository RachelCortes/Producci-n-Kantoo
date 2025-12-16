using Kantoo.BaseDatos;
using Kantoo.Models;
using Kantoo.Services;
using Microsoft.AspNetCore.Mvc;

namespace Kantoo.Controllers
{
    public class UserController : Controller
    {
        public IActionResult Index()
        {
            UserModel userModel = new UserModel();
            userModel.listaRoles = new AccesoBaseDatos().ObtenerRolesEmpresa();
            userModel.listaUsuarios = new AccesoBaseDatos().ObtenerListaUsuarios();
            return View(userModel);
        }

        public ActionResult ActivarDesactivarUsuario([FromBody] DTOActualizarEstadoUser modelo)
        {
            string mensaje = string.Empty;
            int resultado = new AccesoBaseDatos().ActivarDesactivarUsuario(modelo.UsuarioID, modelo.accion);

            if (resultado == -1)
            {
                mensaje = "No se puede inactivar el usuario ya que tiene tareas pendientes.";
            }

            return Json(new { resultado, mensaje });
        }

        public IActionResult Profile()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Crear(UserModel usuario)
        {
            {
                int resultado = new AccesoBaseDatos().CrearUsuario(usuario);

                if (resultado > 0)
                {
                    // Usuario creado correctamente
                    TempData["Success"] = "Usuario creado correctamente";

                    try
                    {
                        // Generar cuerpo del correo
                        string enlaceAcceso = "https://localhost:7190/Account/Login";
                        string cuerpo = $@"
                    <h2>¡Bienvenido, {usuario.NombreUsuario}!</h2>
                    <p>Tu cuenta ha sido creada correctamente.</p>
                    <p><b>Usuario:</b> {usuario.Correo}</p>
                    <p><b>Contraseña:</b> {usuario.ContrasenaHash}</p>
                    <p>Puedes acceder desde aquí: <a href='{enlaceAcceso}'>Iniciar sesión</a></p>
                ";

                        // Enviar correo
                        var emailService = new EmailService();
                        emailService.EnviarCorreo(usuario.Correo, "Tu cuenta ha sido creada", cuerpo);
                    }
                    catch (Exception ex)
                    {
                        TempData["ErrorCorreo"] = "El usuario fue creado, pero no se pudo enviar el correo.";
                        Console.WriteLine("Error al enviar correo: " + ex.Message);
                    }
                }
                else
                {
                    TempData["Error"] = "No se pudo crear el usuario";
                }

                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public IActionResult Actualizar(UserModel usuario)
        {
            int resultado = new AccesoBaseDatos().ActualizarUsuario(usuario);
            if (resultado > 0)
                TempData["Success"] = "Usuario actualizado correctamente";
            else
                TempData["Error"] = "No se pudo actualizar el usuario";

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ActualizarRol(int usuarioID, int rolID)
        {
            int resultado = new AccesoBaseDatos().ActualizarRolUsuario(usuarioID, rolID);
            if (resultado > 0)
                TempData["Success"] = "Rol actualizado correctamente";
            else
                TempData["Error"] = "No se pudo actualizar el rol";

            return RedirectToAction("Index");
        }

        public ActionResult HistorialPorUsuario([FromBody] DTOObtenerHistorial UsuarioID)
        {
            HistorialModel historial = new HistorialModel();
            historial.listaHistorial = new AccesoBaseDatos().ObtenerHistorialPorUsuario(UsuarioID.UsuarioID);

            return Json(new { historial.listaHistorial });
        }

    }
}
