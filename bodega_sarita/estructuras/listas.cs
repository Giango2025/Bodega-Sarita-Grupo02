using System;
using System.Collections.Generic;

namespace bodega_sarita.estructuras
{
    // Tres listas implementadas con nodos propios, sin usar List<T> como almacenamiento.
    public sealed class lista_simple<T>
    {
        private sealed class nodo
        {
            public T dato;
            public nodo siguiente;
            public nodo(T valor) { dato = valor; }
        }
        private nodo primero;
        private nodo ultimo;
        public int cantidad { get; private set; }
        public void agregar(T dato)
        {
            nodo nuevo = new nodo(dato);
            if (primero == null) primero = nuevo;
            else ultimo.siguiente = nuevo;
            ultimo = nuevo;
            cantidad++;
        }
        // Búsqueda secuencial: visita cada nodo hasta encontrar el dato.
        public bool buscar(Predicate<T> criterio, out T dato, out int comparaciones)
        {
            comparaciones = 0;
            for (nodo actual = primero; actual != null; actual = actual.siguiente)
            {
                comparaciones++;
                if (criterio(actual.dato)) { dato = actual.dato; return true; }
            }
            dato = default(T); return false;
        }
        // Burbuja sobre nodos: intercambia datos, sin modificar los enlaces.
        public int ordenar_burbuja(Comparison<T> comparar)
        {
            int comparaciones = 0;
            bool cambio;
            do
            {
                cambio = false;
                for (nodo a = primero; a != null && a.siguiente != null; a = a.siguiente)
                {
                    comparaciones++;
                    if (comparar(a.dato, a.siguiente.dato) > 0)
                    { T aux = a.dato; a.dato = a.siguiente.dato; a.siguiente.dato = aux; cambio = true; }
                }
            } while (cambio);
            return comparaciones;
        }
        public bool retirar_en(int indice)
        {
            if (indice < 0 || indice >= cantidad) return false;
            nodo anterior = null, actual = primero;
            for (int i = 0; i < indice; i++) { anterior = actual; actual = actual.siguiente; }
            if (anterior == null) primero = actual.siguiente;
            else anterior.siguiente = actual.siguiente;
            if (actual == ultimo) ultimo = anterior;
            cantidad--; return true;
        }
        public void limpiar() { primero = null; ultimo = null; cantidad = 0; }
        public IEnumerable<T> elementos()
        {
            nodo actual = primero;
            while (actual != null) { yield return actual.dato; actual = actual.siguiente; }
        }
    }

    public sealed class lista_doble<T>
    {
        private sealed class nodo
        {
            public T dato;
            public nodo anterior;
            public nodo siguiente;
            public nodo(T dato) { this.dato = dato; }
        }
        private nodo primero;
        private nodo ultimo;
        public int cantidad { get; private set; }
        public void agregar(T dato)
        {
            nodo nuevo = new nodo(dato);
            if (ultimo == null) primero = nuevo;
            else { ultimo.siguiente = nuevo; nuevo.anterior = ultimo; }
            ultimo = nuevo;
            cantidad++;
        }
        public IEnumerable<T> adelante()
        {
            nodo actual = primero;
            while (actual != null) { yield return actual.dato; actual = actual.siguiente; }
        }
        public IEnumerable<T> atras()
        {
            nodo actual = ultimo;
            while (actual != null) { yield return actual.dato; actual = actual.anterior; }
        }
    }

    // Ronda circular. Extraer la cabeza y reinsertarla al final equivale a rotar turnos.
    public sealed class lista_circular<T>
    {
        private sealed class nodo
        {
            public T dato;
            public nodo siguiente;
            public nodo(T dato) { this.dato = dato; }
        }
        private nodo ultimo;
        public int cantidad { get; private set; }
        public void agregar(T dato)
        {
            nodo nuevo = new nodo(dato);
            if (ultimo == null) { ultimo = nuevo; nuevo.siguiente = nuevo; }
            else { nuevo.siguiente = ultimo.siguiente; ultimo.siguiente = nuevo; ultimo = nuevo; }
            cantidad++;
        }
        public T retirar_primero()
        {
            if (ultimo == null) throw new InvalidOperationException("No hay pagos pendientes.");
            nodo primero = ultimo.siguiente;
            if (ultimo == primero) ultimo = null;
            else ultimo.siguiente = primero.siguiente;
            cantidad--;
            return primero.dato;
        }
        public IEnumerable<T> elementos()
        {
            if (ultimo == null) yield break;
            nodo actual = ultimo.siguiente;
            int contador = cantidad;
            while (contador-- > 0) { yield return actual.dato; actual = actual.siguiente; }
        }
    }
}
