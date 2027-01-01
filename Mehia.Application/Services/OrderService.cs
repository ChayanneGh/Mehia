using Mehia.Domain.Exceptions;
using Mehia.Domain.Pricing;
using Mehia.Domain.StateMachines;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class OrderService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : IOrderService
{
    #region Cotizaciones

    public async Task<PagedResult<CotizacionResponse>> GetCotizacionesAsync(PagedRequest page, int? clientId, QuoteStatus? status, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Cotizaciones.AsNoTracking().AsQueryable();
        if (clientId.HasValue) query = query.Where(c => c.IdCliente == clientId.Value);
        if (status.HasValue) query = query.Where(c => c.Estado == status.Value.ToString());
        if (desde.HasValue) query = query.Where(c => c.Fechacotizacion >= desde.Value.UtcDateTime);
        if (hasta.HasValue) query = query.Where(c => c.Fechacotizacion <= hasta.Value.UtcDateTime);
        query = query.OrderByDescending(c => c.Fechacotizacion);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToCotizacionResponse).ToList();
        return new PagedResult<CotizacionResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);

            await EnsureClienteExistsAsync(dbContext, request.ClientId, cancellationToken);
            var workType = await dbContext.Tipostrabajos
                .AsNoTracking()
                .FirstOrDefaultAsync(w => w.IdTipotrabajo == request.WorkTypeId, cancellationToken)
                ?? throw new NotFoundDomainException("El tipo de trabajo especificado no existe.");
            var product = await EnsureProductMatchesWorkTypeAsync(dbContext, request.ProductId, request.WorkTypeId, cancellationToken);

            var quotedAt = (request.QuotedAt ?? DateTimeOffset.UtcNow).UtcDateTime;
            if (request.ExpiresAt.HasValue && request.ExpiresAt.Value.UtcDateTime <= quotedAt)
                throw new BusinessRuleException("La fecha de vencimiento debe ser posterior a la fecha de cotización.");

            var (waste, margin, risk, labor, total) = ResolveQuoteValues(
                request.ManuallyEdited, request.ManualAdjustmentNote,
                request.AppliedWastePercentage, request.AppliedMarginPercentage, request.RiskCost,
                request.EstimatedMaterialCost, request.EstimatedLaborCost, request.TotalQuoted,
                workType, product);

            var materialCost = request.EstimatedMaterialCost
                ?? (request.ManuallyEdited ? 0m : product?.Preciobaseestimado ?? 0m);

            var cotizacion = new Cotizacione
            {
                IdCliente = request.ClientId,
                IdTipotrabajo = request.WorkTypeId,
                IdProducto = request.ProductId,
                Origen = request.Origin.ToString(),
                Fechacotizacion = quotedAt,
                Fechavencimiento = request.ExpiresAt?.UtcDateTime,
                Descripcionsolicitud = request.RequestDescription.Trim(),
                Porcentajedesperdicioaplicado = waste,
                Porcentajemargenaplicado = margin,
                Costoriesgo = risk,
                Fueeditadomanualmente = request.ManuallyEdited,
                Notaajustemanual = request.ManuallyEdited ? request.ManualAdjustmentNote!.Trim() : request.ManualAdjustmentNote?.Trim(),
                Costomaterialesestimado = materialCost,
                Costomanoobraestimado = labor,
                Totalcotizado = total,
                Estado = (request.Status ?? QuoteStatus.Pendiente).ToString()
            };

            dbContext.Cotizaciones.Add(cotizacion);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(cotizacion).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToCotizacionResponse(cotizacion);
        });
    }

    public async Task<CotizacionResponse> UpdateCotizacionAsync(int id, UpdateCotizacionRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var cotizacion = await dbContext.Cotizaciones
                .FirstOrDefaultAsync(c => c.IdCotizacion == id, cancellationToken)
                ?? throw new NotFoundDomainException("La cotización no existe.");

            var currentStatus = Enum.Parse<QuoteStatus>(cotizacion.Estado);
            WorkflowRules.EnsureQuoteTransition(currentStatus, request.Status);

            if (currentStatus == QuoteStatus.Aprobada && request.Status != QuoteStatus.Anulada)
                throw new ConflictDomainException("Una cotización aprobada es inmutable; debe anularse para corregirla.");
            if (await dbContext.Pedidos.AnyAsync(p => p.IdCotizacion == id, cancellationToken))
                throw new ConflictDomainException("La cotización ya fue convertida en pedido y no se puede modificar.");

            var workType = await dbContext.Tipostrabajos
                .AsNoTracking()
                .FirstOrDefaultAsync(w => w.IdTipotrabajo == cotizacion.IdTipotrabajo, cancellationToken)
                ?? throw new NotFoundDomainException("El tipo de trabajo de la cotización no existe.");
            var product = await EnsureProductMatchesWorkTypeAsync(dbContext, cotizacion.IdProducto, cotizacion.IdTipotrabajo, cancellationToken);

            if (request.ExpiresAt.HasValue && request.ExpiresAt.Value.UtcDateTime <= cotizacion.Fechacotizacion)
                throw new BusinessRuleException("La fecha de vencimiento debe ser posterior a la fecha de cotización.");

            var (waste, margin, risk, labor, total) = ResolveQuoteValues(
                request.ManuallyEdited, request.ManualAdjustmentNote,
                request.AppliedWastePercentage, request.AppliedMarginPercentage, request.RiskCost,
                request.EstimatedMaterialCost, request.EstimatedLaborCost, request.TotalQuoted,
                workType, product, currentBaseMaterial: cotizacion.Costomaterialesestimado);

            cotizacion.Origen = request.Origin.ToString();
            cotizacion.Fechavencimiento = request.ExpiresAt?.UtcDateTime;
            cotizacion.Descripcionsolicitud = request.RequestDescription.Trim();
            cotizacion.Porcentajedesperdicioaplicado = waste;
            cotizacion.Porcentajemargenaplicado = margin;
            cotizacion.Costoriesgo = risk;
            cotizacion.Fueeditadomanualmente = request.ManuallyEdited;
            cotizacion.Notaajustemanual = request.ManuallyEdited ? request.ManualAdjustmentNote!.Trim() : request.ManualAdjustmentNote?.Trim();
            cotizacion.Costomanoobraestimado = labor;
            cotizacion.Totalcotizado = total;
            cotizacion.Estado = request.Status.ToString();

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(cotizacion).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToCotizacionResponse(cotizacion);
        });
    }

    public async Task<CotizacionResponse> AnularCotizacionAsync(int id, AnnulRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var cotizacion = await dbContext.Cotizaciones
                .FirstOrDefaultAsync(c => c.IdCotizacion == id, cancellationToken)
                ?? throw new NotFoundDomainException("La cotización no existe.");

            WorkflowRules.EnsureQuoteTransition(Enum.Parse<QuoteStatus>(cotizacion.Estado), QuoteStatus.Anulada);
            cotizacion.Estado = QuoteStatus.Anulada.ToString();
            cotizacion.Notaajustemanual = $"Anulada: {request.Reason.Trim()}";

            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToCotizacionResponse(cotizacion);
        });
    }

    #endregion

    #region Pedidos

    public async Task<PagedResult<PedidoResponse>> GetPedidosAsync(PagedRequest page, int? clientId, OrderStatus? status, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Pedidos.AsNoTracking().AsQueryable();
        if (clientId.HasValue) query = query.Where(p => p.IdCliente == clientId.Value);
        if (status.HasValue) query = query.Where(p => p.Estado == status.Value.ToString());
        if (desde.HasValue) query = query.Where(p => p.Fechacreacion >= desde.Value.UtcDateTime);
        if (hasta.HasValue) query = query.Where(p => p.Fechacreacion <= hasta.Value.UtcDateTime);
        query = query.OrderByDescending(p => p.Fechacreacion);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToPedidoResponse).ToList();
        return new PagedResult<PedidoResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);

            Cotizacione? quote = null;
            if (request.QuoteId.HasValue)
            {
                quote = await dbContext.Cotizaciones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.IdCotizacion == request.QuoteId.Value, cancellationToken)
                    ?? throw new NotFoundDomainException("La cotización especificada no existe.");

                if (Enum.Parse<QuoteStatus>(quote.Estado) != QuoteStatus.Aprobada)
                    throw new BusinessRuleException("Solo se puede crear un pedido a partir de una cotización aprobada.");
                if (quote.Fechavencimiento.HasValue && quote.Fechavencimiento.Value < DateTime.UtcNow)
                    throw new BusinessRuleException("La cotización está vencida y no se puede convertir en pedido.");
                if (quote.IdCliente != request.ClientId || quote.IdTipotrabajo != request.WorkTypeId)
                    throw new BusinessRuleException("El cliente y el tipo de trabajo del pedido deben coincidir con los de la cotización.");
                if (await dbContext.Pedidos.AnyAsync(p => p.IdCotizacion == quote.IdCotizacion, cancellationToken))
                    throw new ConflictDomainException("La cotización ya tiene un pedido asociado.");
            }

            await EnsureClienteExistsAsync(dbContext, request.ClientId, cancellationToken);
            var workType = await dbContext.Tipostrabajos
                .AsNoTracking()
                .FirstOrDefaultAsync(w => w.IdTipotrabajo == request.WorkTypeId, cancellationToken)
                ?? throw new NotFoundDomainException("El tipo de trabajo especificado no existe.");

            var status = request.Status ?? (quote is not null ? OrderStatus.Aprobado : OrderStatus.Cotizado);
            if (status is not (OrderStatus.Cotizado or OrderStatus.Aprobado))
                throw new BusinessRuleException("Un pedido nuevo debe iniciar en estado Cotizado o Aprobado.");

            decimal waste, margin, risk, agreedTotal;
            bool manuallyEdited = request.ManuallyEdited;
            string? manualNote = request.ManualAdjustmentNote?.Trim();

            if (quote is not null && !manuallyEdited)
            {
                waste = quote.Porcentajedesperdicioaplicado;
                margin = quote.Porcentajemargenaplicado;
                risk = quote.Costoriesgo;
                agreedTotal = quote.Totalcotizado;
            }
            else
            {
                if (manuallyEdited && string.IsNullOrWhiteSpace(manualNote))
                    throw new BusinessRuleException("Un pedido editado manualmente requiere una nota de ajuste.");

                var breakdown = QuotePricing.Calculate(
                    productBaseCost: 0m,
                    wastePercentage: workType.Porcentajedesperdiciobase,
                    marginPercentage: workType.Porcentajemargenbase,
                    riskCost: workType.Requierecostoriesgopordefecto ? workType.Costoriesgosugerido : 0m);
                waste = workType.Porcentajedesperdiciobase;
                margin = workType.Porcentajemargenbase;
                risk = workType.Requierecostoriesgopordefecto ? workType.Costoriesgosugerido : 0m;
                agreedTotal = manuallyEdited
                    ? request.AgreedTotal ?? throw new BusinessRuleException("Un pedido editado manualmente debe indicar el total acordado.")
                    : request.AgreedTotal ?? breakdown.TotalQuoted;
            }

            var pedido = new Pedido
            {
                IdCotizacion = request.QuoteId,
                IdCliente = request.ClientId,
                IdTipotrabajo = request.WorkTypeId,
                Tipopedido = request.OrderType.ToString(),
                Estado = status.ToString(),
                Porcentajedesperdicioaplicado = waste,
                Porcentajemargenaplicado = margin,
                Costoriesgo = risk,
                Fueeditadomanualmente = manuallyEdited,
                Notaajustemanual = manualNote,
                Fechacreacion = (request.CreatedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
                Fechaentregaestimada = request.EstimatedDeliveryAt?.UtcDateTime,
                Totalacordado = agreedTotal
            };

            dbContext.Pedidos.Add(pedido);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(pedido).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPedidoResponse(pedido);
        });
    }

    public async Task<PedidoResponse> UpdatePedidoAsync(int id, UpdatePedidoRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var pedido = await dbContext.Pedidos
                .FirstOrDefaultAsync(p => p.IdPedido == id, cancellationToken)
                ?? throw new NotFoundDomainException("El pedido no existe.");

            var currentStatus = Enum.Parse<OrderStatus>(pedido.Estado);
            if (request.Status != currentStatus)
                WorkflowRules.EnsureOrderTransition(currentStatus, request.Status);

            if (currentStatus != OrderStatus.Cotizado
                && (request.AgreedTotal != pedido.Totalacordado
                    || request.ManuallyEdited != pedido.Fueeditadomanualmente
                    || !string.Equals(request.ManualAdjustmentNote?.Trim(), pedido.Notaajustemanual, StringComparison.Ordinal)))
            {
                throw new ConflictDomainException("Los montos y notas de un pedido aprobado no se pueden modificar; anúlelo y cree uno nuevo.");
            }

            if (request.ManuallyEdited && string.IsNullOrWhiteSpace(request.ManualAdjustmentNote))
                throw new BusinessRuleException("Una edición manual requiere nota de ajuste.");

            pedido.Tipopedido = request.OrderType.ToString();
            pedido.Estado = request.Status.ToString();
            pedido.Fueeditadomanualmente = request.ManuallyEdited;
            pedido.Notaajustemanual = request.ManualAdjustmentNote?.Trim();
            pedido.Fechaentregaestimada = request.EstimatedDeliveryAt?.UtcDateTime;
            if (currentStatus != OrderStatus.Cotizado)
                pedido.Totalacordado = request.AgreedTotal ?? pedido.Totalacordado;

            if (request.Status == OrderStatus.Entregado)
                pedido.Fechaentregareal ??= DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(pedido).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPedidoResponse(pedido);
        });
    }

    public async Task<PedidoResponse> AnularPedidoAsync(int id, AnnulRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var pedido = await dbContext.Pedidos
                .FirstOrDefaultAsync(p => p.IdPedido == id, cancellationToken)
                ?? throw new NotFoundDomainException("El pedido no existe.");

            WorkflowRules.EnsureOrderTransition(Enum.Parse<OrderStatus>(pedido.Estado), OrderStatus.Anulado);
            pedido.Estado = OrderStatus.Anulado.ToString();
            pedido.Notaajustemanual = $"Anulado: {request.Reason.Trim()}";

            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPedidoResponse(pedido);
        });
    }

    #endregion

    #region Pedido Avances

    public async Task<PagedResult<PedidoAvanceResponse>> GetPedidoAvancesAsync(PagedRequest page, int? orderId, CancellationToken cancellationToken)
    {
        if (!orderId.HasValue)
            throw new ArgumentException("El identificador del pedido (orderId) es obligatorio para listar sus avances.");

        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Pedidoavances.AsNoTracking().AsQueryable();
        query = query.Where(a => a.IdPedido == orderId.Value);
        query = query.OrderByDescending(a => a.Fecharegistro);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToPedidoAvanceResponse).ToList();
        return new PagedResult<PedidoAvanceResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var pedido = await dbContext.Pedidos
                .FirstOrDefaultAsync(p => p.IdPedido == request.OrderId, cancellationToken)
                ?? throw new NotFoundDomainException("El pedido especificado no existe.");
            WorkflowRules.EnsureCanRegisterAdvance(Enum.Parse<OrderStatus>(pedido.Estado));
            await EnsureUsuarioActivoAsync(dbContext, request.UserId, cancellationToken);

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
            await ApplyAdvanceToOrderAsync(dbContext, pedido, cancellationToken);
            await dbContext.Entry(avance).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPedidoAvanceResponse(avance);
        });
    }

    public async Task<PedidoAvanceResponse> UpdatePedidoAvanceAsync(int id, UpdatePedidoAvanceRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var avance = await dbContext.Pedidoavances
                .FirstOrDefaultAsync(a => a.IdPedidoavance == id, cancellationToken)
                ?? throw new NotFoundDomainException("El avance de pedido no existe.");
            var pedido = await dbContext.Pedidos
                .FirstOrDefaultAsync(p => p.IdPedido == avance.IdPedido, cancellationToken)
                ?? throw new NotFoundDomainException("El pedido del avance no existe.");
            WorkflowRules.EnsureCanRegisterAdvance(Enum.Parse<OrderStatus>(pedido.Estado));

            avance.Nota = request.Note.Trim();
            avance.Fotourl = request.PhotoUrl?.Trim();
            avance.Porcentajeprogreso = request.ProgressPercentage;

            await dbContext.SaveChangesAsync(cancellationToken);
            await ApplyAdvanceToOrderAsync(dbContext, pedido, cancellationToken);
            await dbContext.Entry(avance).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPedidoAvanceResponse(avance);
        });
    }

    public async Task DeletePedidoAvanceAsync(int id, CancellationToken cancellationToken)
    {
        await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var avance = await dbContext.Pedidoavances
                .FirstOrDefaultAsync(a => a.IdPedidoavance == id, cancellationToken)
                ?? throw new NotFoundDomainException("El avance de pedido no existe.");
            var pedido = await dbContext.Pedidos
                .FirstOrDefaultAsync(p => p.IdPedido == avance.IdPedido, cancellationToken);

            dbContext.Pedidoavances.Remove(avance);
            await dbContext.SaveChangesAsync(cancellationToken);
            if (pedido is not null)
                await ApplyAdvanceToOrderAsync(dbContext, pedido, cancellationToken);
            await tx.CommitAsync(cancellationToken);
        });
    }

    private static async Task ApplyAdvanceToOrderAsync(DB_MehiaDbContext dbContext, Pedido pedido, CancellationToken cancellationToken)
    {
        var maxProgress = await dbContext.Pedidoavances
            .AsNoTracking()
            .Where(a => a.IdPedido == pedido.IdPedido)
            .Select(a => a.Porcentajeprogreso)
            .ToListAsync(cancellationToken);
        var progress = maxProgress.Max();
        var current = Enum.Parse<OrderStatus>(pedido.Estado);
        var next = WorkflowRules.StatusFromProgress(current, progress);
        if (next == current)
            return;

        WorkflowRules.EnsureOrderTransition(current, next);
        pedido.Estado = next.ToString();
        if (next == OrderStatus.Entregado)
            pedido.Fechaentregareal ??= DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Pedido Materiales

    public async Task<PagedResult<PedidoMaterialResponse>> GetPedidoMaterialesAsync(PagedRequest page, int? orderId, int? materialId, CancellationToken cancellationToken)
    {
        if (!orderId.HasValue)
            throw new ArgumentException("El identificador del pedido (orderId) es obligatorio para listar sus materiales.");

        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Pedidomateriales.AsNoTracking().AsQueryable();
        query = query.Where(pm => pm.IdPedido == orderId.Value);
        if (materialId.HasValue) query = query.Where(pm => pm.IdMaterial == materialId.Value);
        query = query.OrderBy(pm => pm.IdPedidomaterial);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToPedidoMaterialResponse).ToList();
        return new PagedResult<PedidoMaterialResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            await EnsurePedidoConsumibleAsync(dbContext, request.OrderId, cancellationToken);
            var material = await dbContext.Materiales
                .FirstOrDefaultAsync(m => m.IdMaterial == request.MaterialId, cancellationToken)
                ?? throw new NotFoundDomainException("El material especificado no existe.");

            await EnsureStockDisponibleAsync(dbContext, material, request.ActualQuantityUsed, cancellationToken);

            var item = new Pedidomateriale
            {
                IdPedido = request.OrderId,
                IdMaterial = request.MaterialId,
                Cantidadestimada = request.EstimatedQuantity,
                Cantidadusadareal = request.ActualQuantityUsed,
                // Si no se indica, el trigger toma el costo promedio vigente en la BD.
                Costounitariomomento = request.UnitCostAtAssignment ?? material.Costopromedio
            };

            dbContext.Pedidomateriales.Add(item);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(item).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPedidoMaterialResponse(item);
        });
    }

    public async Task<PedidoMaterialResponse> UpdatePedidoMaterialAsync(int id, UpdatePedidoMaterialRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var item = await dbContext.Pedidomateriales
                .FirstOrDefaultAsync(pm => pm.IdPedidomaterial == id, cancellationToken)
                ?? throw new NotFoundDomainException("El material del pedido no existe.");
            await EnsurePedidoConsumibleAsync(dbContext, item.IdPedido, cancellationToken);

            var material = await dbContext.Materiales
                .FirstOrDefaultAsync(m => m.IdMaterial == item.IdMaterial, cancellationToken)
                ?? throw new NotFoundDomainException("El material asignado no existe.");
            var deltaConsumo = request.ActualQuantityUsed - item.Cantidadusadareal;
            if (deltaConsumo > 0)
                await EnsureStockDisponibleAsync(dbContext, material, deltaConsumo, cancellationToken);

            item.Cantidadestimada = request.EstimatedQuantity;
            item.Cantidadusadareal = request.ActualQuantityUsed;
            item.Costounitariomomento = request.UnitCostAtAssignment ?? item.Costounitariomomento;

            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToPedidoMaterialResponse(item);
        });
    }

    public async Task DeletePedidoMaterialAsync(int id, CancellationToken cancellationToken)
    {
        await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var item = await dbContext.Pedidomateriales
                .FirstOrDefaultAsync(pm => pm.IdPedidomaterial == id, cancellationToken)
                ?? throw new NotFoundDomainException("El material del pedido no existe.");
            await EnsurePedidoConsumibleAsync(dbContext, item.IdPedido, cancellationToken);

            dbContext.Pedidomateriales.Remove(item);
            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        });
    }

    #endregion

    /// <summary>
    /// Resuelve porcentajes, riesgo y total: si no hay edición manual, aplica el motor de precios
    /// del taller sobre tipostrabajo + catálogo; de lo contrario exige nota de auditoría y total.
    /// </summary>
    private static (decimal Waste, decimal Margin, decimal Risk, decimal Labor, decimal Total) ResolveQuoteValues(
        bool manuallyEdited,
        string? manualNote,
        decimal? requestedWaste,
        decimal? requestedMargin,
        decimal? requestedRisk,
        decimal? requestedMaterial,
        decimal? requestedLabor,
        decimal? requestedTotal,
        Tipostrabajo workType,
        Catalogoproducto? product,
        decimal currentBaseMaterial = 0m)
    {
        var waste = requestedWaste ?? workType.Porcentajedesperdiciobase;
        var margin = requestedMargin ?? workType.Porcentajemargenbase;
        var risk = requestedRisk ?? (workType.Requierecostoriesgopordefecto ? workType.Costoriesgosugerido : 0m);
        var labor = requestedLabor ?? 0m;

        if (manuallyEdited && string.IsNullOrWhiteSpace(manualNote))
            throw new BusinessRuleException("Una cotización editada manualmente requiere una nota de ajuste.");

        if (manuallyEdited)
        {
            return (waste, margin, risk, labor,
                requestedTotal ?? throw new BusinessRuleException("Una cotización editada manualmente debe indicar el total cotizado."));
        }

        var material = requestedMaterial ?? product?.Preciobaseestimado ?? currentBaseMaterial;
        var breakdown = QuotePricing.Calculate(material + labor, waste, margin, risk);
        return (waste, margin, risk, labor, breakdown.TotalQuoted);
    }

    private static async Task EnsureStockDisponibleAsync(DB_MehiaDbContext dbContext, Materiale material, decimal cantidad, CancellationToken cancellationToken)
    {
        if (cantidad <= 0) return;

        // En PostgreSQL se bloquea la fila para evitar consumos concurrentes por encima del stock.
        Materiale? bloqueado = null;
        if (dbContext.Database.IsRelational())
        {
            bloqueado = await dbContext.Materiales
                .FromSqlRaw("SELECT *, xmin FROM public.materiales WHERE id_material = {0} FOR UPDATE", material.IdMaterial)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var disponible = bloqueado?.Stockactual ?? material.Stockactual;
        if (disponible < cantidad)
            throw new ConflictDomainException(
                $"Stock insuficiente para '{material.Nombre}': disponible {disponible}, requerido {cantidad}.");
    }

    private static async Task EnsurePedidoConsumibleAsync(DB_MehiaDbContext dbContext, int orderId, CancellationToken cancellationToken)
    {
        var pedido = await dbContext.Pedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdPedido == orderId, cancellationToken)
            ?? throw new NotFoundDomainException("El pedido especificado no existe.");

        var status = Enum.Parse<OrderStatus>(pedido.Estado);
        if (status is OrderStatus.Anulado or OrderStatus.Facturado)
            throw new ConflictDomainException($"No se pueden modificar materiales de un pedido en estado {status}.");
    }

    private static async Task<Catalogoproducto?> EnsureProductMatchesWorkTypeAsync(
        DB_MehiaDbContext dbContext, int? productId, int workTypeId, CancellationToken cancellationToken)
    {
        if (!productId.HasValue) return null;
        var product = await dbContext.Catalogoproductos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdProducto == productId.Value, cancellationToken)
            ?? throw new NotFoundDomainException("El producto del catálogo especificado no existe.");
        if (product.IdTipotrabajo != workTypeId)
            throw new BusinessRuleException("El producto del catálogo no pertenece al tipo de trabajo indicado.");
        return product;
    }

    private static async Task EnsureClienteExistsAsync(DB_MehiaDbContext dbContext, int clientId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Clientes.AnyAsync(c => c.IdCliente == clientId, cancellationToken))
            throw new NotFoundDomainException("El cliente especificado no existe.");
    }

    private static async Task EnsurePedidoExistsAsync(DB_MehiaDbContext dbContext, int orderId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Pedidos.AnyAsync(p => p.IdPedido == orderId, cancellationToken))
            throw new NotFoundDomainException("El pedido especificado no existe.");
    }

    private static async Task EnsureUsuarioActivoAsync(DB_MehiaDbContext dbContext, int userId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Usuarios.AnyAsync(u => u.IdUsuario == userId && u.Activo, cancellationToken))
            throw new NotFoundDomainException("El usuario especificado no existe o está inactivo.");
    }

    private static DateTimeOffset ToUtcOffset(DateTime dateTime) =>
        new(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));

    private static CotizacionResponse ToCotizacionResponse(Cotizacione c) =>
        new(
            c.IdCotizacion,
            c.IdCliente,
            c.IdTipotrabajo,
            c.IdProducto,
            Enum.Parse<QuoteOrigin>(c.Origen),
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
            Enum.Parse<QuoteStatus>(c.Estado));

    private static PedidoResponse ToPedidoResponse(Pedido p) =>
        new(
            p.IdPedido,
            p.IdCotizacion,
            p.IdCliente,
            p.IdTipotrabajo,
            Enum.Parse<OrderType>(p.Tipopedido),
            Enum.Parse<OrderStatus>(p.Estado),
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
