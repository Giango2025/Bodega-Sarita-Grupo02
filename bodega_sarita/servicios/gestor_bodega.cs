using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using bodega_sarita.estructuras;
using bodega_sarita.modelos;

namespace bodega_sarita.servicios
{
    public sealed class gestor_bodega
    {
        public const string en_cola = "En cola";
        public const string confirmado = "Confirmado";
        public const string pendiente = "Pendiente";
        public const string rechazado = "Rechazado";
        public const string revision = "Revisión manual";
        public const string corregido = "Corregido";
        public const string revertido = "Revertido";

        private readonly lista_simple<producto> productos = new lista_simple<producto>();
        private readonly lista_simple<venta> ventas = new lista_simple<venta>();
        private readonly lista_simple<pago> pagos = new lista_simple<pago>();
        private readonly lista_doble<movimiento> historial = new lista_doble<movimiento>();
        private readonly cola<pago> espera = new cola<pago>();
        private readonly lista_circular<pago> pendientes = new lista_circular<pago>();
        private readonly pila<pago> reversibles = new pila<pago>();
        private readonly arbol_binario_busqueda indice = new arbol_binario_busqueda();
        private DateTime ultimo_instante = DateTime.MinValue;
        private DateTime instante()
        {
            DateTime ahora = DateTime.Now;
            if (ahora <= ultimo_instante) ahora = ultimo_instante.AddTicks(1);
            ultimo_instante = ahora; return ahora;
        }
        private int sec_producto;
        private int sec_venta;
        private int sec_pago;
        private readonly string carpeta;
        private readonly List<movimiento> movimientos_cargados = new List<movimiento>();
        public string carpeta_datos { get { return carpeta; } }
        public int cantidad_cola { get { return espera.cantidad; } }
        public int cantidad_pendientes { get { return pendientes.cantidad; } }
        public int cantidad_reversibles { get { return reversibles.cantidad; } }
        public int cantidad_ventas { get { return ventas.cantidad; } }
        public int cantidad_pagos { get { return pagos.cantidad; } }
        public int cantidad_indices { get { return indice.cantidad; } }

        public gestor_bodega(string ruta_alternativa = null)
        {
            carpeta = ruta_alternativa ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BodegaSarita", "datos");
            Directory.CreateDirectory(carpeta);
            cargar();
            if (productos.cantidad == 0) agregar_catalogo_demostrativo();
        }

        private static string moneda(decimal importe) { return importe.ToString("0.00", CultureInfo.InvariantCulture); }
        private static decimal parse_monto(string valor) { return decimal.Parse(valor, CultureInfo.InvariantCulture); }
        private static string fecha(DateTime instante) { return instante.ToString("o", CultureInfo.InvariantCulture); }
        private static DateTime parse_fecha(string valor) { return DateTime.Parse(valor, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind); }
        private static bool es_digital(pago p) { return p.medio == "Yape" || p.medio == "Plin"; }
        private static string codigo_siguiente(string prefijo, ref int contador)
        {
            contador++;
            return prefijo + contador.ToString("D6", CultureInfo.InvariantCulture);
        }
        private static void actualizar_secuencia(string codigo, string prefijo, ref int contador)
        {
            if (!codigo.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase)) return;
            int valor;
            if (int.TryParse(codigo.Substring(prefijo.Length), out valor)) contador = Math.Max(contador, valor);
        }
        private void registrar(movimiento m) { historial.agregar(m); }
        private void evento(pago p, string accion, string detalle, decimal monto)
        {
            registrar(new movimiento { fecha = instante(), pago_codigo = p.codigo, accion = accion,
                detalle = detalle, monto = monto, simulada = p.simulada });
        }

        public IEnumerable<producto> ver_productos() { return productos.elementos(); }
        public IEnumerable<venta> ver_ventas() { return ventas.elementos(); }
        public IEnumerable<pago> ver_pagos() { return pagos.elementos(); }
        public IEnumerable<pago> ver_cola() { return espera.elementos(); }
        public IEnumerable<pago> ver_pendientes() { return pendientes.elementos(); }
        public IEnumerable<movimiento> ver_historial(bool descendente)
        { return descendente ? historial.atras() : historial.adelante(); }
        public pago ver_tope() { return reversibles.cantidad == 0 ? null : reversibles.consultar_cima(); }

