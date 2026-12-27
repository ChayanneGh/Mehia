using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Catalogoproducto
{
    public int IdProducto { get; set; }

    public int IdTipotrabajo { get; set; }

    public string Nombre { get; set; } = null!;

    public string? Descripcion { get; set; }

    public decimal Preciobaseestimado { get; set; }

    public int Tiempoestimadodias { get; set; }

    public string? Imagenurl { get; set; }

    public bool Visibleenweb { get; set; }

    public virtual ICollection<Cotizacione> Cotizaciones { get; set; } = new List<Cotizacione>();

    public virtual Tipostrabajo IdTipotrabajoNavigation { get; set; } = null!;
}
