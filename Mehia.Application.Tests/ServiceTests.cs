using Mehia.Application.Services;
using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;

namespace Mehia.Application.Tests;

public sealed class ServiceTests
{
    [Fact]
    public async Task IdentityService_RoleAndCliente_CrudWorks()
    {
        var factory = new TestDbContextFactory(nameof(IdentityService_RoleAndCliente_CrudWorks));
        var service = new IdentityService(factory);

        var role = await service.CreateRoleAsync(new CreateRoleRequest { Name = "Admin", Description = "Desc" }, CancellationToken.None);
        Assert.True(role.Id > 0);
        Assert.Equal("Admin", role.Name);

        var fetchedRole = await service.GetRoleByIdAsync(role.Id, CancellationToken.None);
        Assert.NotNull(fetchedRole);

        var updatedRole = await service.UpdateRoleAsync(role.Id, new UpdateRoleRequest { Name = "Admin2", Description = "Desc2" }, CancellationToken.None);
        Assert.Equal("Admin2", updatedRole.Name);

        var cliente = await service.CreateClienteAsync(new CreateClienteRequest { FullName = "Juan", Phone = "809-555-0000" }, CancellationToken.None);
        Assert.True(cliente.Id > 0);

        await service.DeleteClienteAsync(cliente.Id, CancellationToken.None);
        Assert.Null(await service.GetClienteByIdAsync(cliente.Id, CancellationToken.None));

        await service.DeleteRoleAsync(role.Id, CancellationToken.None);
        Assert.Null(await service.GetRoleByIdAsync(role.Id, CancellationToken.None));
    }

    [Fact]
    public async Task IdentityService_DeleteUsuario_IsSoftDelete()
    {
        var factory = new TestDbContextFactory(nameof(IdentityService_DeleteUsuario_IsSoftDelete));
        var service = new IdentityService(factory);
        var role = await service.CreateRoleAsync(new CreateRoleRequest { Name = "Admin" }, CancellationToken.None);
        var user = await service.CreateUsuarioAsync(new CreateUsuarioRequest
        {
            RoleId = role.Id,
            FullName = "Admin",
            Email = "admin@test.com",
            Password = "secret123",
            Active = true
        }, CancellationToken.None);

        await service.DeleteUsuarioAsync(user.Id, CancellationToken.None);

        var persisted = await service.GetUsuarioByIdAsync(user.Id, CancellationToken.None);
        Assert.NotNull(persisted);
        Assert.False(persisted!.Active);
    }

    [Fact]
    public async Task CatalogService_Product_CrudWorks()
    {
        var factory = new TestDbContextFactory(nameof(CatalogService_Product_CrudWorks));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Tipostrabajos.Add(new Tipostrabajo { Nombre = "Cocina", Porcentajedesperdiciobase = 10, Porcentajemargenbase = 30, Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0 });
            await db.SaveChangesAsync();
        }

        var service = new CatalogService(factory);
        var created = await service.CreateProductAsync(new CreateCatalogProductRequest
        {
            WorkTypeId = 1,
            Name = "Cocina Pro",
            EstimatedBasePrice = 1000m,
            EstimatedTimeDays = 10,
            VisibleOnWeb = true
        }, CancellationToken.None);

        Assert.Equal("Cocina Pro", created.Name);
        var updated = await service.UpdateProductAsync(created.Id, new UpdateCatalogProductRequest
        {
            WorkTypeId = 1,
            Name = "Cocina Pro 2",
            EstimatedBasePrice = 1200m,
            EstimatedTimeDays = 12,
            VisibleOnWeb = false
        }, CancellationToken.None);
        Assert.Equal("Cocina Pro 2", updated.Name);

