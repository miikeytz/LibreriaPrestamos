using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using MySqlConnector;

namespace LibreriaPrestamos
{
    public class FormPrincipal : Form
    {
        // ---------- Paleta ----------
        static readonly Color Fondo = Color.FromArgb(24, 24, 37);
        static readonly Color Superficie = Color.FromArgb(34, 34, 52);
        static readonly Color Tarjeta = Color.FromArgb(44, 44, 66);
        static readonly Color Acento = Color.FromArgb(124, 92, 255);
        static readonly Color Verde = Color.FromArgb(46, 204, 113);
        static readonly Color Rojo = Color.FromArgb(235, 87, 87);
        static readonly Color TextoClaro = Color.FromArgb(235, 235, 245);
        static readonly Color TextoSuave = Color.FromArgb(150, 150, 175);

        // ---------- Controles ----------
        ComboBox cmbPersona, cmbLibro;
        Button btnEvaluar, btnRegistrar, btnDevuelto, btnEliminar, btnRefrescar;
        Label lblConclusion, lblDetalleConclusion, lblEstado;
        Label[] lblNombres = new Label[5];
        Label[] lblVotos = new Label[5];
        Label[] lblDetalles = new Label[5];
        DataGridView grid;

        // ---------- Último cálculo ----------
        Veredicto ultimoVeredicto;
        DatosPrestamo ultimosDatos;
        int idPersonaActual, idLibroActual;

        public FormPrincipal()
        {
            Text = "Librería · Préstamos";
            Size = new Size(1180, 760);
            MinimumSize = new Size(1000, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Fondo;
            ForeColor = TextoClaro;
            Font = new Font("Segoe UI", 9.5f);

            ConstruirInterfaz();
            Seguro(() => { CargarCombos(); CargarPrestamos(); });
        }

        // ================= CONSTRUCCIÓN DE LA INTERFAZ =================
        void ConstruirInterfaz()
        {
            // --- Panel central: conclusión y tarjetas de los 5 árboles ---
            var centro = new Panel { Dock = DockStyle.Fill, BackColor = Fondo };

            var panelConc = new Panel
            {
                Location = new Point(20, 16),
                Size = new Size(700, 100),
                BackColor = Superficie,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            lblConclusion = new Label
            {
                Text = "Esperando análisis",
                Font = new Font("Segoe UI Black", 20f),
                ForeColor = TextoSuave,
                AutoSize = true,
                Location = new Point(20, 12)
            };
            lblDetalleConclusion = NuevaEtiqueta("Elige persona y libro, luego pulsa Evaluar.", 22, 62, TextoSuave);
            panelConc.Controls.Add(lblConclusion);
            panelConc.Controls.Add(lblDetalleConclusion);
            centro.Controls.Add(panelConc);

            var flowArboles = new FlowLayoutPanel
            {
                Location = new Point(20, 134),
                Size = new Size(700, 300),
                BackColor = Fondo,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            for (int i = 0; i < 5; i++)
            {
                var tarjeta = new Panel
                {
                    Size = new Size(210, 120),
                    BackColor = Tarjeta,
                    Margin = new Padding(0, 0, 12, 12)
                };
                lblNombres[i] = NuevaEtiqueta(ArbolesPrestamo.Nombres[i], 14, 12, TextoSuave);
                lblVotos[i] = NuevaEtiqueta("—", 14, 36, TextoSuave);
                lblVotos[i].Font = new Font("Segoe UI Semibold", 11f);
                lblDetalles[i] = NuevaEtiqueta("", 14, 70, TextoSuave);
                lblDetalles[i].Size = new Size(185, 40);
                lblDetalles[i].AutoSize = false;

                tarjeta.Controls.Add(lblNombres[i]);
                tarjeta.Controls.Add(lblVotos[i]);
                tarjeta.Controls.Add(lblDetalles[i]);
                flowArboles.Controls.Add(tarjeta);
            }
            centro.Controls.Add(flowArboles);

            // --- Panel inferior: tabla de préstamos ---
            var inferior = new Panel { Dock = DockStyle.Bottom, Height = 290, BackColor = Superficie };

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BorderStyle = BorderStyle.None,
                BackgroundColor = Tarjeta,
                GridColor = Fondo,
                EnableHeadersVisualStyles = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Tarjeta,
                    ForeColor = TextoClaro,
                    SelectionBackColor = Acento,
                    SelectionForeColor = Color.White
                },
                AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Superficie,
                    ForeColor = TextoClaro,
                    SelectionBackColor = Acento,
                    SelectionForeColor = Color.White
                },
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Fondo,
                    ForeColor = TextoSuave,
                    Font = new Font("Segoe UI Semibold", 9f)
                }
            };
            grid.Columns.Add("colId", "Id");
            grid.Columns.Add("colPersona", "Persona");
            grid.Columns.Add("colLibro", "Libro");
            grid.Columns.Add("colPrestado", "Prestado");
            grid.Columns.Add("colDevuelto", "Devuelto");
            grid.Columns.Add("colEstado", "Estado");

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Superficie };
            btnDevuelto = NuevoBoton("Marcar devuelto", 20, 9, 170, Verde);
            btnEliminar = NuevoBoton("Eliminar", 200, 9, 140, Rojo);
            btnRefrescar = NuevoBoton("Actualizar lista", 350, 9, 150, Tarjeta);
            btnDevuelto.Height = btnEliminar.Height = btnRefrescar.Height = 32;
            toolbar.Controls.Add(btnDevuelto);
            toolbar.Controls.Add(btnEliminar);
            toolbar.Controls.Add(btnRefrescar);

