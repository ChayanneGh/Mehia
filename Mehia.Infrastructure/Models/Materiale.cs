using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Materiale
{
    public int IdMaterial { get; set; }

    public string Nombre { get; set; } = null!;

    public string Tipo { get; set; } = null!;

    public string Unidadmedida { get; set; } = null!;

    public decimal Stockactual { get; set; }

    public decimal Costopromedio { get; set; }

    public decimal Stockminimo { get; set; }

    public virtual ICollection<Detallecompra> Detallecompras { get; set; } = new List<Detallecompra>();

    public virtual ICollection<Pedidomateriale> Pedidomateriales { get; set; } = new List<Pedidomateriale>();
}