        await service.DeleteProductAsync(created.Id, CancellationToken.None);
        Assert.Null(await service.GetProductByIdAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task CatalogService_PublicCatalog_ReturnsOnlyVisibleProducts()
    {
        var factory = new TestDbContextFactory(nameof(CatalogService_PublicCatalog_ReturnsOnlyVisibleProducts));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Tipostrabajos.Add(new Tipostrabajo { Nombre = "Cocina", Porcentajedesperdiciobase = 10, Porcentajemargenbase = 30, Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0 });
            await db.SaveChangesAsync();
        }

        var service = new CatalogService(factory);
        var visible = await service.CreateProductAsync(new CreateCatalogProductRequest
        {
            WorkTypeId = 1,
            Name = "Visible",
            EstimatedBasePrice = 1000m,
            EstimatedTimeDays = 10,
            VisibleOnWeb = true
        }, CancellationToken.None);

        var hidden = await service.CreateProductAsync(new CreateCatalogProductRequest
        {
            WorkTypeId = 1,
            Name = "Oculta",
            EstimatedBasePrice = 1000m,
            EstimatedTimeDays = 10,
            VisibleOnWeb = false
        }, CancellationToken.None);

        var publicProducts = (await service.GetPublicProductsAsync(new PagedRequest(), CancellationToken.None)).Items;
        Assert.Single(publicProducts);
        Assert.Equal(visible.Id, publicProducts[0].Id);
        Assert.NotNull(await service.GetPublicProductByIdAsync(visible.Id, CancellationToken.None));
        Assert.Null(await service.GetPublicProductByIdAsync(hidden.Id, CancellationToken.None));

        var internalProducts = (await service.GetProductsAsync(new PagedRequest(), CancellationToken.None)).Items;
        Assert.Equal(2, internalProducts.Count);
        Assert.NotNull(await service.GetProductByIdAsync(hidden.Id, CancellationToken.None));
    }

    [Fact]
    public async Task InventoryService_Material_CrudWorks()
    {
        var factory = new TestDbContextFactory(nameof(InventoryService_Material_CrudWorks));
        var service = new InventoryService(factory);

        var created = await service.CreateMaterialAsync(new CreateMaterialRequest
        {
            Name = "Roble",
            Type = MaterialType.Madera,
            UnitOfMeasure = "Ft3",
            CurrentStock = 50m,
            AverageCost = 400m,
            MinimumStock = 10m
        }, CancellationToken.None);

        Assert.Equal("Roble", created.Name);
        var updated = await service.UpdateMaterialAsync(created.Id, new UpdateMaterialRequest
        {
            Name = "Roble Americano",
            Type = MaterialType.Madera,
            UnitOfMeasure = "Ft3",
            MinimumStock = 10m
        }, CancellationToken.None);
        Assert.Equal("Roble Americano", updated.Name);

        await service.DeleteMaterialAsync(created.Id, CancellationToken.None);
        Assert.Null(await service.GetMaterialByIdAsync(created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task OrderService_Pedido_CrudWorks()
    {
        var factory = new TestDbContextFactory(nameof(OrderService_Pedido_CrudWorks));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Clientes.Add(new Cliente { Nombrecompleto = "Cliente 1", Telefono = "809-000-0000", Fecharegistro = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified) });
            db.Tipostrabajos.Add(new Tipostrabajo { Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30, Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0 });
            await db.SaveChangesAsync();
        }

        var service = new OrderService(factory);
        var created = await service.CreatePedidoAsync(new CreatePedidoRequest
        {
            ClientId = 1,
            WorkTypeId = 1,
            OrderType = OrderType.Fabricacion,
            Status = OrderStatus.Cotizado,
            AgreedTotal = 5000m
        }, CancellationToken.None);

        Assert.Equal(OrderStatus.Cotizado, created.Status);
        var updated = await service.UpdatePedidoAsync(created.Id, new UpdatePedidoRequest
        {
            OrderType = OrderType.Fabricacion,
            Status = OrderStatus.Aprobado,
            AgreedTotal = 5500m
        }, CancellationToken.None);
        Assert.Equal(OrderStatus.Aprobado, updated.Status);

        var annulled = await service.AnularPedidoAsync(created.Id, new AnnulRequest { Reason = "Cliente canceló" }, CancellationToken.None);
        Assert.Equal(OrderStatus.Anulado, annulled.Status);
    }

    [Fact]
    public async Task FinanceService_CreatePago_RejectsOverpayment()
    {
        var factory = new TestDbContextFactory(nameof(FinanceService_CreatePago_RejectsOverpayment));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Roles.Add(new Role { Nombre = "Admin" });
            db.Usuarios.Add(new Usuario { IdRol = 1, Nombrecompleto = "Admin", Email = "a@b.com", Passwordhash = "x", Activo = true, Fechacreacion = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified) });
            db.Clientes.Add(new Cliente { Nombrecompleto = "Cliente 1", Telefono = "809-000-0000", Fecharegistro = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified) });
            db.Tipostrabajos.Add(new Tipostrabajo { Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30, Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0 });
            db.Pedidos.Add(new Pedido { IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Entregado", Porcentajedesperdicioaplicado = 0, Porcentajemargenaplicado = 0, Costoriesgo = 0, Fueeditadomanualmente = false, Fechacreacion = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified), Totalacordado = 1000m });
            db.Facturas.Add(new Factura { IdPedido = 1, Numerofactura = "F-1", Tipocomprobante = "Factura", Fechaemision = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified), Subtotal = 1000m, Impuestos = 0m, Totalfacturado = 1000m, Estadopago = "Pendiente", Anulado = false });
            await db.SaveChangesAsync();
        }