        public IEnumerable<pago> ver_pila() { return reversibles.elementos(); }
        public List<Tuple<string,string,string>> enlaces_arbol() { return indice.enlaces(); }
        public string recorrido_arbol(string orden) { return string.Join(" -> ", indice.recorrer(orden).Select(x=>x.codigo)); }
        public string comparar_busquedas(string codigo)
        {
            codigo=(codigo??"").Trim();
            // Mismo universo: códigos de venta y de pago. Preparación fuera del cronómetro.
            var lista=ventas.elementos().Select(v=>v.codigo).Concat(pagos.elementos().Select(p=>p.codigo)).ToArray();
            var orden=indice.ordenados().Select(x=>x.codigo).ToArray();
            var cmp=StringComparer.OrdinalIgnoreCase;
            int a=0,b=0,c=0; bool f1=false,f2=false;
            var reloj=Stopwatch.StartNew();
            foreach(string x in lista){a++;if(cmp.Equals(x,codigo)){f1=true;break;}}
            reloj.Stop(); double t1=reloj.Elapsed.TotalMilliseconds;
            reloj.Restart(); int iz=0,de=orden.Length-1;
            while(iz<=de){int m=iz+(de-iz)/2;b++;int k=cmp.Compare(codigo,orden[m]);if(k==0){f2=true;break;}if(k<0)de=m-1;else iz=m+1;}
            reloj.Stop(); double t2=reloj.Elapsed.TotalMilliseconds;
            reloj.Restart(); bool f3=indice.buscar(codigo,out c)!=null; reloj.Stop();
            return "Código: "+codigo+" | registros: "+lista.Length+"\r\nSecuencial: "+f1+" | "+a+" comparaciones | "+t1.ToString("F6")+" ms\r\nBinaria: "+f2+" | "+b+" comparaciones | "+t2.ToString("F6")+" ms\r\nABB: "+f3+" | "+c+" comparaciones | "+reloj.Elapsed.TotalMilliseconds.ToString("F6")+" ms\r\nUna ejecución; excluye preparación. Repetir para comparar tiempos.";
        }
        public producto buscar_producto(string codigo, out int comparaciones)
        {
            producto encontrado;
            productos.buscar(p => string.Equals(p.codigo, (codigo ?? "").Trim(), StringComparison.OrdinalIgnoreCase), out encontrado, out comparaciones);
            return encontrado;
        }
        public int ordenar_catalogo()
        {
            int n = productos.ordenar_burbuja((a,b) => StringComparer.CurrentCultureIgnoreCase.Compare(a.nombre,b.nombre));
            guardar_todo(); return n;
        }
        public producto nuevo_producto(string nombre, string unidad, decimal precio, bool guardar_catalogo)
        {
            nombre = (nombre ?? "").Trim();
            if (nombre.Length < 2) throw new ArgumentException("El nombre del producto debe tener al menos dos caracteres.");
            if (unidad != "Unidad" && unidad != "kg") throw new ArgumentException("Seleccione Unidad o kg.");
            if (precio <= 0 || precio != decimal.Round(precio, 2)) throw new ArgumentException("El precio debe ser mayor que cero.");
            producto p = new producto { codigo = guardar_catalogo ? codigo_siguiente("PR", ref sec_producto) : "TEMP",
                nombre = nombre, unidad = unidad, precio = precio };
            if (guardar_catalogo) { productos.agregar(p); guardar_todo(); }
            return p;
        }
        private void agregar_catalogo_demostrativo()
        {
            // Estos importes son ficticios: NO provienen de la observación de campo.
            nuevo_producto("Papa (ejemplo)", "kg", 3.50m, true);
            nuevo_producto("Camote (ejemplo)", "kg", 3.00m, true);
            nuevo_producto("Carne (ejemplo)", "kg", 24.00m, true);
            nuevo_producto("Limón (ejemplo)", "kg", 4.00m, true);
            nuevo_producto("Agua (ejemplo)", "Unidad", 2.50m, true);
            nuevo_producto("Champú (ejemplo)", "Unidad", 9.00m, true);
            nuevo_producto("Piqueo (ejemplo)", "Unidad", 2.00m, true);
        }

