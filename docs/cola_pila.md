# Cola y pila

La cola procesa pagos por orden de llegada (FIFO). Un pago pendiente pasa a la ronda circular y no debe impedir atender al siguiente. Tras tres reintentos pendientes, pasa a revisión.

La pila conserva los pagos elegibles para reversión en orden LIFO. Una corrección parcial válida conserva el elemento y reduce el saldo; una reversión completa devuelve el saldo restante. No se corrige un pago en efectivo o revertido ni un monto que sea cero o que alcance o exceda el saldo.

La prueba de consulta de cima comprueba que observar el elemento no lo retira.
