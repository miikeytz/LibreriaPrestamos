using System;
using System.Collections.Generic;
using System.Text;
using MySqlConnector;

namespace LibreriaPrestamos
{
    // =====================================================
    //  MODELOS
    // =====================================================
    public class Persona
    {
        public int Id;
        public string Nombre;
        public string Apellido;
        public DateTime? FechaNacimiento;
        public string Ciudad;
        public bool Activo;
    }

    public class Libro
    {
        public int Id;
        public string Titulo;
        public string Autor;
        public int Anio;
        public int NumPaginas;
        public string Genero;
    }

    public class Prestamo
    {
        public int Id;
        public int IdPersona;
        public int IdLibro;
        public DateTime FechaPrestamo;
        public DateTime? FechaDevolucion;
        public string Estado;          // Prestado, Retrasado, Devuelto
        public string NombrePersona;   // solo para mostrar (viene del JOIN)
        public string TituloLibro;     // solo para mostrar (viene del JOIN)
    }

    // Datos que reciben los 5 árboles
    public class DatosPrestamo
    {
        public int Edad;
        public int PrestamosTotales;
        public int PrestamosRetrasados;
        public int PrestamosActivos;
        public int NumPaginas;
        public string Genero;
    }

    // =====================================================
    //  ÁRBOL DE DECISIÓN (estructura simple)
    // =====================================================
    public class Nodo
    {
        public string Pregunta;
        public Func<DatosPrestamo, bool> Condicion;
        public Nodo Si;
        public Nodo No;
        public bool? Resultado; // solo las hojas lo tienen

        public bool EsHoja { get { return Resultado.HasValue; } }

        public static Nodo Hoja(bool resultado)
        {
            return new Nodo { Resultado = resultado };
        }

        public static Nodo Decision(string pregunta, Func<DatosPrestamo, bool> condicion, Nodo si, Nodo no)
        {
            return new Nodo { Pregunta = pregunta, Condicion = condicion, Si = si, No = no };
        }
    }

    public static class Arbol
    {
        // Recorre el árbol desde la raíz hasta una hoja
        public static bool Evaluar(Nodo nodo, DatosPrestamo datos)
        {
            while (!nodo.EsHoja)
            {
                nodo = nodo.Condicion(datos) ? nodo.Si : nodo.No;
            }
            return nodo.Resultado.Value;
        }
    }

    // =====================================================
    //  LOS 5 ÁRBOLES  (true = se devuelve, false = no se devuelve)
    // =====================================================
    public static class ArbolesPrestamo
    {
        static readonly HashSet<string> GenerosDensos = new HashSet<string>
        {
            "Filosofía", "Novela filosófica", "Ficción filosófica",
            "Ciencia", "Tecnología", "Psicología", "Historia",
            "Estrategia", "Política", "Novela histórica"
        };

        public static readonly string[] Nombres = new string[]
        {
            "Edad", "Historial de retrasos", "Préstamos activos",
            "Páginas del libro", "Género del libro"
        };

        public static Nodo ArbolEdad()
        {
            return Nodo.Decision("Edad >= 25?", d => d.Edad >= 25,
                Nodo.Hoja(true),
                Nodo.Decision("Edad >= 20?", d => d.Edad >= 20,
                    Nodo.Hoja(true),
                    Nodo.Hoja(false)));
        }

        public static Nodo ArbolRetrasos()
        {
            return Nodo.Decision("Tiene historial?", d => d.PrestamosTotales > 0,
                Nodo.Decision("Retrasos >= 30%?",
                    d => (double)d.PrestamosRetrasados / d.PrestamosTotales >= 0.3,
                    Nodo.Hoja(false),
                    Nodo.Hoja(true)),
                Nodo.Hoja(true));
        }

        public static Nodo ArbolActivos()
        {
            return Nodo.Decision("Activos >= 3?", d => d.PrestamosActivos >= 3,
                Nodo.Hoja(false),
                Nodo.Hoja(true));
        }

        public static Nodo ArbolPaginas()
        {
            return Nodo.Decision("Paginas >= 700?", d => d.NumPaginas >= 700,
                Nodo.Hoja(false),
                Nodo.Hoja(true));
        }

        public static Nodo ArbolGenero()
        {
            return Nodo.Decision("Genero denso?",
                d => d.Genero != null && GenerosDensos.Contains(d.Genero),
                Nodo.Hoja(false),
                Nodo.Hoja(true));
        }

        // Mismo orden que Nombres
        public static Nodo[] CrearTodos()
        {
            return new Nodo[]
            {
                ArbolEdad(), ArbolRetrasos(), ArbolActivos(),
                ArbolPaginas(), ArbolGenero()
            };
        }
    }

