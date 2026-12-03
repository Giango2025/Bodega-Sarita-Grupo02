using System;
using System.Collections.Generic;
using bodega_sarita.modelos;

namespace bodega_sarita.estructuras
{
    public sealed class cola<T>
    {
        private sealed class nodo
        {
            public T dato;
            public nodo siguiente;
            public nodo(T dato) { this.dato = dato; }
        }
        private nodo primero;
        private nodo ultimo;
        public int cantidad { get; private set; }
        public void encolar(T dato)
        {
            nodo nuevo = new nodo(dato);
            if (primero == null) primero = nuevo;
            else ultimo.siguiente = nuevo;
            ultimo = nuevo;
            cantidad++;
        }
        public T desencolar()
        {
            if (primero == null) throw new InvalidOperationException("La cola está vacía.");
            T dato = primero.dato;
            primero = primero.siguiente;
            if (primero == null) ultimo = null;
            cantidad--;
            return dato;
        }
        public IEnumerable<T> elementos()
        {
            nodo actual = primero;
            while (actual != null) { yield return actual.dato; actual = actual.siguiente; }
        }
    }

    public sealed class pila<T>
    {
        private sealed class nodo
        {
            public T dato;
            public nodo siguiente;
            public nodo(T dato, nodo siguiente) { this.dato = dato; this.siguiente = siguiente; }
        }
        private nodo cima;
        public int cantidad { get; private set; }
        public void apilar(T dato) { cima = new nodo(dato, cima); cantidad++; }
        public IEnumerable<T> elementos()
        { for (nodo n = cima; n != null; n = n.siguiente) yield return n.dato; }
        public T consultar_cima()
        {
            if (cima == null) throw new InvalidOperationException("No hay pagos elegibles para revertir.");
            return cima.dato;
        }
        public T desapilar()
        {
            T dato = consultar_cima();
            cima = cima.siguiente;
            cantidad--;
            return dato;
        }
    }

    // ABB con nodos propios; puede desbalancearse, lo explicamos en el README.
    // La reconstrucción equilibrada evita una cadena larga después de cargar/generar lotes.
    public sealed class arbol_binario_busqueda
    {
        private sealed class nodo
        {
            public registro_indice dato;
            public nodo izquierdo;
            public nodo derecho;
            public nodo(registro_indice dato) { this.dato = dato; }
        }
        private nodo raiz;
        public int cantidad { get; private set; }
        public void insertar(registro_indice dato)
        {
            if (raiz == null) { raiz = new nodo(dato); cantidad++; return; }
            nodo actual = raiz;
            while (true)
            {
                int comparacion = StringComparer.OrdinalIgnoreCase.Compare(dato.codigo, actual.dato.codigo);
                if (comparacion == 0) { actual.dato = dato; return; }
                if (comparacion < 0)
                {
                    if (actual.izquierdo == null) { actual.izquierdo = new nodo(dato); cantidad++; return; }
                    actual = actual.izquierdo;
                }
                else
                {
                    if (actual.derecho == null) { actual.derecho = new nodo(dato); cantidad++; return; }
                    actual = actual.derecho;
                }
            }
        }
        public registro_indice buscar(string codigo, out int comparaciones)
        {
            nodo actual = raiz;
            comparaciones = 0;
            while (actual != null)
            {
                comparaciones++;
                int comparacion = StringComparer.OrdinalIgnoreCase.Compare(codigo, actual.dato.codigo);
                if (comparacion == 0) return actual.dato;
                actual = comparacion < 0 ? actual.izquierdo : actual.derecho;
            }
            return null;
        }
        // Traversal in-order iterativo para evitar desbordamiento de pila en un ABB degenerado.
        public List<registro_indice> ordenados()
        {
            List<registro_indice> resultado = new List<registro_indice>();
            Stack<nodo> pendientes = new Stack<nodo>();
            nodo actual = raiz;
            while (actual != null || pendientes.Count > 0)
            {
                while (actual != null) { pendientes.Push(actual); actual = actual.izquierdo; }
                actual = pendientes.Pop();
                resultado.Add(actual.dato);
                actual = actual.derecho;
            }
            return resultado;
        }
        public List<registro_indice> recorrer(string orden)
        {
            var resultado = new List<registro_indice>();
            visitar(raiz, orden, resultado); return resultado;
        }
        private static void visitar(nodo n, string orden, List<registro_indice> salida)
        {
            if (n == null) return;
            if (orden == "Preorden") salida.Add(n.dato);
            visitar(n.izquierdo, orden, salida);
            if (orden == "Inorden") salida.Add(n.dato);
            visitar(n.derecho, orden, salida);
            if (orden == "Postorden") salida.Add(n.dato);
        }
        public List<Tuple<string,string,string>> enlaces()
        {
            var salida = new List<Tuple<string,string,string>>();
            enlaces_nodo(raiz, salida); return salida;
        }
        private static void enlaces_nodo(nodo n, List<Tuple<string,string,string>> salida)
        {
            if (n == null) return;
            salida.Add(Tuple.Create(n.dato.codigo, n.izquierdo == null ? "" : n.izquierdo.dato.codigo,
                n.derecho == null ? "" : n.derecho.dato.codigo));
            enlaces_nodo(n.izquierdo, salida); enlaces_nodo(n.derecho, salida);
        }
        public void reconstruir_equilibrado()
        {
            List<registro_indice> datos = ordenados();
            raiz = construir(datos, 0, datos.Count - 1);
            cantidad = datos.Count;
        }
        private static nodo construir(List<registro_indice> datos, int inicio, int fin)
        {
            if (inicio > fin) return null;
            int centro = inicio + (fin - inicio) / 2;
            nodo nuevo = new nodo(datos[centro]);
            nuevo.izquierdo = construir(datos, inicio, centro - 1);
            nuevo.derecho = construir(datos, centro + 1, fin);
            return nuevo;
        }
    }
}
