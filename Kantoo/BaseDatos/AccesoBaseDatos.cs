using Kantoo.Models;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using Kantoo.Models;
using System.Text;


namespace Kantoo.BaseDatos
{
    public class AccesoBaseDatos
    {
        //string connectionString = "Server=localhost\\SQLEXPRESS;Database=Kantoo;Trusted_Connection=True;";
        string connectionString = "workstation id=KANTOODB.mssql.somee.com;packet size=4096;user id=rcortes_SQLLogin_1;pwd=e8h6twcgnc;data source=KANTOODB.mssql.somee.com;persist security info=False;initial catalog=KANTOODB;TrustServerCertificate=True";
        #region Ejemplos para llamar a la base de datos
        /// <summary>
        /// Mètodo para insertar, actualizar o eliminar datos usando un Stored Procedure, devuelve la cantidad de filas actualizadas
        /// </summary>
        /// <returns></returns>
        public int Mantenimiento()
        {
            int filasAfectadas = 0;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                // 2. Crear el comando, pasando el nombre del SP y la conexión
                string storedProcedureName = "NombreDeTuStoredProcedure";
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    // 3. Indicar que el tipo de comando es un Stored Procedure
                    command.CommandType = CommandType.StoredProcedure;

                    // 4. Agregar parámetros de ENTRADA. El nombre del parámetro debe coincidir con el del SP.
                    command.Parameters.Add(new SqlParameter("@EmpleadoID", SqlDbType.Int)).Value = 1;
                    command.Parameters.Add(new SqlParameter("@Nombre", SqlDbType.NVarChar, 50)).Value = "as";

                    try
                    {
                        // 1. Abrir la conexión
                        connection.Open();

                        // 5. Ejecutar el comando
                        filasAfectadas = command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        // Manejo de errores
                        Console.WriteLine("Error al ejecutar SP: " + ex.Message);
                        // Opcionalmente, lanzar una excepción
                        throw;
                    }
                }
            }
            return filasAfectadas;
        }

        /// <summary>
        /// Filtrar tareas por múltiples criterios opcionales.
        /// </summary>
        public List<TaskModel> FiltrarTareas(TaskFilterModel filtro)
        {
            var tareas = new List<TaskModel>();

            using (var connection = new SqlConnection(connectionString))
            {
                var sb = new StringBuilder();
                sb.Append(@"SELECT t.TareaID, t.ProyectoID, t.NombreTarea, t.Descripcion, t.FechaLimite, t.FechaCreacion, t.Estado, t.UsuarioID, p.NombreProyecto, u.NombreUsuario as Responsable FROM Tarea t LEFT JOIN Proyecto p ON t.ProyectoID = p.ProyectoID LEFT JOIN Usuario u ON t.UsuarioID = u.UsuarioID WHERE 1=1");

                var cmd = new SqlCommand();
                if (filtro != null)
                {
                    if (filtro.ProyectoID.HasValue)
                    {
                        sb.Append(" AND t.ProyectoID = @ProyectoID");
                        cmd.Parameters.AddWithValue("@ProyectoID", filtro.ProyectoID.Value);
                    }
                    if (filtro.UsuarioID.HasValue)
                    {
                        sb.Append(" AND t.UsuarioID = @UsuarioID");
                        cmd.Parameters.AddWithValue("@UsuarioID", filtro.UsuarioID.Value);
                    }
                    if (!string.IsNullOrWhiteSpace(filtro.Estado))
                    {
                        sb.Append(" AND t.Estado = @Estado");
                        cmd.Parameters.AddWithValue("@Estado", filtro.Estado);
                    }
                    if (filtro.FechaCreacionDesde.HasValue)
                    {
                        sb.Append(" AND t.FechaCreacion >= @FechaCreacionDesde");
                        cmd.Parameters.AddWithValue("@FechaCreacionDesde", filtro.FechaCreacionDesde.Value);
                    }
                    if (filtro.FechaCreacionHasta.HasValue)
                    {
                        sb.Append(" AND t.FechaCreacion <= @FechaCreacionHasta");
                        cmd.Parameters.AddWithValue("@FechaCreacionHasta", filtro.FechaCreacionHasta.Value);
                    }
                    if (filtro.FechaLimiteDesde.HasValue)
                    {
                        sb.Append(" AND t.FechaLimite >= @FechaLimiteDesde");
                        cmd.Parameters.AddWithValue("@FechaLimiteDesde", filtro.FechaLimiteDesde.Value);
                    }
                    if (filtro.FechaLimiteHasta.HasValue)
                    {
                        sb.Append(" AND t.FechaLimite <= @FechaLimiteHasta");
                        cmd.Parameters.AddWithValue("@FechaLimiteHasta", filtro.FechaLimiteHasta.Value);
                    }
                    if (!string.IsNullOrWhiteSpace(filtro.Termino))
                    {
                        sb.Append(" AND (LOWER(t.NombreTarea) LIKE @Term OR LOWER(t.Descripcion) LIKE @Term)");
                        cmd.Parameters.AddWithValue("@Term", "%" + filtro.Termino.ToLowerInvariant() + "%");
                    }
                    // Límite
                    int limite = filtro?.Limite > 0 ? filtro.Limite : 100;
                    sb.Append(" ORDER BY t.FechaCreacion DESC OFFSET 0 ROWS FETCH NEXT " + limite + " ROWS ONLY");
                }
                else
                {
                    sb.Append(" ORDER BY t.FechaCreacion DESC OFFSET 0 ROWS FETCH NEXT 100 ROWS ONLY");
                }

                cmd.CommandText = sb.ToString();
                cmd.Connection = connection;

                connection.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        TaskModel tarea = new TaskModel
                        {
                            TareaID = reader.GetInt32(reader.GetOrdinal("TareaID")),
                            ProyectoID = reader.GetInt32(reader.GetOrdinal("ProyectoID")),
                            NombreTarea = reader.IsDBNull(reader.GetOrdinal("NombreTarea")) ? string.Empty : reader.GetString(reader.GetOrdinal("NombreTarea")),
                            Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? string.Empty : reader.GetString(reader.GetOrdinal("Descripcion")),
                            FechaLimite = reader.IsDBNull(reader.GetOrdinal("FechaLimite")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FechaLimite")),
                            FechaCreacion = reader.IsDBNull(reader.GetOrdinal("FechaCreacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                            Estado = reader.IsDBNull(reader.GetOrdinal("Estado")) ? string.Empty : reader.GetString(reader.GetOrdinal("Estado")),
                            UsuarioID = reader.IsDBNull(reader.GetOrdinal("UsuarioID")) ? 0 : reader.GetInt32(reader.GetOrdinal("UsuarioID")),
                            NombreProyecto = reader.IsDBNull(reader.GetOrdinal("NombreProyecto")) ? "Sin Proyecto" : reader.GetString(reader.GetOrdinal("NombreProyecto")),
                            Responsable = reader.IsDBNull(reader.GetOrdinal("Responsable")) ? "Sin asignar" : reader.GetString(reader.GetOrdinal("Responsable"))
                        };

                        tarea.FechaCreacionFormateada = tarea.FechaCreacion?.ToString("dd/MM/yyyy") ?? "N/A";
                        tarea.FechaLimiteFormateada = tarea.FechaLimite?.ToString("dd/MM/yyyy") ?? "N/A";

                        tareas.Add(tarea);
                    }
                }
            }

            return tareas;
        }

        public class Producto { public int Id { get; set; } public string Nombre { get; set; } }
        /// <summary>
        /// Metodo para consultar datos usando un Stored Procedure.
        /// </summary>
        /// <param name="categoriaId"></param>
        /// <returns></returns>
        public List<Producto> ObtenerProductosPorCategoria(int categoriaId)
        {
            List<Producto> productos = new List<Producto>();
            string storedProcedureName = "SP_ObtenerProductosPorCategoria";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    // Agregar el parámetro de entrada
                    command.Parameters.AddWithValue("@CategoriaID", categoriaId);

                    connection.Open();

                    // Ejecutar el lector de datos
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        // Leer las filas devueltas
                        while (reader.Read())
                        {
                            // Mapear los datos de la fila actual al objeto Producto
                            productos.Add(new Producto
                            {
                                // Usa el nombre o el índice de la columna
                                Id = reader.GetInt32(reader.GetOrdinal("ProductoID")),
                                Nombre = reader.GetString(reader.GetOrdinal("NombreProducto"))
                            });
                        }
                    } // El SqlDataReader se cierra automáticamente aquí
                }
            } // La SqlConnection se cierra automáticamente aquí

            return productos;
        }

        #endregion

        public List<UserModel> ObtenerListaUsuarios()
        {
            List<UserModel> listaUsuarios = new List<UserModel>();
            string consulta = "sp_ConsultarUsuarios";
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(consulta, connection))
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            UserModel usuario = new UserModel
                            {
                                UsuarioID = reader.GetInt32(reader.GetOrdinal("UsuarioID")),
                                NombreUsuario = reader.GetString(reader.GetOrdinal("NombreUsuario")),
                                Correo = reader.GetString(reader.GetOrdinal("Correo")),
                                ContrasenaHash = reader.GetString(reader.GetOrdinal("ContrasenaHash")),
                                Estado = reader.IsDBNull(reader.GetOrdinal("Estado")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("Estado")),
                                RolID = reader.GetInt32(reader.GetOrdinal("RolID")),
                                NombreRol = reader.GetString(reader.GetOrdinal("NombreRol")),
                                FechaCreacion = reader.IsDBNull(reader.GetOrdinal("FechaCreacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                                EmpresaID = reader.IsDBNull(reader.GetOrdinal("EmpresaID")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("EmpresaID"))
                            };
                            if (usuario.FechaCreacion.HasValue)
                            {
                                usuario.FechaCreacionFormateada = usuario.FechaCreacion.Value.ToString("dd/MM/yyyy");
                            }
                            else
                            {
                                usuario.FechaCreacionFormateada = "N/A";
                            }
                            if (usuario.Estado.HasValue)
                            {
                                usuario.NombreEstado = reader.GetString(reader.GetOrdinal("NombreEstado"));
                            }
                            else
                            {
                                usuario.NombreEstado = "Sin estado";
                            }
                            listaUsuarios.Add(usuario);
                        }
                    }
                }
            }
            return listaUsuarios;
        }

        public List<RolesModel> ObtenerRolesEmpresa()
        {
            List<RolesModel> listaRoles = new List<RolesModel>();
            string consulta = "sp_ConsultarRoles";
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(consulta, connection))
                {
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            RolesModel rol = new RolesModel
                            {
                                RolID = reader.GetInt32(reader.GetOrdinal("RolID")),
                                NombreRol = reader.GetString(reader.GetOrdinal("NombreRol")),
                                Descripcion = reader.GetString(reader.GetOrdinal("Descripcion")),
                            };

                            listaRoles.Add(rol);
                        }
                    }
                }
            }
            return listaRoles;
        }

        public int ActivarDesactivarUsuario(int UsuarioID, int accion)
        {
            int filasAfectadas = 0;

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string storedProcedureName = "sp_ActivarDesactivarUsuario";
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add(new SqlParameter("@UsuarioID", SqlDbType.Int)).Value = UsuarioID;
                    command.Parameters.Add(new SqlParameter("@accion", SqlDbType.Int)).Value = accion;

                    try
                    {
                        connection.Open();

                        filasAfectadas = command.ExecuteNonQuery();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Error al ejecutar SP: " + ex.Message);
                        throw;
                    }
                }
            }
            return filasAfectadas;
        }

        public List<ProjectModel> ObtenerListaProyectos()
        {
            List<ProjectModel> listaProyectos = new List<ProjectModel>();
            string consulta = "sp_ConsultarProyectos";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(consulta, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    connection.Open();

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ProjectModel proyecto = new ProjectModel
                            {
                                ProyectoID = reader.GetInt32(reader.GetOrdinal("ProyectoID")),
                                NombreProyecto = reader.GetString(reader.GetOrdinal("NombreProyecto")),
                                Descripcion = reader.GetString(reader.GetOrdinal("Descripcion")),
                                EmpresaID = reader.GetInt32(reader.GetOrdinal("EmpresaID")),
                                UsuarioID = reader.GetInt32(reader.GetOrdinal("UsuarioID")),
                                FechaCreacion = reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                                FechaFin = reader.IsDBNull(reader.GetOrdinal("FechaFin")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FechaFin")),
                                Estado = reader.GetString(reader.GetOrdinal("Estado"))

                            };
                            listaProyectos.Add(proyecto);
                        }
                    }
                }
            }
            return listaProyectos;
        }

        public int CrearProyecto(ProjectModel proyecto)
        {
            int filasAfectadas = 0;
            string storedProcedureName = "sp_CrearProyecto";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.AddWithValue("@NombreProyecto", proyecto.NombreProyecto);
                    command.Parameters.AddWithValue("@Descripcion", proyecto.Descripcion);
                    command.Parameters.AddWithValue("@EmpresaID", proyecto.EmpresaID);
                    command.Parameters.AddWithValue("@UsuarioID", proyecto.UsuarioID);
                    command.Parameters.AddWithValue("@FechaCreacion", proyecto.FechaCreacion);
                    command.Parameters.AddWithValue("@FechaFin", (object)proyecto.FechaFin ?? DBNull.Value);
                    command.Parameters.AddWithValue("@Estado", proyecto.Estado);

                    connection.Open();
                    filasAfectadas = command.ExecuteNonQuery();
                }
            }
            return filasAfectadas;
        }

        public bool ExisteProyecto(string nombreProyecto)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string storedProcedureName = "sp_ExisteProyecto";
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@NombreProyecto", nombreProyecto ?? (object)DBNull.Value);

                    connection.Open();
                    int count = (int)command.ExecuteScalar();
                    return count > 0;
                }
            }
        }

        public List<EmpresaModel> ObtenerEmpresas()
        {
            var empresas = new List<EmpresaModel>();
            using (var conn = new SqlConnection(connectionString))
            {
                using (var cmd = new SqlCommand("SELECT EmpresaID, NombreEmpresa FROM Empresa", conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            empresas.Add(new EmpresaModel
                            {
                                EmpresaID = reader.GetInt32("EmpresaID"),
                                NombreEmpresa = reader.GetString("NombreEmpresa")
                            });
                        }
                    }
                }
            }
            return empresas;
        }

        public List<UsuarioModel> ObtenerUsuarios()
        {
            var usuarios = new List<UsuarioModel>();
            using (var conn = new SqlConnection(connectionString))
            {
                using (var cmd = new SqlCommand("SELECT UsuarioID, NombreUsuario FROM Usuario", conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            usuarios.Add(new UsuarioModel
                            {
                                UsuarioID = reader.GetInt32("UsuarioID"),
                                NombreUsuario = reader.GetString("NombreUsuario")
                            });
                        }
                    }
                }
            }
            return usuarios;
        }

        public ProjectModel ObtenerProyectoPorId(int id)
        {
            ProjectModel proyecto = null;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand("sp_ObtenerProyectoPorId", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@ProyectoID", id);
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            proyecto = new ProjectModel
                            {
                                ProyectoID = reader.GetInt32("ProyectoID"),
                                NombreProyecto = reader.GetString("NombreProyecto"),
                                Descripcion = reader.IsDBNull("Descripcion") ? "" : reader.GetString("Descripcion"),
                                EmpresaID = reader.GetInt32("EmpresaID"),
                                UsuarioID = reader.GetInt32("UsuarioID"),
                                FechaCreacion = reader.GetDateTime("FechaCreacion"),
                                FechaFin = reader.IsDBNull("FechaFin") ? (DateTime?)null : reader.GetDateTime("FechaFin"),
                                Estado = reader.IsDBNull("Estado") ? "Planeado" : reader.GetString("Estado")
                            };
                        }
                    }
                }
            }
            return proyecto;
        }

        // Actualizar proyecto
        public int ActualizarProyecto(ProjectModel proyecto)
        {
            int filasAfectadas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand("sp_ActualizarProyecto", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@ProyectoID", proyecto.ProyectoID);
                    command.Parameters.AddWithValue("@NombreProyecto", proyecto.NombreProyecto);
                    command.Parameters.AddWithValue("@Descripcion", proyecto.Descripcion);
                    command.Parameters.AddWithValue("@EmpresaID", proyecto.EmpresaID);
                    command.Parameters.AddWithValue("@UsuarioID", proyecto.UsuarioID);
                    command.Parameters.AddWithValue("@FechaCreacion", proyecto.FechaCreacion);
                    command.Parameters.AddWithValue("@FechaFin", proyecto.FechaFin.HasValue ? (object)proyecto.FechaFin.Value : DBNull.Value);
                    command.Parameters.AddWithValue("@Estado", proyecto.Estado);

                    try
                    {
                        connection.Open();
                        filasAfectadas = command.ExecuteNonQuery();
                        if (filasAfectadas == 0)
                        {
                            try
                            {
                                var log = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ActualizarProyecto afectó 0 filas. ProyectoID={proyecto.ProyectoID}, Nombre={proyecto.NombreProyecto}, EmpresaID={proyecto.EmpresaID}, UsuarioID={proyecto.UsuarioID}, FechaCreacion={proyecto.FechaCreacion}, FechaFin={proyecto.FechaFin}, Estado={proyecto.Estado}\n";
                                System.IO.Directory.CreateDirectory("logs");
                                System.IO.File.AppendAllText("logs/db-updates.log", log);
                            }
                            catch { /* no bloquear por logging */ }
                        }
                    }
                    catch (Exception ex)
                    {
                        try
                        {
                            var err = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Error en ActualizarProyecto: {ex.Message}\nStack: {ex.StackTrace}\nParametros: ProyectoID={proyecto.ProyectoID}, Nombre={proyecto.NombreProyecto}, EmpresaID={proyecto.EmpresaID}, UsuarioID={proyecto.UsuarioID}, FechaCreacion={proyecto.FechaCreacion}, FechaFin={proyecto.FechaFin}, Estado={proyecto.Estado}\n";
                            System.IO.Directory.CreateDirectory("logs");
                            System.IO.File.AppendAllText("logs/db-updates.log", err);
                        }
                        catch { }
                        throw;
                    }
                }
            }
            return filasAfectadas;
        }

        // Eliminar proyecto
        public int EliminarProyecto(int proyectoID)
        {
            int filasAfectadas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand("sp_EliminarProyecto", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@ProyectoID", proyectoID);
                    connection.Open();
                    filasAfectadas = command.ExecuteNonQuery();
                }
            }
            return filasAfectadas;
        }

        // Verificar duplicidad al editar  
        public bool ExisteProyectoConNombreDiferenteId(string nombreProyecto, int proyectoID)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand("sp_ExisteProyectoConNombreDiferenteId", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@NombreProyecto", nombreProyecto);
                    command.Parameters.AddWithValue("@ProyectoID", proyectoID);
                    connection.Open();
                    int count = (int)command.ExecuteScalar();
                    return count > 0;
                }
            }
        }

        public int CrearUsuario(UserModel usuario)
        {
            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_CrearUsuario", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@NombreUsuario", usuario.NombreUsuario);
                    cmd.Parameters.AddWithValue("@Correo", usuario.Correo);
                    cmd.Parameters.AddWithValue("@ContrasenaHash", usuario.ContrasenaHash);
                    cmd.Parameters.AddWithValue("@RolID", usuario.RolID);
                    cmd.Parameters.AddWithValue("@EmpresaID", usuario.EmpresaID ?? (object)DBNull.Value);

                    connection.Open();
                    filas = cmd.ExecuteNonQuery();
                }
            }
            return filas;
        }

        public int ActualizarUsuario(UserModel usuario)
        {
            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ActualizarUsuario", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UsuarioID", usuario.UsuarioID);
                    cmd.Parameters.AddWithValue("@NombreUsuario", usuario.NombreUsuario);
                    cmd.Parameters.AddWithValue("@Correo", usuario.Correo);
                    cmd.Parameters.AddWithValue("@Estado", usuario.Estado ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@RolID", usuario.RolID);
                    cmd.Parameters.AddWithValue("@EmpresaID", usuario.EmpresaID ?? (object)DBNull.Value);

                    connection.Open();
                    filas = cmd.ExecuteNonQuery();
                }
            }
            return filas;
        }

        public int ActualizarRolUsuario(int usuarioID, int rolID)
        {
            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ActualizarRolUsuario", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UsuarioID", usuarioID);
                    cmd.Parameters.AddWithValue("@RolID", rolID);

                    connection.Open();
                    filas = cmd.ExecuteNonQuery();
                }
            }
            return filas;
        }

        public UserModel ValidarUsuario(string correo, string contrasena)
        {
            UserModel usuario = null;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ValidarLogin", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Correo", correo);
                    cmd.Parameters.AddWithValue("@Contrasena", contrasena);

                    connection.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            usuario = new UserModel
                            {
                                UsuarioID = reader.GetInt32(reader.GetOrdinal("UsuarioID")),
                                NombreUsuario = reader.GetString(reader.GetOrdinal("NombreUsuario")),
                                Correo = reader.GetString(reader.GetOrdinal("Correo")),
                                RolID = reader.GetInt32(reader.GetOrdinal("RolID")),
                                Estado = reader.IsDBNull(reader.GetOrdinal("Estado")) ? (bool?)null : reader.GetBoolean(reader.GetOrdinal("Estado"))
                            };
                        }
                    }
                }
            }
            return usuario;
        }
        public bool SolicitarRestablecerContrasena(string correo)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_SolicitarRestablecerContrasena", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Correo", correo);

                    // Parámetro de salida para saber si el correo existe
                    var existeCorreoParam = new SqlParameter("@Existe", SqlDbType.Bit)
                    {
                        Direction = ParameterDirection.Output
                    };
                    cmd.Parameters.Add(existeCorreoParam);

                    connection.Open();
                    cmd.ExecuteNonQuery();

                    return (bool)existeCorreoParam.Value;
                }
            }
        }

        public List<TaskModel> ObtenerTareasPorProyecto(int proyectoID)
        {
            var tareas = new List<TaskModel>();
            using (var connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ConsultarTareasPorProyecto", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@ProyectoID", proyectoID);

                    connection.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            TaskModel tarea = new TaskModel
                            {
                                TareaID = reader.GetInt32("TareaID"),
                                NombreTarea = reader.GetString("NombreTarea"),
                                Descripcion = reader.IsDBNull("Descripcion") ? "" : reader.GetString("Descripcion"),
                                Estado = reader.GetString("Estado"),
                                FechaLimite = reader.IsDBNull("FechaLimite") ? (DateTime?)null : reader.GetDateTime("FechaLimite"),
                                ProyectoID = reader.GetInt32("ProyectoID"),
                                NombreProyecto = reader.IsDBNull("NombreProyecto") ? "" : reader.GetString("NombreProyecto"),
                                UsuarioID = reader.GetInt32("UsuarioID"),
                                Responsable = reader.IsDBNull("Responsable") ? "Sin asignar" : reader.GetString("Responsable"),
                                FechaCreacion = reader.IsDBNull("FechaCreacion") ? (DateTime?)null : reader.GetDateTime("FechaCreacion")
                            };

                            // Formatear fechas
                            tarea.FechaCreacionFormateada = tarea.FechaCreacion?.ToString("dd/MM/yyyy") ?? "N/A";
                            tarea.FechaLimiteFormateada = tarea.FechaLimite?.ToString("dd/MM/yyyy") ?? "N/A";

                            tareas.Add(tarea);
                        }
                    }
                }
            }
            return tareas;
        }

        public List<TaskModel> ConsultarTareas()
        {
            var tareas = new List<TaskModel>();
            using (var connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ConsultarTareas", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure; // IMPORTANTE: ejecutar SP
                    connection.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            TaskModel tarea = new TaskModel
                            {
                                TareaID = reader.GetInt32(reader.GetOrdinal("TareaID")),
                                NombreTarea = reader.IsDBNull(reader.GetOrdinal("NombreTarea")) ? "" : reader.GetString(reader.GetOrdinal("NombreTarea")),
                                Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? "" : reader.GetString(reader.GetOrdinal("Descripcion")),
                                Estado = reader.IsDBNull(reader.GetOrdinal("Estado")) ? "Pendiente" : reader.GetString(reader.GetOrdinal("Estado")),
                                FechaLimite = reader.IsDBNull(reader.GetOrdinal("FechaLimite")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FechaLimite")),
                                ProyectoID = reader.GetInt32(reader.GetOrdinal("ProyectoID")),
                                NombreProyecto = reader.IsDBNull(reader.GetOrdinal("NombreProyecto")) ? "Sin Proyecto" : reader.GetString(reader.GetOrdinal("NombreProyecto")),
                                UsuarioID = reader.GetInt32(reader.GetOrdinal("UsuarioID")),
                                Responsable = reader.IsDBNull(reader.GetOrdinal("Responsable")) ? "Sin asignar" : reader.GetString(reader.GetOrdinal("Responsable")),
                                FechaCreacion = reader.IsDBNull(reader.GetOrdinal("FechaCreacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FechaCreacion"))
                            };
                            tarea.FechaCreacionFormateada = tarea.FechaCreacion?.ToString("dd/MM/yyyy") ?? "N/A";
                            tarea.FechaLimiteFormateada = tarea.FechaLimite?.ToString("dd/MM/yyyy") ?? "N/A";
                            tareas.Add(tarea);
                        }
                    }
                }
            }
            return tareas;
        }
        public int CrearTarea(TaskModel taskModel)
        {
            // Verificación de similitud antes de crear
            var similar = BuscarTareaSimilarEnProyecto(taskModel);
            if (similar != null)
            {
                // -2 indica potencial duplicado similar
                return -2;
            }

            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_CrearTarea", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@NombreTarea", taskModel.NombreTarea);
                    cmd.Parameters.AddWithValue("@Descripcion", taskModel.Descripcion);
                    cmd.Parameters.AddWithValue("@Estado", taskModel.Estado);
                    cmd.Parameters.AddWithValue("@FechaLimite", taskModel.FechaLimite);
                    cmd.Parameters.AddWithValue("@ProyectoID", taskModel.ProyectoID);
                    cmd.Parameters.AddWithValue("@UsuarioID", taskModel.UsuarioID);

                    connection.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        filas = Convert.ToInt32(result);
                    }
                }
            }
            return filas;
        }

        public int ActualizarTarea(TaskModel taskModel)
        {
            // NOTE: No verificar duplicados al actualizar. La verificación de similitud
            // solo se aplica al crear nuevas tareas para evitar falsos positivos cuando
            // se edita una tarea existente.

            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ActualizarTarea", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@TareaID", taskModel.TareaID);
                    cmd.Parameters.AddWithValue("@NombreTarea", taskModel.NombreTarea);
                    cmd.Parameters.AddWithValue("@Descripcion", taskModel.Descripcion);
                    cmd.Parameters.AddWithValue("@Estado", taskModel.Estado);
                    cmd.Parameters.AddWithValue("@FechaLimite", taskModel.FechaLimite);
                    cmd.Parameters.AddWithValue("@ProyectoID", taskModel.ProyectoID);
                    cmd.Parameters.AddWithValue("@UsuarioID", taskModel.UsuarioID);
                    cmd.Parameters.AddWithValue("@UsuarioModificador", taskModel.UsuarioModificador);

                    connection.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        filas = Convert.ToInt32(result);
                    }
                }
            }
            return filas;
        }

        public List<NotificationModel> ConsultarNotificacionesPorUsuario(int UsuarioID)
        {
            var notificaciones = new List<NotificationModel>();
            using (var connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ConsultarNotificacionesPorUsuario", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UsuarioID", UsuarioID);

                    connection.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            NotificationModel notificacion = new NotificationModel
                            {
                                NotificacionID = reader.GetInt32("NotificacionID"),
                                UsuarioID = reader.GetInt32("UsuarioID"),
                                NombreUsuario = reader.GetString("NombreUsuario"),
                                Mensaje = reader.GetString("Mensaje"),
                                Leida = reader.GetBoolean("Leida"),
                                FechaCreacion = reader.GetDateTime("FechaCreacion"),
                            };

                            notificacion.FechaCreacionFormateada = notificacion.FechaCreacion.ToString("dd/MM/yyyy");

                            notificaciones.Add(notificacion);
                        }
                    }
                }
            }
            return notificaciones;
        }
        public List<HistorialModel> ObtenerHistorialPorUsuario(int UsuarioID)
        {
            var historiales = new List<HistorialModel>();
            using (var connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ObtenerHistorialPorUsuario", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UsuarioID", UsuarioID);

                    connection.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            HistorialModel historial = new HistorialModel
                            {
                                HistorialID = reader.GetInt32("HistorialID"),
                                Accion = reader.GetString("Accion"),
                                FechaAccion = reader.GetDateTime("FechaAccion"),
                            };

                            historial.FechaAccionFormateada = historial.FechaAccion.ToString("dd/MM/yyyy");

                            historiales.Add(historial);
                        }
                    }
                }
            }
            return historiales;
        }

        public bool MarcarNotificacionComoLeida(int NotificacionID)
        {
            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand("sp_MarcarNotificacionComoLeida", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@NotificacionID", NotificacionID);
                    connection.Open();
                    filas = command.ExecuteNonQuery();
                }
            }
            return filas > 0;
        }

        public List<string> ObtenerPredicciones(string termino, int? proyectoId = null, int? usuarioId = null, int limite = 10)
        {
            var resultados = new List<string>();
            if (string.IsNullOrWhiteSpace(termino)) return resultados;

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_ObtenerPrediccionesDescripcion", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Term", termino);
                cmd.Parameters.AddWithValue("@ProyectoId", (object?)proyectoId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UsuarioId", (object?)usuarioId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Limite", limite);

                connection.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        resultados.Add(reader.GetString(0));
                    }
                }
            }
            return resultados;
        }

        public void GuardarOActualizarPrediccion(string descripcion, int? proyectoId = null, int? usuarioId = null)
        {
            if (string.IsNullOrWhiteSpace(descripcion)) return;

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_GuardarOActualizarPrediccion", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Descripcion", descripcion);
                cmd.Parameters.AddWithValue("@ProyectoId", (object?)proyectoId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UsuarioId", (object?)usuarioId ?? DBNull.Value);

                connection.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public int CrearComentario(DTOCrearComentario CommentModel)
        {
            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_CrearComentario", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@TareaID", CommentModel.TareaID);
                    cmd.Parameters.AddWithValue("@Contenido", CommentModel.Contenido);
                    cmd.Parameters.AddWithValue("@UsuarioID", CommentModel.UsuarioID);

                    connection.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        filas = Convert.ToInt32(result);
                    }
                }
            }
            return filas;
        }
        public List<ComentarioModel> ConsultarComentarios(int TareaID)
        {
            var comentarios = new List<ComentarioModel>();
            using (var connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_ConsultarComentarios", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@TareaID", TareaID);
                    connection.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            ComentarioModel tarea = new ComentarioModel
                            {
                                ComentarioID = reader.GetInt32("ComentarioID"),
                                Contenido = reader.GetString("Contenido"),
                                FechaCreacion = reader.GetDateTime("FechaCreacion"),
                                TareaID = reader.GetInt32("TareaID"),
                                NombreTarea = reader.GetString("NombreTarea"),
                                UsuarioID = reader.GetInt32("UsuarioID"),
                                NombreUsuario = reader.GetString("NombreUsuario")
                            };
                            if (tarea.FechaCreacion.HasValue)
                            {
                                tarea.FechaCreacionFormateada = tarea.FechaCreacion.Value.ToString("dd/MM/yyyy");
                            }
                            else
                            {
                                tarea.FechaCreacionFormateada = "N/A";
                            }
                            comentarios.Add(tarea);
                        }
                    }
                }
            }
            return comentarios;
        }

        public void CrearNotificacionesVencidas(int UsuarioID)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand cmd = new SqlCommand("sp_CrearNotificacionesTareaVencida", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@UsuarioID", UsuarioID);

                    connection.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<CompanyModel> ObtenerEmpresasCompleto()
        {
            List<CompanyModel> empresas = new List<CompanyModel>();
            string storedProcedureName = "sp_ConsultarEmpresas";
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            CompanyModel empresa = new CompanyModel
                            {
                                EmpresaID = reader.GetInt32(reader.GetOrdinal("EmpresaID")),
                                NombreEmpresa = reader.GetString(reader.GetOrdinal("NombreEmpresa")),
                                Contacto = reader.IsDBNull(reader.GetOrdinal("Contacto"))
                                           ? null
                                           : reader.GetString(reader.GetOrdinal("Contacto")),
                                UsuarioID = reader.IsDBNull(reader.GetOrdinal("UsuarioID"))
                                            ? (int?)null
                                            : reader.GetInt32(reader.GetOrdinal("UsuarioID")),
                                FechaCreacion = reader.GetDateTime(reader.GetOrdinal("FechaCreacion"))
                            };
                            empresas.Add(empresa);
                        }
                    }
                }
            }
            return empresas;
        }

        public CompanyModel ObtenerEmpresaPorId(int empresaID)
        {
            CompanyModel empresa = null;
            string storedProcedureName = "sp_ObtenerEmpresaPorId";
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@EmpresaID", empresaID);
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            empresa = new CompanyModel
                            {
                                EmpresaID = reader.GetInt32("EmpresaID"),
                                NombreEmpresa = reader.GetString("NombreEmpresa"),
                                Contacto = reader.IsDBNull("Contacto") ? null : reader.GetString("Contacto"),
                                UsuarioID = reader.IsDBNull("UsuarioID") ? (int?)null : reader.GetInt32("UsuarioID"),
                                FechaCreacion = reader.GetDateTime("FechaCreacion")
                            };
                        }
                    }
                }
            }
            return empresa;
        }

        public int CrearEmpresa(CompanyModel empresa)
        {
            int filasAfectadas = 0;
            string storedProcedureName = "sp_CrearEmpresa";
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@NombreEmpresa", empresa.NombreEmpresa);
                    command.Parameters.AddWithValue("@Contacto", (object)empresa.Contacto ?? DBNull.Value);
                    command.Parameters.AddWithValue("@UsuarioID", (object)empresa.UsuarioID ?? DBNull.Value);
                    command.Parameters.AddWithValue("@FechaCreacion", DateTime.Now);
                    connection.Open();
                    filasAfectadas = command.ExecuteNonQuery();
                }
            }
            return filasAfectadas;
        }

        public int ActualizarEmpresa(CompanyModel empresa)
        {
            int filasAfectadas = 0;
            string storedProcedureName = "sp_ActualizarEmpresa";
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@EmpresaID", empresa.EmpresaID);
                    command.Parameters.AddWithValue("@NombreEmpresa", empresa.NombreEmpresa);
                    command.Parameters.AddWithValue("@Contacto", (object)empresa.Contacto ?? DBNull.Value);
                    command.Parameters.AddWithValue("@UsuarioID", (object)empresa.UsuarioID ?? DBNull.Value);
                    connection.Open();
                    filasAfectadas = command.ExecuteNonQuery();
                }
            }
            return filasAfectadas;
        }

        public int EliminarEmpresa(int empresaID)
        {
            int filasAfectadas = 0;
            string storedProcedureName = "sp_EliminarEmpresa";
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@EmpresaID", empresaID);
                    connection.Open();
                    filasAfectadas = command.ExecuteNonQuery();
                }
            }
            return filasAfectadas;
        }

        // Verificar si ya existe una empresa con ese nombre
        public bool ExisteEmpresaPorNombre(string nombreEmpresa)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string storedProcedureName = "sp_ExisteEmpresaPorNombre";
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@NombreEmpresa", nombreEmpresa ?? (object)DBNull.Value);
                    connection.Open();
                    int count = (int)command.ExecuteScalar();
                    return count > 0;
                }
            }
        }

        // Verificar duplicidad al editar
        public bool ExisteEmpresaConNombreDiferenteId(string nombreEmpresa, int empresaID)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string storedProcedureName = "sp_ExisteEmpresaConNombreDiferenteId";
                using (SqlCommand command = new SqlCommand(storedProcedureName, connection))
                {
                    command.CommandType = CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@NombreEmpresa", nombreEmpresa);
                    command.Parameters.AddWithValue("@EmpresaID", empresaID);
                    connection.Open();
                    int count = (int)command.ExecuteScalar();
                    return count > 0;
                }
            }
        }

        public int EditarComentario(DTOEditarComentario comentario)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                using (var cmd = new SqlCommand("sp_EditarComentario", connection))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@ComentarioID", comentario.ComentarioID);
                    cmd.Parameters.AddWithValue("@Contenido", comentario.Contenido); // <-- aquí

                    connection.Open();

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int resultado = reader.GetInt32(reader.GetOrdinal("Resultado"));
                            string mensaje = reader.GetString(reader.GetOrdinal("Mensaje"));
                            Console.WriteLine(mensaje);
                            return resultado;
                        }
                    }
                }
            }
            return 0;
        }

        public int EliminarComentario(int comentarioID)
        {
            int filas = 0;
            using (var connection = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand("sp_EliminarComentario", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ComentarioID", comentarioID);
                connection.Open();
                filas = cmd.ExecuteNonQuery();
            }
            return filas;
        }

        private static string NormalizarTexto(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            var lower = input.ToLowerInvariant();
            // quitar acentos básicos
            lower = lower
                .Replace("á", "a").Replace("é", "e").Replace("í", "i")
                .Replace("ó", "o").Replace("ú", "u").Replace("ü", "u")
                .Replace("ñ", "n");
            // eliminar no alfanumérico y colapsar espacios
            lower = Regex.Replace(lower, @"[^a-z0-9\s]", " ");
            lower = Regex.Replace(lower, @"\s+", " ").Trim();
            return lower;
        }

        private static double JaccardTokens(string a, string b)
        {
            var ta = NormalizarTexto(a).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().ToHashSet();
            var tb = NormalizarTexto(b).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().ToHashSet();
            if (ta.Count == 0 && tb.Count == 0) return 1.0;
            if (ta.Count == 0 || tb.Count == 0) return 0.0;
            var inter = ta.Intersect(tb).Count();
            var union = ta.Count + tb.Count - inter;
            return union == 0 ? 0.0 : (double)inter / union;
        }

        private static bool EsSimilar(string tituloA, string descA, string tituloB, string descB, double umbralTitulo = 0.75, double umbralDesc = 0.6)
        {
            // Coincidencia directa o inclusión
            var na = NormalizarTexto(tituloA);
            var nb = NormalizarTexto(tituloB);
            if (string.Equals(na, nb, StringComparison.Ordinal)) return true;
            if (!string.IsNullOrEmpty(na) && !string.IsNullOrEmpty(nb) && (na.Contains(nb) || nb.Contains(na))) return true;

            var scoreTitulo = JaccardTokens(tituloA ?? "", tituloB ?? "");
            var scoreDesc = JaccardTokens(descA ?? "", descB ?? "");

            // si el título es suficientemente similar o títulos medianos pero descripción también similar
            if (scoreTitulo >= umbralTitulo) return true;
            if (scoreTitulo >= (umbralTitulo - 0.15) && scoreDesc >= umbralDesc) return true;
            return false;
        }

        public TaskModel BuscarTareaSimilarEnProyecto(TaskModel candidata)
        {
            // Carga tareas del proyecto y compara
            var existentes = ObtenerTareasPorProyecto(candidata.ProyectoID);
            foreach (var t in existentes)
            {
                // Ignorar la misma tarea al actualizar
                if (candidata.TareaID != 0 && t.TareaID == candidata.TareaID) continue;

                if (EsSimilar(candidata.NombreTarea, candidata.Descripcion, t.NombreTarea, t.Descripcion))
                {
                    return t;
                }
            }
            return null;
        }

        public List<TaskModel> ObtenerSugerenciasTareas(int? usuarioID = null, int? proyectoID = null, string terminoBusqueda = "", int limite = 5)
        {
            var tareasSugeridas = new List<TaskModel>();

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_ObtenerSugerenciasTareas", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UsuarioID", (object?)usuarioID ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ProyectoID", (object?)proyectoID ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TerminoBusqueda", terminoBusqueda ?? string.Empty);
                cmd.Parameters.AddWithValue("@Limite", limite);

                connection.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        TaskModel tarea = new TaskModel
                        {
                            TareaID = reader.GetInt32("TareaID"),
                            NombreTarea = reader.GetString("NombreTarea"),
                            Descripcion = reader.IsDBNull("Descripcion") ? "" : reader.GetString("Descripcion"),
                            Estado = reader.IsDBNull("Estado") ? "" : reader.GetString("Estado"),
                            ProyectoID = reader.GetInt32("ProyectoID"),
                            NombreProyecto = reader.IsDBNull("NombreProyecto") ? "" : reader.GetString("NombreProyecto"),
                            UsuarioID = reader.GetInt32("UsuarioID"),
                            Responsable = reader.IsDBNull("Responsable") ? "Sin asignar" : reader.GetString("Responsable"),
                            FechaCreacion = reader.IsDBNull("FechaCreacion") ? (DateTime?)null : reader.GetDateTime("FechaCreacion")
                        };

                        if (tarea.FechaCreacion.HasValue)
                            tarea.FechaCreacionFormateada = tarea.FechaCreacion.Value.ToString("dd/MM/yyyy");

                        tareasSugeridas.Add(tarea);
                    }
                }
            }

            return tareasSugeridas;
        }

        // Métodos relacionados con Slack (almacenamiento simple en BD)
        public int GuardarSlackConfig(Kantoo.Models.SlackConfig cfg)
        {
            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string sql = "INSERT INTO SlackConfig (Name, WebhookUrl, BotToken, Channel, CreatedAt) VALUES (@Name,@WebhookUrl,@BotToken,@Channel,@CreatedAt)";
                using (SqlCommand cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@Name", (object)cfg.Name ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@WebhookUrl", (object)cfg.WebhookUrl ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@BotToken", (object)cfg.BotToken ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Channel", (object)cfg.Channel ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@CreatedAt", cfg.CreatedAt);
                    connection.Open();
                    filas = cmd.ExecuteNonQuery();
                }
            }
            return filas;
        }

        public Kantoo.Models.SlackConfig ObtenerUltimaSlackConfig()
        {
            Kantoo.Models.SlackConfig cfg = null;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string sql = "SELECT TOP 1 Id, Name, WebhookUrl, BotToken, Channel, CreatedAt FROM SlackConfig ORDER BY CreatedAt DESC";
                using (SqlCommand cmd = new SqlCommand(sql, connection))
                {
                    connection.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            cfg = new Kantoo.Models.SlackConfig
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                WebhookUrl = reader.IsDBNull(reader.GetOrdinal("WebhookUrl")) ? null : reader.GetString(reader.GetOrdinal("WebhookUrl")),
                                BotToken = reader.IsDBNull(reader.GetOrdinal("BotToken")) ? null : reader.GetString(reader.GetOrdinal("BotToken")),
                                Channel = reader.IsDBNull(reader.GetOrdinal("Channel")) ? null : reader.GetString(reader.GetOrdinal("Channel")),
                                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                            };
                        }
                    }
                }
            }
            return cfg;
        }

        public int RegistrarErrorSlack(int slackConfigId, string mensaje, string detalle)
        {
            int filas = 0;
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                string sql = "INSERT INTO SlackErrors (SlackConfigId, Mensaje, Detalle, CreatedAt) VALUES (@SlackConfigId,@Mensaje,@Detalle,@CreatedAt)";
                using (SqlCommand cmd = new SqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@SlackConfigId", slackConfigId);
                    cmd.Parameters.AddWithValue("@Mensaje", (object)mensaje ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Detalle", (object)detalle ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@CreatedAt", DateTime.Now);
                    connection.Open();
                    filas = cmd.ExecuteNonQuery();
                }
            }
            return filas;
        }

        public List<Kantoo.Models.SlackErrorModel> ObtenerErroresSlack(int? top = null)
        {
            var lista = new List<Kantoo.Models.SlackErrorModel>();
            using var conn = new SqlConnection(connectionString);
            var sql = "SELECT Id, SlackConfigId, Mensaje, Detalle, CreatedAt FROM SlackErrors ORDER BY CreatedAt DESC" + (top.HasValue ? " OFFSET 0 ROWS FETCH NEXT " + top.Value + " ROWS ONLY" : "");
            using var cmd = new SqlCommand(sql, conn);
            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new Kantoo.Models.SlackErrorModel
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    SlackConfigId = reader.IsDBNull(reader.GetOrdinal("SlackConfigId")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("SlackConfigId")),
                    Mensaje = reader.IsDBNull(reader.GetOrdinal("Mensaje")) ? string.Empty : reader.GetString(reader.GetOrdinal("Mensaje")),
                    Detalle = reader.IsDBNull(reader.GetOrdinal("Detalle")) ? string.Empty : reader.GetString(reader.GetOrdinal("Detalle")),
                    CreatedAt = reader.IsDBNull(reader.GetOrdinal("CreatedAt")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                });
            }
            return lista;
        }

        // Obtener todas las tareas (uso general)
        public List<TaskModel> ObtenerTodasLasTareas()
        {
            var tareas = new List<TaskModel>();
            using (var connection = new SqlConnection(connectionString))
            {
                var query = @"
            SELECT 
                t.TareaID,
                t.ProyectoID,
                t.NombreTarea,
                t.Descripcion,
                t.FechaLimite,
                t.FechaCreacion,
                t.Estado,
                t.UsuarioID
            FROM Tarea t";

                using (var command = new SqlCommand(query, connection))
                {
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tareas.Add(new TaskModel
                            {
                                TareaID = reader.GetInt32(reader.GetOrdinal("TareaID")),
                                ProyectoID = reader.GetInt32(reader.GetOrdinal("ProyectoID")),
                                NombreTarea = reader.IsDBNull(reader.GetOrdinal("NombreTarea")) ? string.Empty : reader.GetString(reader.GetOrdinal("NombreTarea")),
                                Descripcion = reader.IsDBNull(reader.GetOrdinal("Descripcion")) ? string.Empty : reader.GetString(reader.GetOrdinal("Descripcion")),
                                FechaLimite = reader.IsDBNull(reader.GetOrdinal("FechaLimite")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FechaLimite")),
                                FechaCreacion = reader.IsDBNull(reader.GetOrdinal("FechaCreacion")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("FechaCreacion")),
                                Estado = reader.IsDBNull(reader.GetOrdinal("Estado")) ? string.Empty : reader.GetString(reader.GetOrdinal("Estado")),
                                UsuarioID = reader.IsDBNull(reader.GetOrdinal("UsuarioID")) ? 0 : reader.GetInt32(reader.GetOrdinal("UsuarioID"))
                            });
                        }
                    }
                }
            }
            return tareas;
        }

        // Historial
        public void RegistrarHistorial(int proyectoId, string accion, string nombreUsuario)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                // Guardar el historial en la tabla "Historial" (la consulta de lectura usa esta tabla).
                // Usar FechaAccion como nombre de columna para que coincida con la consulta de obtención.
                var query = @"
            INSERT INTO Historial (ProyectoID, Accion, FechaAccion, NombreUsuario)
            VALUES (@ProyectoID, @Accion, GETDATE(), @NombreUsuario)";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ProyectoID", proyectoId);
                    command.Parameters.AddWithValue("@Accion", accion);
                    command.Parameters.AddWithValue("@NombreUsuario", nombreUsuario ?? (object)DBNull.Value);

                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
        }

        public void RegistrarHistorial(int proyectoId, int usuarioId, string accion)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                var command = new SqlCommand("sp_RegistrarHistorial", connection)
                {
                    CommandType = CommandType.StoredProcedure
                };

                command.Parameters.AddWithValue("@ProyectoID", proyectoId);
                command.Parameters.AddWithValue("@UsuarioID", usuarioId);
                command.Parameters.AddWithValue("@Accion", accion);

                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        public List<HistorialModel> ObtenerHistorialPorProyecto(int proyectoId)
        {
            var historial = new List<HistorialModel>();
            using (var connection = new SqlConnection(connectionString))
            {
                // Intentar leer desde ambas fuentes posibles (Historial o ProjectHistory) para compatibilidad
                var query = @"
SELECT HistorialID, ProyectoID, Accion, FechaAccion, NombreUsuario
FROM Historial
WHERE ProyectoID = @ProyectoID
UNION ALL
SELECT ISNULL(PH.HistorialID, 0) AS HistorialID, PH.ProyectoID, PH.Accion, PH.FechaCambio AS FechaAccion, PH.UsuarioResponsable AS NombreUsuario
FROM ProjectHistory PH
WHERE PH.ProyectoID = @ProyectoID
ORDER BY FechaAccion DESC";

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@ProyectoID", proyectoId);
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var item = new HistorialModel
                            {
                                HistorialID = reader.IsDBNull(reader.GetOrdinal("HistorialID")) ? 0 : reader.GetInt32(reader.GetOrdinal("HistorialID")),
                                ProyectoID = reader.IsDBNull(reader.GetOrdinal("ProyectoID")) ? 0 : reader.GetInt32(reader.GetOrdinal("ProyectoID")),
                                Accion = reader.IsDBNull(reader.GetOrdinal("Accion")) ? string.Empty : reader.GetString(reader.GetOrdinal("Accion")),
                                FechaAccion = reader.IsDBNull(reader.GetOrdinal("FechaAccion")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("FechaAccion")),
                                NombreUsuario = reader.IsDBNull(reader.GetOrdinal("NombreUsuario")) ? null : reader.GetString(reader.GetOrdinal("NombreUsuario"))
                            };

                            item.FechaAccionFormateada = item.FechaAccion == DateTime.MinValue ? "N/A" : item.FechaAccion.ToString("dd/MM/yyyy HH:mm:ss");
                            historial.Add(item);
                        }
                    }
                }
            }
            return historial;

        }
        
        /// <summary>
        /// Registra un commit relacionado a una tarea (si existe la tabla TaskCommits en la BD).
        /// No lanza excepciones hacia el controlador, devuelve true si se insertó al menos una fila.
        /// </summary>
        public bool RegistrarCommitTarea(int tareaId, string commitHash, string mensaje, string url, string autor)
        {
            try
            {
                using (var connection = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand("INSERT INTO TaskCommits (TareaID, CommitHash, Mensaje, Url, Autor, Fecha) VALUES (@TareaID,@CommitHash,@Mensaje,@Url,@Autor, GETDATE())", connection))
                {
                    cmd.Parameters.AddWithValue("@TareaID", tareaId);
                    cmd.Parameters.AddWithValue("@CommitHash", (object)commitHash ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Mensaje", (object)mensaje ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Url", (object)url ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Autor", (object)autor ?? DBNull.Value);

                    connection.Open();
                    int rows = cmd.ExecuteNonQuery();
                    return rows > 0;
                }
            }
            catch (Exception ex)
            {
                try
                {
                    System.IO.Directory.CreateDirectory("logs");
                    System.IO.File.AppendAllText("logs/git-webhook.log", $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Error registrar commit: {ex.Message}\nMensaje: {mensaje}\n\n");
                }
                catch { }
                return false;
            }
        }
    }
}
