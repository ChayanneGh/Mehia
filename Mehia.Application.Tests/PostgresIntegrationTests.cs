using System.Data;
using Mehia.Application.Services;
using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Mehia.Application.Tests;

/// <summary>
/// Activa únicamente cuando MEHIA_TEST_PG_CONNECTION apunta a un PostgreSQL de pruebas.
/// Puede ejecutarse contra un contenedor Docker/Testcontainers o una instancia local:
///   $env:MEHIA_TEST_PG_CONNECTION="Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=..."
///   dotnet test
/// Cada ejecución crea y destruye una base de datos aislada; nunca toca DB_Mehia.
/// </summary>
internal sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MEHIA_TEST_PG_CONNECTION")))
            Skip = "Requiere MEHIA_TEST_PG_CONNECTION (PostgreSQL de pruebas / Testcontainers).";
    }
}

public sealed class NpgsqlDbContextFactory(string connectionString) : IDbContextFactory<DB_MehiaDbContext>
{
    public DB_MehiaDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<DB_MehiaDbContext>().UseNpgsql(connectionString).Options);

    public Task<DB_MehiaDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(CreateDbContext());
}

/// <summary>Crea una base de datos PostgreSQL temporal con el esquema y los triggers reales.</summary>
public sealed class PostgresTestDatabase : IAsyncLifetime
{
    private string _adminConnectionString = "";
    private string _databaseName = "";

    public string ConnectionString { get; private set; } = "";
    public NpgsqlDbContextFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        // Cuando no hay conexión configurada, los [PostgresFact] se omiten y el fixture no hace nada.
        var baseConnectionString = Environment.GetEnvironmentVariable("MEHIA_TEST_PG_CONNECTION");
        if (string.IsNullOrWhiteSpace(baseConnectionString))
            return;

        var builder = new NpgsqlConnectionStringBuilder(baseConnectionString) { Database = "postgres" };
        _adminConnectionString = builder.ConnectionString;
        _databaseName = "mehia_test_" + Guid.NewGuid().ToString("N");

        await using (var admin = new NpgsqlConnection(_adminConnectionString))
        {
            await admin.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE {_databaseName}", admin);
            await create.ExecuteNonQueryAsync();
        }

        builder.Database = _databaseName;
        ConnectionString = builder.ConnectionString;
        Factory = new NpgsqlDbContextFactory(ConnectionString);

        await using (var db = await Factory.CreateDbContextAsync())
            await db.Database.EnsureCreatedAsync();

        await ExecuteScriptAsync("UtcTimestampsMigration.sql");
        await ExecuteScriptAsync("BusinessRulesMigration.sql");
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(_adminConnectionString))
            return;

        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(_adminConnectionString);
        await admin.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {_databaseName} WITH (FORCE)", admin);
        await drop.ExecuteNonQueryAsync();
    }

    public async Task ResetAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "TRUNCATE TABLE public.detallecompra, public.pedidomateriales, public.pedidoavances, " +
            "public.pagos, public.facturas, public.cierresfiscales, public.cotizaciones, " +
            "public.pedidos, public.compramaterial, public.catalogoproductos, public.materiales, " +
            "public.clientes, public.proveedores, public.usuarios, public.roles, public.tipostrabajo " +
            "RESTART IDENTITY CASCADE", connection);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task ExecuteSqlAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, connection);
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task ExecuteScriptAsync(string scriptName)
    {
        var root = FindRepoRoot();
        var path = Path.Combine(root, "Mehia.Infrastructure", "Data", scriptName);
        await ExecuteSqlAsync(await File.ReadAllTextAsync(path));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Mehia.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("No se encontró Mehia.slnx.");
    }
}

public sealed class PostgresIntegrationTests(PostgresTestDatabase fixture) : IClassFixture<PostgresTestDatabase>
{
    private readonly PostgresTestDatabase _db = fixture;

