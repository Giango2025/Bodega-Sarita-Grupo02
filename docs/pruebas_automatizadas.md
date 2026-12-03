# Pruebas automatizadas

| Etapa | Resultado reportado en Windows |
| --- | --- |
| Pruebas originales | 33/33 superadas |
| Pruebas ampliadas | 55/55 superadas, incluidas las 33 originales y 22 adicionales |

El equipo reportó en la ejecución ampliada la salida `TODAS LAS PRUEBAS SUPERADAS: 55`. Incorporar la captura de consola a los anexos junto con la revisión Git correspondiente.

## Repetir la validación

Abrir `bodega_sarita.sln` en Visual Studio en Windows, compilar la solución, ejecutar `Pruebas_BodegaSarita` y registrar la salida de consola. El ejecutable usa una carpeta temporal aislada. Un fallo genera una excepción y código de salida distinto de cero.
