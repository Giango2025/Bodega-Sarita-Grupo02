using System;
using System.IO;
using System.Linq;
using bodega_sarita.estructuras;
using bodega_sarita.modelos;
using bodega_sarita.servicios;

namespace pruebas
{
    internal static class pruebas
    {
        private static int ok;
        private static void comprobar(bool condicion, string nombre)
        {
            if (!condicion) throw new Exception("FALLÓ: " + nombre);
            Console.WriteLine("OK: " + nombre);
            ok++;
        }
        private static bool rechaza_argumento(Action accion)
        {
            try { accion(); return false; }
            catch (ArgumentException) { return true; }
        }
        private static void Main()
        {
            string carpeta = Path.Combine(Path.GetTempPath(), "test_sarita_" + Guid.NewGuid().ToString("N"));
            try
            {
                lista_simple<int> simple = new lista_simple<int>();
                simple.agregar(3); simple.agregar(1); simple.agregar(2);
                simple.ordenar_burbuja((a,b) => a.CompareTo(b));
                comprobar(simple.elementos().SequenceEqual(new[] {1,2,3}), "Burbuja sobre nodos");
                int dato, comparaciones;
                comprobar(simple.buscar(x => x == 2, out dato, out comparaciones) && dato == 2 && comparaciones == 2, "Busqueda secuencial");
                comprobar(simple.retirar_en(2) && simple.retirar_en(0) && simple.retirar_en(0) && simple.cantidad == 0, "Retirar nodos hasta vaciar");
                simple.agregar(9); comprobar(simple.elementos().Single() == 9, "Reinsertar tras vaciar");
                var vacia = new lista_simple<int>();
                comprobar(!vacia.buscar(x => true, out dato, out comparaciones) && comparaciones == 0
                    && !vacia.retirar_en(-1) && !vacia.retirar_en(0), "Lista simple vacía y límites");
                cola<int> q = new cola<int>(); q.encolar(10); q.encolar(20);
                comprobar(q.desencolar() == 10 && q.desencolar() == 20, "Cola FIFO");
                comprobar(q.cantidad == 0 && !q.elementos().Any(), "Cola vacía después de retirar");
                q.encolar(30);
                comprobar(q.desencolar() == 30 && q.cantidad == 0, "Cola reinserción");
                pila<int> p = new pila<int>(); p.apilar(10); p.apilar(20);
                comprobar(p.desapilar() == 20 && p.desapilar() == 10, "Pila LIFO");
                p.apilar(30);
                comprobar(p.consultar_cima() == 30 && p.cantidad == 1 && p.desapilar() == 30 && p.cantidad == 0, "Cima sin retirar y vaciado");
                lista_circular<string> circulo = new lista_circular<string>();
                circulo.agregar("uno"); circulo.agregar("dos");
                string primero = circulo.retirar_primero(); circulo.agregar(primero);
                comprobar(circulo.retirar_primero() == "dos", "Rotación lista circular");
                var ronda = new lista_circular<int>();
                ronda.agregar(1); ronda.agregar(2); ronda.agregar(3);
                ronda.agregar(ronda.retirar_primero());
                comprobar(ronda.elementos().SequenceEqual(new[]{2,3,1}), "Rotación de tres nodos");
                comprobar(ronda.retirar_primero()==2 && ronda.retirar_primero()==3 && ronda.retirar_primero()==1 && ronda.cantidad==0, "Vaciado circular");
                lista_doble<int> doble = new lista_doble<int>(); doble.agregar(1); doble.agregar(2);
                comprobar(doble.atras().First() == 2 && doble.adelante().First() == 1, "Lista doble");
                doble.agregar(3);
                comprobar(doble.adelante().SequenceEqual(new[]{1,2,3}) && doble.atras().SequenceEqual(new[]{3,2,1}), "Lista doble recorridos completos");
                arbol_binario_busqueda abb = new arbol_binario_busqueda();
                abb.insertar(new registro_indice { codigo = "P000002", clase = "Pago" });
                abb.insertar(new registro_indice { codigo = "P000001", clase = "Pago" });
                abb.insertar(new registro_indice { codigo = "P000003", clase = "Pago" });
                abb.reconstruir_equilibrado();
                int cmp;
                comprobar(abb.buscar("P000001", out cmp) != null && cmp <= 2, "Búsqueda ABB");
                comprobar(abb.buscar("p000003", out cmp) != null && abb.buscar("NO_EXISTE", out cmp) == null, "ABB consulta sin distinguir mayúsculas y ausencia");
                grafo_ponderado grafo = new grafo_ponderado();
                comprobar(grafo.floyd()[0, 2] == 6, "Floyd: ruta A-B-C cuesta 6");
                comprobar(grafo.floyd().Cast<int>().SequenceEqual(new[] {
                    0,4,6,9,14, 4,0,2,5,10, 6,2,0,3,8, 9,5,3,0,5, 14,10,8,5,0 }), "Floyd: matriz final completa");
                string trazaFloyd = grafo.mostrar_floyd();
                comprobar(Enumerable.Range(0, 6).All(i => trazaFloyd.Contains("D" + i + ":"))
                    && trazaFloyd.Contains("(MATRIZ FINAL)") && trazaFloyd.Contains("*"), "Floyd: matrices intermedias y mejoras");
                comprobar(grafo.warshall()[0, 4], "Warshall: A se comunica con E");
                comprobar(grafo.prim().Count == 4 && grafo.prim().Sum(e => e.Item3) == 14, "Prim: suma mínima 14");

                int[] anterior; comprobar(grafo.dijkstra(0,out anterior).SequenceEqual(new[]{0,4,6,9,14}), "Dijkstra desde A");
                string[] matrizDirecta = grafo.mostrar_matriz().Split(new[] {"\r\n", "\n"}, StringSplitOptions.RemoveEmptyEntries);
                string[] matrizAlcance = grafo.mostrar_warshall().Split(new[] {"\r\n", "\n"}, StringSplitOptions.RemoveEmptyEntries);
                comprobar(Enumerable.Range(0, 5).All(i => matrizDirecta[1][12 + i * 5] == (char)('A' + i)
                    && matrizAlcance[1][12 + i * 5] == (char)('A' + i)), "Encabezados de matrices alineados");
                var red = new grafo_ponderado();
                comprobar(rechaza_argumento(() => red.conectar(0,0,4))
                    && rechaza_argumento(() => red.conectar(0,1,0))
                    && rechaza_argumento(() => red.conectar(0,1,10001))
                    && red.peso(0,1)==4, "Aristas inválidas no modifican el grafo");
                red.quitar(0, 2);
                comprobar(red.peso(0, 2) == grafo_ponderado.infinito && red.floyd()[0, 2] == 6
                    && red.warshall()[0, 4], "Corte A-C conserva ruta alternativa");
                red.conectar(0, 2, 9);
                comprobar(red.peso(0, 2) == 9 && red.peso(2, 0) == 9, "Restauracion simetrica de A-C");
                red.conectar(0, 1, 12);
                int[] esperadas = {0, 11, 9, 12, 17};
                comprobar(red.dijkstra(0, out anterior).SequenceEqual(esperadas)
                    && Enumerable.Range(0, 5).All(i => red.floyd()[0, i] == esperadas[i]), "Floyd y Dijkstra con peso A-B modificado");
                red.conectar(0, 1, 4);
                comprobar(red.dijkstra(0, out anterior).SequenceEqual(new[] {0,4,6,9,14}), "Restauracion de peso A-B");
                red.quitar(1, 2);
                comprobar(red.recorrido(0, true) == "BFS: A -> B -> C -> D -> E"
                    && red.recorrido(0, false) == "DFS: A -> B -> D -> C -> E", "BFS y DFS con orden diferente");
                comprobar(abb.recorrer("Inorden").Select(x=>x.codigo).SequenceEqual(new[]{"P000001","P000002","P000003"}), "Inorden");
                comprobar(abb.recorrer("Preorden").First().codigo=="P000002" && abb.recorrer("Postorden").Last().codigo=="P000002", "Preorden y postorden");
                grafo.quitar(3,4); grafo.quitar(2,4);
                comprobar(!grafo.warshall()[0,4] && grafo.dijkstra(0,out anterior)[4]==grafo_ponderado.infinito && grafo.prim().Count==3, "Red desconectada");
                Directory.CreateDirectory(carpeta);
                string csvPrueba = Path.Combine(carpeta, "prueba_formato.csv");
                archivo_csv.escribir(csvPrueba, new[]{archivo_csv.linea("A;B", "C\"D", "E\nF")});
                comprobar(archivo_csv.leer(csvPrueba).Single().SequenceEqual(new[]{"A;B", "C\"D", "E F"}), "CSV conserva delimitadores y comillas");
                File.Delete(csvPrueba);
                gestor_bodega gestor = new gestor_bodega(carpeta);
                linea_venta l = new linea_venta { producto_codigo = "TMP", nombre = "Agua", unidad = "Unidad", cantidad = 2m, precio_unitario = 2.50m };
                var fraccion = new linea_venta { producto_codigo="TMP", nombre="Agua", unidad="Unidad", cantidad=0.5m, precio_unitario=2.50m };
                comprobar(rechaza_argumento(() => gestor.crear_venta("", new[]{fraccion}, 1.25m, 0m, 0m, false))
                    && gestor.cantidad_ventas == 0 && gestor.cantidad_pagos == 0, "Cantidad fraccionaria no genera registros");
                venta v = gestor.crear_venta("", new [] { l }, 2m, 3m, 0m, false);
                comprobar(v.total == 5m && gestor.cantidad_cola == 2, "Venta mixta genera dos pagos");
                comprobar(gestor.procesar_siguiente("Confirmado").Contains("Confirmado"), "Efectivo procesado FIFO");
                comprobar(gestor.procesar_siguiente("Pendiente").Contains("Pendiente"), "Pago digital pendiente");
                comprobar(gestor.cantidad_pendientes == 1 && gestor.cantidad_cola == 0, "Pendiente no bloquea la cola");
                gestor.reintentar_siguiente("Pendiente");
                gestor.reintentar_siguiente("Pendiente");
                gestor.reintentar_siguiente("Pendiente");
                comprobar(gestor.cantidad_pendientes == 0 && gestor.buscar_pago("P000002").estado == gestor_bodega.revision, "Tope estricto de tres reintentos");

                venta v2 = gestor.crear_venta("", new [] { l }, 0m, 5m, 0m, false);
                gestor.procesar_siguiente("Confirmado");
                string codigo = gestor.ver_tope().codigo;
                gestor.correccion_parcial(codigo, 1m);
                comprobar(gestor.ver_tope().saldo == 4m && gestor.ver_tope().estado == gestor_bodega.corregido, "Corrección parcial conserva pila");
                comprobar(rechaza_argumento(() => gestor.correccion_parcial(codigo, 0m))
                    && rechaza_argumento(() => gestor.correccion_parcial(codigo, 4m))
                    && rechaza_argumento(() => gestor.correccion_parcial(codigo, 5m))
                    && gestor.ver_tope().saldo == 4m, "Correcciones inválidas no cambian el saldo");
                gestor.revertir_ultimo();
                comprobar(gestor.buscar_pago(codigo).estado == gestor_bodega.revertido && gestor.buscar_pago(codigo).monto_devuelto == 5m,
                    "Reversión LIFO restante tras corrección parcial");
                comprobar(rechaza_argumento(() => gestor.correccion_parcial("P000001", 1m))
                    && rechaza_argumento(() => gestor.correccion_parcial(codigo, 1m)), "Efectivo y revertido no admiten corrección");
                gestor_bodega reinicio = new gestor_bodega(carpeta);
                comprobar(reinicio.buscar_venta(v2.codigo) != null && reinicio.buscar_pago(codigo).estado == gestor_bodega.revertido,
                    "Persistencia CSV tras reiniciar");
                comprobar(reinicio.consulta_por_arbol(v.codigo).Contains("VENTA"), "Índice de ventas reconstruido");
                reinicio.generar_simulacion(15);
                comprobar(File.Exists(Path.Combine(carpeta, "simulaciones_pagos.csv")), "Archivos de simulación separados");
                var a1 = reinicio.crear_venta("",new[]{l},0m,5m,0m,false);
                var a2 = reinicio.crear_venta("",new[]{l},0m,0m,5m,false);
                comprobar(reinicio.ver_ventas().Select(x=>x.codigo).Distinct().Count()==reinicio.cantidad_ventas
                    && reinicio.ver_pagos().Select(x=>x.codigo).Distinct().Count()==reinicio.cantidad_pagos, "Códigos únicos tras reinicio");
                // Drenar el lote anterior antes de comprobar los dos últimos pagos.
                while(reinicio.cantidad_cola>2) reinicio.procesar_siguiente("Confirmado",false);
                reinicio.procesar_siguiente("Pendiente"); reinicio.procesar_siguiente("Pendiente");
                reinicio.reintentar_siguiente("Pendiente");
                var ordenAntes=reinicio.ver_pendientes().Select(x=>x.codigo).ToArray();
                var reinicio2=new gestor_bodega(carpeta);
                comprobar(reinicio2.ver_pendientes().Select(x=>x.codigo).SequenceEqual(ordenAntes), "Ronda circular conservada al reiniciar");
                comprobar(reinicio2.buscar_venta(a1.codigo)!=null && reinicio2.buscar_venta(a2.codigo)!=null, "Referencias ABB restauradas");
                comprobar(reinicio2.buscar_pago("NO_EXISTE")==null, "Código inexistente");
                bool fallo=false;
                try { reinicio2.crear_venta("",new[]{l},0m,4m,0m,false); } catch(ArgumentException) { fallo=true; }
                comprobar(fallo, "Rechazo de total de pago incorrecto");
                string respaldo=reinicio2.copia_seguridad(carpeta);
                comprobar(File.Exists(Path.Combine(respaldo,"manuales_pagos.csv")), "Copia de seguridad manual");
                comprobar(Directory.Exists(Path.Combine(carpeta,"respaldo_anterior")), "Respaldo anterior al guardado");
                File.WriteAllText(Path.Combine(carpeta,"guardado_en_proceso.flag"),"prueba");
                fallo=false; try { new gestor_bodega(carpeta); } catch(InvalidDataException) { fallo=true; }
                comprobar(fallo,"Detecta guardado interrumpido sin sobrescribir archivos");
                Console.WriteLine("\r\nTODAS LAS PRUEBAS SUPERADAS: " + ok);
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.ToString());
                Environment.ExitCode = 1;
            }
            finally
            {
                try { if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true); } catch { }
            }
            Console.WriteLine("Presione ENTER para terminar.");
            Console.ReadLine();
        }
    }
}
