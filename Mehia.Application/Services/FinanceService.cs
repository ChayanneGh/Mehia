using Mehia.Domain.Exceptions;
using Mehia.Domain.StateMachines;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class FinanceService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : IFinanceService
{
    #region Facturas

    public async Task<PagedResult<FacturaResponse>> GetFacturasAsync(PagedRequest page, int? orderId, PaymentStatus? status, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Facturas.AsNoTracking().AsQueryable();
        if (orderId.HasValue) query = query.Where(f => f.IdPedido == orderId.Value);
        if (status.HasValue) query = query.Where(f => f.Estadopago == status.Value.ToString());
        if (desde.HasValue) query = query.Where(f => f.Fechaemision >= desde.Value.UtcDateTime);
        if (hasta.HasValue) query = query.Where(f => f.Fechaemision <= hasta.Value.UtcDateTime);
        query = query.OrderByDescending(f => f.Fechaemision);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToFacturaResponse).ToList();
        return new PagedResult<FacturaResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
    }

    public async Task<FacturaResponse?> GetFacturaByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var factura = await dbContext.Facturas
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.IdFactura == id, cancellationToken);

        return factura is null ? null : ToFacturaResponse(factura);
    }

    public async Task<FacturaResponse> CreateFacturaAsync(CreateFacturaRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);

            var pedido = await dbContext.Pedidos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdPedido == request.OrderId, cancellationToken)
                ?? throw new NotFoundDomainException("El pedido especificado no existe.");
            WorkflowRules.EnsureCanInvoice(Enum.Parse<OrderStatus>(pedido.Estado));

            if (request.FiscalCloseId.HasValue)
            {
                var cierre = await dbContext.Cierresfiscales
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.IdCierre == request.FiscalCloseId.Value && !c.Anulado, cancellationToken)
                    ?? throw new NotFoundDomainException("El cierre fiscal especificado no existe o está anulado.");
                var issuedAt = (request.IssuedAt ?? DateTimeOffset.UtcNow).UtcDateTime;
                if (issuedAt < cierre.Fechainicioperiodo || issuedAt > cierre.Fechafinperiodo)
                    throw new BusinessRuleException("La fecha de emisión no pertenece al periodo del cierre fiscal indicado.");
            }

            var invoiceNumber = request.InvoiceNumber.Trim();
            await EnsureInvoiceNumberIsUniqueAsync(dbContext, invoiceNumber, null, cancellationToken);

            var factura = new Factura
            {
                IdPedido = request.OrderId,
                IdCierre = request.FiscalCloseId,
                Numerofactura = invoiceNumber,
                Tipocomprobante = request.ReceiptType.ToString(),
                Fechaemision = (request.IssuedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
                Subtotal = request.Subtotal,
                Impuestos = request.Taxes,
                Estadopago = PaymentStatus.Pendiente.ToString(),
                Anulado = false
            };

            dbContext.Facturas.Add(factura);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(factura).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToFacturaResponse(factura);
        });
    }

    public async Task<FacturaResponse> UpdateFacturaAsync(int id, UpdateFacturaRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var factura = await dbContext.Facturas
                .FirstOrDefaultAsync(f => f.IdFactura == id, cancellationToken)
                ?? throw new NotFoundDomainException("La factura no existe.");

            if (factura.Anulado)
                throw new ConflictDomainException("La factura está anulada y no se puede modificar.");
            if (await dbContext.Pagos.AnyAsync(p => p.IdFactura == id && !p.Anulado, cancellationToken))
                throw new ConflictDomainException("La factura tiene pagos vigentes; anúlela y reemita para corregirla.");

            var invoiceNumber = request.InvoiceNumber.Trim();
            await EnsureInvoiceNumberIsUniqueAsync(dbContext, invoiceNumber, id, cancellationToken);

            factura.Numerofactura = invoiceNumber;
            factura.Tipocomprobante = request.ReceiptType.ToString();
            if (request.IssuedAt.HasValue)
                factura.Fechaemision = request.IssuedAt.Value.UtcDateTime;
            factura.Subtotal = request.Subtotal;
            factura.Impuestos = request.Taxes;

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(factura).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToFacturaResponse(factura);
        });
    }

    public async Task<FacturaResponse> AnularFacturaAsync(int id, AnnulRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var factura = await dbContext.Facturas
                .FirstOrDefaultAsync(f => f.IdFactura == id, cancellationToken)
                ?? throw new NotFoundDomainException("La factura no existe.");

            if (factura.Anulado)
                throw new ConflictDomainException("La factura ya está anulada.");

            factura.Anulado = true;
            factura.Fechaanulacion = DateTime.UtcNow;
            factura.Motivoanulacion = request.Reason.Trim();
            factura.Estadopago = PaymentStatus.Anulada.ToString();

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(factura).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToFacturaResponse(factura);
        });
    }

    #endregion

    #region Pagos

    public async Task<PagedResult<PagoResponse>> GetPagosAsync(PagedRequest page, int? invoiceId, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Pagos.AsNoTracking().AsQueryable();
        if (invoiceId.HasValue) query = query.Where(p => p.IdFactura == invoiceId.Value);
        if (desde.HasValue) query = query.Where(p => p.Fechapago >= desde.Value.UtcDateTime);
        if (hasta.HasValue) query = query.Where(p => p.Fechapago <= hasta.Value.UtcDateTime);
        query = query.OrderByDescending(p => p.Fechapago);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToPagoResponse).ToList();
        return new PagedResult<PagoResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
    }

    public async Task<PagoResponse?> GetPagoByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pago = await dbContext.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdPago == id, cancellationToken);

        return pago is null ? null : ToPagoResponse(pago);
    }

    public async Task<PagoResponse> CreatePagoAsync(CreatePagoRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);

            // Bloquea la factura para que dos pagos simultáneos no superen el saldo.
            var factura = await LockFacturaAsync(dbContext, request.InvoiceId, cancellationToken)
                ?? throw new NotFoundDomainException("La factura especificada no existe.");
            if (factura.Anulado)
                throw new ConflictDomainException("No se pueden registrar pagos sobre una factura anulada.");
            await EnsureUsuarioActivoAsync(dbContext, request.ReceivedByUserId, cancellationToken);

            var totalPagado = await dbContext.Pagos
                .AsNoTracking()
                .Where(p => p.IdFactura == request.InvoiceId && !p.Anulado)
                .SumAsync(p => p.Monto, cancellationToken);
            var totalFactura = factura.Totalfacturado ?? (factura.Subtotal + factura.Impuestos);
            if (totalPagado + request.Amount > totalFactura + 0.009m)
                throw new ConflictDomainException(
                    $"El pago supera el saldo pendiente de la factura {factura.Numerofactura} (por cobrar: {Math.Max(totalFactura - totalPagado, 0):N2}).");

            var pago = new Pago
            {
                IdFactura = request.InvoiceId,
                IdUsuariorecibe = request.ReceivedByUserId,
                Fechapago = (request.PaidAt ?? DateTimeOffset.UtcNow).UtcDateTime,
                Monto = request.Amount,
                Metodopago = request.PaymentMethod.ToString(),
                Referenciatransaccion = request.TransactionReference?.Trim(),
                Anulado = false
            };

            dbContext.Pagos.Add(pago);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(pago).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPagoResponse(pago);
        });
    }

    public async Task<PagoResponse> UpdatePagoAsync(int id, UpdatePagoRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var pago = await dbContext.Pagos
                .FirstOrDefaultAsync(p => p.IdPago == id, cancellationToken)
                ?? throw new NotFoundDomainException("El pago no existe.");

            if (pago.Anulado)
                throw new ConflictDomainException("Un pago anulado no se puede modificar.");
            await EnsureUsuarioActivoAsync(dbContext, request.ReceivedByUserId, cancellationToken);

            var factura = await LockFacturaAsync(dbContext, pago.IdFactura, cancellationToken)
                ?? throw new NotFoundDomainException("La factura especificada no existe.");
            if (factura.Anulado)
                throw new ConflictDomainException("No se pueden mantener pagos vigentes sobre una factura anulada.");

            var otrosPagos = await dbContext.Pagos
                .AsNoTracking()
                .Where(p => p.IdFactura == pago.IdFactura && !p.Anulado && p.IdPago != id)
                .SumAsync(p => p.Monto, cancellationToken);
            var totalFactura = factura.Totalfacturado ?? (factura.Subtotal + factura.Impuestos);
            if (otrosPagos + request.Amount > totalFactura + 0.009m)
                throw new ConflictDomainException("El pago actualizado supera el total de la factura.");

            pago.IdUsuariorecibe = request.ReceivedByUserId;
            if (request.PaidAt.HasValue)
                pago.Fechapago = request.PaidAt.Value.UtcDateTime;
            pago.Monto = request.Amount;
            pago.Metodopago = request.PaymentMethod.ToString();
            pago.Referenciatransaccion = request.TransactionReference?.Trim();

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(pago).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPagoResponse(pago);
        });
    }

    public async Task<PagoResponse> AnularPagoAsync(int id, AnnulRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var pago = await dbContext.Pagos
                .FirstOrDefaultAsync(p => p.IdPago == id, cancellationToken)
                ?? throw new NotFoundDomainException("El pago no existe.");

            if (pago.Anulado)
                throw new ConflictDomainException("El pago ya está anulado.");

            pago.Anulado = true;
            pago.Fechaanulacion = DateTime.UtcNow;
            pago.Motivoanulacion = request.Reason.Trim();

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(pago).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPagoResponse(pago);
        });
    }

    #endregion

    #region Cierres Fiscales

    public async Task<PagedResult<CierreFiscalResponse>> GetCierresFiscalesAsync(PagedRequest page, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Cierresfiscales.AsNoTracking().AsQueryable();
        if (desde.HasValue) query = query.Where(c => c.Fechainicioperiodo >= desde.Value.UtcDateTime);
        if (hasta.HasValue) query = query.Where(c => c.Fechafinperiodo <= hasta.Value.UtcDateTime);
        query = query.OrderByDescending(c => c.Fechageneracioncierre);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToCierreFiscalResponse).ToList();
        return new PagedResult<CierreFiscalResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
    }

    public async Task<CierreFiscalResponse?> GetCierreFiscalByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cierre = await dbContext.Cierresfiscales
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.IdCierre == id, cancellationToken);

        return cierre is null ? null : ToCierreFiscalResponse(cierre);
    }

    public async Task<CierreFiscalResponse> CreateCierreFiscalAsync(CreateCierreFiscalRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            var start = request.PeriodStartsAt.UtcDateTime;
            var end = request.PeriodEndsAt.UtcDateTime;
            if (end <= start)
                throw new BusinessRuleException("La fecha fin del periodo debe ser mayor a la fecha inicio.");

            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            await EnsureUsuarioActivoAsync(dbContext, request.ClosedByUserId, cancellationToken);

            var solapa = await dbContext.Cierresfiscales
                .AsNoTracking()
                .AnyAsync(c => !c.Anulado && start < c.Fechafinperiodo && end > c.Fechainicioperiodo, cancellationToken);
            if (solapa)
                throw new ConflictDomainException("El periodo se solapa con un cierre fiscal vigente; anúlelo antes de emitir uno nuevo.");

            var esAjuste = request.AdjustsCloseId.HasValue;
            if (esAjuste)
            {
                var ajustado = await dbContext.Cierresfiscales
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.IdCierre == request.AdjustsCloseId!.Value && c.Anulado, cancellationToken)
                    ?? throw new BusinessRuleException("Un cierre de ajuste debe referenciar un cierre anulado.");
            }

            // Los totales salen de la BD (fn_calcular_cierre_fiscal), nunca del JSON del cliente.
            var totales = await CalcularTotalesCierreAsync(dbContext, start, end, cancellationToken);

            var cierre = new Cierresfiscale
            {
                IdUsuariocierre = request.ClosedByUserId,
                Fechainicioperiodo = start,
                Fechafinperiodo = end,
                Totalfacturado = totales.InvoicedTotal,
                Totalitbis = totales.ItbisTotal,
                Totalcobradoefectivo = totales.CashCollected,
                Totalcobradotransferenciatarjeta = totales.TransferAndCardCollected,
                Cantidadfacturasemitidas = totales.InvoiceCount,
                Fechageneracioncierre = (request.GeneratedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
                Observaciones = request.Notes?.Trim(),
                Anulado = false,
                Esajuste = esAjuste,
                IdCierreRelacionado = request.AdjustsCloseId
            };

            dbContext.Cierresfiscales.Add(cierre);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(cierre).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToCierreFiscalResponse(cierre);
        });
    }

    public async Task<CierreFiscalResponse> AnularCierreFiscalAsync(int id, AnnulRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var cierre = await dbContext.Cierresfiscales
                .FirstOrDefaultAsync(c => c.IdCierre == id, cancellationToken)
                ?? throw new NotFoundDomainException("El cierre fiscal no existe.");

            if (cierre.Anulado)
                throw new ConflictDomainException("El cierre fiscal ya está anulado.");

            // Un cierre emitido es inmutable: solo se permite anularlo con motivo.
            cierre.Anulado = true;
            cierre.Fechaanulacion = DateTime.UtcNow;
            cierre.Motivoanulacion = request.Reason.Trim();

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(cierre).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToCierreFiscalResponse(cierre);
        });
    }

    private sealed record CloseTotals(
        decimal InvoicedTotal, decimal ItbisTotal, int InvoiceCount,
        decimal CashCollected, decimal TransferAndCardCollected);

    private static async Task<CloseTotals> CalcularTotalesCierreAsync(
        DB_MehiaDbContext dbContext, DateTime start, DateTime end, CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsRelational())
        {
            // El procedimiento/función de BD es la fuente de verdad.
            var rows = await dbContext.Database
                .SqlQueryRaw<CloseTotals>(
                    """
                    SELECT totalfacturado AS "InvoicedTotal",
                           totalitbis AS "ItbisTotal",
                           cantidadfacturasemitidas AS "InvoiceCount",
                           totalcobradoefectivo AS "CashCollected",
                           totalcobradotransferenciatarjeta AS "TransferAndCardCollected"
                      FROM public.fn_calcular_cierre_fiscal({0}, {1})
                    """, start, end)
                .ToListAsync(cancellationToken);
            return rows.First();
        }

        // Equivalente para los tests con proving InMemory (sin PostgreSQL).
        var facturas = await dbContext.Facturas
            .AsNoTracking()
            .Where(f => !f.Anulado && f.Fechaemision >= start && f.Fechaemision <= end)
            .ToListAsync(cancellationToken);
        var pagos = await dbContext.Pagos
            .AsNoTracking()
            .Where(p => !p.Anulado && p.Fechapago >= start && p.Fechapago <= end)
            .ToListAsync(cancellationToken);

        var facturasVigentes = facturas.Select(f => f.IdFactura).ToHashSet();
        var pagosVigentes = pagos.Where(p => facturasVigentes.Contains(p.IdFactura)).ToList();

        return new CloseTotals(
            facturas.Sum(f => f.Totalfacturado ?? f.Subtotal + f.Impuestos),
            facturas.Sum(f => f.Impuestos),
            facturas.Count,
            pagosVigentes.Where(p => p.Metodopago == nameof(PaymentMethod.Efectivo)).Sum(p => p.Monto),
            pagosVigentes.Where(p => p.Metodopago != nameof(PaymentMethod.Efectivo)).Sum(p => p.Monto));
    }

    #endregion

    private static async Task<Factura?> LockFacturaAsync(
        DB_MehiaDbContext dbContext, int id, CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsRelational())
        {
            return await dbContext.Facturas
                .FromSqlRaw("SELECT *, xmin FROM public.facturas WHERE id_factura = {0} FOR UPDATE", id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return await dbContext.Facturas.FirstOrDefaultAsync(f => f.IdFactura == id, cancellationToken);
    }

    private static async Task EnsureUsuarioActivoAsync(DB_MehiaDbContext dbContext, int userId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Usuarios.AnyAsync(u => u.IdUsuario == userId && u.Activo, cancellationToken))
            throw new NotFoundDomainException("El usuario especificado no existe o está inactivo.");
    }

    private static DateTimeOffset ToUtcOffset(DateTime dateTime) =>
        new(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));

    private static DateTimeOffset? ToNullableUtcOffset(DateTime? dateTime) =>
        dateTime.HasValue ? ToUtcOffset(dateTime.Value) : null;

    private static async Task EnsureInvoiceNumberIsUniqueAsync(
        DB_MehiaDbContext dbContext, string invoiceNumber, int? excludeInvoiceId, CancellationToken cancellationToken)
    {
        if (await dbContext.Facturas.AnyAsync(f => f.Numerofactura == invoiceNumber && f.IdFactura != excludeInvoiceId, cancellationToken))
            throw new ConflictDomainException("Ya existe una factura con ese n?mero.");
    }

    private static FacturaResponse ToFacturaResponse(Factura f) =>
        new(
            f.IdFactura,
            f.IdPedido,
            f.IdCierre,
            f.Numerofactura,
            Enum.Parse<ReceiptType>(f.Tipocomprobante),
            ToUtcOffset(f.Fechaemision),
            f.Subtotal,
            f.Impuestos,
            f.Totalfacturado,
            Enum.Parse<PaymentStatus>(f.Estadopago),
            f.Anulado,
            ToNullableUtcOffset(f.Fechaanulacion),
            f.Motivoanulacion);

    private static PagoResponse ToPagoResponse(Pago p) =>
        new(
            p.IdPago,
            p.IdFactura,
            p.IdUsuariorecibe,
            ToUtcOffset(p.Fechapago),
            p.Monto,
            Enum.Parse<PaymentMethod>(p.Metodopago),
            p.Referenciatransaccion,
            p.Anulado,
            ToNullableUtcOffset(p.Fechaanulacion),
            p.Motivoanulacion);

    private static CierreFiscalResponse ToCierreFiscalResponse(Cierresfiscale c) =>
        new(
            c.IdCierre,
            c.IdUsuariocierre,
            ToUtcOffset(c.Fechainicioperiodo),
            ToUtcOffset(c.Fechafinperiodo),
            c.Totalfacturado,
            c.Totalitbis,
            c.Totalcobradoefectivo,
            c.Totalcobradotransferenciatarjeta,
            c.Cantidadfacturasemitidas,
            ToUtcOffset(c.Fechageneracioncierre),
            c.Observaciones,
            c.Anulado,
            ToNullableUtcOffset(c.Fechaanulacion),
            c.Motivoanulacion,
            c.Esajuste);
}