    // =====================================================
    //  VOTACIÓN POR MAYORÍA
    // =====================================================
    public class Veredicto
    {
        public bool[] Votos;
        public int VotosSi;
        public int VotosNo;
        public bool SeDevuelve;
    }

    public static class Votacion
    {
        public static Veredicto Evaluar(DatosPrestamo datos)
        {
            Nodo[] arboles = ArbolesPrestamo.CrearTodos();
            var v = new Veredicto();
            v.Votos = new bool[arboles.Length];

            for (int i = 0; i < arboles.Length; i++)
            {
                v.Votos[i] = Arbol.Evaluar(arboles[i], datos);
                if (v.Votos[i]) v.VotosSi++;
                else v.VotosNo++;
            }

            v.SeDevuelve = v.VotosSi > v.VotosNo;
            return v;
        }

        public static void Mostrar(Veredicto v)
        {
            for (int i = 0; i < v.Votos.Length; i++)
            {
                Console.WriteLine("  " + ArbolesPrestamo.Nombres[i] + ": " +
                    (v.Votos[i] ? "SE DEVUELVE" : "NO SE DEVUELVE"));
            }
            Console.WriteLine("  Votos a favor: " + v.VotosSi + " | en contra: " + v.VotosNo);
            Console.WriteLine("  VEREDICTO: " +
                (v.SeDevuelve ? "SE DEVOLVERÁ EL LIBRO" : "NO SE DEVOLVERÁ EL LIBRO"));
        }
    }

    // =====================================================
    //  CONEXIÓN Y REPOSITORIO (MySQL)
    // =====================================================
    public static class Conexion
    {
        // Ajusta usuario y contraseña a tu MySQL (XAMPP suele ser root sin contraseña)
        public static readonly string Cadena =
            "Server=127.0.0.1;Port=3306;Database=libreria;User ID=root;Password=;";

        public static MySqlConnection Abrir()
        {
            var con = new MySqlConnection(Cadena);
            con.Open();
            return con;
        }
    }

