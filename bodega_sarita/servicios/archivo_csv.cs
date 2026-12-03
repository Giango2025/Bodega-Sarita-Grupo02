using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace bodega_sarita.servicios
{
    // CSV delimitado por punto y coma con comillas escapadas.
    // Cada registro es una sola línea: eliminamos saltos de los campos de texto en la interfaz.
    public static class archivo_csv
    {
        public static string campo(string valor)
        {
            if (valor == null) valor = "";
            valor = valor.Replace("\r", " ").Replace("\n", " ");
            return "\"" + valor.Replace("\"", "\"\"") + "\"";
        }
        public static string linea(params string[] valores)
        {
            string[] esc = new string[valores.Length];
            for (int i = 0; i < valores.Length; i++) esc[i] = campo(valores[i]);
            return string.Join(";", esc);
        }
        public static List<string[]> leer(string ruta)
        {
            var filas = new List<string[]>();
            if (!File.Exists(ruta)) return filas;
            foreach (string linea in File.ReadAllLines(ruta, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(linea)) continue;
                List<string> valores = new List<string>();
                StringBuilder actual = new StringBuilder();
                bool dentro = false;
                for (int i = 0; i < linea.Length; i++)
                {
                    char c = linea[i];
                    if (c == '"')
                    {
                        if (dentro && i + 1 < linea.Length && linea[i + 1] == '"')
                        { actual.Append('"'); i++; }
                        else dentro = !dentro;
                    }
                    else if (c == ';' && !dentro) { valores.Add(actual.ToString()); actual.Clear(); }
                    else actual.Append(c);
                }
                if (dentro) throw new InvalidDataException("Hay comillas CSV sin cerrar en " + Path.GetFileName(ruta));
                valores.Add(actual.ToString());
                filas.Add(valores.ToArray());
            }
            return filas;
        }
        public static void escribir(string ruta, IEnumerable<string> lineas)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            string temporal = ruta + ".tmp";
            File.WriteAllLines(temporal, lineas, new UTF8Encoding(false));
            if (File.Exists(ruta))
            {
                try { File.Replace(temporal, ruta, ruta + ".bak", true); }
                catch (PlatformNotSupportedException) { File.Delete(ruta); File.Move(temporal, ruta); }
            }
            else File.Move(temporal, ruta);
        }
    }
}
