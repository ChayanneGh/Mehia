using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Pago
{
    public int IdPago { get; set; }

    public int IdFactura { get; set; }

    public int IdUsuariorecibe { get; set; }

    public DateTime Fechapago { get; set; }

    public decimal Monto { get; set; }

    public string Metodopago { get; set; } = null!;

    public string? Referenciatransaccion { get; set; }

    public virtual Factura IdFacturaNavigation { get; set; } = null!;

    public virtual Usuario IdUsuariorecibeNavigation { get; set; } = null!;
}