    private async Task SeedBaseDataAsync()
    {
        await _db.ResetAsync();
        await _db.ExecuteSqlAsync("""
            INSERT INTO public.roles (nombre, descripcion) VALUES ('Administrador', 'Admin');
            INSERT INTO public.usuarios (id_rol, nombrecompleto, email, passwordhash, activo, fechacreacion)
            VALUES (1, 'Admin', 'admin@mehia.com', 'x', true, CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
            INSERT INTO public.clientes (nombrecompleto, telefono, fecharegistro)
            VALUES ('Cliente 1', '809-000-0000', CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
            INSERT INTO public.proveedores (nombreempresa, telefono, activo)
            VALUES ('Proveedor 1', '809-000-0001', true);
            INSERT INTO public.tipostrabajo (nombre, porcentajedesperdiciobase, porcentajemargenbase,
                nivelcomplejidad, requierecostoriesgopordefecto, costoriesgosugerido)
            VALUES ('Puerta', 8, 30, 3, false, 0);
            """);
    }

    [PostgresFact]
    public async Task TimestampColumns_AreWithoutTimeZone_AndUpdatesDoNotShiftDates()
    {
        await SeedBaseDataAsync();
        // Zona horaria con desplazamiento (-04:00) para detectar desplazamientos de fecha.
        await _db.ExecuteSqlAsync("SET TIME ZONE 'America/Santo_Domingo'; " +
            "INSERT INTO public.clientes (nombrecompleto, telefono, fecharegistro) " +
            "VALUES ('Cliente Zona', '809-000-0009', TIMESTAMP '2025-06-15 10:30:00');");

        await using (var connection = new NpgsqlConnection(_db.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT data_type FROM information_schema.columns WHERE table_name = 'clientes' AND column_name = 'fecharegistro'",
                connection);
            Assert.Equal("timestamp without time zone", await cmd.ExecuteScalarAsync());
        }

        var expected = new DateTimeOffset(2025, 6, 15, 10, 30, 0, TimeSpan.Zero);
        var service = new IdentityService(_db.Factory);
        var cliente = (await service.GetClientesAsync(new PagedRequest(), CancellationToken.None)).Items
            .Single(c => c.FullName == "Cliente Zona");
        Assert.Equal(expected, cliente.RegisteredAt);

        var updated = await service.UpdateClienteAsync(cliente.Id, new UpdateClienteRequest
        {
            FullName = "Cliente Zona Editado", Phone = "809-000-0009"
        }, CancellationToken.None);

        Assert.Equal(expected, updated.RegisteredAt);
        Assert.NotEqual(DateTimeOffset.MinValue, updated.RegisteredAt);
    }

    [PostgresFact]
    public async Task PostgresUniqueIndexes_TranslateToConflictDomainException()
    {
        await SeedBaseDataAsync();
        var identity = new IdentityService(_db.Factory);

        await Assert.ThrowsAsync<ConflictDomainException>(() => identity.CreateUsuarioAsync(
            new CreateUsuarioRequest
            {
                RoleId = 1, FullName = "Otro", Email = "ADMIN@MEHIA.COM",
                Password = "secret123", Active = true
            }, CancellationToken.None));

        // Verifica además la traducción del código SQLSTATE 23505 de PostgreSQL vía EF Core.
        await using var db = await _db.Factory.CreateDbContextAsync();
        db.Usuarios.Add(new Usuario
        {
            IdRol = 1, Nombrecompleto = "Directo", Email = "admin@mehia.com",
            Passwordhash = "x", Activo = true, Fechacreacion = DateTime.UtcNow
        });
        var dbEx = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.IsType<ConflictDomainException>(PostgresErrorTranslator.Translate(dbEx));
    }

    [PostgresFact]
    public async Task DeletingEntitiesWithDependencies_ReturnsConflict()
    {
        await SeedBaseDataAsync();
        var identity = new IdentityService(_db.Factory);
        await Assert.ThrowsAsync<ConflictDomainException>(() => identity.DeleteRoleAsync(1, CancellationToken.None));

        await _db.ExecuteSqlAsync(
            "INSERT INTO public.pedidos (id_cliente, id_tipotrabajo, tipopedido, estado, " +
            "porcentajedesperdicioaplicado, porcentajemargenaplicado, costoriesgo, fueeditadomanualmente, fechacreacion, totalacordado) " +
            "VALUES (1, 1, 'Fabricacion', 'Cotizado', 8, 30, 0, false, CURRENT_TIMESTAMP AT TIME ZONE 'UTC', 100);");
        await Assert.ThrowsAsync<ConflictDomainException>(() => identity.DeleteClienteAsync(1, CancellationToken.None));

        var pgEx = await Assert.ThrowsAsync<PostgresException>(() => _db.ExecuteSqlAsync(
            "DELETE FROM public.roles WHERE id_rol = 1"));
        Assert.IsType<ConflictDomainException>(
            PostgresErrorTranslator.Translate(new DbUpdateException("Fallo FK", pgEx)));
    }

