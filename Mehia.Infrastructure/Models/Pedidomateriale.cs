using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Pedidomateriale
{
    public int IdPedidomaterial { get; set; }

    public int IdPedido { get; set; }

    public int IdMaterial { get; set; }

    public decimal Cantidadestimada { get; set; }

    public decimal Cantidadusadareal { get; set; }

    public decimal Costounitariomomento { get; set; }

    public virtual Materiale IdMaterialNavigation { get; set; } = null!;

    public virtual Pedido IdPedidoNavigation { get; set; } = null!;
}
