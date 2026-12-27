using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Pedidoavance
{
    public int IdPedidoavance { get; set; }

    public int IdPedido { get; set; }

    public int IdUsuario { get; set; }

    public DateTime Fecharegistro { get; set; }

    public string Nota { get; set; } = null!;

    public string? Fotourl { get; set; }

    public int? Porcentajeprogreso { get; set; }

    public virtual Pedido IdPedidoNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