    public static class Repositorio
    {
        // ---------- Personas y libros (solo lectura) ----------
        public static Persona ObtenerPersona(int id)
        {
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand(
                "SELECT id, nombre, apellido, fecha_nacimiento, ciudad, activo " +
                "FROM personas WHERE id = @id", con))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    var p = new Persona();
                    p.Id = r.GetInt32("id");
                    p.Nombre = r.GetString("nombre");
                    p.Apellido = r.GetString("apellido");
                    p.FechaNacimiento = r.IsDBNull(r.GetOrdinal("fecha_nacimiento"))
                        ? (DateTime?)null : r.GetDateTime("fecha_nacimiento");
                    p.Ciudad = r.IsDBNull(r.GetOrdinal("ciudad")) ? null : r.GetString("ciudad");
                    p.Activo = r.IsDBNull(r.GetOrdinal("activo")) ? true : r.GetBoolean("activo");
                    return p;
                }
            }
        }

        public static Libro ObtenerLibro(int id)
        {
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand(
                "SELECT id, titulo, autor, anio, num_paginas, genero " +
                "FROM libros WHERE id = @id", con))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    var l = new Libro();
                    l.Id = r.GetInt32("id");
                    l.Titulo = r.GetString("titulo");
                    l.Autor = r.GetString("autor");
                    l.Anio = r.IsDBNull(r.GetOrdinal("anio")) ? 0 : r.GetInt32("anio");
                    l.NumPaginas = r.IsDBNull(r.GetOrdinal("num_paginas")) ? 0 : r.GetInt32("num_paginas");
                    l.Genero = r.IsDBNull(r.GetOrdinal("genero")) ? null : r.GetString("genero");
                    return l;
                }
            }
        }

        static int CalcularEdad(DateTime nacimiento)
        {
            DateTime hoy = DateTime.Today;
            int edad = hoy.Year - nacimiento.Year;
            if (nacimiento.Date > hoy.AddYears(-edad)) edad--;
            return edad;
        }

        // Arma los datos que reciben los 5 árboles
        public static DatosPrestamo ConstruirDatos(Persona persona, Libro libro)
        {
            var d = new DatosPrestamo();
            d.Edad = persona.FechaNacimiento.HasValue ? CalcularEdad(persona.FechaNacimiento.Value) : 0;
            d.NumPaginas = libro.NumPaginas;
            d.Genero = libro.Genero;

            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand(
                "SELECT COUNT(*), " +
                "COALESCE(SUM(estado = 'Retrasado'), 0), " +
                "COALESCE(SUM(estado IN ('Prestado','Retrasado')), 0) " +
                "FROM prestamos WHERE id_persona = @id", con))
            {
                cmd.Parameters.AddWithValue("@id", persona.Id);
                using (var r = cmd.ExecuteReader())
                {
                    r.Read();
                    d.PrestamosTotales = Convert.ToInt32(r.GetValue(0));
                    d.PrestamosRetrasados = Convert.ToInt32(r.GetValue(1));
                    d.PrestamosActivos = Convert.ToInt32(r.GetValue(2));
                }
            }
            return d;
        }

        // ---------- CRUD de préstamos ----------
        const string SelectPrestamo =
            "SELECT p.id, p.id_persona, p.id_libro, p.fecha_prestamo, p.fecha_devolucion, p.estado, " +
            "CONCAT(pe.nombre, ' ', pe.apellido) AS persona, l.titulo AS libro " +
            "FROM prestamos p " +
            "JOIN personas pe ON pe.id = p.id_persona " +
            "JOIN libros l ON l.id = p.id_libro ";

        static Prestamo LeerPrestamo(MySqlDataReader r)
        {
            var p = new Prestamo();
            p.Id = r.GetInt32("id");
            p.IdPersona = r.GetInt32("id_persona");
            p.IdLibro = r.GetInt32("id_libro");
            p.FechaPrestamo = r.GetDateTime("fecha_prestamo");
            p.FechaDevolucion = r.IsDBNull(r.GetOrdinal("fecha_devolucion"))
                ? (DateTime?)null : r.GetDateTime("fecha_devolucion");
            p.Estado = r.IsDBNull(r.GetOrdinal("estado")) ? "" : r.GetString("estado");
            p.NombrePersona = r.GetString("persona");
            p.TituloLibro = r.GetString("libro");
            return p;
        }

        // CREATE
        public static int CrearPrestamo(int idPersona, int idLibro)
        {
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand(
                "INSERT INTO prestamos (id_persona, id_libro, fecha_prestamo, fecha_devolucion, estado) " +
                "VALUES (@persona, @libro, @fecha, NULL, 'Prestado')", con))
            {
                cmd.Parameters.AddWithValue("@persona", idPersona);
                cmd.Parameters.AddWithValue("@libro", idLibro);
                cmd.Parameters.AddWithValue("@fecha", DateTime.Today);
                cmd.ExecuteNonQuery();
                return (int)cmd.LastInsertedId;
            }
        }

        // READ (lista de los últimos N)
        public static List<Prestamo> ListarPrestamos(int cantidad)
        {
            var lista = new List<Prestamo>();
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand(
                SelectPrestamo + "ORDER BY p.id DESC LIMIT @n", con))
            {
                cmd.Parameters.AddWithValue("@n", cantidad);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read()) lista.Add(LeerPrestamo(r));
                }
            }
            return lista;
        }

        // READ (uno por id)
        public static Prestamo ObtenerPrestamo(int id)
        {
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand(SelectPrestamo + "WHERE p.id = @id", con))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;
                    return LeerPrestamo(r);
                }
            }
        }

        // UPDATE (estado y fecha de devolución)
        public static bool ActualizarEstado(int id, string estado, DateTime? fechaDevolucion)
        {
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand(
                "UPDATE prestamos SET estado = @estado, fecha_devolucion = @fecha WHERE id = @id", con))
            {
                cmd.Parameters.AddWithValue("@estado", estado);
                cmd.Parameters.AddWithValue("@fecha",
                    fechaDevolucion.HasValue ? (object)fechaDevolucion.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@id", id);
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // DELETE
        public static bool EliminarPrestamo(int id)
        {
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand("DELETE FROM prestamos WHERE id = @id", con))
            {
                cmd.Parameters.AddWithValue("@id", id);
                return cmd.ExecuteNonQuery() > 0;
            }
        }
    }

    // =====================================================
    //  PROGRAMA (menú de consola)
    // =====================================================
    public class Program
    {
        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            bool salir = false;

            while (!salir)
            {
                Console.WriteLine();
                Console.WriteLine("===== PRÉSTAMOS DE LIBRERÍA =====");
                Console.WriteLine("1. Crear préstamo (con veredicto de los árboles)");
                Console.WriteLine("2. Listar últimos préstamos");
                Console.WriteLine("3. Buscar préstamo por id");
                Console.WriteLine("4. Actualizar estado de un préstamo");
                Console.WriteLine("5. Eliminar préstamo");
                Console.WriteLine("0. Salir");
                int opcion = LeerEntero("Opción: ");

                try
                {
                    switch (opcion)
                    {
                        case 1: CrearPrestamo(); break;
                        case 2: ListarPrestamos(); break;
                        case 3: BuscarPrestamo(); break;
                        case 4: ActualizarPrestamo(); break;
                        case 5: EliminarPrestamo(); break;
                        case 0: salir = true; break;
                        default: Console.WriteLine("Opción inválida."); break;
                    }
                }
                catch (MySqlException ex)
                {
                    Console.WriteLine("Error de base de datos: " + ex.Message);
                }
            }
        }

        // ---------- Acciones del menú ----------
        static void CrearPrestamo()
        {
            int idPersona = LeerEntero("Id de la persona: ");
            Persona persona = Repositorio.ObtenerPersona(idPersona);
            if (persona == null) { Console.WriteLine("No existe esa persona."); return; }
            if (!persona.Activo) { Console.WriteLine("La persona está inactiva."); return; }

            int idLibro = LeerEntero("Id del libro: ");
            Libro libro = Repositorio.ObtenerLibro(idLibro);
            if (libro == null) { Console.WriteLine("No existe ese libro."); return; }

            DatosPrestamo datos = Repositorio.ConstruirDatos(persona, libro);

            Console.WriteLine();
            Console.WriteLine("Persona: " + persona.Nombre + " " + persona.Apellido + " (" + datos.Edad + " años)");
            Console.WriteLine("Libro:   " + libro.Titulo + " (" + libro.NumPaginas + " págs., " + libro.Genero + ")");
            Console.WriteLine("Historial: " + datos.PrestamosTotales + " préstamos, " +
                datos.PrestamosRetrasados + " retrasados, " + datos.PrestamosActivos + " activos");
            Console.WriteLine();
            Console.WriteLine("Resultado de los 5 árboles:");

            Veredicto v = Votacion.Evaluar(datos);
            Votacion.Mostrar(v);

            Console.WriteLine();
            if (!Confirmar("¿Registrar el préstamo? (s/n): ")) return;

            int nuevoId = Repositorio.CrearPrestamo(idPersona, idLibro);
            Console.WriteLine("Préstamo registrado con id " + nuevoId + ".");
        }

        static void ListarPrestamos()
        {
            int n = LeerEntero("¿Cuántos mostrar? ");
            if (n <= 0) n = 20;
            List<Prestamo> lista = Repositorio.ListarPrestamos(n);
            if (lista.Count == 0) { Console.WriteLine("No hay préstamos."); return; }
            foreach (Prestamo p in lista) MostrarPrestamo(p);
        }

        static void BuscarPrestamo()
        {
            int id = LeerEntero("Id del préstamo: ");
            Prestamo p = Repositorio.ObtenerPrestamo(id);
            if (p == null) { Console.WriteLine("No existe ese préstamo."); return; }
            MostrarPrestamo(p);
        }

        static void ActualizarPrestamo()
        {
            int id = LeerEntero("Id del préstamo: ");
            Prestamo p = Repositorio.ObtenerPrestamo(id);
            if (p == null) { Console.WriteLine("No existe ese préstamo."); return; }
            MostrarPrestamo(p);

            Console.WriteLine("Nuevo estado: 1) Prestado  2) Retrasado  3) Devuelto");
            int op = LeerEntero("Opción: ");

            string estado;
            DateTime? fecha = null;
            if (op == 1) estado = "Prestado";
            else if (op == 2) estado = "Retrasado";
            else if (op == 3) { estado = "Devuelto"; fecha = DateTime.Today; }
            else { Console.WriteLine("Opción inválida."); return; }

            if (Repositorio.ActualizarEstado(id, estado, fecha))
                Console.WriteLine("Préstamo actualizado a " + estado + ".");
            else
                Console.WriteLine("No se pudo actualizar.");
        }

        static void EliminarPrestamo()
        {
            int id = LeerEntero("Id del préstamo: ");
            Prestamo p = Repositorio.ObtenerPrestamo(id);
            if (p == null) { Console.WriteLine("No existe ese préstamo."); return; }
            MostrarPrestamo(p);

            if (!Confirmar("¿Seguro que quieres eliminarlo? (s/n): ")) return;

            if (Repositorio.EliminarPrestamo(id))
                Console.WriteLine("Préstamo eliminado.");
            else
                Console.WriteLine("No se pudo eliminar.");
        }

        // ---------- Utilidades de consola ----------
        static void MostrarPrestamo(Prestamo p)
        {
            string devolucion = p.FechaDevolucion.HasValue
                ? p.FechaDevolucion.Value.ToString("yyyy-MM-dd") : "-";
            Console.WriteLine("#" + p.Id + " | " + p.NombrePersona + " | " + p.TituloLibro +
                " | prestado: " + p.FechaPrestamo.ToString("yyyy-MM-dd") +
                " | devuelto: " + devolucion + " | " + p.Estado);
        }

        static int LeerEntero(string mensaje)
        {
            while (true)
            {
                Console.Write(mensaje);
                int n;
                if (int.TryParse(Console.ReadLine(), out n)) return n;
                Console.WriteLine("Número inválido.");
            }
        }

        static bool Confirmar(string mensaje)
        {
            Console.Write(mensaje);
            string r = Console.ReadLine();
            return r != null && r.Trim().ToLower() == "s";
        }
    }
}