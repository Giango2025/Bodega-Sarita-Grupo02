# Arquitectura

Aplicación de escritorio C# / Windows Forms, .NET Framework 4.8. La solución contiene el proyecto principal y el ejecutable de pruebas.

- `modelos/`: entidades de producto, venta, línea, pago e índice.
- `estructuras/`: listas enlazadas, cola, pila, ABB y grafo ponderado.
- `servicios/`: reglas de negocio, gestor de bodega y persistencia CSV.
- `formularios/`: interfaz, registro de ventas y módulos de consulta.

El formulario invoca el gestor; las estructuras se mantienen en memoria y el servicio CSV conserva los registros. El grafo es un escenario didáctico, no una red bancaria real.