        var service = new FinanceService(factory);
        await Assert.ThrowsAsync<ConflictDomainException>(() => service.CreatePagoAsync(new CreatePagoRequest
        {
            InvoiceId = 1,
            ReceivedByUserId = 1,
            Amount = 1200m,
            PaymentMethod = PaymentMethod.Efectivo
        }, CancellationToken.None));
    }

    [Fact]
    public async Task FinanceService_CierreFiscal_CalculatesTotalsFromData()
    {
        var factory = new TestDbContextFactory(nameof(FinanceService_CierreFiscal_CalculatesTotalsFromData));
        await using (var db = await factory.CreateDbContextAsync())
        {
            var periodStart = DateTime.SpecifyKind(new DateTime(2026, 12, 1), DateTimeKind.Unspecified);
            db.Roles.Add(new Role { Nombre = "Admin" });
            db.Usuarios.Add(new Usuario { IdRol = 1, Nombrecompleto = "Admin", Email = "a@b.com", Passwordhash = "x", Activo = true, Fechacreacion = periodStart });
            db.Clientes.Add(new Cliente { Nombrecompleto = "Cliente 1", Telefono = "809-000-0000", Fecharegistro = periodStart });
            db.Tipostrabajos.Add(new Tipostrabajo { Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30, Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0 });
            db.Pedidos.Add(new Pedido { IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Entregado", Porcentajedesperdicioaplicado = 0, Porcentajemargenaplicado = 0, Costoriesgo = 0, Fueeditadomanualmente = false, Fechacreacion = periodStart, Totalacordado = 1000m });
            db.Facturas.Add(new Factura { IdPedido = 1, Numerofactura = "F-1", Tipocomprobante = "Factura", Fechaemision = periodStart.AddDays(2), Subtotal = 1000m, Impuestos = 180m, Totalfacturado = 1180m, Estadopago = "Pendiente", Anulado = false });
            db.Pagos.Add(new Pago { IdFactura = 1, IdUsuariorecibe = 1, Fechapago = periodStart.AddDays(3), Monto = 500m, Metodopago = "Efectivo", Anulado = false });
            db.Pagos.Add(new Pago { IdFactura = 1, IdUsuariorecibe = 1, Fechapago = periodStart.AddDays(4), Monto = 680m, Metodopago = "Transferencia", Anulado = false });
            await db.SaveChangesAsync();
        }

        var service = new FinanceService(factory);
        var created = await service.CreateCierreFiscalAsync(new CreateCierreFiscalRequest
        {
            ClosedByUserId = 1,
            PeriodStartsAt = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
            PeriodEndsAt = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero)
        }, CancellationToken.None);

        Assert.Equal(1180m, created.InvoicedTotal);
        Assert.Equal(180m, created.ItbisTotal);
        Assert.Equal(500m, created.CashCollected);
        Assert.Equal(680m, created.TransferAndCardCollected);
        Assert.Equal(1, created.InvoiceCount);

        var annulled = await service.AnularCierreFiscalAsync(created.Id, new AnnulRequest { Reason = "Corrección" }, CancellationToken.None);
        Assert.True(annulled.Annulled);
    }

    [Fact]
    public async Task Services_ThrowNotFoundDomainException_WhenEntityDoesNotExist()
    {
        var factory = new TestDbContextFactory(nameof(Services_ThrowNotFoundDomainException_WhenEntityDoesNotExist));
        var identity = new IdentityService(factory);
        await Assert.ThrowsAsync<NotFoundDomainException>(() => identity.DeleteRoleAsync(999, CancellationToken.None));
    }
}
