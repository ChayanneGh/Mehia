namespace Mehia.Infrastructure.Models;

/// <summary>Columnas de anulación fiscal/contable: nunca se borran los comprobantes.</summary>
public partial class Factura
{
    public bool Anulado { get; set; }
    public DateTime? Fechaanulacion { get; set; }
    public string? Motivoanulacion { get; set; }
}

public partial class Pago
{
    public bool Anulado { get; set; }
    public DateTime? Fechaanulacion { get; set; }
    public string? Motivoanulacion { get; set; }
}

public partial class Cierresfiscale
{
    public bool Anulado { get; set; }
    public DateTime? Fechaanulacion { get; set; }
    public string? Motivoanulacion { get; set; }
    public bool Esajuste { get; set; }
    public int? IdCierreRelacionado { get; set; }
}
