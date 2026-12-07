using System.Collections.Generic;
using MySqlConnector;

namespace LibreriaPrestamos
{
    // Elemento de un ComboBox: guarda el id y muestra el texto
    public class Opcion
    {
        public int Id;
        public string Texto;
        public override string ToString() { return Texto; }
    }

    public static class RepositorioUI
    {
        public static List<Opcion> Personas()
        {
            var lista = new List<Opcion>();
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand(
                "SELECT id, nombre, apellido FROM personas WHERE activo = 1 ORDER BY nombre", con))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    lista.Add(new Opcion
                    {
                        Id = r.GetInt32(0),
                        Texto = r.GetInt32(0) + " · " + r.GetString(1) + " " + r.GetString(2)
                    });
                }
            }
            return lista;
        }

        public static List<Opcion> Libros()
        {
            var lista = new List<Opcion>();
            using (var con = Conexion.Abrir())
            using (var cmd = new MySqlCommand("SELECT id, titulo FROM libros ORDER BY titulo", con))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    lista.Add(new Opcion { Id = r.GetInt32(0), Texto = r.GetString(1) });
                }
            }
            return lista;
        }
    }
}