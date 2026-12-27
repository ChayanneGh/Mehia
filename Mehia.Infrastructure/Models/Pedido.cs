using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Pedido
{
    public int IdPedido { get; set; }

    public int? IdCotizacion { get; set; }

    public int IdCliente { get; set; }

    public int IdTipotrabajo { get; set; }

    public string Tipopedido { get; set; } = null!;

    public string Estado { get; set; } = null!;

    public decimal Porcentajedesperdicioaplicado { get; set; }

    public decimal Porcentajemargenaplicado { get; set; }

    public decimal Costoriesgo { get; set; }

    public bool Fueeditadomanualmente { get; set; }

    public string? Notaajustemanual { get; set; }

    public DateTime Fechacreacion { get; set; }

    public DateTime? Fechaentregaestimada { get; set; }

    public DateTime? Fechaentregareal { get; set; }

    public decimal Totalacordado { get; set; }

    public virtual ICollection<Factura> Facturas { get; set; } = new List<Factura>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual Cotizacione? IdCotizacionNavigation { get; set; }

    public virtual Tipostrabajo IdTipotrabajoNavigation { get; set; } = null!;

    public virtual ICollection<Pedidoavance> Pedidoavances { get; set; } = new List<Pedidoavance>();

    public virtual ICollection<Pedidomateriale> Pedidomateriales { get; set; } = new List<Pedidomateriale>();
}
