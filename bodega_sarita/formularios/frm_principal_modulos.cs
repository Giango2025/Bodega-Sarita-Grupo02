using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using bodega_sarita.modelos;
using bodega_sarita.estructuras;

namespace bodega_sarita.formularios
{
    public sealed partial class frm_principal
    {
        private DataGridView dgv_cola, dgv_pendientes, dgv_consultas;
        private ComboBox cmb_resultado, cmb_reintento, cmb_filtro_medio, cmb_filtro_estado;
        private Label lbl_cola, lbl_pendientes, lbl_cima;
        private TextBox txt_busqueda, txt_resultado, txt_reversion, txt_sim_resultados;
        private NumericUpDown num_devolucion, num_sim;
        private DateTimePicker dtp_filtro;
        private CheckBox chk_filtrar_fecha, chk_historial_desc;
        private TextBox txt_grafos;
        private Panel lienzo_grafo;
        private bool red_alternada;
        private int peso_ac = 9;
        private System.Collections.Generic.HashSet<string> aristas_resaltadas = new System.Collections.Generic.HashSet<string>();
        private string clave_arista(int a,int b) { return Math.Min(a,b)+":"+Math.Max(a,b); }

        private void crear_tab_cola()
        {
            TabPage tab = nueva_tab("2. Cola FIFO");
            etiqueta(tab, "PROCESAMIENTO DE PAGOS — Cola FIFO implementada con nodos", 20, 22, 970, 34, true);
            etiqueta(tab, "El pago más antiguo de la cola se procesa primero. La verificación digital es ficticia.", 20, 58, 1070, 30);
            lbl_cola = etiqueta(tab, "En cola: 0", 20, 106, 400, 30, true);
            dgv_cola = tabla(tab, 20, 148, 1175, 312);
            etiqueta(tab, "Resultado simulado para el siguiente pago DIGITAL", 20, 492, 450);
            cmb_resultado = combo(tab, 20, 524, 280, "Confirmado", "Pendiente", "Rechazado");
            boton(tab, "Procesar siguiente", 325, 519, 195, () =>
            {
                string info = gestor.procesar_siguiente(cmb_resultado.Text);
                actualizar_todo(); mensaje(info);
            }, true);
            boton(tab, "Procesar todo automáticamente", 535, 519, 295, () =>
            {
                if (MessageBox.Show("Se procesará la cola y sus reintentos con resultados ficticios. ¿Continuar?",
                    "Procesamiento simulado", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                string resultado = gestor.procesar_lote_automatico();
                actualizar_todo();
                MessageBox.Show(resultado, "Medición de simulación");
            });
            etiqueta(tab, "Efectivo: se registra automáticamente. Yape/Plin: confirme, rechace o envíe a reintentos.", 20, 581, 1080, 30);
        }
        private void actualizar_cola()
        {
            DataTable t = construir_tabla("Código pago", "Venta", "Medio", "Importe S/", "Registro", "Tipo");
            foreach (pago p in gestor.ver_cola())
                t.Rows.Add(p.codigo, p.venta_codigo, p.medio, p.monto.ToString("0.00"), p.fecha.ToString("g"),
                    p.simulada ? "SIMULACIÓN" : "Manual");
            dgv_cola.DataSource = t;
            lbl_cola.Text = "OPERACIONES EN COLA: " + gestor.cantidad_cola;
        }
        private void crear_tab_pendientes()
        {
            TabPage tab = nueva_tab("3. Reintentos");
            etiqueta(tab, "PAGOS PENDIENTES — Lista enlazada circular", 20, 20, 1000, 37, true);
            etiqueta(tab, "La operación pendiente sale de la cola FIFO y rota al final de esta lista. Máximo tres reintentos.", 20, 60, 1150, 50);
            lbl_pendientes = etiqueta(tab, "Pendientes: 0", 20, 120, 500, 30, true);
            dgv_pendientes = tabla(tab, 20, 160, 1175, 315);
            etiqueta(tab, "Resultado ficticio del próximo turno", 20, 508, 550);
            cmb_reintento = combo(tab, 20, 540, 285, "No llegó confirmación", "Confirmado", "Rechazado");
            boton(tab, "Reintentar siguiente", 330, 535, 240, () =>
            {
                string r = gestor.reintentar_siguiente(cmb_reintento.Text == "No llegó confirmación" ? "Pendiente" : cmb_reintento.Text);
                actualizar_todo(); mensaje(r);
            }, true);
            etiqueta(tab, "Si los tres reintentos fallan, pasa a 'Revisión manual'. No se cobran importes de nuevo.", 20, 605, 1120, 40);
        }
        private void actualizar_pendientes()
        {
            DataTable t = construir_tabla("Código pago", "Medio", "Importe S/", "Reintentos", "Situación", "Origen");
            foreach (pago p in gestor.ver_pendientes())
                t.Rows.Add(p.codigo, p.medio, p.monto.ToString("0.00"), p.reintentos + " / 3", p.estado,
                    p.simulada ? "SIMULACIÓN" : "Manual");
            dgv_pendientes.DataSource = t;
            lbl_pendientes.Text = "EN RONDA CIRCULAR: " + gestor.cantidad_pendientes;
        }
        private void crear_tab_consultas()
        {
            TabPage tab = nueva_tab("4. Consultas ABB");
            etiqueta(tab, "BÚSQUEDA POR CÓDIGO — Árbol binario de búsqueda", 20, 18, 900, 35, true);
            etiqueta(tab, "Código de venta V000001 o de pago P000001:", 20, 67, 490);
            txt_busqueda = texto(tab, 20, 100, 260, "P000001");
            boton(tab, "Buscar por ABB", 297, 96, 182, () => txt_resultado.Text = gestor.consulta_por_arbol(txt_busqueda.Text), true);
            boton(tab, "Equilibrar árbol", 490, 96, 173, () =>
            { gestor.equilibrar_indice(); mensaje("ABB reconstruido equilibradamente en memoria."); });
            txt_resultado = new TextBox { Location = new Point(20, 150), Size = new Size(650, 186),
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 9), BackColor = Color.FromArgb(242, 244, 246) };
            tab.Controls.Add(txt_resultado);
            etiqueta(tab, "CONSULTAS COMPLEMENTARIAS (filtros secuenciales, no un árbol por cada campo)", 20, 359, 940, 32, true);
            etiqueta(tab, "Medio:", 20, 404, 80);
            cmb_filtro_medio = combo(tab, 93, 399, 160, "Todos", "Efectivo", "Yape", "Plin");
            etiqueta(tab, "Estado:", 275, 404, 85);
            cmb_filtro_estado = combo(tab, 354, 399, 190, "Todos", "En cola", "Confirmado", "Pendiente", "Rechazado", "Revisión manual", "Corregido", "Revertido");
            chk_filtrar_fecha = new CheckBox { Text = "Filtrar por fecha", Location = new Point(570, 400), Size = new Size(170, 30) };
            tab.Controls.Add(chk_filtrar_fecha);
            dtp_filtro = new DateTimePicker { Format = DateTimePickerFormat.Short,
                Location = new Point(742, 402), Size = new Size(140, 28) };
            tab.Controls.Add(dtp_filtro);
            boton(tab, "Aplicar filtros", 909, 395, 180, actualizar_consultas, true);
            dgv_consultas = tabla(tab, 20, 450, 1175, 195);
            boton(tab, "Mostrar bitácora doblemente enlazada", 688, 96, 390, mostrar_bitacora);
            chk_historial_desc = new CheckBox { Text = "Ver de más reciente a más antiguo", Location = new Point(692, 139),
                Size = new Size(430, 26), Checked = true };
            tab.Controls.Add(chk_historial_desc);
            etiqueta(tab, "La bitácora conserva los eventos originales y los de corrección/reversión.", 693, 178, 465, 65);
        }
        private void actualizar_consultas()
        {
            DataTable t = construir_tabla("Código", "Venta", "Medio", "Monto S/", "Estado", "Fecha", "Origen");
            string medio = cmb_filtro_medio.Text, estado = cmb_filtro_estado.Text;
            foreach (pago p in gestor.ver_pagos())
            {
                if (medio != "Todos" && p.medio != medio) continue;
                if (estado != "Todos" && p.estado != estado) continue;
                if (chk_filtrar_fecha.Checked && p.fecha.Date != dtp_filtro.Value.Date) continue;
                t.Rows.Add(p.codigo, p.venta_codigo, p.medio, p.monto.ToString("0.00"), p.estado,
                    p.fecha.ToString("g"), p.simulada ? "SIMULACIÓN" : "Manual");
            }
            dgv_consultas.DataSource = t;
        }
        private void mostrar_bitacora()
        {
            Form f = new Form { Text = "Historial doblemente enlazado | Bodega Sarita", Size = new Size(1100, 530),
                StartPosition = FormStartPosition.CenterParent, Font = new Font("Segoe UI", 10) };
            DataGridView d = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true,
                AllowUserToAddRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            DataTable t = construir_tabla("Fecha", "Pago", "Acción", "Detalle", "Importe S/", "Origen");
            foreach (movimiento m in gestor.ver_historial(chk_historial_desc.Checked))
                t.Rows.Add(m.fecha.ToString("g"), m.pago_codigo, m.accion, m.detalle,
                    m.monto.ToString("0.00"), m.simulada ? "SIMULACIÓN" : "Manual");
            d.DataSource = t;
            f.Controls.Add(d);
            f.ShowDialog(this);
        }
        private void crear_tab_reversiones()
        {
            TabPage tab = nueva_tab("5. Pila LIFO");
            etiqueta(tab, "REVERSIÓN SIMULADA — Pila LIFO estricta", 20, 23, 1000, 39, true);
            etiqueta(tab, "Solo se revierte el último pago digital confirmado o parcialmente corregido.", 20, 66, 1120, 34);
            lbl_cima = etiqueta(tab, "Cima: (vacía)", 20, 116, 1070, 80, true);
            lbl_cima.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            boton(tab, "REVERTIR ÚLTIMO ELEGIBLE", 20, 207, 350, () =>
            {
                pago ultimo = gestor.ver_tope();
                if (ultimo == null) throw new ArgumentException("La pila está vacía.");
                if (MessageBox.Show("Reversión FICTICIA del último pago " + ultimo.codigo + " por " + sol(ultimo.saldo) + ". ¿Continuar?",
                    "Principio LIFO", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                string r = gestor.revertir_ultimo();
                actualizar_todo(); MessageBox.Show(r, "Reversión académica");
            }, true);
            etiqueta(tab, "CORRECCIÓN PARCIAL INDEPENDIENTE — No cambia el orden de la pila", 20, 281, 900, 38, true);
            etiqueta(tab, "Código del pago digital confirmado", 20, 334, 430);
            txt_reversion = texto(tab, 20, 364, 250, "P000001");
            etiqueta(tab, "Importe a corregir S/", 303, 334, 270);
            num_devolucion = numero(tab, 303, 364, 202, 2, 0m);
            boton(tab, "Registrar corrección parcial", 530, 360, 332, () =>
            {
                string resultado = gestor.correccion_parcial(txt_reversion.Text, num_devolucion.Value);
                actualizar_todo(); MessageBox.Show(resultado, "Corrección académica");
            }, true);
            etiqueta(tab, "La devolución es un movimiento académico, no una transferencia real. Se conserva el pago original y su historial.",
                20, 426, 1180, 80);
        }
        private void actualizar_reversiones()
        {
            pago p = gestor.ver_tope();
            lbl_cima.Text = p == null ? "Pila vacía: no hay pagos elegibles." :
                "CIMA → " + p.codigo + "  |  " + p.medio + "  |  saldo " + sol(p.saldo) +
                "  |  " + p.estado + "\r\nElementos elegibles en la pila: " + gestor.cantidad_reversibles;
        }
        private void crear_tab_explorador()
        {
            var tab=nueva_tab("8. Análisis y estructuras");
            etiqueta(tab,"EXPLORADOR DE ESTRUCTURAS Y COMPARACIONES",20,20,1000,32,true);
            var tipo=combo(tab,20,64,230,"Lista simple","Lista doble","Lista circular","Cola FIFO","Pila LIFO","Árbol ABB","Grafo");
            var orden=combo(tab,265,64,160,"Preorden","Inorden","Postorden");
            var codigo=texto(tab,20,120,220,"P000001");
            var salida=new TextBox { Location=new Point(20,180), Size=new Size(1110,390), Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",10)};
            tab.Controls.Add(salida);
            boton(tab,"Ver estructura",440,60,175,()=>{
                switch(tipo.Text){
                    case "Lista simple": salida.Text=string.Join(" -> ",carrito.elementos().Select(x=>x.nombre))+" -> NULL";break;
                    case "Lista doble": salida.Text="NULL <-> "+string.Join(" <-> ",gestor.ver_historial(false).Select(x=>x.pago_codigo+":"+x.accion))+" <-> NULL";break;
                    case "Lista circular": salida.Text=string.Join(" -> ",gestor.ver_pendientes().Select(x=>x.codigo))+" -> inicio (si no está vacía)";break;
                    case "Cola FIFO": salida.Text="Frente -> "+string.Join(" -> ",gestor.ver_cola().Select(x=>x.codigo))+" <- Final";break;
                    case "Pila LIFO": salida.Text="Cima -> "+string.Join(" -> ",gestor.ver_pila().Select(x=>x.codigo));break;
                    case "Árbol ABB": salida.Text=gestor.recorrido_arbol(orden.Text)+"\r\n\r\nNodo | Izquierdo | Derecho\r\n"+string.Join("\r\n",gestor.enlaces_arbol().Select(x=>x.Item1+" | "+x.Item2+" | "+x.Item3));break;
                    default: salida.Text=grafo.adyacencias();break;
                }
            },true);
            boton(tab,"Comparar búsquedas",255,116,225,()=>salida.Text=gestor.comparar_busquedas(codigo.Text));
            boton(tab,"Estadísticas",500,116,175,()=>{
                var p=gestor.ver_pagos().ToArray();
                salida.Text=string.Join("\r\n",p.GroupBy(x=>x.simulada?"Sintético":"Ingreso manual").Select(g=>g.Key+" | pagos: "+g.Count()+"\r\n"+string.Join("\r\n",g.GroupBy(x=>x.estado).Select(z=>z.Key+": "+z.Count()))+"\r\n"+string.Join("\r\n",g.GroupBy(x=>x.medio).Select(z=>z.Key+": S/ "+z.Sum(x=>x.monto).ToString("F2")))));
            });
            boton(tab,"Exportar texto",695,116,180,()=>{using(var d=new SaveFileDialog{Filter="Texto|*.txt",FileName="resultado_sarita.txt"})if(d.ShowDialog()==DialogResult.OK)System.IO.File.WriteAllText(d.FileName,salida.Text);});
        }
        private void crear_tab_grafos()
        {
            TabPage tab = nueva_tab("6. Grafos");
            etiqueta(tab, "RED ACADÉMICA DE SINCRONIZACIÓN — 5 puntos ficticios", 20, 19, 1120, 36, true);
            etiqueta(tab, "Cada arista indica minutos SIMULADOS. No son agencias reales de Bodega Sarita.", 20, 60, 1120, 35);
            lienzo_grafo = new Panel { Location = new Point(20, 104), Size = new Size(540, 430),
                BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White };
            lienzo_grafo.Paint += dibujar_grafo;
            tab.Controls.Add(lienzo_grafo);
            txt_grafos = new TextBox { Location = new Point(585, 104), Size = new Size(596, 430),
                Multiline = true, ReadOnly = true, Font = new Font("Consolas", 10),
                ScrollBars = ScrollBars.Both, WordWrap = false, Text = grafo.mostrar_matriz() };
            tab.Controls.Add(txt_grafos);
            boton(tab, "Matriz", 20, 550, 125, () => mostrar_grafo_sin_resaltado(grafo.mostrar_matriz()));
            boton(tab, "Floyd", 155, 550, 125, () => { aristas_resaltadas.Clear(); lienzo_grafo.Invalidate(); txt_grafos.Text = grafo.mostrar_floyd(); txt_grafos.SelectionStart = 0; txt_grafos.ScrollToCaret(); }, true);
            boton(tab, "Warshall", 290, 550, 125, () => mostrar_grafo_sin_resaltado(grafo.mostrar_warshall()));
            boton(tab, "Prim", 425, 550, 125, () => { txt_grafos.Text = grafo.mostrar_prim(); aristas_resaltadas.Clear(); foreach(var a in grafo.prim()) aristas_resaltadas.Add(clave_arista(a.Item1,a.Item2)); lienzo_grafo.Invalidate(); });
            boton(tab, "Simular corte / restablecer A-C", 585, 550, 310, () =>
            {
                if (!red_alternada) { peso_ac = grafo.peso(0,2); grafo.quitar(0, 2); }
                else grafo.conectar(0, 2, peso_ac);
                aristas_resaltadas.Clear();
                red_alternada = !red_alternada;
                lienzo_grafo.Invalidate();
                txt_grafos.Text = "Estado A—C: " + (red_alternada ? "interrumpido" : "normal") + "\r\n\r\n" + grafo.mostrar_floyd();
            });
            var origen=combo(tab,20,605,100,"A","B","C","D","E");
            boton(tab,"Dijkstra",130,600,125,()=>{txt_grafos.Text=grafo.mostrar_dijkstra(origen.SelectedIndex); int[] ant; grafo.dijkstra(origen.SelectedIndex,out ant); aristas_resaltadas.Clear(); for(int i=0;i<ant.Length;i++)if(ant[i]>=0)aristas_resaltadas.Add(clave_arista(i,ant[i])); lienzo_grafo.Invalidate();});
            boton(tab,"BFS",265,600,90,()=>mostrar_grafo_sin_resaltado(grafo.recorrido(origen.SelectedIndex,true)));
            boton(tab,"DFS",365,600,90,()=>mostrar_grafo_sin_resaltado(grafo.recorrido(origen.SelectedIndex,false)));
            boton(tab,"Adyacencias",465,600,150,()=>mostrar_grafo_sin_resaltado(grafo.adyacencias()));
            var destino=combo(tab,630,605,100,"A","B","C","D","E"); destino.SelectedIndex=1;
            var peso=numero(tab,740,605,90,0,4,10000);
            boton(tab,"Cambiar peso",840,600,150,()=>{grafo.conectar(origen.SelectedIndex,destino.SelectedIndex,(int)peso.Value); if(clave_arista(origen.SelectedIndex,destino.SelectedIndex)=="0:2")red_alternada=false; aristas_resaltadas.Clear();lienzo_grafo.Invalidate();txt_grafos.Text=grafo.mostrar_matriz();});
        }
        private void mostrar_grafo_sin_resaltado(string resultado)
        {
            aristas_resaltadas.Clear();
            lienzo_grafo.Invalidate();
            txt_grafos.Text = resultado;
            txt_grafos.SelectionStart = 0;
            txt_grafos.ScrollToCaret();
        }
        private void dibujar_grafo(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Point[] pts = { new Point(255, 45), new Point(90, 150), new Point(420, 150),
                new Point(155, 340), new Point(355, 340) };
            for (int i = 0; i < 5; i++)
                for (int j = i + 1; j < 5; j++)
                {
                    int w = grafo.peso(i, j);
                    if (w == grafo_ponderado.infinito) continue;
                    using (Pen lapiz = new Pen(aristas_resaltadas.Contains(clave_arista(i,j)) ? Color.SeaGreen : Color.FromArgb(125, 142, 161), aristas_resaltadas.Contains(clave_arista(i,j)) ? 4 : 2))
                        e.Graphics.DrawLine(lapiz, pts[i], pts[j]);
                    int x = (pts[i].X + pts[j].X) / 2;
                    int y = (pts[i].Y + pts[j].Y) / 2;
                    e.Graphics.FillRectangle(Brushes.White, x - 13, y - 13, 29, 25);
                    using(var f = new Font("Segoe UI", 10, FontStyle.Bold)) e.Graphics.DrawString(w.ToString(), f, Brushes.DarkOrange, x - 8, y - 11);
                }
            for (int i = 0; i < 5; i++)
            {
                Rectangle circulo = new Rectangle(pts[i].X - 28, pts[i].Y - 28, 56, 56);
                using (Brush b = new SolidBrush(oscuro)) e.Graphics.FillEllipse(b, circulo);
                using(var f = new Font("Segoe UI", 15, FontStyle.Bold)) e.Graphics.DrawString(((char)('A' + i)).ToString(), f, Brushes.White,
                    circulo.X + 18, circulo.Y + 10);
                using(var f = new Font("Segoe UI", 9)) e.Graphics.DrawString(grafo.nombres[i], f, Brushes.Black, circulo.X - 12, circulo.Bottom + 3);
            }
        }
        private void crear_tab_pruebas()
        {
            TabPage tab = nueva_tab("7. Pruebas");
            etiqueta(tab, "GENERADOR DE PRUEBAS — Datos totalmente sintéticos", 20, 20, 1050, 38, true);
            etiqueta(tab, "Crea ventas artificiales para estudiar la cola, las estructuras y los estados. No representan transacciones reales.",
                20, 64, 1110, 57);
            etiqueta(tab, "Cantidad de ventas por generar (1 a 1000)", 20, 153, 530);
            num_sim = numero(tab, 20, 190, 170, 0, 15m, 1000m);
            num_sim.Minimum = 1m;
            boton(tab, "Generar ventas de prueba", 210, 186, 280, () =>
            {
                int cantidad = gestor.generar_simulacion((int)num_sim.Value);
                actualizar_todo();
                txt_sim_resultados.Text = "Se generaron " + cantidad + " ventas sintéticas.\r\n" +
                    "Los archivos de simulación se guardan SEPARADOS de los manuales.\r\n" +
                    "Use Cola FIFO o el botón siguiente para procesar.";
            }, true);
            boton(tab, "Procesar cola + reintentos (simulado)", 515, 186, 405, () =>
            {
                txt_sim_resultados.Text = gestor.procesar_lote_automatico();
                actualizar_todo();
            });
            txt_sim_resultados = new TextBox { Location = new Point(20, 267), Size = new Size(1100, 230),
                Multiline = true, ReadOnly = true, Font = new Font("Consolas", 10.5f),
                ScrollBars = ScrollBars.Vertical, BackColor = Color.FromArgb(245, 247, 250),
                Text = "Aquí aparecerán los resultados medidos en la computadora.\r\n" +
                    "Pruebas sugeridas: 15 ventas (referencia de campo), 100 y 500 ventas sintéticas." };
            tab.Controls.Add(txt_sim_resultados);
            etiqueta(tab, "LIMITACIONES: tiempo medido en memoria/proceso local ≠ tiempo real de atención o demora de billetera bancaria.",
                20, 535, 1175, 60, true);
            boton(tab, "Guardar resultado fechado", 370, 610, 255, () => { using(var d = new SaveFileDialog { Filter="Texto|*.txt", FileName="prueba_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".txt" }) if(d.ShowDialog()==DialogResult.OK) System.IO.File.WriteAllText(d.FileName,DateTime.Now.ToString("o")+"\r\n"+txt_sim_resultados.Text); });
            boton(tab, "Copia de seguridad", 640, 610, 220, () => { using(var d = new FolderBrowserDialog()) if(d.ShowDialog()==DialogResult.OK) MessageBox.Show(gestor.copia_seguridad(d.SelectedPath)); });
            boton(tab, "Abrir carpeta de archivos CSV", 20, 610, 330, () =>
            {
                System.Diagnostics.Process.Start("explorer.exe", "\"" + gestor.carpeta_datos + "\"");
            });
        }
    }
}
