using System;
using System.Collections.Generic;
using System.Text;

namespace bodega_sarita.estructuras
{
    public sealed class grafo_ponderado
    {
        public const int infinito = 1000000;
        public readonly string[] nombres = { "Agencia A", "Agencia B", "Agencia C", "Punto D", "Punto E" };
        private readonly int[,] aristas = new int[5, 5];
        public int numero_nodos { get { return nombres.Length; } }
        public grafo_ponderado()
        {
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 5; j++)
                    aristas[i, j] = i == j ? 0 : infinito;
            conectar(0, 1, 4); conectar(0, 2, 9);
            conectar(1, 2, 2); conectar(1, 3, 6);
            conectar(2, 3, 3); conectar(2, 4, 8);
            conectar(3, 4, 5);
        }
        public void conectar(int a, int b, int minutos)
        {
            if (a < 0 || a >= 5 || b < 0 || b >= 5 || a == b || minutos <= 0 || minutos > 10000)
                throw new ArgumentException("Conexión inválida.");
            aristas[a, b] = minutos;
            aristas[b, a] = minutos;
        }
        public void quitar(int a, int b)
        {
            if (a == b) return;
            aristas[a, b] = infinito;
            aristas[b, a] = infinito;
        }
        public int peso(int a, int b) { return aristas[a, b]; }
        public int[] dijkstra(int origen, out int[] anterior)
        {
            int n = numero_nodos; var d = new int[n]; anterior = new int[n]; var visitado = new bool[n];
            for (int i=0;i<n;i++) { d[i]=infinito; anterior[i]=-1; }
            d[origen]=0;
            for (int k=0;k<n;k++)
            {
                int u=-1;
                for (int i=0;i<n;i++) if (!visitado[i] && (u<0 || d[i]<d[u])) u=i;
                if (u<0 || d[u]==infinito) break;
                visitado[u]=true;
                for (int v=0;v<n;v++) if (!visitado[v] && aristas[u,v]!=infinito && d[u]+aristas[u,v]<d[v])
                { d[v]=d[u]+aristas[u,v]; anterior[v]=u; }
            }
            return d;
        }
        public string mostrar_dijkstra(int origen)
        {
            int[] ant; int[] d=dijkstra(origen,out ant); var s=new StringBuilder("DIJKSTRA: desde "+nombres[origen]+"\r\n");
            for (int i=0;i<numero_nodos;i++)
            {
                if(d[i]==infinito) {s.AppendLine(nombres[i]+": sin ruta"); continue;}
                var camino=new List<string>(); for(int v=i;v!=-1;v=ant[v]) camino.Insert(0,((char)('A'+v)).ToString());
                s.AppendLine(string.Join(" -> ",camino)+": "+d[i]+" min");
            }
            return s.ToString();
        }
        public string adyacencias()
        {
            var s=new StringBuilder("LISTAS DE ADYACENCIA\r\n");
            for(int i=0;i<numero_nodos;i++) {s.Append(nombres[i]+": "); for(int j=0;j<numero_nodos;j++)
                if(i!=j && aristas[i,j]!=infinito) s.Append(((char)('A'+j))+"("+aristas[i,j]+") "); s.AppendLine();}
            return s.ToString();
        }
        public string recorrido(int origen, bool amplitud)
        {
            bool[] visto=new bool[numero_nodos]; var salida=new List<string>();
            if(amplitud) { var q=new cola<int>(); q.encolar(origen); visto[origen]=true;
                while(q.cantidad>0) {int u=q.desencolar(); salida.Add(((char)('A'+u)).ToString());
                    for(int v=0;v<numero_nodos;v++) if(u!=v && !visto[v] && aristas[u,v]!=infinito){visto[v]=true;q.encolar(v);} } }
            else dfs(origen,visto,salida);
            return (amplitud?"BFS: ":"DFS: ")+string.Join(" -> ",salida);
        }
        private void dfs(int u,bool[] visto,List<string> salida)
        {
            visto[u]=true; salida.Add(((char)('A'+u)).ToString());
            for(int v=0;v<numero_nodos;v++) if(u!=v && !visto[v] && aristas[u,v]!=infinito) dfs(v,visto,salida);
        }
        public int[,] floyd()
        {
            return calcular_floyd(null);
        }
        private int[,] calcular_floyd(Action<int, int[,]> mostrar_paso)
        {
            int[,] distancias = (int[,])aristas.Clone();
            int n = numero_nodos;
            if (mostrar_paso != null) mostrar_paso(-1, distancias);
            for (int k = 0; k < n; k++)
            {
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        if (distancias[i, k] == infinito || distancias[k, j] == infinito)
                            continue;
                        int suma = distancias[i, k] + distancias[k, j];
                        if (suma < distancias[i, j]) distancias[i, j] = suma;
                    }
                if (mostrar_paso != null) mostrar_paso(k, distancias);
            }
            return distancias;
        }
        public bool[,] warshall()
        {
            bool[,] alcanza = new bool[5, 5];
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 5; j++)
                    alcanza[i, j] = (i == j || aristas[i, j] < infinito);
            for (int k = 0; k < 5; k++)
                for (int i = 0; i < 5; i++)
                    for (int j = 0; j < 5; j++)
                        alcanza[i, j] = alcanza[i, j] || (alcanza[i, k] && alcanza[k, j]);
            return alcanza;
        }
        public List<Tuple<int, int, int>> prim()
        {
            int n = numero_nodos;
            bool[] usado = new bool[n]; int[] clave = new int[n], padre = new int[n];
            for (int i = 0; i < n; i++) { clave[i] = infinito; padre[i] = -1; }
            clave[0] = 0;
            var seleccion = new List<Tuple<int,int,int>>();
            for (int paso = 0; paso < n; paso++)
            {
                int u = -1;
                for (int i = 0; i < n; i++) if (!usado[i] && (u < 0 || clave[i] < clave[u])) u = i;
                if (u < 0 || clave[u] == infinito) break;
                usado[u] = true;
                if (padre[u] >= 0) seleccion.Add(Tuple.Create(padre[u], u, clave[u]));
                for (int v = 0; v < n; v++)
                    if (!usado[v] && aristas[u,v] < clave[v]) { clave[v] = aristas[u,v]; padre[v] = u; }
            }
            return seleccion;
        }
        public string mostrar_matriz()
        {
            StringBuilder s = new StringBuilder("MATRIZ DIRECTA: tiempos simulados (minutos)\r\n\r\n");
            s.Append("        ");
            for (int j = 0; j < numero_nodos; j++)
                s.Append(((char)('A' + j)).ToString().PadLeft(5));
            s.AppendLine();
            for (int i = 0; i < 5; i++)
            {
                s.Append(((char)('A' + i)).ToString().PadRight(8));
                for (int j = 0; j < 5; j++) s.Append((aristas[i, j] == infinito ? "INF" : aristas[i, j].ToString()).PadLeft(5));
                s.AppendLine();
            }
            return s.ToString();
        }
        public string mostrar_floyd()
        {
            StringBuilder s = new StringBuilder("FLOYD: caminos mínimos (minutos simulados)\r\n");
            s.AppendLine("0: mismo nodo; ∞: sin camino. *: distancia mejorada.");
            int[,] anterior = null;
            calcular_floyd((k, d) =>
            {
                s.AppendLine();
                s.AppendLine(k < 0 ? "D0: matriz de adyacencia ponderada" :
                    "D" + (k + 1) + ": intermediario " + (char)('A' + k) +
                    (k == numero_nodos - 1 ? " (MATRIZ FINAL)" : ""));
                s.Append("        ");
                for (int j = 0; j < numero_nodos; j++)
                    s.Append(((char)('A' + j)).ToString().PadLeft(6));
                s.AppendLine();
                for (int i = 0; i < numero_nodos; i++)
                {
                    s.Append(((char)('A' + i)).ToString().PadRight(8));
                    for (int j = 0; j < numero_nodos; j++)
                    {
                        string valor = d[i, j] == infinito ? "∞" : d[i, j].ToString();
                        if (anterior != null && d[i, j] < anterior[i, j]) valor += "*";
                        s.Append(valor.PadLeft(6));
                    }
                    s.AppendLine();
                }
                anterior = (int[,])d.Clone();
            });
            return s.ToString();
        }
        public string mostrar_warshall()
        {
            bool[,] d = warshall();
            StringBuilder s = new StringBuilder("WARSHALL: 1 significa que existe ruta entre los puntos\r\n\r\n");
            s.Append("        ");
            for (int j = 0; j < numero_nodos; j++)
                s.Append(((char)('A' + j)).ToString().PadLeft(5));
            s.AppendLine();
            for (int i = 0; i < 5; i++)
            {
                s.Append(((char)('A' + i)).ToString().PadRight(8));
                for (int j = 0; j < 5; j++) s.Append((d[i, j] ? "1" : "0").PadLeft(5));
                s.AppendLine();
            }
            return s.ToString();
        }
        public string mostrar_prim()
        {
            var seleccion = prim();
            StringBuilder s = new StringBuilder("PRIM: red de peso total mínimo (no rutas individuales más rápidas)\r\n\r\n");
            int suma = 0;
            foreach (var arista in seleccion)
            {
                s.AppendLine(nombres[arista.Item1] + " — " + nombres[arista.Item2] + ": " + arista.Item3 + " min");
                suma += arista.Item3;
            }
            s.AppendLine("\r\nPeso total de conexiones: " + suma + " min (peso académico).");
            if (seleccion.Count != 4) s.AppendLine("ADVERTENCIA: la red no está totalmente conectada.");
            return s.ToString();
        }
    }
}
