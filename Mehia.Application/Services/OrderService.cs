using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class OrderService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : IOrderService
{
    #region Cotizaciones

    public async Task<IReadOnlyList<CotizacionResponse>> GetCotizacionesAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cotizaciones = await dbContext.Cotizaciones
            .AsNoTracking()
            .OrderByDescending(c => c.Fechacotizacion)
            .ToListAsync(cancellationToken);

        return cotizaciones.Select(ToCotizacionResponse).ToList();
    }

    public async Task<CotizacionResponse?> GetCotizacionByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cotizacion = await dbContext.Cotizaciones
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.IdCotizacion == id, cancellationToken);

        return cotizacion is null ? null : ToCotizacionResponse(cotizacion);
    }

    public async Task<CotizacionResponse> CreateCotizacionAsync(CreateCotizacionRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureClienteExistsAsync(dbContext, request.ClientId, cancellationToken);
        await EnsureWorkTypeExistsAsync(dbContext, request.WorkTypeId, cancellationToken);
        if (request.ProductId.HasValue)
        {
            await EnsureProductExistsAsync(dbContext, request.ProductId.Value, cancellationToken);
        }

        var cotizacion = new Cotizacione
        {
            IdCliente = request.ClientId,
            IdTipotrabajo = request.WorkTypeId,
            IdProducto = request.ProductId,
            Origen = request.Origin.Trim(),
            Fechacotizacion = request.QuotedAt == default ? DateTime.UtcNow : request.QuotedAt.UtcDateTime,
            Fechavencimiento = request.ExpiresAt?.UtcDateTime,
            Descripcionsolicitud = request.RequestDescription.Trim(),
            Porcentajedesperdicioaplicado = request.AppliedWastePercentage,
            Porcentajemargenaplicado = request.AppliedMarginPercentage,
            Costoriesgo = request.RiskCost,
            Fueeditadomanualmente = request.ManuallyEdited,
            Notaajustemanual = request.ManualAdjustmentNote?.Trim(),
            Costomaterialesestimado = request.EstimatedMaterialCost,
            Costomanoobraestimado = request.EstimatedLaborCost,
            Totalcotizado = request.TotalQuoted,
            Estado = request.Status.Trim()
        };

        dbContext.Cotizaciones.Add(cotizacion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToCotizacionResponse(cotizacion);
    }

    public async Task<CotizacionResponse> UpdateCotizacionAsync(int id, UpdateCotizacionRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cotizacion = await dbContext.Cotizaciones
            .FirstOrDefaultAsync(c => c.IdCotizacion == id, cancellationToken)
            ?? throw new NotFoundDomainException("La cotización no existe.");

        await EnsureClienteExistsAsync(dbContext, request.ClientId, cancellationToken);
        await EnsureWorkTypeExistsAsync(dbContext, request.WorkTypeId, cancellationToken);
        if (request.ProductId.HasValue)
        {
            await EnsureProductExistsAsync(dbContext, request.ProductId.Value, cancellationToken);
        }

        cotizacion.IdCliente = request.ClientId;
        cotizacion.IdTipotrabajo = request.WorkTypeId;
        cotizacion.IdProducto = request.ProductId;
        cotizacion.Origen = request.Origin.Trim();
        cotizacion.Fechacotizacion = request.QuotedAt.UtcDateTime;
        cotizacion.Fechavencimiento = request.ExpiresAt?.UtcDateTime;
        cotizacion.Descripcionsolicitud = request.RequestDescription.Trim();
        cotizacion.Porcentajedesperdicioaplicado = request.AppliedWastePercentage;
        cotizacion.Porcentajemargenaplicado = request.AppliedMarginPercentage;
        cotizacion.Costoriesgo = request.RiskCost;
        cotizacion.Fueeditadomanualmente = request.ManuallyEdited;
        cotizacion.Notaajustemanual = request.ManualAdjustmentNote?.Trim();
        cotizacion.Costomaterialesestimado = request.EstimatedMaterialCost;
        cotizacion.Costomanoobraestimado = request.EstimatedLaborCost;
        cotizacion.Totalcotizado = request.TotalQuoted;
        cotizacion.Estado = request.Status.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToCotizacionResponse(cotizacion);
    }

    public async Task DeleteCotizacionAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cotizacion = await dbContext.Cotizaciones
            .FirstOrDefaultAsync(c => c.IdCotizacion == id, cancellationToken)
            ?? throw new NotFoundDomainException("La cotización no existe.");

        dbContext.Cotizaciones.Remove(cotizacion);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Pedidos

    public async Task<IReadOnlyList<PedidoResponse>> GetPedidosAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pedidos = await dbContext.Pedidos
            .AsNoTracking()
            .OrderByDescending(p => p.Fechacreacion)
            .ToListAsync(cancellationToken);

        return pedidos.Select(ToPedidoResponse).ToList();
    }

    public async Task<PedidoResponse?> GetPedidoByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await dbContext.Pedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdPedido == id, cancellationToken);

        return pedido is null ? null : ToPedidoResponse(pedido);
    }

    public async Task<PedidoResponse> CreatePedidoAsync(CreatePedidoRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        if (request.QuoteId.HasValue)
        {
            await EnsureCotizacionExistsAsync(dbContext, request.QuoteId.Value, cancellationToken);
        }
        await EnsureClienteExistsAsync(dbContext, request.ClientId, cancellationToken);
        await EnsureWorkTypeExistsAsync(dbContext, request.WorkTypeId, cancellationToken);

        var pedido = new Pedido
        {
            IdCotizacion = request.QuoteId,
            IdCliente = request.ClientId,
            IdTipotrabajo = request.WorkTypeId,
            Tipopedido = request.OrderType.Trim(),
            Estado = request.Status.Trim(),
            Porcentajedesperdicioaplicado = request.AppliedWastePercentage,
            Porcentajemargenaplicado = request.AppliedMarginPercentage,
            Costoriesgo = request.RiskCost,
            Fueeditadomanualmente = request.ManuallyEdited,
            Notaajustemanual = request.ManualAdjustmentNote?.Trim(),
            Fechacreacion = (request.CreatedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
            Fechaentregaestimada = request.EstimatedDeliveryAt?.UtcDateTime,
            Fechaentregareal = request.DeliveredAt?.UtcDateTime,
            Totalacordado = request.AgreedTotal
        };

        dbContext.Pedidos.Add(pedido);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPedidoResponse(pedido);
    }

    public async Task<PedidoResponse> UpdatePedidoAsync(int id, UpdatePedidoRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await dbContext.Pedidos
            .FirstOrDefaultAsync(p => p.IdPedido == id, cancellationToken)
            ?? throw new NotFoundDomainException("El pedido no existe.");

        if (request.QuoteId.HasValue)
        {
            await EnsureCotizacionExistsAsync(dbContext, request.QuoteId.Value, cancellationToken);
        }
        await EnsureClienteExistsAsync(dbContext, request.ClientId, cancellationToken);
        await EnsureWorkTypeExistsAsync(dbContext, request.WorkTypeId, cancellationToken);

        pedido.IdCotizacion = request.QuoteId;
        pedido.IdCliente = request.ClientId;
        pedido.IdTipotrabajo = request.WorkTypeId;
        pedido.Tipopedido = request.OrderType.Trim();
        pedido.Estado = request.Status.Trim();
        pedido.Porcentajedesperdicioaplicado = request.AppliedWastePercentage;
        pedido.Porcentajemargenaplicado = request.AppliedMarginPercentage;
        pedido.Costoriesgo = request.RiskCost;
        pedido.Fueeditadomanualmente = request.ManuallyEdited;
        pedido.Notaajustemanual = request.ManualAdjustmentNote?.Trim();
        pedido.Fechacreacion = request.CreatedAt.UtcDateTime;
        pedido.Fechaentregaestimada = request.EstimatedDeliveryAt?.UtcDateTime;
        pedido.Fechaentregareal = request.DeliveredAt?.UtcDateTime;
        pedido.Totalacordado = request.AgreedTotal;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPedidoResponse(pedido);
    }

    public async Task DeletePedidoAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var pedido = await dbContext.Pedidos
            .FirstOrDefaultAsync(p => p.IdPedido == id, cancellationToken)
            ?? throw new NotFoundDomainException("El pedido no existe.");

        dbContext.Pedidos.Remove(pedido);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Pedido Avances

    public async Task<IReadOnlyList<PedidoAvanceResponse>> GetPedidoAvancesAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var avances = await dbContext.Pedidoavances
            .AsNoTracking()
            .OrderByDescending(a => a.Fecharegistro)
            .ToListAsync(cancellationToken);

        return avances.Select(ToPedidoAvanceResponse).ToList();
    }

    public async Task<PedidoAvanceResponse?> GetPedidoAvanceByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var avance = await dbContext.Pedidoavances
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.IdPedidoavance == id, cancellationToken);

        return avance is null ? null : ToPedidoAvanceResponse(avance);
    }

    public async Task<PedidoAvanceResponse> CreatePedidoAvanceAsync(CreatePedidoAvanceRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsurePedidoExistsAsync(dbContext, request.OrderId, cancellationToken);
        await EnsureUsuarioExistsAsync(dbContext, request.UserId, cancellationToken);

        var avance = new Pedidoavance
        {
            IdPedido = request.OrderId,
            IdUsuario = request.UserId,
            Fecharegistro = (request.RegisteredAt ?? DateTimeOffset.UtcNow).UtcDateTime,
            Nota = request.Note.Trim(),
            Fotourl = request.PhotoUrl?.Trim(),
            Porcentajeprogreso = request.ProgressPercentage
        };

        dbContext.Pedidoavances.Add(avance);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPedidoAvanceResponse(avance);
    }

    public async Task<PedidoAvanceResponse> UpdatePedidoAvanceAsync(int id, UpdatePedidoAvanceRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var avance = await dbContext.Pedidoavances
            .FirstOrDefaultAsync(a => a.IdPedidoavance == id, cancellationToken)
            ?? throw new NotFoundDomainException("El avance de pedido no existe.");

        await EnsurePedidoExistsAsync(dbContext, request.OrderId, cancellationToken);
        await EnsureUsuarioExistsAsync(dbContext, request.UserId, cancellationToken);

        avance.IdPedido = request.OrderId;
        avance.IdUsuario = request.UserId;
        avance.Fecharegistro = request.RegisteredAt.UtcDateTime;
        avance.Nota = request.Note.Trim();
        avance.Fotourl = request.PhotoUrl?.Trim();
        avance.Porcentajeprogreso = request.ProgressPercentage;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPedidoAvanceResponse(avance);
    }

    public async Task DeletePedidoAvanceAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var avance = await dbContext.Pedidoavances
            .FirstOrDefaultAsync(a => a.IdPedidoavance == id, cancellationToken)
            ?? throw new NotFoundDomainException("El avance de pedido no existe.");

        dbContext.Pedidoavances.Remove(avance);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Pedido Materiales

    public async Task<IReadOnlyList<PedidoMaterialResponse>> GetPedidoMaterialesAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var items = await dbContext.Pedidomateriales
            .AsNoTracking()
            .OrderBy(pm => pm.IdPedidomaterial)
            .ToListAsync(cancellationToken);

        return items.Select(ToPedidoMaterialResponse).ToList();
    }

    public async Task<PedidoMaterialResponse?> GetPedidoMaterialByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var item = await dbContext.Pedidomateriales
            .AsNoTracking()
            .FirstOrDefaultAsync(pm => pm.IdPedidomaterial == id, cancellationToken);

        return item is null ? null : ToPedidoMaterialResponse(item);
    }

    public async Task<PedidoMaterialResponse> CreatePedidoMaterialAsync(CreatePedidoMaterialRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsurePedidoExistsAsync(dbContext, request.OrderId, cancellationToken);
        await EnsureMaterialExistsAsync(dbContext, request.MaterialId, cancellationToken);

        var item = new Pedidomateriale
        {
            IdPedido = request.OrderId,
            IdMaterial = request.MaterialId,
            Cantidadestimada = request.EstimatedQuantity,
            Cantidadusadareal = request.ActualQuantityUsed,
            Costounitariomomento = request.UnitCostAtAssignment
        };

        dbContext.Pedidomateriales.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPedidoMaterialResponse(item);
    }

    public async Task<PedidoMaterialResponse> UpdatePedidoMaterialAsync(int id, UpdatePedidoMaterialRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var item = await dbContext.Pedidomateriales
            .FirstOrDefaultAsync(pm => pm.IdPedidomaterial == id, cancellationToken)
            ?? throw new NotFoundDomainException("El material del pedido no existe.");

        await EnsurePedidoExistsAsync(dbContext, request.OrderId, cancellationToken);
        await EnsureMaterialExistsAsync(dbContext, request.MaterialId, cancellationToken);

        item.IdPedido = request.OrderId;
        item.IdMaterial = request.MaterialId;
        item.Cantidadestimada = request.EstimatedQuantity;
        item.Cantidadusadareal = request.ActualQuantityUsed;
        item.Costounitariomomento = request.UnitCostAtAssignment;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToPedidoMaterialResponse(item);
    }

    public async Task DeletePedidoMaterialAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var item = await dbContext.Pedidomateriales
            .FirstOrDefaultAsync(pm => pm.IdPedidomaterial == id, cancellationToken)
            ?? throw new NotFoundDomainException("El material del pedido no existe.");

        dbContext.Pedidomateriales.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    private static async Task EnsureClienteExistsAsync(DB_MehiaDbContext dbContext, int clientId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Clientes.AnyAsync(c => c.IdCliente == clientId, cancellationToken))
            throw new NotFoundDomainException("El cliente especificado no existe.");
    }

    private static async Task EnsureWorkTypeExistsAsync(DB_MehiaDbContext dbContext, int workTypeId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Tipostrabajos.AnyAsync(w => w.IdTipotrabajo == workTypeId, cancellationToken))
            throw new NotFoundDomainException("El tipo de trabajo especificado no existe.");
    }

    private static async Task EnsureProductExistsAsync(DB_MehiaDbContext dbContext, int productId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Catalogoproductos.AnyAsync(p => p.IdProducto == productId, cancellationToken))
            throw new NotFoundDomainException("El producto del catálogo especificado no existe.");
    }

    private static async Task EnsureCotizacionExistsAsync(DB_MehiaDbContext dbContext, int quoteId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Cotizaciones.AnyAsync(c => c.IdCotizacion == quoteId, cancellationToken))
            throw new NotFoundDomainException("La cotización especificada no existe.");
    }

    private static async Task EnsurePedidoExistsAsync(DB_MehiaDbContext dbContext, int orderId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Pedidos.AnyAsync(p => p.IdPedido == orderId, cancellationToken))
            throw new NotFoundDomainException("El pedido especificado no existe.");
    }

    private static async Task EnsureUsuarioExistsAsync(DB_MehiaDbContext dbContext, int userId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Usuarios.AnyAsync(u => u.IdUsuario == userId, cancellationToken))
            throw new NotFoundDomainException("El usuario especificado no existe.");
    }

    private static async Task EnsureMaterialExistsAsync(DB_MehiaDbContext dbContext, int materialId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Materiales.AnyAsync(m => m.IdMaterial == materialId, cancellationToken))
            throw new NotFoundDomainException("El material especificado no existe.");
    }

    private static DateTimeOffset ToUtcOffset(DateTime dateTime) =>
        new(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));

    private static CotizacionResponse ToCotizacionResponse(Cotizacione c) =>
        new(
            c.IdCotizacion,
            c.IdCliente,
            c.IdTipotrabajo,
            c.IdProducto,
            c.Origen,
            ToUtcOffset(c.Fechacotizacion),
            c.Fechavencimiento.HasValue ? ToUtcOffset(c.Fechavencimiento.Value) : null,
            c.Descripcionsolicitud,
            c.Porcentajedesperdicioaplicado,
            c.Porcentajemargenaplicado,
            c.Costoriesgo,
            c.Fueeditadomanualmente,
            c.Notaajustemanual,
            c.Costomaterialesestimado,
            c.Costomanoobraestimado,
            c.Totalcotizado,
            c.Estado);

    private static PedidoResponse ToPedidoResponse(Pedido p) =>
        new(
            p.IdPedido,
            p.IdCotizacion,
            p.IdCliente,
            p.IdTipotrabajo,
            p.Tipopedido,
            p.Estado,
            p.Porcentajedesperdicioaplicado,
            p.Porcentajemargenaplicado,
            p.Costoriesgo,
            p.Fueeditadomanualmente,
            p.Notaajustemanual,
            ToUtcOffset(p.Fechacreacion),
            p.Fechaentregaestimada.HasValue ? ToUtcOffset(p.Fechaentregaestimada.Value) : null,
            p.Fechaentregareal.HasValue ? ToUtcOffset(p.Fechaentregareal.Value) : null,
            p.Totalacordado);

    private static PedidoAvanceResponse ToPedidoAvanceResponse(Pedidoavance a) =>
        new(
            a.IdPedidoavance,
            a.IdPedido,
            a.IdUsuario,
            ToUtcOffset(a.Fecharegistro),
            a.Nota,
            a.Fotourl,
            a.Porcentajeprogreso);

    private static PedidoMaterialResponse ToPedidoMaterialResponse(Pedidomateriale pm) =>
        new(
            pm.IdPedidomaterial,
            pm.IdPedido,
            pm.IdMaterial,
            pm.Cantidadestimada,
            pm.Cantidadusadareal,
            pm.Costounitariomomento);
}