            inferior.Controls.Add(grid);
            inferior.Controls.Add(toolbar);

            // --- Panel izquierdo: formulario ---
            var izquierda = new Panel { Dock = DockStyle.Left, Width = 320, BackColor = Superficie };

            izquierda.Controls.Add(NuevaEtiqueta("Persona", 20, 20, TextoSuave));
            cmbPersona = NuevoCombo(44);
            izquierda.Controls.Add(cmbPersona);

            izquierda.Controls.Add(NuevaEtiqueta("Libro", 20, 90, TextoSuave));
            cmbLibro = NuevoCombo(114);
            izquierda.Controls.Add(cmbLibro);

            btnEvaluar = NuevoBoton("Evaluar con los 5 árboles", 20, 170, 280, Acento);
            btnRegistrar = NuevoBoton("Registrar préstamo", 20, 222, 280, Verde);
            btnRegistrar.Enabled = false;
            izquierda.Controls.Add(btnEvaluar);
            izquierda.Controls.Add(btnRegistrar);

            lblEstado = NuevaEtiqueta("", 20, 280, TextoSuave);
            lblEstado.AutoSize = false;
            lblEstado.Size = new Size(280, 70);
            izquierda.Controls.Add(lblEstado);

            // --- Encabezado ---
            var encabezado = new Panel { Dock = DockStyle.Top, Height = 74, BackColor = Fondo };
            encabezado.Controls.Add(new Label
            {
                Text = "Préstamos de libros",
                Font = new Font("Segoe UI Semibold", 18f),
                ForeColor = TextoClaro,
                AutoSize = true,
                Location = new Point(24, 12)
            });
            encabezado.Controls.Add(NuevaEtiqueta("Cinco árboles de decisión votan si el libro se devolverá", 26, 46, TextoSuave));

            // Orden: Fill primero; el último agregado se acopla primero
            Controls.Add(centro);
            Controls.Add(inferior);
            Controls.Add(izquierda);
            Controls.Add(encabezado);

