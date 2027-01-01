namespace Mehia.Domain.Pricing;

/// <summary>Desglose calculado por el motor de precios del taller.</summary>
public sealed record QuotePriceBreakdown(
    decimal MaterialCost,
    decimal WasteCost,
    decimal RiskCost,
    decimal MarginAmount,
    decimal TotalQuoted);

/// <summary>
/// Motor de precios acordado con el taller:
/// (Base + desperdicio + riesgo + margen) x 1.20
/// donde Base = materiales estimados + mano de obra estimada
/// (o preciobaseestimado del catálogo si no hay estimación explícita),
/// desperdicio = Base x %desperdicio,
/// margen = (Base + desperdicio + riesgo) x %margen,
/// y el factor 1.20 garantiza la ganancia mínima del 20% del trabajo.
/// </summary>
public static class QuotePricing
{
    public const decimal MinimumProfitFactor = 1.20m;

    public static QuotePriceBreakdown Calculate(
        decimal productBaseCost,
        decimal wastePercentage,
        decimal marginPercentage,
        decimal riskCost)
    {
        if (productBaseCost < 0) throw new ArgumentOutOfRangeException(nameof(productBaseCost));
        if (wastePercentage is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(wastePercentage));
        if (marginPercentage is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(marginPercentage));
        if (riskCost < 0) throw new ArgumentOutOfRangeException(nameof(riskCost));

        var waste = Round(productBaseCost * wastePercentage / 100m);
        var marginBase = productBaseCost + waste + riskCost;
        var margin = Round(marginBase * marginPercentage / 100m);
        var total = Round((marginBase + margin) * MinimumProfitFactor);

        return new QuotePriceBreakdown(productBaseCost, waste, riskCost, margin, total);
    }

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
