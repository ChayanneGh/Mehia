using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Usuario
{
    public int IdUsuario { get; set; }

    public int IdRol { get; set; }

    public string Nombrecompleto { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Passwordhash { get; set; } = null!;

    public string? Telefono { get; set; }

    public bool Activo { get; set; }

    public DateTime Fechacreacion { get; set; }

    public virtual ICollection<Cierresfiscale> Cierresfiscales { get; set; } = new List<Cierresfiscale>();

    public virtual ICollection<Cliente> Clientes { get; set; } = new List<Cliente>();

    public virtual ICollection<Compramaterial> Compramaterials { get; set; } = new List<Compramaterial>();

    public virtual Role IdRolNavigation { get; set; } = null!;

    public virtual ICollection<Pago> Pagos { get; set; } = new List<Pago>();

    public virtual ICollection<Pedidoavance> Pedidoavances { get; set; } = new List<Pedidoavance>();
}
