# Bodega Sarita — Grupo 02

Proyecto académico del curso Estructuras de Datos (CIIN1190P), UPN, 2026-II. Prototipo en C# y Windows Forms para simular operaciones de pago, gestionar estructuras dinámicas y estudiar rutas de sincronización.

> Los pagos, devoluciones y tiempos de red son simulados. No hay conexión con Yape, Plin ni entidades bancarias.

## Ejecución

1. Clonar el repositorio y abrir `bodega_sarita.sln` con Visual Studio 2022 en Windows.
2. Instalar la carga de trabajo Desarrollo de escritorio de .NET y el paquete de destino de .NET Framework 4.8.
3. Compilar la solución y establecer `bodega_sarita` como proyecto de inicio; ejecutar con F5.
4. Para el ejecutor de pruebas, establecer `Pruebas_BodegaSarita` como proyecto de inicio y ejecutar con Ctrl+F5.

## Estado

Importación del código fuente del equipo y de la corrección didáctica de Floyd. La recompilación y validación de esta revisión exacta en Windows queda pendiente. No se incluyen datos privados, respaldos locales, binarios ni archivos temporales del IDE.

Los datos CSV se generan localmente en `%LOCALAPPDATA%\BodegaSarita\datos`. Conservar una copia de seguridad antes de ejecutar sobre un historial existente.

## Documentación

- [Arquitectura](docs/arquitectura.md)
- [Listas enlazadas](docs/listas.md), [FIFO y LIFO](docs/cola_pila.md), [ABB](docs/abb_busquedas.md)
- [Grafos y resultados esperados](docs/grafos.md)
- [Persistencia y respaldos](docs/persistencia.md)
- [Pruebas automatizadas](docs/pruebas_automatizadas.md), [validación manual](docs/casos_interfaz.md)
- [Evidencias previas](docs/resultados_2026-12-02.md), [limitaciones](docs/limitaciones.md)
- [Propuesta Kanban](docs/kanban.md), [contribución](CONTRIBUTING.md), [uso de IA](docs/uso_ia.md)
- [Trazabilidad](docs/trazabilidad_rubrica.md) y [guion de sustentación](docs/sustentacion.md)

La integración del 2 de diciembre de 2026 conserva los archivos fuente y la corrección previa de Floyd, añade dos ajustes visuales y amplía el proyecto de pruebas de 33 a 55 comprobaciones. Las 33 anteriores se reportaron superadas; el resultado de las 55 en esta revisión queda pendiente. El historial registra cambios reales de integración asistida, no contribuciones históricas individuales.