        public venta crear_venta(string cliente, IEnumerable<linea_venta> detalle,
            decimal efectivo, decimal yape, decimal plin, bool simulada, bool guardar = true)
        {
            List<linea_venta> lineas = detalle.ToList();
            if (lineas.Count == 0) throw new ArgumentException("Agregue al menos un producto.");
            decimal total = 0;
            foreach (linea_venta l in lineas)
            {
                if (l == null || (l.unidad != "Unidad" && l.unidad != "kg") || l.cantidad <= 0 || l.precio_unitario <= 0 || l.cantidad != decimal.Round(l.cantidad, 2) || l.precio_unitario != decimal.Round(l.precio_unitario, 2) || l.subtotal <= 0)
                    throw new ArgumentException("Las cantidades y los precios deben ser positivos.");
                if (l.unidad == "Unidad" && l.cantidad != decimal.Truncate(l.cantidad))
                    throw new ArgumentException("Los productos por unidad requieren cantidades enteras.");
                total += l.subtotal;
            }
            total = decimal.Round(total, 2, MidpointRounding.AwayFromZero);
            if (efectivo < 0 || yape < 0 || plin < 0 || efectivo != decimal.Round(efectivo, 2) || yape != decimal.Round(yape, 2) || plin != decimal.Round(plin, 2) || efectivo + yape + plin != total)
                throw new ArgumentException("Los montos en efectivo, Yape y Plin deben sumar exactamente S/ " + total.ToString("0.00") + ".");
            venta v = new venta { codigo = codigo_siguiente("V", ref sec_venta),
                cliente = (cliente ?? "").Trim().Replace("\r", " ").Replace("\n", " "),
                total = total, fecha = instante(), simulada = simulada };
            foreach (linea_venta l in lineas)
                v.lineas.agregar(new linea_venta { producto_codigo = l.producto_codigo,
                    nombre = l.nombre, unidad = l.unidad, cantidad = l.cantidad, precio_unitario = l.precio_unitario });
            ventas.agregar(v);
            indice.insertar(new registro_indice { codigo = v.codigo, clase = "Venta", referencia_venta = v });
            if (efectivo > 0) nuevo_pago(v, "Efectivo", efectivo);
            if (yape > 0) nuevo_pago(v, "Yape", yape);
            if (plin > 0) nuevo_pago(v, "Plin", plin);
            if (guardar) guardar_todo();
            return v;
        }
        private void nuevo_pago(venta v, string medio, decimal monto)
        {
            pago p = new pago { codigo = codigo_siguiente("P", ref sec_pago), venta_codigo = v.codigo,
                medio = medio, monto = monto, monto_devuelto = 0m, reintentos = 0,
                estado = en_cola, fecha = instante(), fecha_procesado = DateTime.MinValue, simulada = v.simulada };
            pagos.agregar(p);
            indice.insertar(new registro_indice { codigo = p.codigo, clase = "Pago", referencia_pago = p });
            espera.encolar(p);
            evento(p, "Encolado", "Pago registrado en cola FIFO", monto);
        }
        private void confirmar(pago p, string detalle)
        {
            p.estado = confirmado;
            p.fecha_procesado = instante();
            if (es_digital(p)) reversibles.apilar(p);
            evento(p, "Confirmación simulada", detalle, p.monto);
        }
        public string procesar_siguiente(string resultado_digital, bool guardar = true)
        {
            if (espera.cantidad == 0) return "La cola está vacía.";
            pago p = espera.desencolar();
            if (p.medio == "Efectivo") confirmar(p, "Registro de efectivo (sin verificación bancaria)");
            else if (resultado_digital == "Confirmado") confirmar(p, "Notificación de pago simulada");
            else if (resultado_digital == "Rechazado")
            { p.estado = rechazado; evento(p, "Rechazo simulado", "No se confirmó el pago", 0); }
            else
            {
                p.estado = pendiente;
                pendientes.agregar(p);
                evento(p, "Pendiente", "Se traslada a la lista circular sin bloquear la cola", 0);
            }
            if (guardar) guardar_todo();
            return p.codigo + " [" + p.medio + "] → " + p.estado;
        }
        public string reintentar_siguiente(string resultado, bool guardar = true)
        {
            if (pendientes.cantidad == 0) return "No existen pagos en reintento.";
            pago p = pendientes.retirar_primero();
            p.reintentos++;
            if (resultado == "Confirmado") confirmar(p, "Confirmado en reintento " + p.reintentos);
            else if (resultado == "Rechazado")
            { p.estado = rechazado; evento(p, "Rechazo simulado", "Rechazado en reintento " + p.reintentos, 0); }
            else if (p.reintentos >= 3)
            {
                p.estado = revision;
                evento(p, "Revisión manual", "Se agotaron 3 reintentos sin confirmación", 0);
            }
            else
            {
                p.estado = pendiente;
                pendientes.agregar(p); // Se coloca al final: turno circular.
                evento(p, "Reintento fallido", "Intento " + p.reintentos + " de 3", 0);
            }
            if (guardar) guardar_todo();
            return p.codigo + " → " + p.estado + " (reintentos: " + p.reintentos + ")";
        }
        public string revertir_ultimo()
        {
            if (reversibles.cantidad == 0) throw new InvalidOperationException("No existen pagos digitales confirmados elegibles.");
            pago p = reversibles.desapilar(); // No se permite elegir un pago anterior.
            decimal resta = p.saldo;
            p.monto_devuelto += resta;
            p.estado = revertido;
            evento(p, "Reversión LIFO simulada", "Solo el último pago elegible en la pila", resta);
            guardar_todo();
            return "Reversión simulada de " + p.codigo + ", por S/ " + resta.ToString("0.00") + ".";
        }
        public string correccion_parcial(string codigo, decimal monto)
        {
            pago p = buscar_pago(codigo);
            if (p == null) throw new ArgumentException("No se encontró el código de pago.");
            if (!es_digital(p) || (p.estado != confirmado && p.estado != corregido))
                throw new ArgumentException("Solo se admiten correcciones parciales de pagos digitales confirmados.");
            if (monto <= 0 || monto >= p.saldo || monto != decimal.Round(monto, 2))
                throw new ArgumentException("La corrección debe ser mayor que cero y menor que el saldo; las reversiones totales respetan LIFO.");
            p.monto_devuelto += monto;
            p.estado = corregido; // Se mantiene en la pila para una eventual reversión posterior.
            evento(p, "Corrección parcial simulada", "Ajuste independiente; el orden LIFO no cambia", monto);
            guardar_todo();
            return "Corrección simulada registrada. Saldo de " + p.codigo + ": S/ " + p.saldo.ToString("0.00") + ".";
        }
        public venta buscar_venta(string codigo)
        {
            int comparaciones; var item = indice.buscar((codigo ?? "").Trim(), out comparaciones);
            return item == null ? null : item.referencia_venta;
        }
        public pago buscar_pago(string codigo)
        {
            int comparaciones; var item = indice.buscar((codigo ?? "").Trim(), out comparaciones);
            return item == null ? null : item.referencia_pago;
        }
        public string consulta_por_arbol(string codigo)
        {
            codigo = (codigo ?? "").Trim().ToUpperInvariant();
            int comparaciones;
            registro_indice idx = indice.buscar(codigo, out comparaciones);
            if (idx == null) return "No se encontró '" + codigo + "' en el árbol. Comparaciones: " + comparaciones;
            if (idx.clase == "Venta")
            {
                venta v = idx.referencia_venta;
                if (v == null) return "Índice inconsistente: falta la venta.";
                return "VENTA " + v.codigo + "\r\nCliente: " + (v.cliente == "" ? "No indicado" : v.cliente) +
                    "\r\nFecha: " + v.fecha.ToString("g") + "\r\nTotal: S/ " + v.total.ToString("0.00") +
                    "\r\nOrigen: " + (v.simulada ? "SIMULACIÓN" : "Ingreso manual") +
                    "\r\nPagos: " + string.Join(", ", pagos.elementos().Where(p => p.venta_codigo == v.codigo).Select(p => p.codigo + " " + p.estado)) +
                    "\r\nComparaciones ABB: " + comparaciones;
            }
            pago p2 = idx.referencia_pago;
            if (p2 == null) return "Índice inconsistente: falta el pago.";
            return "PAGO " + p2.codigo + "\r\nVenta asociada: " + p2.venta_codigo +
                "\r\nMedio: " + p2.medio + "\r\nMonto: S/ " + p2.monto.ToString("0.00") +
                "\r\nDevuelto simulado: S/ " + p2.monto_devuelto.ToString("0.00") +
                "\r\nEstado: " + p2.estado + "\r\nReintentos: " + p2.reintentos +
                "\r\nFecha: " + p2.fecha.ToString("g") +
                "\r\nOrigen: " + (p2.simulada ? "SIMULACIÓN" : "Ingreso manual") +
                "\r\nComparaciones ABB: " + comparaciones;
        }
        public void equilibrar_indice() { indice.reconstruir_equilibrado(); }

