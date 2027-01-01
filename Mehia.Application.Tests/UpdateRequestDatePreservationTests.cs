using System.Reflection;
using System.Text.Json;
using Mehia.Application.Services;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;

namespace Mehia.Application.Tests;

/// <summary>
/// Regresión del bug: los campos DateTimeOffset no anulables en DTOs de actualización
/// se inicializaban en 0001-01-01 al omitirlos en JSON y sobrescribían la fecha original.
/// </summary>
public sealed class UpdateRequestDatePreservationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    [Fact]
    public void AllUpdateRequestDateFields_AreNullable()
    {
        var updateDtos = typeof(UpdateClienteRequest).Assembly.GetTypes()
            .Where(t => t.Name.StartsWith("Update") && t.Name.EndsWith("Request"))
            .ToList();

        Assert.NotEmpty(updateDtos);
        foreach (var dto in updateDtos)
        {
            foreach (var prop in dto.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.PropertyType == typeof(DateTimeOffset) || prop.PropertyType == typeof(DateTime))
                    Assert.Fail($"{dto.Name}.{prop.Name} debe ser anulable para no sobrescribir la fecha con 0001-01-01.");
            }
        }
    }

    [Fact]
    public async Task UpdateCliente_WhenRegisteredAtOmitted_PreservesOriginalDate()
    {
        var factory = new TestDbContextFactory(nameof(UpdateCliente_WhenRegisteredAtOmitted_PreservesOriginalDate));
        var original = new DateTimeOffset(2025, 6, 15, 10, 30, 0, TimeSpan.Zero);
        var service = new IdentityService(factory);
        var cliente = await service.CreateClienteAsync(new CreateClienteRequest
        {
            FullName = "Juan", Phone = "809-555-0000", RegisteredAt = original
        }, CancellationToken.None);

        var request = JsonSerializer.Deserialize<UpdateClienteRequest>(
            """{"fullName":"Juan Actualizado","phone":"809-555-0001"}""", JsonOptions)!;
        Assert.Null(request.RegisteredAt);

        var updated = await service.UpdateClienteAsync(cliente.Id, request, CancellationToken.None);

        Assert.Equal(original, updated.RegisteredAt);
        Assert.Equal("Juan Actualizado", updated.FullName);
    }

    [Fact]
    public async Task UpdateCompra_WhenPurchasedAtOmitted_PreservesOriginalDate()
    {
        var factory = new TestDbContextFactory(nameof(UpdateCompra_WhenPurchasedAtOmitted_PreservesOriginalDate));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Roles.Add(new Role { Nombre = "Admin" });
            db.Usuarios.Add(new Usuario
            {
                IdRol = 1, Nombrecompleto = "Admin", Email = "a@b.com", Passwordhash = "x", Activo = true,
                Fechacreacion = DateTime.UtcNow
            });
            db.Proveedores.Add(new Proveedore { Nombreempresa = "Proveedor", Telefono = "809-000-0000", Activo = true });
            await db.SaveChangesAsync();
        }

        var original = new DateTimeOffset(2025, 7, 20, 14, 0, 0, TimeSpan.Zero);
        var service = new InventoryService(factory);
        var compra = await service.CreateCompraAsync(new CreateCompraMaterialRequest
        {
            SupplierId = 1, RegisteredByUserId = 1, PurchasedAt = original
        }, CancellationToken.None);

        var request = JsonSerializer.Deserialize<UpdateCompraMaterialRequest>(
            """{"supplierId":1,"registeredByUserId":1,"notes":"Revisada"}""", JsonOptions)!;
        var updated = await service.UpdateCompraAsync(compra.Id, request, CancellationToken.None);

        Assert.Equal(original, updated.PurchasedAt);
        Assert.Equal("Revisada", updated.Notes);
    }

    [Fact]
    public async Task UpdateFacturaAndPago_WhenDatesOmitted_PreserveOriginalDates()
    {
        var factory = new TestDbContextFactory(nameof(UpdateFacturaAndPago_WhenDatesOmitted_PreserveOriginalDates));
        var issuedAt = new DateTimeOffset(2025, 8, 1, 9, 0, 0, TimeSpan.Zero);
        var paidAt = new DateTimeOffset(2025, 8, 5, 11, 0, 0, TimeSpan.Zero);
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Roles.Add(new Role { Nombre = "Admin" });
            db.Usuarios.Add(new Usuario
            {
                IdRol = 1, Nombrecompleto = "Admin", Email = "a@b.com", Passwordhash = "x", Activo = true,
                Fechacreacion = DateTime.UtcNow
            });
            db.Clientes.Add(new Cliente { Nombrecompleto = "Cliente", Telefono = "809-000-0000" });
            db.Tipostrabajos.Add(new Tipostrabajo
            {
                Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30,
                Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0
            });
            await db.SaveChangesAsync();
            db.Pedidos.Add(new Pedido
            {
                IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Entregado",
                Fechacreacion = issuedAt.UtcDateTime, Totalacordado = 1000m
            });
            await db.SaveChangesAsync();
            db.Facturas.Add(new Factura
            {
                IdPedido = 1, Numerofactura = "F-1", Tipocomprobante = "Factura",
                Fechaemision = issuedAt.UtcDateTime, Subtotal = 1000m, Impuestos = 0m,
                Totalfacturado = 1000m, Estadopago = "Pendiente", Anulado = false
            });
            await db.SaveChangesAsync();
        }

        var service = new FinanceService(factory);
        var facturaReq = JsonSerializer.Deserialize<UpdateFacturaRequest>(
            """{"invoiceNumber":"F-1","receiptType":"Factura","subtotal":1000,"taxes":0}""", JsonOptions)!;
        var factura = await service.UpdateFacturaAsync(1, facturaReq, CancellationToken.None);
        Assert.Equal(issuedAt, factura.IssuedAt);

        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Pagos.Add(new Pago
            {
                IdFactura = 1, IdUsuariorecibe = 1, Fechapago = paidAt.UtcDateTime,
                Monto = 400m, Metodopago = "Efectivo", Anulado = false
            });
            await db.SaveChangesAsync();
        }

        var pagoReq = JsonSerializer.Deserialize<UpdatePagoRequest>(
            """{"receivedByUserId":1,"amount":500,"paymentMethod":"Efectivo"}""", JsonOptions)!;
        var pago = await service.UpdatePagoAsync(1, pagoReq, CancellationToken.None);
        Assert.Equal(paidAt, pago.PaidAt);
        Assert.Equal(500m, pago.Amount);
    }

    [Fact]
    public async Task UpdateCliente_WhenDateExplicitlyProvided_ChangesDate()
    {
        var factory = new TestDbContextFactory(nameof(UpdateCliente_WhenDateExplicitlyProvided_ChangesDate));
        var original = new DateTimeOffset(2025, 6, 15, 10, 30, 0, TimeSpan.Zero);
        var replacement = new DateTimeOffset(2024, 1, 2, 0, 0, 0, TimeSpan.Zero);
        var service = new IdentityService(factory);
        var cliente = await service.CreateClienteAsync(new CreateClienteRequest
        {
            FullName = "Juan", Phone = "809-555-0000", RegisteredAt = original
        }, CancellationToken.None);

        var updated = await service.UpdateClienteAsync(cliente.Id, new UpdateClienteRequest
        {
            FullName = "Juan", Phone = "809-555-0000", RegisteredAt = replacement
        }, CancellationToken.None);

        Assert.Equal(replacement, updated.RegisteredAt);
    }
}
