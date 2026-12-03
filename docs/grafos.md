# Grafo ponderado

Aristas no dirigidas: A-B=4, A-C=9, B-C=2, B-D=6, C-D=3, C-E=8, D-E=5. Pesos en minutos simulados.

Matriz final esperada de Floyd:

```
    A  B  C  D  E
A   0  4  6  9 14
B   4  0  2  5 10
C   6  2  0  3  8
D   9  5  3  0  5
E  14 10  8  5  0
```

Dijkstra desde A: 0,4,6,9,14. Prim: A-B, B-C, C-D, D-E; total 14. Warshall: todos alcanzables en la red inicial. Floyd muestra D0 hasta D5, marcando las mejoras con asterisco. Cortar A-C conserva el camino A-B-C; cambiar A-B a 12 produce desde A las distancias 0,11,9,12,17. Restaurar A-B a 4 recupera los resultados iniciales.