        public int generar_simulacion(int cantidad)
        {
            if (cantidad < 1 || cantidad > 1000) throw new ArgumentException("Genere entre 1 y 1000 ventas por lote.");
            producto[] catalogo = productos.elementos().ToArray();
            if (catalogo.Length == 0) throw new InvalidOperationException("Necesita productos para simular ventas.");
            Random aleatorio = new Random(9371 + cantidad + sec_venta);
            for (int i = 0; i < cantidad; i++)
            {
                producto p = catalogo[aleatorio.Next(catalogo.Length)];
                decimal n = p.unidad == "kg" ? (aleatorio.Next(1, 9) / 2m) : (decimal)aleatorio.Next(1, 5);
                linea_venta l = new linea_venta { producto_codigo = p.codigo, nombre = p.nombre,
                    unidad = p.unidad, cantidad = n, precio_unitario = p.precio };
                int metodo = aleatorio.Next(4);
                decimal efectivo = metodo == 0 ? l.subtotal : 0m;
                decimal yape = metodo == 1 || metodo == 3 ? l.subtotal : 0m;
                decimal plin = metodo == 2 ? l.subtotal : 0m;
                crear_venta("SIMULADO", new[] { l }, efectivo, yape, plin, true, false);
            }
            indice.reconstruir_equilibrado();
            guardar_todo();
            return cantidad;
        }
        public string procesar_lote_automatico()
        {
            Stopwatch cronometro = Stopwatch.StartNew();
            int total = 0, aprobados = 0, en_revision = 0, intentos_lote = 0;
            Random a = new Random(31 + espera.cantidad);
            while (espera.cantidad > 0)
            {
                string resultado = a.Next(10) < 7 ? "Confirmado" : (a.Next(3) == 0 ? "Rechazado" : "Pendiente");
                procesar_siguiente(resultado, false);
                total++;
            }
            // La lista circular se recorre por turnos con máximo 3 verificaciones.
            while (pendientes.cantidad > 0)
            {
                string resultado = a.Next(10) < 6 ? "Confirmado" : "Pendiente";
                reintentar_siguiente(resultado, false); intentos_lote++;
            }
            foreach (pago p in pagos.elementos())
            {
                if (p.estado == confirmado || p.estado == corregido) aprobados++;
                if (p.estado == revision) en_revision++;
            }
            cronometro.Stop();
            guardar_todo();
            return "Procesados en este lote: " + total + "\r\n" +
                "Reintentos en este lote: " + intentos_lote + "\r\n" +
                "Tiempo de algoritmo + actualización de estructuras: " + cronometro.Elapsed.TotalMilliseconds.ToString("0.000") + " ms\r\n" +
                "Pagos confirmados acumulados: " + aprobados + "\r\n" +
                "Pendientes de revisión acumulados: " + en_revision + "\r\n" +
                "NOTA: No es un tiempo real de espera de clientes ni una medición bancaria.";
        }

