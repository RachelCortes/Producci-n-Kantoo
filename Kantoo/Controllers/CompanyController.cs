using Kantoo.BaseDatos;
using Kantoo.Models;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;


namespace Kantoo.Controllers
{
    public class CompanyController : Controller
    {
        // GET: Company
        public ActionResult Index()
        {
            var empresas = new AccesoBaseDatos().ObtenerEmpresasCompleto();
            ViewBag.ListaUsuarios = new AccesoBaseDatos().ObtenerUsuarios();
            return View(empresas);
        }

        // POST: Company/CrearEmpresa
        [HttpPost]
        public IActionResult CrearEmpresa([FromBody] CompanyModel empresa)
        {
            var acceso = new AccesoBaseDatos();

            // Validar que el nombre no sea nulo o vacío
            if (string.IsNullOrWhiteSpace(empresa.NombreEmpresa))
            {
                return Json(new { success = false, message = "El nombre de la empresa es obligatorio." });
            }

            // Validar duplicados
            if (acceso.ExisteEmpresaPorNombre(empresa.NombreEmpresa))
            {
                return Json(new { success = false, message = "Ya existe una empresa con ese nombre." });
            }

            // Si FechaCreacion es nula, asignar la fecha actual
            if (!empresa.FechaCreacion.HasValue)
            {
                empresa.FechaCreacion = DateTime.Now;
            }

            int filas = acceso.CrearEmpresa(empresa);
            if (filas > 0)
            {
                return Json(new { success = true, message = "Empresa creada correctamente." });
            }
            else
            {
                return Json(new { success = false, message = "Error al crear la empresa." });
            }
        }

        // POST: Company/ActualizarEmpresa
        [HttpPost]
        public IActionResult ActualizarEmpresa([FromBody] CompanyModel empresa)
        {
            var acceso = new AccesoBaseDatos();

            if (string.IsNullOrWhiteSpace(empresa.NombreEmpresa))
            {
                return Json(new { success = false, message = "El nombre de la empresa es obligatorio." });
            }

            if (acceso.ExisteEmpresaConNombreDiferenteId(empresa.NombreEmpresa, empresa.EmpresaID))
            {
                return Json(new { success = false, message = "Ya existe otra empresa con ese nombre." });
            }

            int filas = acceso.ActualizarEmpresa(empresa);
            if (filas > 0)
            {
                return Json(new { success = true, message = "Empresa actualizada correctamente." });
            }
            else
            {
                return Json(new { success = false, message = "Error al actualizar la empresa." });
            }
        }

        // POST: Company/EliminarEmpresa
        [HttpPost]
        public IActionResult EliminarEmpresa(int id)
        {
            int filas = new AccesoBaseDatos().EliminarEmpresa(id);
            if (filas > 0)
            {
                return Json(new { success = true, message = "Empresa eliminada correctamente." });
            }
            else
            {
                return Json(new { success = false, message = "No se pudo eliminar la empresa." });
            }
        }

        // GET: Company/ObtenerEmpresaJson/
        public IActionResult ObtenerEmpresaJson(int id)
        {
            var empresa = new AccesoBaseDatos().ObtenerEmpresaPorId(id);
            if (empresa == null)
            {
                return Json(new { error = "Empresa no encontrada" });
            }

            // Devolver JSON en formato camelCase
            return Json(new
            {
                empresaID = empresa.EmpresaID,
                nombreEmpresa = empresa.NombreEmpresa,
                contacto = empresa.Contacto,
                usuarioID = empresa.UsuarioID
            });
        }
    }
}
