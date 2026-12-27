using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Tipostrabajo
{
    public int IdTipotrabajo { get; set; }

    public string Nombre { get; set; } = null!;

    public decimal Porcentajedesperdiciobase { get; set; }

    public decimal Porcentajemargenbase { get; set; }

    public int Nivelcomplejidad { get; set; }

    public bool Requierecostoriesgopordefecto { get; set; }

    public decimal Costoriesgosugerido { get; set; }

    public virtual ICollection<Catalogoproducto> Catalogoproductos { get; set; } = new List<Catalogoproducto>();

    public virtual ICollection<Cotizacione> Cotizaciones { get; set; } = new List<Cotizacione>();

    public virtual ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
}
