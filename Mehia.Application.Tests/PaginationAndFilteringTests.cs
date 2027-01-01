using Mehia.Application.Services;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Tests;

public sealed class PaginationAndFilteringTests
{
    [Fact]
    public void PagedRequest_NormalizesOutOfRangeValues()
    {
        var empty = new PagedRequest { Page = 0, PageSize = 0 };
        Assert.Equal(1, empty.NormalizedPage);
        Assert.Equal(20, empty.NormalizedPageSize);

        var capped = new PagedRequest { Page = 3, PageSize = 999 };
        Assert.Equal(3, capped.NormalizedPage);
        Assert.Equal(200, capped.NormalizedPageSize);

        var result = new PagedResult<int>([1, 2, 3], 2, 2, 5);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task CatalogService_GetProductsAsync_PaginatesAndIncludesWorkTypeName()
    {
        var factory = new TestDbContextFactory(nameof(CatalogService_GetProductsAsync_PaginatesAndIncludesWorkTypeName));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Tipostrabajos.Add(new Tipostrabajo
            {
                Nombre = "Cocina", Porcentajedesperdiciobase = 10, Porcentajemargenbase = 30,
                Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0
            });
            await db.SaveChangesAsync();
            for (var i = 1; i <= 5; i++)
            {
                db.Catalogoproductos.Add(new Catalogoproducto
                {
                    IdTipotrabajo = 1, Nombre = $"Producto {i:D2}", Preciobaseestimado = 100m,
                    Tiempoestimadodias = 5, Visibleenweb = true
                });
            }
            await db.SaveChangesAsync();
        }

        var service = new CatalogService(factory);
        var page2 = await service.GetProductsAsync(new PagedRequest { Page = 2, PageSize = 2 }, CancellationToken.None);

        Assert.Equal(5, page2.TotalCount);
        Assert.Equal(3, page2.TotalPages);
        Assert.Equal(2, page2.Items.Count);
        Assert.Equal("Producto 03", page2.Items[0].Name);
        Assert.Equal("Cocina", page2.Items[0].WorkTypeName);
    }

