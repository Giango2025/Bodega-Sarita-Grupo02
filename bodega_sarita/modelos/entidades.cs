using System;
using bodega_sarita.estructuras;

namespace bodega_sarita.modelos
{
    // Una venta puede contener varios productos y varios pagos. Son entidades separadas.
    public sealed class producto
    {
        public string codigo { get; set; }
        public string nombre { get; set; }
        public string unidad { get; set; } // Unidad o kg
        public decimal precio { get; set; }
    }

    public sealed class linea_venta
    {
        public string producto_codigo { get; set; }
        public string nombre { get; set; }
        public string unidad { get; set; }
        public decimal cantidad { get; set; }
        public decimal precio_unitario { get; set; }
        public decimal subtotal { get { return decimal.Round(cantidad * precio_unitario, 2, MidpointRounding.AwayFromZero); } }
    }

    public sealed class venta
    {
        public string codigo { get; set; }
        public string cliente { get; set; }
        public DateTime fecha { get; set; }
        public decimal total { get; set; }
        public bool simulada { get; set; }
        public lista_simple<linea_venta> lineas { get; private set; }
        public venta() { lineas = new lista_simple<linea_venta>(); }
    }

    public sealed class pago
    {
        public string codigo { get; set; }
        public string venta_codigo { get; set; }
        public string medio { get; set; } // Efectivo, Yape, Plin
        public decimal monto { get; set; }
        public decimal monto_devuelto { get; set; }
        public string estado { get; set; }
        public int reintentos { get; set; }
        public DateTime fecha { get; set; }
        public DateTime fecha_procesado { get; set; }
        public bool simulada { get; set; }
        public decimal saldo { get { return monto - monto_devuelto; } }
    }

    public sealed class movimiento
    {
        public DateTime fecha { get; set; }
        public string pago_codigo { get; set; }
        public string accion { get; set; }
        public string detalle { get; set; }
        public decimal monto { get; set; }
        public bool simulada { get; set; }
    }

    public sealed class registro_indice
    {
        public string codigo { get; set; }
        public string clase { get; set; } // Venta o Pago
        public venta referencia_venta { get; set; }
        public pago referencia_pago { get; set; }
    }
}