    [PostgresFact]
    public async Task ConcurrentPayments_CannotExceedInvoiceBalance()
    {
        await SeedBaseDataAsync();
        await _db.ExecuteSqlAsync("""
            INSERT INTO public.pedidos (id_cliente, id_tipotrabajo, tipopedido, estado,
                porcentajedesperdicioaplicado, porcentajemargenaplicado, costoriesgo, fueeditadomanualmente, fechacreacion, totalacordado)
            VALUES (1, 1, 'Fabricacion', 'Entregado', 8, 30, 0, false, CURRENT_TIMESTAMP AT TIME ZONE 'UTC', 1000);
            INSERT INTO public.facturas (id_pedido, numerofactura, tipocomprobante, fechaemision,
                subtotal, impuestos, estadopago, anulado)
            VALUES (1, 'F-CONC', 'Factura', CURRENT_TIMESTAMP AT TIME ZONE 'UTC', 1000, 0, 'Pendiente', false);
            """);

        var service = new FinanceService(_db.Factory);
        var tasks = new[]
        {
            service.CreatePagoAsync(new CreatePagoRequest
            {
                InvoiceId = 1, ReceivedByUserId = 1, Amount = 600m, PaymentMethod = PaymentMethod.Efectivo
            }, CancellationToken.None),
            service.CreatePagoAsync(new CreatePagoRequest
            {
                InvoiceId = 1, ReceivedByUserId = 1, Amount = 600m, PaymentMethod = PaymentMethod.Transferencia
            }, CancellationToken.None)
        };

        var results = await Task.WhenAll(tasks.Select(async t =>
        {
            try { await t; return "ok"; }
            catch (ConflictDomainException) { return "conflict"; }
        }));

        Assert.Equal(1, results.Count(r => r == "ok"));
        Assert.Equal(1, results.Count(r => r == "conflict"));

        await using var db = await _db.Factory.CreateDbContextAsync();
        Assert.Equal(600m, await db.Pagos.Where(p => !p.Anulado).SumAsync(p => p.Monto));
    }

    [PostgresFact]
    public async Task ConcurrentStockConsumption_CannotMakeStockNegative()
    {
        await SeedBaseDataAsync();
        await _db.ExecuteSqlAsync("""
            INSERT INTO public.materiales (nombre, tipo, unidadmedida, stockactual, costopromedio, stockminimo, valortotal)
            VALUES ('Roble', 'Madera', 'Ft3', 10, 100, 1, 1000);
            INSERT INTO public.pedidos (id_cliente, id_tipotrabajo, tipopedido, estado,
                porcentajedesperdicioaplicado, porcentajemargenaplicado, costoriesgo, fueeditadomanualmente, fechacreacion, totalacordado)
            VALUES (1, 1, 'Fabricacion', 'Aprobado', 8, 30, 0, false, CURRENT_TIMESTAMP AT TIME ZONE 'UTC', 1000);
            """);

        var service = new OrderService(_db.Factory);
        var tasks = new[]
        {
            service.CreatePedidoMaterialAsync(new CreatePedidoMaterialRequest
            {
                OrderId = 1, MaterialId = 1, EstimatedQuantity = 8m, ActualQuantityUsed = 8m
            }, CancellationToken.None),
            service.CreatePedidoMaterialAsync(new CreatePedidoMaterialRequest
            {
                OrderId = 1, MaterialId = 1, EstimatedQuantity = 8m, ActualQuantityUsed = 8m
            }, CancellationToken.None)
        };

        var results = await Task.WhenAll(tasks.Select(async t =>
        {
            try { await t; return "ok"; }
            catch (DomainException) { return "rejected"; }
            catch (DbUpdateException) { return "rejected"; }
        }));

        Assert.Equal(1, results.Count(r => r == "ok"));
        Assert.Equal(1, results.Count(r => r == "rejected"));

        await using var db = await _db.Factory.CreateDbContextAsync();
        Assert.Equal(2m, (await db.Materiales.SingleAsync()).Stockactual);
    }
}
