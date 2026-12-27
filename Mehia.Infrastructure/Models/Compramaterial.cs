using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Compramaterial
{
    public int IdCompra { get; set; }

    public int IdProveedor { get; set; }

    public int IdUsuarioregistro { get; set; }

    public string? Numerofacturaproveedor { get; set; }

    public DateTime Fechacompra { get; set; }

    public decimal Totalcompra { get; set; }

    public string? Observaciones { get; set; }

    public virtual ICollection<Detallecompra> Detallecompras { get; set; } = new List<Detallecompra>();

    public virtual Proveedore IdProveedorNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioregistroNavigation { get; set; } = null!;
}
