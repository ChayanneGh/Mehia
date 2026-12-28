using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class FinanceService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : IFinanceService
{
    #region Facturas

    public async Task<IReadOnlyList<FacturaResponse>> GetFacturasAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var facturas = await dbContext.Facturas
            .AsNoTracking()
            .OrderByDescending(f => f.Fechaemision)
            .ToListAsync(cancellationToken);

        return facturas.Select(ToFacturaResponse).ToList();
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
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsurePedidoExistsAsync(dbContext, request.OrderId, cancellationToken);
        if (request.FiscalCloseId.HasValue)
        {
            await EnsureCierreFiscalExistsAsync(dbContext, request.FiscalCloseId.Value, cancellationToken);
        }

        var factura = new Factura
        {
            IdPedido = request.OrderId,
            IdCierre = request.FiscalCloseId,
            Numerofactura = request.InvoiceNumber.Trim(),
            Tipocomprobante = request.ReceiptType.Trim(),
            Fechaemision = (request.IssuedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
            Subtotal = request.Subtotal,
            Impuestos = request.Taxes,
            Totalfacturado = request.InvoicedTotal ?? (request.Subtotal + request.Taxes),
            Estadopago = request.PaymentStatus.Trim()
        };

        dbContext.Facturas.Add(factura);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToFacturaResponse(factura);
    }

    public async Task<FacturaResponse> UpdateFacturaAsync(int id, UpdateFacturaRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var factura = await dbContext.Facturas
            .FirstOrDefaultAsync(f => f.IdFactura == id, cancellationToken)
            ?? throw new NotFoundDomainException("La factura no existe.");

        await EnsurePedidoExistsAsync(dbContext, request.OrderId, cancellationToken);
        if (request.FiscalCloseId.HasValue)
        {
            await EnsureCierreFiscalExistsAsync(dbContext, request.FiscalCloseId.Value, cancellationToken);
        }

        factura.IdPedido = request.OrderId;
        factura.IdCierre = request.FiscalCloseId;
        factura.Numerofactura = request.InvoiceNumber.Trim();
        factura.Tipocomprobante = request.ReceiptType.Trim();
        factura.Fechaemision = request.IssuedAt.UtcDateTime;
        factura.Subtotal = request.Subtotal;
        factura.Impuestos = request.Taxes;
        factura.Totalfacturado = request.InvoicedTotal ?? (request.Subtotal + request.Taxes);
        factura.Estadopago = request.PaymentStatus.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToFacturaResponse(factura);
    }

    public async Task DeleteFacturaAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var factura = await dbContext.Facturas
            .FirstOrDefaultAsync(f => f.IdFactura == id, cancellationToken)
            ?? throw new NotFoundDomainException("La factura no existe.");

        dbContext.Facturas.Remove(factura);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Pagos

    public async Task<IReadOnlyList<PagoResponse>> GetPagosAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pagos = await dbContext.Pagos
            .AsNoTracking()
            .OrderByDescending(p => p.Fechapago)
            .ToListAsync(cancellationToken);

        return pagos.Select(ToPagoResponse).ToList();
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
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureFacturaExistsAsync(dbContext, request.InvoiceId, cancellationToken);
        await EnsureUsuarioExistsAsync(dbContext, request.ReceivedByUserId, cancellationToken);

        var pago = new Pago
        {
            IdFactura = request.InvoiceId,
            IdUsuariorecibe = request.ReceivedByUserId,
            Fechapago = (request.PaidAt ?? DateTimeOffset.UtcNow).UtcDateTime,
            Monto = request.Amount,
            Metodopago = request.PaymentMethod.Trim(),
            Referenciatransaccion = request.TransactionReference?.Trim()
        };

        dbContext.Pagos.Add(pago);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPagoResponse(pago);
    }

    public async Task<PagoResponse> UpdatePagoAsync(int id, UpdatePagoRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pago = await dbContext.Pagos
            .FirstOrDefaultAsync(p => p.IdPago == id, cancellationToken)
            ?? throw new NotFoundDomainException("El pago no existe.");

        await EnsureFacturaExistsAsync(dbContext, request.InvoiceId, cancellationToken);
        await EnsureUsuarioExistsAsync(dbContext, request.ReceivedByUserId, cancellationToken);

        pago.IdFactura = request.InvoiceId;
        pago.IdUsuariorecibe = request.ReceivedByUserId;
        pago.Fechapago = request.PaidAt.UtcDateTime;
        pago.Monto = request.Amount;
        pago.Metodopago = request.PaymentMethod.Trim();
        pago.Referenciatransaccion = request.TransactionReference?.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPagoResponse(pago);
    }

    public async Task DeletePagoAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pago = await dbContext.Pagos
            .FirstOrDefaultAsync(p => p.IdPago == id, cancellationToken)
            ?? throw new NotFoundDomainException("El pago no existe.");

        dbContext.Pagos.Remove(pago);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Cierres Fiscales

    public async Task<IReadOnlyList<CierreFiscalResponse>> GetCierresFiscalesAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cierres = await dbContext.Cierresfiscales
            .AsNoTracking()
            .OrderByDescending(c => c.Fechageneracioncierre)
            .ToListAsync(cancellationToken);

        return cierres.Select(ToCierreFiscalResponse).ToList();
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
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureUsuarioExistsAsync(dbContext, request.ClosedByUserId, cancellationToken);

        var cierre = new Cierresfiscale
        {
            IdUsuariocierre = request.ClosedByUserId,
            Fechainicioperiodo = request.PeriodStartsAt.UtcDateTime,
            Fechafinperiodo = request.PeriodEndsAt.UtcDateTime,
            Totalfacturado = request.InvoicedTotal,
            Totalitbis = request.ItbisTotal,
            Totalcobradoefectivo = request.CashCollected,
            Totalcobradotransferenciatarjeta = request.TransferAndCardCollected,
            Cantidadfacturasemitidas = request.InvoiceCount,
            Fechageneracioncierre = (request.GeneratedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
            Observaciones = request.Notes?.Trim()
        };

        dbContext.Cierresfiscales.Add(cierre);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToCierreFiscalResponse(cierre);
    }

    public async Task<CierreFiscalResponse> UpdateCierreFiscalAsync(int id, UpdateCierreFiscalRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cierre = await dbContext.Cierresfiscales
            .FirstOrDefaultAsync(c => c.IdCierre == id, cancellationToken)
            ?? throw new NotFoundDomainException("El cierre fiscal no existe.");

        await EnsureUsuarioExistsAsync(dbContext, request.ClosedByUserId, cancellationToken);

        cierre.IdUsuariocierre = request.ClosedByUserId;
        cierre.Fechainicioperiodo = request.PeriodStartsAt.UtcDateTime;
        cierre.Fechafinperiodo = request.PeriodEndsAt.UtcDateTime;
        cierre.Totalfacturado = request.InvoicedTotal;
        cierre.Totalitbis = request.ItbisTotal;
        cierre.Totalcobradoefectivo = request.CashCollected;
        cierre.Totalcobradotransferenciatarjeta = request.TransferAndCardCollected;
        cierre.Cantidadfacturasemitidas = request.InvoiceCount;
        cierre.Fechageneracioncierre = request.GeneratedAt.UtcDateTime;
        cierre.Observaciones = request.Notes?.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToCierreFiscalResponse(cierre);
    }

    public async Task DeleteCierreFiscalAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cierre = await dbContext.Cierresfiscales
            .FirstOrDefaultAsync(c => c.IdCierre == id, cancellationToken)
            ?? throw new NotFoundDomainException("El cierre fiscal no existe.");

        dbContext.Cierresfiscales.Remove(cierre);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    private static async Task EnsurePedidoExistsAsync(DB_MehiaDbContext dbContext, int orderId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Pedidos.AnyAsync(p => p.IdPedido == orderId, cancellationToken))
            throw new NotFoundDomainException("El pedido especificado no existe.");
    }

    private static async Task EnsureCierreFiscalExistsAsync(DB_MehiaDbContext dbContext, int fiscalCloseId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Cierresfiscales.AnyAsync(c => c.IdCierre == fiscalCloseId, cancellationToken))
            throw new NotFoundDomainException("El cierre fiscal especificado no existe.");
    }

    private static async Task EnsureFacturaExistsAsync(DB_MehiaDbContext dbContext, int invoiceId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Facturas.AnyAsync(f => f.IdFactura == invoiceId, cancellationToken))
            throw new NotFoundDomainException("La factura especificada no existe.");
    }

    private static async Task EnsureUsuarioExistsAsync(DB_MehiaDbContext dbContext, int userId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Usuarios.AnyAsync(u => u.IdUsuario == userId, cancellationToken))
            throw new NotFoundDomainException("El usuario especificado no existe.");
    }

    private static DateTimeOffset ToUtcOffset(DateTime dateTime) =>
        new(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));

    private static FacturaResponse ToFacturaResponse(Factura f) =>
        new(
            f.IdFactura,
            f.IdPedido,
            f.IdCierre,
            f.Numerofactura,
            f.Tipocomprobante,
            ToUtcOffset(f.Fechaemision),
            f.Subtotal,
            f.Impuestos,
            f.Totalfacturado,
            f.Estadopago);

    private static PagoResponse ToPagoResponse(Pago p) =>
        new(
            p.IdPago,
            p.IdFactura,
            p.IdUsuariorecibe,
            ToUtcOffset(p.Fechapago),
            p.Monto,
            p.Metodopago,
            p.Referenciatransaccion);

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
            c.Observaciones);
}
