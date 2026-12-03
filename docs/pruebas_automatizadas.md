# Pruebas automatizadas

El proyecto pruebas contiene 55 llamadas de comprobación: 33 originales y 22 incorporadas durante la actualización del repositorio. Las 33 originales fueron reportadas como superadas en la ejecución anterior en Windows. Las 22 nuevas todavía deben ejecutarse.

Abrir bodega_sarita.sln en Visual Studio, compilar ambos proyectos, ejecutar pruebas y registrar la salida de consola. El ejecutable usa una carpeta temporal aislada; no requiere las bases de datos del equipo. Un fallo genera una excepción y código de salida no nulo. El número esperado tras una ejecución íntegra sin fallos es 55. No afirmar que esta revisión pasa las pruebas hasta obtener esa salida.
