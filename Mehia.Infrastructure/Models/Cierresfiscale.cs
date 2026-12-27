using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Cierresfiscale
{
    public int IdCierre { get; set; }

    public int IdUsuariocierre { get; set; }

    public DateTime Fechainicioperiodo { get; set; }

    public DateTime Fechafinperiodo { get; set; }

    public decimal Totalfacturado { get; set; }

    public decimal Totalitbis { get; set; }

    public decimal Totalcobradoefectivo { get; set; }

    public decimal Totalcobradotransferenciatarjeta { get; set; }

    public int Cantidadfacturasemitidas { get; set; }

    public DateTime Fechageneracioncierre { get; set; }

    public string? Observaciones { get; set; }

    public virtual ICollection<Factura> Facturas { get; set; } = new List<Factura>();

    public virtual Usuario IdUsuariocierreNavigation { get; set; } = null!;
}