            // --- Eventos ---
            btnEvaluar.Click += (s, e) => Seguro(Evaluar);
            btnRegistrar.Click += (s, e) => Seguro(RegistrarPrestamo);
            btnDevuelto.Click += (s, e) => Seguro(MarcarDevuelto);
            btnEliminar.Click += (s, e) => Seguro(EliminarPrestamo);
            btnRefrescar.Click += (s, e) => Seguro(CargarPrestamos);
            cmbPersona.SelectedIndexChanged += (s, e) => InvalidarAnalisis();
            cmbLibro.SelectedIndexChanged += (s, e) => InvalidarAnalisis();
        }

        // ================= HELPERS DE DISEÑO =================
        Label NuevaEtiqueta(string texto, int x, int y, Color color)
        {
            return new Label { Text = texto, ForeColor = color, AutoSize = true, Location = new Point(x, y) };
        }

        Button NuevoBoton(string texto, int x, int y, int ancho, Color fondo)
        {
            var b = new Button
            {
                Text = texto,
                Location = new Point(x, y),
                Size = new Size(ancho, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = fondo,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 10f)
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        ComboBox NuevoCombo(int y)
        {
            return new ComboBox
            {
                Location = new Point(20, y),
                Width = 280,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Tarjeta,
                ForeColor = TextoClaro
            };
        }

        void MostrarEstado(string texto, Color color)
        {
            lblEstado.Text = texto;
            lblEstado.ForeColor = color;
        }

        // Muestra errores de base de datos en vez de cerrar la app
        void Seguro(Action accion)
        {
            try
            {
                accion();
            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Error de base de datos:\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Si cambia la selección, los resultados anteriores ya no sirven
        void InvalidarAnalisis()
        {
            btnRegistrar.Enabled = false;
            ultimoVeredicto = null;
        }

        // ================= CARGA DE DATOS =================
        void CargarCombos()
        {
            cmbPersona.Items.Clear();
            cmbLibro.Items.Clear();
            cmbPersona.Items.AddRange(RepositorioUI.Personas().ToArray());
            cmbLibro.Items.AddRange(RepositorioUI.Libros().ToArray());
            if (cmbPersona.Items.Count > 0) cmbPersona.SelectedIndex = 0;
            if (cmbLibro.Items.Count > 0) cmbLibro.SelectedIndex = 0;
        }

        void CargarPrestamos()
        {
            grid.Rows.Clear();
            foreach (Prestamo p in Repositorio.ListarPrestamos(100))
            {
                int idx = grid.Rows.Add(
                    p.Id,
                    p.NombrePersona,
                    p.TituloLibro,
                    p.FechaPrestamo.ToString("yyyy-MM-dd"),
                    p.FechaDevolucion.HasValue ? p.FechaDevolucion.Value.ToString("yyyy-MM-dd") : "-",
                    p.Estado);

                if (p.Estado == "Retrasado") grid.Rows[idx].DefaultCellStyle.ForeColor = Rojo;
                else if (p.Estado == "Devuelto") grid.Rows[idx].DefaultCellStyle.ForeColor = Verde;
            }
        }

        // ================= LÓGICA DE LA INTERFAZ =================
        void Evaluar()
        {
            if (cmbPersona.SelectedItem == null || cmbLibro.SelectedItem == null)
            {
                MostrarEstado("Elige una persona y un libro.", Rojo);
                return;
            }

            idPersonaActual = ((Opcion)cmbPersona.SelectedItem).Id;
            idLibroActual = ((Opcion)cmbLibro.SelectedItem).Id;

            Persona persona = Repositorio.ObtenerPersona(idPersonaActual);
            Libro libro = Repositorio.ObtenerLibro(idLibroActual);
            if (persona == null || libro == null)
            {
                MostrarEstado("No se encontró la persona o el libro.", Rojo);
                return;
            }
            if (!persona.Activo)
            {
                MostrarEstado("Esta persona está inactiva.", Rojo);
                return;
            }

            ultimosDatos = Repositorio.ConstruirDatos(persona, libro);
            ultimoVeredicto = Votacion.Evaluar(ultimosDatos);

            MostrarResultados();
            btnRegistrar.Enabled = true;
            MostrarEstado("Análisis listo. Revisa el resultado antes de registrar.", TextoSuave);
        }

        void MostrarResultados()
        {
            for (int i = 0; i < 5; i++)
            {
                bool voto = ultimoVeredicto.Votos[i];
                lblVotos[i].Text = voto ? "SE DEVUELVE" : "NO SE DEVUELVE";
                lblVotos[i].ForeColor = voto ? Verde : Rojo;
                lblDetalles[i].Text = Detalle(i, ultimosDatos);
            }

            bool si = ultimoVeredicto.SeDevuelve;
            lblConclusion.Text = si ? "SE DEVOLVERÁ EL LIBRO" : "NO SE DEVOLVERÁ EL LIBRO";
            lblConclusion.ForeColor = si ? Verde : Rojo;
            lblDetalleConclusion.Text = ultimoVeredicto.VotosSi +
                " de 5 árboles dicen que sí · se necesitan 3 para devolver";
        }

        static string Detalle(int i, DatosPrestamo d)
        {
            switch (i)
            {
                case 0: return d.Edad + " años (umbrales 20 y 25)";
                case 1:
                    return d.PrestamosTotales == 0
                    ? "Sin historial de préstamos"
                    : d.PrestamosRetrasados + " de " + d.PrestamosTotales + " retrasados (límite 30 %)";
                case 2: return d.PrestamosActivos + " préstamos activos (límite 3)";
                case 3: return d.NumPaginas + " páginas (límite 700)";
                default: return "Género: " + (d.Genero ?? "sin género");
            }
        }

        void RegistrarPrestamo()
        {
            if (ultimoVeredicto == null) return;

            if (!ultimoVeredicto.SeDevuelve)
            {
                DialogResult r = MessageBox.Show(
                    "Los árboles dicen que NO se devolverá. ¿Registrar el préstamo de todos modos?",
                    "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            int nuevoId = Repositorio.CrearPrestamo(idPersonaActual, idLibroActual);
            MostrarEstado("Préstamo #" + nuevoId + " registrado.", Verde);
            btnRegistrar.Enabled = false;
            ultimoVeredicto = null;
            CargarPrestamos();
        }

        int? IdSeleccionado()
        {
            if (grid.SelectedRows.Count == 0) return null;
            return Convert.ToInt32(grid.SelectedRows[0].Cells[0].Value);
        }

        void MarcarDevuelto()
        {
            int? id = IdSeleccionado();
            if (id == null)
            {
                MostrarEstado("Selecciona un préstamo en la tabla.", Rojo);
                return;
            }
            if (Repositorio.ActualizarEstado(id.Value, "Devuelto", DateTime.Today))
                MostrarEstado("Préstamo #" + id + " marcado como devuelto.", Verde);
            CargarPrestamos();
        }

        void EliminarPrestamo()
        {
            int? id = IdSeleccionado();
            if (id == null)
            {
                MostrarEstado("Selecciona un préstamo en la tabla.", Rojo);
                return;
            }

            DialogResult r = MessageBox.Show(
                "¿Eliminar el préstamo #" + id + "? Esta acción no se puede deshacer.",
                "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) return;

            if (Repositorio.EliminarPrestamo(id.Value))
                MostrarEstado("Préstamo eliminado.", TextoSuave);
            CargarPrestamos();
        }
    }
}