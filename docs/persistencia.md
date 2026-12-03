# Persistencia

Los CSV separan registros manuales y simulaciones. Los códigos, estados y orden de las estructuras se reconstruyen al iniciar el gestor. El guardado utiliza archivos temporales y un respaldo anterior; el indicador guardado_en_proceso.flag permite detectar una operación interrumpida.

No subir datos de clientes, respaldos reales ni archivos generados por pruebas. Para recuperar datos, conservar primero una copia íntegra de la carpeta local y trabajar con una copia. No borrar el indicador de guardado sin revisar la consistencia.
