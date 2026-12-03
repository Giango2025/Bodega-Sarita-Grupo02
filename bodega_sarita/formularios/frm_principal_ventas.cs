using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using bodega_sarita.modelos;

namespace bodega_sarita.formularios
{
    public sealed partial class frm_principal
    {
        private DataGridView dgv_catalogo;
        private DataGridView dgv_carrito;
        private ComboBox cmb_productos;
        private NumericUpDown num_cantidad;
        private NumericUpDown num_precio;
        private NumericUpDown num_efectivo;
        private NumericUpDown num_yape;
        private NumericUpDown num_plin;
        private TextBox txt_cliente;
        private Label lbl_total;
        private Label lbl_unidad;
        private decimal total_carrito;
        private TextBox txt_codigo_producto;
        private Label lbl_nodos;

        private void crear_tab_ventas()
        {
            TabPage tab = nueva_tab("1. Ventas y catálogo");
            Panel contenido = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            tab.Controls.Add(contenido);
            GroupBox cat = new GroupBox { Text = "CATÁLOGO DE PRODUCTOS", Location = new Point(12, 10),
                Size = new Size(340, 610), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            contenido.Controls.Add(cat);
            etiqueta(cat, "Precios iniciales ficticios: edítelos en el código o agregue nuevos.", 12, 28, 310, 50);
            dgv_catalogo = tabla(cat, 12, 83, 313, 350);
            dgv_catalogo.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            boton(cat, "Nuevo producto", 12, 442, 160, crear_producto, true);
            boton(cat, "Ordenar A-Z", 179, 442, 145, () => { int n = gestor.ordenar_catalogo(); actualizar_ventas(); mensaje("Burbuja: " + n + " comparaciones."); });
            txt_codigo_producto = texto(cat, 12, 492, 145, "PR000001");
            boton(cat, "Buscar código", 165, 488, 159, () => {
                int n; producto p = gestor.buscar_producto(txt_codigo_producto.Text, out n);
                MessageBox.Show((p == null ? "No encontrado" : p.nombre + " | " + sol(p.precio)) + "\r\nComparaciones: " + n);
            });
            etiqueta(cat, "Permite guardar en catálogo o solo usar en esta venta.", 12, 574, 315, 28);
            GroupBox ven = new GroupBox { Text = "NUEVA VENTA (ingreso manual)", Location = new Point(363, 10),
                Size = new Size(875, 650), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            contenido.Controls.Add(ven);
            etiqueta(ven, "Producto del catálogo", 13, 29, 200);
            cmb_productos = new ComboBox { Location = new Point(13, 58), Size = new Size(300, 29),
                DropDownStyle = ComboBoxStyle.DropDownList };
            ven.Controls.Add(cmb_productos);
            etiqueta(ven, "Cantidad", 329, 29, 140);
            num_cantidad = numero(ven, 329, 57, 102, 2, 1m, 5000m);
            lbl_unidad = etiqueta(ven, "Unidad", 438, 59, 88);
            etiqueta(ven, "Precio unitario S/", 536, 29, 150);
            num_precio = numero(ven, 536, 57, 130, 2, 1m);
            boton(ven, "+ Añadir", 690, 53, 165, agregar_desde_catalogo, true);
            cmb_productos.SelectedIndexChanged += (s, e) => cambiar_producto();
            dgv_carrito = tabla(ven, 13, 105, 843, 190);
            dgv_carrito.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            boton(ven, "Vaciar detalle", 13, 301, 135, () => { carrito.limpiar(); actualizar_ventas(); });
            boton(ven, "Quitar fila", 158, 301, 125, () => {
                if (dgv_carrito.CurrentRow == null || !carrito.retirar_en(dgv_carrito.CurrentRow.Index)) throw new ArgumentException("Seleccione una fila.");
                actualizar_ventas();
            });
            lbl_nodos = etiqueta(ven, "", 13, 623, 830, 28);
            lbl_total = etiqueta(ven, "TOTAL: S/ 0.00", 620, 302, 235, 35, true);
            lbl_total.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            etiqueta(ven, "Cliente (opcional)", 13, 350, 180);
            txt_cliente = texto(ven, 190, 347, 355);
            etiqueta(ven, "Distribuya el total entre los medios de pago (la suma debe ser exacta):", 13, 393, 830, 28, true);
            etiqueta(ven, "Efectivo S/", 13, 434, 125);
            num_efectivo = numero(ven, 13, 464, 160);
            etiqueta(ven, "Yape S/", 206, 434, 125);
            num_yape = numero(ven, 206, 464, 160);
            etiqueta(ven, "Plin S/", 399, 434, 125);
            num_plin = numero(ven, 399, 464, 160);
            boton(ven, "Todo efectivo", 585, 430, 130, () => llenar_medio("Efectivo"));
            boton(ven, "Todo Yape", 725, 430, 130, () => llenar_medio("Yape"));
            boton(ven, "Todo Plin", 585, 471, 130, () => llenar_medio("Plin"));
            boton(ven, "REGISTRAR Y ENCOLAR VENTA", 13, 532, 390, registrar_venta, true);
            etiqueta(ven, "Los pagos se registran como SIMULACIÓN: no se ejecuta ningún cobro bancario.", 13, 588, 830, 33);
        }
        private void crear_producto()
        {
            using (frm_producto f = new frm_producto())
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                producto p = gestor.nuevo_producto(f.nombre_producto, f.unidad_producto, f.precio_producto, f.guardar_catalogo);
                if (!f.guardar_catalogo)
                {
                    // Nuevo artículo temporal: solo aparecerá en el detalle de la venta.
                    agregar_linea(p, 1m, p.precio);
                }
                else
                {
                    actualizar_ventas();
                    for (int i = 0; i < cmb_productos.Items.Count; i++)
                        if (((producto)cmb_productos.Items[i]).codigo == p.codigo) { cmb_productos.SelectedIndex = i; break; }
                }
                mensaje(f.guardar_catalogo ? "Producto guardado en catálogo." : "Producto temporal agregado solo a la venta.");
            }
        }
        private void cambiar_producto()
        {
            producto p = cmb_productos.SelectedItem as producto;
            if (p == null) return;
            num_precio.Value = Math.Min(num_precio.Maximum, p.precio);
            num_cantidad.DecimalPlaces = p.unidad == "Unidad" ? 0 : 2;
            num_cantidad.Increment = p.unidad == "Unidad" ? 1m : 0.25m;
            num_cantidad.Value = 1m;
            lbl_unidad.Text = p.unidad;
        }
        private void agregar_desde_catalogo()
        {
            producto p = cmb_productos.SelectedItem as producto;
            if (p == null) throw new ArgumentException("Seleccione un producto.");
            agregar_linea(p, num_cantidad.Value, num_precio.Value);
        }
        private void agregar_linea(producto p, decimal cantidad, decimal precio)
        {
            if (cantidad <= 0 || precio <= 0) throw new ArgumentException("Cantidad y precio deben ser positivos.");
            if (p.unidad == "Unidad" && cantidad != decimal.Truncate(cantidad))
                throw new ArgumentException("Los artículos por unidad no aceptan cantidades decimales.");
            carrito.agregar(new linea_venta { producto_codigo = p.codigo, nombre = p.nombre, unidad = p.unidad,
                cantidad = cantidad, precio_unitario = precio });
            actualizar_ventas();
            mensaje("Producto añadido al detalle de la venta.");
        }
        private void llenar_medio(string medio)
        {
            num_efectivo.Value = 0m;
            num_yape.Value = 0m;
            num_plin.Value = 0m;
            if (medio == "Efectivo") num_efectivo.Value = Math.Min(num_efectivo.Maximum, total_carrito);
            if (medio == "Yape") num_yape.Value = Math.Min(num_yape.Maximum, total_carrito);
            if (medio == "Plin") num_plin.Value = Math.Min(num_plin.Maximum, total_carrito);
        }
        private void registrar_venta()
        {
            venta v = gestor.crear_venta(txt_cliente.Text, carrito.elementos(),
                num_efectivo.Value, num_yape.Value, num_plin.Value, false);
            carrito.limpiar();
            txt_cliente.Text = "";
            num_efectivo.Value = 0m; num_yape.Value = 0m; num_plin.Value = 0m;
            gestor.equilibrar_indice();
            actualizar_todo();
            MessageBox.Show("Venta " + v.codigo + " creada por " + sol(v.total) +
                ".\r\nSus pagos ingresaron a la cola FIFO.\r\nAbra '2. Cola FIFO' para procesarlos.",
                "Registro exitoso", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private void actualizar_ventas()
        {
            DataTable catalogo = construir_tabla("Código", "Producto", "Medida", "Precio S/");
            producto seleccionado = cmb_productos.SelectedItem as producto;
            string codigo_previo = seleccionado == null ? "" : seleccionado.codigo;
            producto[] disponibles = gestor.ver_productos().ToArray();
            foreach (producto p in disponibles) catalogo.Rows.Add(p.codigo, p.nombre, p.unidad, p.precio.ToString("0.00"));
            dgv_catalogo.DataSource = catalogo;
            cmb_productos.Items.Clear();
            foreach (producto p in disponibles) cmb_productos.Items.Add(p);
            cmb_productos.DisplayMember = "nombre";
            int posicion = Array.FindIndex(disponibles, p => p.codigo == codigo_previo);
            if (cmb_productos.Items.Count > 0) cmb_productos.SelectedIndex = posicion >= 0 ? posicion : 0;
            DataTable detalles = construir_tabla("Producto", "Medida", "Cantidad", "P. unit. S/", "Subtotal S/");
            total_carrito = 0m;
            foreach (linea_venta l in carrito.elementos())
            {
                total_carrito += l.subtotal;
                detalles.Rows.Add(l.nombre, l.unidad, l.cantidad.ToString("0.##"), l.precio_unitario.ToString("0.00"), l.subtotal.ToString("0.00"));
            }
            dgv_carrito.DataSource = detalles;
            lbl_nodos.Text = "Lista: " + string.Join(" → ", carrito.elementos().Take(5).Select(l => "[" + l.producto_codigo + "]")) + (carrito.cantidad > 5 ? " → …" : " → null");
            foreach (DataGridViewColumn c in dgv_carrito.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            lbl_total.Text = "TOTAL: " + sol(total_carrito);
        }
    }
}
