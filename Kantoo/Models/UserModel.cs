namespace Kantoo.Models
{
    public class UserModel
    {
        public int UsuarioID { get; set; }
        public string NombreUsuario { get; set; }
        public string Correo { get; set; }
        public string ContrasenaHash { get; set; }
        public bool? Estado { get; set; }
        public string NombreEstado { get; set; }
        public int RolID { get; set; }
        public string NombreRol { get; set; }
        public DateTime? FechaCreacion { get; set; }
        public string FechaCreacionFormateada { get; set; }
        public int? EmpresaID { get; set; }

        public List<UserModel> listaUsuarios { get; set; }
        public List<RolesModel> listaRoles { get; set; }
    }

    public class RolesModel
    {
        public int RolID { get; set; }
        public string NombreRol { get; set; }
        public string Descripcion { get; set; }
    }

    public class DTOActualizarEstadoUser
    { 
        public int UsuarioID { get; set; }
        public int accion { get; set; }
    }

    public class DTOObtenerHistorial
    {
        public int UsuarioID { get; set; }
    }
}
