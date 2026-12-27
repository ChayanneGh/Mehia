using System;
using System.Collections.Generic;

namespace Mehia.Infrastructure.Models;

public partial class Cotizacione
{
    public int IdCotizacion { get; set; }

    public int IdCliente { get; set; }

    public int IdTipotrabajo { get; set; }

    public int? IdProducto { get; set; }

    public string Origen { get; set; } = null!;

    public DateTime Fechacotizacion { get; set; }

    public DateTime? Fechavencimiento { get; set; }

    public string Descripcionsolicitud { get; set; } = null!;

    public decimal Porcentajedesperdicioaplicado { get; set; }

    public decimal Porcentajemargenaplicado { get; set; }

    public decimal Costoriesgo { get; set; }

    public bool Fueeditadomanualmente { get; set; }

    public string? Notaajustemanual { get; set; }

    public decimal Costomaterialesestimado { get; set; }

    public decimal Costomanoobraestimado { get; set; }

    public decimal Totalcotizado { get; set; }

    public string Estado { get; set; } = null!;

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual Catalogoproducto? IdProductoNavigation { get; set; }

    public virtual Tipostrabajo IdTipotrabajoNavigation { get; set; } = null!;

    public virtual ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();
}
