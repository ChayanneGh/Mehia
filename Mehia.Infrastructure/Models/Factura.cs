using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Factura
{
    public int IdFactura { get; set; }

    public int IdPedido { get; set; }

    public int? IdCierre { get; set; }

    public string Numerofactura { get; set; } = null!;

    public string Tipocomprobante { get; set; } = null!;

    public DateTime Fechaemision { get; set; }

    public decimal Subtotal { get; set; }

    public decimal Impuestos { get; set; }

    public decimal? Totalfacturado { get; set; }

    public string Estadopago { get; set; } = null!;

    public virtual Cierresfiscale? IdCierreNavigation { get; set; }

    public virtual Pedido IdPedidoNavigation { get; set; } = null!;

    public virtual ICollection<Pago> Pagos { get; set; } = new List<Pago>();
}
