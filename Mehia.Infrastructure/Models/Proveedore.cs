using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Proveedore
{
    public int IdProveedor { get; set; }

    public string Nombreempresa { get; set; } = null!;

    public string? Contactonombre { get; set; }

    public string? Rnc { get; set; }

    public string Telefono { get; set; } = null!;

    public string? Email { get; set; }

    public string? Direccion { get; set; }

    public bool Activo { get; set; }

    public virtual ICollection<Compramaterial> Compramaterials { get; set; } = new List<Compramaterial>();
}
