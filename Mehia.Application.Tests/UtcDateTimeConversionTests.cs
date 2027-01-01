using Mehia.Application.Services;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Tests;

public sealed class UtcDateTimeConversionTests
{
    [Fact]
    public void AllDateTimeProperties_UseUtcWallClockConverter()
    {
        using var db = new TestDbContextFactory(nameof(AllDateTimeProperties_UseUtcWallClockConverter)).CreateDbContext();
        var dateProperties = db.Model.GetEntityTypes()
            .SelectMany(e => e.GetProperties())
            .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?))
            .ToList();

        Assert.NotEmpty(dateProperties);
        var utcInstant = new DateTime(2026, 12, 27, 16, 25, 0, DateTimeKind.Utc);
        foreach (var property in dateProperties)
        {
            Assert.Equal("timestamp without time zone", property.FindAnnotation("Relational:ColumnType")?.Value);
            var converter = property.GetValueConverter();
            Assert.NotNull(converter);
            var stored = (DateTime?)converter.ConvertToProvider(utcInstant);
            Assert.NotNull(stored);
            Assert.Equal(DateTimeKind.Unspecified, stored.Value.Kind);
            Assert.Equal(utcInstant.Ticks, stored.Value.Ticks);

            if (property.ClrType == typeof(DateTime))
                Assert.IsType<UtcDateTimeConverter>(converter);
            else
                Assert.IsType<NullableUtcDateTimeConverter>(converter);
        }
    }

    [Fact]
    public void UtcDateTimeConverter_WritesUtcWallClockAsUnspecified_AndReadsAsUtc()
    {
        var converter = new UtcDateTimeConverter();
        var toProvider = converter.ConvertToProviderExpression.Compile();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();
        var utcInstant = new DateTime(2026, 12, 27, 16, 25, 0, DateTimeKind.Utc);

        var stored = toProvider(utcInstant);
        Assert.Equal(DateTimeKind.Unspecified, stored.Kind);
        Assert.Equal(utcInstant.Ticks, stored.Ticks);

        var loaded = fromProvider(stored);
        Assert.Equal(DateTimeKind.Utc, loaded.Kind);
        Assert.Equal(utcInstant, loaded);
    }

    [Fact]
    public void UtcDateTimeConverter_TreatsUnspecifiedAsUtc_AndConvertsLocalToUtc()
    {
        var converter = new UtcDateTimeConverter();
        var toProvider = converter.ConvertToProviderExpression.Compile();
        var wallClock = new DateTime(2026, 12, 27, 16, 25, 0);

        var fromUnspecified = toProvider(DateTime.SpecifyKind(wallClock, DateTimeKind.Unspecified));
        Assert.Equal(DateTimeKind.Unspecified, fromUnspecified.Kind);
        Assert.Equal(wallClock.Ticks, fromUnspecified.Ticks);

        var local = DateTime.SpecifyKind(wallClock, DateTimeKind.Local);
        var fromLocal = toProvider(local);
        Assert.Equal(DateTimeKind.Unspecified, fromLocal.Kind);
        Assert.Equal(local.ToUniversalTime().Ticks, fromLocal.Ticks);
    }

    [Fact]
    public void NullableUtcDateTimeConverter_HandlesNullAndValues()
    {
        var converter = new NullableUtcDateTimeConverter();
        var toProvider = converter.ConvertToProviderExpression.Compile();
        var fromProvider = converter.ConvertFromProviderExpression.Compile();
        var utcInstant = new DateTime(2026, 12, 27, 16, 25, 0, DateTimeKind.Utc);

        Assert.Null(toProvider(null));
        Assert.Null(fromProvider(null));

        var stored = toProvider(utcInstant);
        Assert.NotNull(stored);
        Assert.Equal(DateTimeKind.Unspecified, stored.Value.Kind);
        Assert.Equal(utcInstant.Ticks, stored.Value.Ticks);

        var loaded = fromProvider(stored);
        Assert.NotNull(loaded);
        Assert.Equal(DateTimeKind.Utc, loaded.Value.Kind);
        Assert.Equal(utcInstant, loaded.Value);
    }

    [Fact]
    public async Task OrderService_CreateAndUpdatePedido_PreserveUtcInstants()
    {
        var factory = new TestDbContextFactory(nameof(OrderService_CreateAndUpdatePedido_PreserveUtcInstants));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Clientes.Add(new Cliente { Nombrecompleto = "Cliente 1", Telefono = "809-000-0000" });
            db.Tipostrabajos.Add(new Tipostrabajo { Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30, Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0 });
            await db.SaveChangesAsync();
        }

        var service = new OrderService(factory);
        var createdAt = new DateTimeOffset(2026, 12, 27, 12, 25, 0, TimeSpan.FromHours(-4)); // 16:25 UTC
        var estimatedAt = new DateTimeOffset(2027, 1, 5, 9, 0, 0, TimeSpan.FromHours(-4));   // 13:00 UTC

        var created = await service.CreatePedidoAsync(new CreatePedidoRequest
        {
            ClientId = 1,
            WorkTypeId = 1,
            OrderType = OrderType.Fabricacion,
            Status = OrderStatus.Cotizado,
            CreatedAt = createdAt,
            EstimatedDeliveryAt = estimatedAt,
            AgreedTotal = 5000m
        }, CancellationToken.None);

        Assert.Equal(createdAt.ToUniversalTime(), created.CreatedAt);
        Assert.Equal(estimatedAt.ToUniversalTime(), created.EstimatedDeliveryAt);
        Assert.Null(created.DeliveredAt);

        var reloaded = await service.GetPedidoByIdAsync(created.Id, CancellationToken.None);
        Assert.NotNull(reloaded);
        Assert.Equal(createdAt.ToUniversalTime(), reloaded!.CreatedAt);
        Assert.Equal(estimatedAt.ToUniversalTime(), reloaded.EstimatedDeliveryAt);
    }
}