    [Fact]
    public async Task OrderService_ListEndpoints_ApplyFiltersAndPaging()
    {
        var factory = new TestDbContextFactory(nameof(OrderService_ListEndpoints_ApplyFiltersAndPaging));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Clientes.AddRange(
                new Cliente { Nombrecompleto = "Cliente A", Telefono = "809-000-0001" },
                new Cliente { Nombrecompleto = "Cliente B", Telefono = "809-000-0002" });
            db.Tipostrabajos.Add(new Tipostrabajo
            {
                Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30,
                Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0
            });
            await db.SaveChangesAsync();
            db.Cotizaciones.AddRange(
                new Cotizacione
                {
                    IdCliente = 1, IdTipotrabajo = 1, Origen = "Presencial",
                    Fechacotizacion = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc),
                    Descripcionsolicitud = "Cotizacion 1", Totalcotizado = 100m, Estado = "Pendiente"
                },
                new Cotizacione
                {
                    IdCliente = 2, IdTipotrabajo = 1, Origen = "Web",
                    Fechacotizacion = new DateTime(2026, 2, 10, 0, 0, 0, DateTimeKind.Utc),
                    Descripcionsolicitud = "Cotizacion 2", Totalcotizado = 200m, Estado = "Aprobada"
                },
                new Cotizacione
                {
                    IdCliente = 1, IdTipotrabajo = 1, Origen = "Web",
                    Fechacotizacion = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
                    Descripcionsolicitud = "Cotizacion 3", Totalcotizado = 300m, Estado = "Pendiente"
                });
            db.Pedidos.AddRange(
                new Pedido
                {
                    IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Cotizado",
                    Fechacreacion = new DateTime(2026, 1, 11, 0, 0, 0, DateTimeKind.Utc), Totalacordado = 100m
                },
                new Pedido
                {
                    IdCliente = 2, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Aprobado",
                    Fechacreacion = new DateTime(2026, 2, 11, 0, 0, 0, DateTimeKind.Utc), Totalacordado = 200m
                });
            await db.SaveChangesAsync();
        }

        var service = new OrderService(factory);
        var quotes = await service.GetCotizacionesAsync(
            new PagedRequest { Page = 1, PageSize = 1 },
            clientId: 1, status: QuoteStatus.Pendiente,
            desde: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            hasta: new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero),
            CancellationToken.None);
        Assert.Equal(1, quotes.TotalCount);
        Assert.Single(quotes.Items);
        Assert.Equal("Cotizacion 1", quotes.Items[0].RequestDescription);

        var orders = await service.GetPedidosAsync(
            new PagedRequest(), clientId: null, status: OrderStatus.Aprobado,
            desde: null, hasta: null, CancellationToken.None);
        Assert.Equal(1, orders.TotalCount);
        Assert.Equal(2, orders.Items[0].ClientId);
    }

    [Fact]
    public async Task FinanceService_ListEndpoints_ApplyFiltersAndPaging()
    {
        var factory = new TestDbContextFactory(nameof(FinanceService_ListEndpoints_ApplyFiltersAndPaging));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Roles.Add(new Role { Nombre = "Admin" });
            db.Usuarios.Add(new Usuario
            {
                IdRol = 1, Nombrecompleto = "Admin", Email = "a@b.com", Passwordhash = "x", Activo = true,
                Fechacreacion = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
            db.Clientes.Add(new Cliente { Nombrecompleto = "Cliente", Telefono = "809-000-0000" });
            db.Tipostrabajos.Add(new Tipostrabajo
            {
                Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30,
                Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0
            });
            await db.SaveChangesAsync();
            db.Pedidos.AddRange(
                new Pedido
                {
                    IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Entregado",
                    Fechacreacion = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), Totalacordado = 1000m
                },
                new Pedido
                {
                    IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Entregado",
                    Fechacreacion = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), Totalacordado = 2000m
                });
            await db.SaveChangesAsync();
            db.Facturas.AddRange(
                new Factura
                {
                    IdPedido = 1, Numerofactura = "F-1", Tipocomprobante = "Factura",
                    Fechaemision = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                    Subtotal = 1000m, Impuestos = 180m, Totalfacturado = 1180m,
                    Estadopago = "Pagada", Anulado = false
                },
                new Factura
                {
                    IdPedido = 2, Numerofactura = "F-2", Tipocomprobante = "Factura",
                    Fechaemision = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                    Subtotal = 2000m, Impuestos = 360m, Totalfacturado = 2360m,
                    Estadopago = "Pendiente", Anulado = false
                });
            await db.SaveChangesAsync();
            db.Pagos.AddRange(
                new Pago
                {
                    IdFactura = 1, IdUsuariorecibe = 1,
                    Fechapago = new DateTime(2026, 2, 5, 0, 0, 0, DateTimeKind.Utc),
                    Monto = 1180m, Metodopago = "Efectivo", Anulado = false
                },
                new Pago
                {
                    IdFactura = 2, IdUsuariorecibe = 1,
                    Fechapago = new DateTime(2026, 3, 5, 0, 0, 0, DateTimeKind.Utc),
                    Monto = 100m, Metodopago = "Transferencia", Anulado = false
                });
            await db.SaveChangesAsync();
        }

        var service = new FinanceService(factory);
        var facturas = await service.GetFacturasAsync(
            new PagedRequest { PageSize = 1 }, orderId: 2, status: PaymentStatus.Pendiente,
            desde: new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero), hasta: null, CancellationToken.None);
        Assert.Equal(1, facturas.TotalCount);
        Assert.Equal("F-2", facturas.Items[0].InvoiceNumber);

        var pagos = await service.GetPagosAsync(
            new PagedRequest(), invoiceId: 2, desde: null, hasta: null, CancellationToken.None);
        Assert.Equal(1, pagos.TotalCount);
        Assert.Equal(100m, pagos.Items[0].Amount);
    }

    [Fact]
    public async Task ChildLineLists_RequireParentScope()
    {
        var factory = new TestDbContextFactory(nameof(ChildLineLists_RequireParentScope));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Roles.Add(new Role { Nombre = "Admin" });
            db.Usuarios.Add(new Usuario
            {
                IdRol = 1, Nombrecompleto = "Admin", Email = "a@b.com", Passwordhash = "x", Activo = true,
                Fechacreacion = DateTime.UtcNow
            });
            db.Clientes.Add(new Cliente { Nombrecompleto = "Cliente", Telefono = "809-000-0000" });
            db.Proveedores.Add(new Proveedore { Nombreempresa = "Proveedor", Telefono = "809-000-0000", Activo = true });
            db.Tipostrabajos.Add(new Tipostrabajo
            {
                Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30,
                Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0
            });
            db.Materiales.Add(new Materiale
            {
                Nombre = "Roble", Tipo = "Madera", Unidadmedida = "Ft3",
                Stockactual = 10m, Costopromedio = 100m, Stockminimo = 1m
            });
            await db.SaveChangesAsync();
            db.Compramaterials.Add(new Compramaterial
            {
                IdProveedor = 1, IdUsuarioregistro = 1, Fechacompra = DateTime.UtcNow, Totalcompra = 100m
            });
            db.Pedidos.Add(new Pedido
            {
                IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Aprobado",
                Fechacreacion = DateTime.UtcNow, Totalacordado = 100m
            });
            db.Pedidos.Add(new Pedido
            {
                IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Aprobado",
                Fechacreacion = DateTime.UtcNow, Totalacordado = 200m
            });
            await db.SaveChangesAsync();
            db.Detallecompras.AddRange(
                new Detallecompra { IdCompra = 1, IdMaterial = 1, Cantidad = 1m, Costounitario = 100m, Subtotal = 100m },
                new Detallecompra { IdCompra = 1, IdMaterial = 1, Cantidad = 2m, Costounitario = 100m, Subtotal = 200m });
            db.Pedidoavances.AddRange(
                new Pedidoavance { IdPedido = 1, IdUsuario = 1, Fecharegistro = DateTime.UtcNow, Nota = "Avance 1" },
                new Pedidoavance { IdPedido = 2, IdUsuario = 1, Fecharegistro = DateTime.UtcNow, Nota = "Avance 2" });
            db.Pedidomateriales.AddRange(
                new Pedidomateriale { IdPedido = 1, IdMaterial = 1, Cantidadestimada = 1m, Cantidadusadareal = 1m, Costounitariomomento = 100m },
                new Pedidomateriale { IdPedido = 2, IdMaterial = 1, Cantidadestimada = 2m, Cantidadusadareal = 2m, Costounitariomomento = 100m });
            await db.SaveChangesAsync();
        }

        var inventory = new InventoryService(factory);
        var orders = new OrderService(factory);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            inventory.GetDetallesCompraAsync(new PagedRequest(), null, null, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            orders.GetPedidoAvancesAsync(new PagedRequest(), null, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            orders.GetPedidoMaterialesAsync(new PagedRequest(), null, null, CancellationToken.None));

        var detalles = await inventory.GetDetallesCompraAsync(new PagedRequest(), purchaseId: 1, materialId: 1, CancellationToken.None);
        Assert.Equal(2, detalles.TotalCount);
        var avances = await orders.GetPedidoAvancesAsync(new PagedRequest(), orderId: 1, CancellationToken.None);
        Assert.Equal(1, avances.TotalCount);
        Assert.Equal("Avance 1", avances.Items[0].Note);
        var materiales = await orders.GetPedidoMaterialesAsync(new PagedRequest(), orderId: 2, materialId: null, CancellationToken.None);
        Assert.Equal(1, materiales.TotalCount);
        Assert.Equal(2m, materiales.Items[0].ActualQuantityUsed);
    }
}
