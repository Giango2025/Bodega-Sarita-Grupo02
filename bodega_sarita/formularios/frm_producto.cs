using System;
using System.Drawing;
using System.Windows.Forms;
using bodega_sarita.modelos;

namespace bodega_sarita.formularios
{
    public sealed class frm_producto : Form
    {
        private readonly TextBox txt_nombre;
        private readonly ComboBox cmb_unidad;
        private readonly NumericUpDown num_precio;
        private readonly CheckBox chk_catalogo;
        public string nombre_producto { get { return txt_nombre.Text.Trim(); } }
        public string unidad_producto { get { return cmb_unidad.Text; } }
        public decimal precio_producto { get { return num_precio.Value; } }
        public bool guardar_catalogo { get { return chk_catalogo.Checked; } }

        public frm_producto()
        {
            Text = "Agregar producto | Bodega Sarita";
            ClientSize = new Size(470, 310);
            Font = new Font("Segoe UI", 10);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.White;
            Label titulo = new Label { Text = "Nuevo producto para la venta", Font = new Font("Segoe UI", 15, FontStyle.Bold),
                Location = new Point(20, 18), Size = new Size(425, 32) };
            Controls.Add(titulo);
            Controls.Add(new Label { Text = "Nombre", Location = new Point(22, 66), AutoSize = true });
            txt_nombre = new TextBox { Location = new Point(165, 62), Size = new Size(276, 28) };
            Controls.Add(txt_nombre);
            Controls.Add(new Label { Text = "Unidad de medida", Location = new Point(22, 105), AutoSize = true });
            cmb_unidad = new ComboBox { Location = new Point(165, 102), Size = new Size(150, 29), DropDownStyle = ComboBoxStyle.DropDownList };
            cmb_unidad.Items.AddRange(new object[] { "Unidad", "kg" });
            cmb_unidad.SelectedIndex = 0;
            Controls.Add(cmb_unidad);
            Controls.Add(new Label { Text = "Precio en S/", Location = new Point(22, 144), AutoSize = true });
            num_precio = new NumericUpDown { Location = new Point(165, 141), Size = new Size(150, 29),
                DecimalPlaces = 2, Maximum = 999999m, Minimum = 0.01m, Value = 1m, Increment = 0.5m };
            Controls.Add(num_precio);
            chk_catalogo = new CheckBox { Text = "Guardar permanentemente en el catálogo", Location = new Point(22, 188),
                Size = new Size(420, 30), Checked = true };
            Controls.Add(chk_catalogo);
            Button btn_aceptar = new Button { Text = "Agregar", Location = new Point(232, 245), Size = new Size(100, 36),
                BackColor = Color.FromArgb(245, 186, 26), FlatStyle = FlatStyle.Flat };
            Button btn_cancelar = new Button { Text = "Cancelar", Location = new Point(342, 245), Size = new Size(100, 36), DialogResult = DialogResult.Cancel };
            btn_aceptar.Click += (s, e) =>
            {
                if (nombre_producto.Length < 2) { MessageBox.Show("Ingrese al menos dos caracteres en el nombre."); return; }
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(btn_aceptar);
            Controls.Add(btn_cancelar);
            AcceptButton = btn_aceptar;
            CancelButton = btn_cancelar;
        }
    }
}