        public string copia_seguridad(string destino)
        {
            string nueva = Path.Combine(destino, "Sarita_respaldo_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + "_" + Guid.NewGuid().ToString("N").Substring(0,8));
            Directory.CreateDirectory(nueva);
            foreach (string archivo in Directory.GetFiles(carpeta, "*.csv")) File.Copy(archivo, Path.Combine(nueva, Path.GetFileName(archivo)));
            return nueva;
        }
        private string ruta(string nombre) { return Path.Combine(carpeta, nombre + ".csv"); }
        private void guardar_todo()
        {
            // Antes de modificar los CSV, guardar la última versión completa en una carpeta aparte.
            // El respaldo es manualmente recuperable, no una transacción ACID.
            if (File.Exists(Path.Combine(carpeta, "guardado_completo.ok")))
            {
                string anterior = Path.Combine(carpeta, "respaldo_anterior");
                Directory.CreateDirectory(anterior);
                foreach (string f in Directory.GetFiles(carpeta, "*.csv")) File.Copy(f, Path.Combine(anterior, Path.GetFileName(f)), true);
                File.Delete(Path.Combine(carpeta, "guardado_completo.ok"));
            }
            string enProceso = Path.Combine(carpeta, "guardado_en_proceso.flag");
            File.WriteAllText(enProceso, DateTime.Now.ToString("o"));
            archivo_csv.escribir(ruta("catalogo_productos"), productos.elementos().Select(p => archivo_csv.linea(p.codigo, p.nombre, p.unidad, moneda(p.precio))));
            guardar_grupo(false, "manuales");
            guardar_grupo(true, "simulaciones");
            File.WriteAllText(Path.Combine(carpeta, "guardado_completo.ok"), DateTime.Now.ToString("o"));
            File.Delete(enProceso);
        }
        private void guardar_grupo(bool simulada, string grupo)
        {
            archivo_csv.escribir(ruta(grupo + "_ventas"), ventas.elementos().Where(v => v.simulada == simulada).Select(v =>
                archivo_csv.linea(v.codigo, v.cliente, fecha(v.fecha), moneda(v.total))));
            archivo_csv.escribir(ruta(grupo + "_lineas"), ventas.elementos().Where(v => v.simulada == simulada).SelectMany(v =>
                v.lineas.elementos().Select(l => archivo_csv.linea(v.codigo, l.producto_codigo, l.nombre, l.unidad, moneda(l.cantidad), moneda(l.precio_unitario)))));
            archivo_csv.escribir(ruta(grupo + "_pagos"), pagos.elementos().Where(p => p.simulada == simulada).Select(p =>
                archivo_csv.linea(p.codigo, p.venta_codigo, p.medio, moneda(p.monto), moneda(p.monto_devuelto),
                    p.estado, p.reintentos.ToString(CultureInfo.InvariantCulture), fecha(p.fecha), fecha(p.fecha_procesado))));
            archivo_csv.escribir(ruta(grupo + "_movimientos"), historial.adelante().Where(m => m.simulada == simulada).Select(m =>
                archivo_csv.linea(fecha(m.fecha), m.pago_codigo, m.accion, m.detalle, moneda(m.monto))));
        }
        private void cargar()
        {
            if (File.Exists(Path.Combine(carpeta, "guardado_en_proceso.flag")))
                throw new InvalidDataException("Guardado interrumpido. Revise los CSV y la carpeta respaldo_anterior antes de recuperar manualmente los datos.");
            foreach (string[] x in archivo_csv.leer(ruta("catalogo_productos")))
            {
                if (x.Length != 4) throw new InvalidDataException("Fila inválida en catálogo.");
                productos.agregar(new producto { codigo = x[0], nombre = x[1], unidad = x[2], precio = parse_monto(x[3]) });
                actualizar_secuencia(x[0], "PR", ref sec_producto);
            }
            cargar_grupo(false, "manuales");
            cargar_grupo(true, "simulaciones");
            indice.reconstruir_equilibrado();
            validar_registros();
            ultimo_instante = movimientos_cargados.Select(m=>m.fecha).Concat(pagos.elementos().Select(p=>p.fecha)).Concat(pagos.elementos().Select(p=>p.fecha_procesado)).Concat(ventas.elementos().Select(v=>v.fecha)).DefaultIfEmpty(DateTime.MinValue).Max();
            List<pago> orden = pagos.elementos().OrderBy(p => p.fecha_procesado).ThenBy(p => p.codigo).ToList();
            foreach (movimiento m in movimientos_cargados.OrderBy(m => m.fecha).ThenBy(m => m.pago_codigo)) registrar(m);
            foreach (pago p in pagos.elementos().OrderBy(p => p.fecha).ThenBy(p => p.codigo))
            {
                if (p.estado == en_cola) espera.encolar(p);
            }
            var ultimo_mov = movimientos_cargados.GroupBy(m=>m.pago_codigo).ToDictionary(g=>g.Key,g=>g.Max(m=>m.fecha));
            foreach (pago p in pagos.elementos().Where(x=>x.estado==pendiente).OrderBy(x=>
                ultimo_mov.ContainsKey(x.codigo) ? ultimo_mov[x.codigo] : x.fecha).ThenBy(x=>x.codigo))
                pendientes.agregar(p);
            foreach (pago p in orden)
                if (es_digital(p) && (p.estado == confirmado || p.estado == corregido)) reversibles.apilar(p);
        }
        private void validar_registros()
        {
            var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (producto p in productos.elementos())
                if (!codigos.Add(p.codigo) || p.precio <= 0 || (p.unidad != "Unidad" && p.unidad != "kg"))
                    throw new InvalidDataException("Catálogo inconsistente: " + p.codigo);
            var totales = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (pago p in pagos.elementos())
            {
                venta v = buscar_venta(p.venta_codigo);
                if (v == null || v.simulada != p.simulada || p.monto <= 0 || p.monto_devuelto < 0 || p.monto_devuelto > p.monto || p.reintentos < 0 || p.reintentos > 3 ||
                    !new[] { en_cola, confirmado, pendiente, rechazado, revision, corregido, revertido }.Contains(p.estado))
                    throw new InvalidDataException("Pago inconsistente: " + p.codigo);
                decimal total; totales.TryGetValue(v.codigo, out total); totales[v.codigo] = total + p.monto;
            }
            foreach (venta v in ventas.elementos())
            {
                decimal total;
                if (v.lineas.cantidad == 0 || v.lineas.elementos().Sum(l=>l.subtotal) != v.total || !totales.TryGetValue(v.codigo, out total) || total != v.total)
                    throw new InvalidDataException("Venta inconsistente: " + v.codigo);
            }
        }
        private void insertar_indice_unico(registro_indice dato)
        {
            int c; if (indice.buscar(dato.codigo, out c) != null) throw new InvalidDataException("Código duplicado: " + dato.codigo);
            indice.insertar(dato);
        }
        private void cargar_grupo(bool sim, string grupo)
        {
            foreach (string[] x in archivo_csv.leer(ruta(grupo + "_ventas")))
            {
                if (x.Length != 4) throw new InvalidDataException("Fila inválida en ventas.");
                venta cargada = new venta { codigo = x[0], cliente = x[1], fecha = parse_fecha(x[2]),
                    total = parse_monto(x[3]), simulada = sim };
                ventas.agregar(cargada);
                insertar_indice_unico(new registro_indice { codigo = x[0], clase = "Venta", referencia_venta = cargada });
                actualizar_secuencia(x[0], "V", ref sec_venta);
            }
            foreach (string[] x in archivo_csv.leer(ruta(grupo + "_lineas")))
            {
                if (x.Length != 6) throw new InvalidDataException("Fila inválida en detalle de ventas.");
                venta v = buscar_venta(x[0]);
                if (v == null) throw new InvalidDataException("Detalle sin venta: " + x[0]);
                v.lineas.agregar(new linea_venta { producto_codigo = x[1], nombre = x[2], unidad = x[3],
                    cantidad = parse_monto(x[4]), precio_unitario = parse_monto(x[5]) });
            }
            foreach (string[] x in archivo_csv.leer(ruta(grupo + "_pagos")))
            {
                if (x.Length != 9) throw new InvalidDataException("Fila inválida en pagos.");
                pago cargado = new pago { codigo = x[0], venta_codigo = x[1], medio = x[2],
                    monto = parse_monto(x[3]), monto_devuelto = parse_monto(x[4]), estado = x[5],
                    reintentos = int.Parse(x[6], CultureInfo.InvariantCulture), fecha = parse_fecha(x[7]),
                    fecha_procesado = parse_fecha(x[8]), simulada = sim };
                pagos.agregar(cargado);
                insertar_indice_unico(new registro_indice { codigo = x[0], clase = "Pago", referencia_pago = cargado });
                actualizar_secuencia(x[0], "P", ref sec_pago);
            }
            foreach (string[] x in archivo_csv.leer(ruta(grupo + "_movimientos")))
            {
                if (x.Length != 5) throw new InvalidDataException("Fila inválida en historial.");
                movimientos_cargados.Add(new movimiento { fecha = parse_fecha(x[0]), pago_codigo = x[1],
                    accion = x[2], detalle = x[3], monto = parse_monto(x[4]), simulada = sim });
            }
        }
    }
}
