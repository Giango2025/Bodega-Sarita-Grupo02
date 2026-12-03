using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using bodega_sarita.modelos;
using bodega_sarita.estructuras;
using bodega_sarita.servicios;

namespace bodega_sarita.formularios
{
    public sealed partial class frm_principal : Form
    {
        private gestor_bodega gestor;
        private readonly grafo_ponderado grafo = new grafo_ponderado();
        private readonly lista_simple<linea_venta> carrito = new lista_simple<linea_venta>();
        private readonly Color oscuro = Color.FromArgb(22, 33, 48);
        private readonly Color amarillo = Color.FromArgb(245, 186, 26);
        private TabControl pestañas;
        private Label lbl_barra;

        public frm_principal()
        {
            Text = "Bodega Sarita | Prototipo académico — Simulación local";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1440, 850);
            MinimumSize = new Size(1120, 730);
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(245, 247, 251);
            try { gestor = new gestor_bodega(); }
            catch (Exception ex)
            {
                MessageBox.Show("No pudieron cargarse los datos locales. Se abrirá una sesión vacía para diagnóstico.\r\n" + ex.Message,
                    "Aviso de datos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                // Nunca sobrescribimos archivos posiblemente dañados de la carpeta original.
                gestor = new gestor_bodega(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BodegaSarita_Recuperacion_" + Guid.NewGuid().ToString("N")));
            }
            crear_ventana();
            actualizar_todo();
        }
        private void crear_ventana()
        {
            TableLayoutPanel marco = new TableLayoutPanel { Dock = DockStyle.Fill,
                ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
            marco.RowStyles.Add(new RowStyle(SizeType.Absolute, 87f));
            marco.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            marco.RowStyles.Add(new RowStyle(SizeType.Absolute, 31f));
            marco.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            Controls.Add(marco);
            Panel cabeza = new Panel { Dock = DockStyle.Fill, BackColor = oscuro };
            marco.Controls.Add(cabeza, 0, 0);
            Label titulo = new Label { Text = "BODEGA SARITA", Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = Color.White, Location = new Point(20, 10), AutoSize = true };
            Label subtitulo = new Label { Text = "Estructuras de datos | C# Windows Forms | Proyecto académico sin conexión bancaria",
                ForeColor = Color.FromArgb(225, 226, 232), Location = new Point(22, 53), AutoSize = true };
            cabeza.Controls.Add(titulo);
            cabeza.Controls.Add(subtitulo);
            Label marca = new Label { Text = "SIMULACIÓN · NO ES PASARELA DE PAGOS", Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = amarillo, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(970, 29) };
            cabeza.Controls.Add(marca);
            cabeza.Resize += (s, e) => marca.Left = Math.Max(650, cabeza.Width - marca.Width - 20);
            lbl_barra = new Label { Dock = DockStyle.Bottom, Height = 31, TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.FromArgb(231, 235, 240), ForeColor = oscuro, Padding = new Padding(14, 0, 0, 0) };
            marco.Controls.Add(lbl_barra, 0, 2);
            pestañas = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Regular),
                Padding = new Point(14, 7) };
            marco.Controls.Add(pestañas, 0, 1);
            crear_tab_ventas();
            crear_tab_cola();
            crear_tab_pendientes();
            crear_tab_consultas();
            crear_tab_reversiones();
            crear_tab_grafos();
            crear_tab_pruebas();
            crear_tab_explorador();
            // Menú lateral sincronizado con las pestañas originales.
            marco.Controls.Remove(pestañas);
            var centro = new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, RowCount=1 };
            centro.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            centro.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            var menu = new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.TopDown, WrapContents=false, AutoScroll=true, BackColor=oscuro };
            centro.Controls.Add(menu,0,0); centro.Controls.Add(pestañas,1,0); marco.Controls.Add(centro,0,1);
            string[] etiquetas = {"Ventas y catálogo", "Cola FIFO", "Reintentos", "Consultas ABB", "Pila LIFO", "Grafos", "Pruebas", "Análisis"};
            for(int i=0;i<etiquetas.Length;i++)
            {
                int destino=i;
                var opcion=new Button { Text=etiquetas[i], Width=145, Height=44, FlatStyle=FlatStyle.Flat, ForeColor=Color.White, BackColor=oscuro, TextAlign=ContentAlignment.MiddleLeft };
                opcion.FlatAppearance.BorderSize=0;
                opcion.Click+=(sender,args)=>pestañas.SelectedIndex=destino;
                menu.Controls.Add(opcion);
            }
        }
        private TabPage nueva_tab(string texto)
        {
            TabPage tab = new TabPage(texto) { BackColor = Color.White, AutoScroll = true };
            pestañas.TabPages.Add(tab);
            return tab;
        }
        private Label etiqueta(Control padre, string texto, int x, int y, int ancho = 550, int altura = 26, bool negrita = false)
        {
            Label l = new Label { Text = texto, Location = new Point(x, y), Size = new Size(ancho, altura),
                ForeColor = oscuro, Font = new Font("Segoe UI", negrita ? 10.4f : 9.5f,
                negrita ? FontStyle.Bold : FontStyle.Regular) };
            padre.Controls.Add(l);
            return l;
        }
        private Button boton(Control padre, string texto, int x, int y, int ancho, Action accion, bool principal = false)
        {
            Button b = new Button { Text = texto, Location = new Point(x, y), Size = new Size(ancho, 35),
                FlatStyle = FlatStyle.Flat, BackColor = principal ? amarillo : Color.FromArgb(231, 235, 240),
                ForeColor = oscuro, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 9.1f, FontStyle.Bold) };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (s, e) => ejecutar(accion);
            padre.Controls.Add(b);
            return b;
        }
        private NumericUpDown numero(Control padre, int x, int y, int ancho, int decimales = 2,
            decimal valor = 0m, decimal maximo = 1000000m)
        {
            NumericUpDown n = new NumericUpDown { Location = new Point(x, y), Size = new Size(ancho, 28),
                DecimalPlaces = decimales, Maximum = maximo, Minimum = 0m, Value = valor,
                Increment = decimales == 0 ? 1m : 0.25m, ThousandsSeparator = true };
            padre.Controls.Add(n);
            return n;
        }
        private DataGridView tabla(Control padre, int x, int y, int ancho, int alto)
        {
            DataGridView d = new DataGridView { Location = new Point(x, y), Size = new Size(ancho, alto),
                ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            d.ColumnHeadersDefaultCellStyle.BackColor = oscuro;
            d.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            d.EnableHeadersVisualStyles = false;
            padre.Controls.Add(d);
            return d;
        }
        private TextBox texto(Control padre, int x, int y, int ancho, string inicial = "")
        {
            TextBox t = new TextBox { Location = new Point(x, y), Size = new Size(ancho, 28), Text = inicial };
            padre.Controls.Add(t);
            return t;
        }
        private ComboBox combo(Control padre, int x, int y, int ancho, params string[] opciones)
        {
            ComboBox cmb = new ComboBox { Location = new Point(x, y), Size = new Size(ancho, 29),
                DropDownStyle = ComboBoxStyle.DropDownList };
            cmb.Items.AddRange(opciones);
            if (opciones.Length > 0) cmb.SelectedIndex = 0;
            padre.Controls.Add(cmb);
            return cmb;
        }
        private void ejecutar(Action accion)
        {
            try { accion(); }
            catch (Exception ex)
            { MessageBox.Show(ex.Message, "Aviso | Bodega Sarita", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
        private static DataTable construir_tabla(params string[] columnas)
        {
            DataTable t = new DataTable();
            foreach (string col in columnas) t.Columns.Add(col);
            return t;
        }
        private static string sol(decimal m) { return "S/ " + m.ToString("0.00"); }
        private void mensaje(string s) { lbl_barra.Text = "  " + s; }
        private void actualizar_todo()
        {
            actualizar_ventas(); actualizar_cola(); actualizar_pendientes();
            actualizar_consultas(); actualizar_reversiones();
            mensaje("Ventas: " + gestor.cantidad_ventas + "    Pagos: " + gestor.cantidad_pagos +
                "    Cola: " + gestor.cantidad_cola + "    Pendientes: " + gestor.cantidad_pendientes +
                "    ABB: " + gestor.cantidad_indices + " registros.     Archivos: " + gestor.carpeta_datos);
        }
    }
}
