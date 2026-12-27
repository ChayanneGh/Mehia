using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Detallecompra
{
    public int IdDetalle { get; set; }

    public int IdCompra { get; set; }

    public int IdMaterial { get; set; }

    public decimal Cantidad { get; set; }

    public decimal Costounitario { get; set; }

    public decimal? Subtotal { get; set; }

    public virtual Compramaterial IdCompraNavigation { get; set; } = null!;

    public virtual Materiale IdMaterialNavigation { get; set; } = null!;
}
