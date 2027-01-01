using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Mehia.Application.Services;

/// <summary>Traduce las excepciones de reglas de negocio de PostgreSQL a excepciones de dominio.</summary>
internal static class PostgresErrorTranslator
{
    /// <summary>Inicia una transacción con Repeatable Read en BD relacional (no-op en InMemory de tests).</summary>
    public static async Task<IDbContextTransaction> BeginBusinessTransactionAsync(
        DB_MehiaDbContext dbContext, CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsRelational())
        {
            return await dbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        }

        return await dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public static Exception Translate(DbUpdateException exception)
    {
        if (exception.InnerException is not PostgresException pg)
            return exception;

        // Formato de los triggers: 'MEHIA_CODIGO|Mensaje legible'
        if (pg.Message is not null && pg.Message.StartsWith("MEHIA_", StringComparison.Ordinal))
        {
            var separator = pg.Message.IndexOf('|');
            var code = separator > 0 ? pg.Message[..separator] : pg.Message;
            var detail = separator > 0 ? pg.Message[(separator + 1)..] : "Regla de negocio incumplida.";

            return code is
                "MEHIA_STOCK_INSUFICIENTE" or
                "MEHIA_PAGO_EXCEDE" or
                "MEHIA_CIERRE_SOLAPADO" or
                "MEHIA_PERIODO_CERRADO" or
                "MEHIA_ESTADO_PEDIDO" or
                "MEHIA_FACTURA_CON_PAGOS" or
                "MEHIA_FACTURA_INMUTABLE" or
                "MEHIA_PAGO_INMUTABLE" or
                "MEHIA_CIERRE_INMUTABLE"
                    ? new ConflictDomainException(detail)
                    : new BusinessRuleException(detail);
        }

        return pg.SqlState switch
        {
            "23505" => new ConflictDomainException("Ya existe un registro único con esos datos."),
            "23514" => new BusinessRuleException("El registro incumple una restricción de integridad de la BD."),
            "23503" => new ConflictDomainException("El registro está referenciado por otros datos y no se puede modificar."),
            "40001" or "40P01" => new ConflictDomainException(
                "La operación entró en conflicto con otra transacción concurrente; inténtelo de nuevo."),
            _ => exception
        };
    }

    private const int MaxConcurrencyAttempts = 3;

    /// <summary>
    /// Ejecuta una acción capturando errores de Postgres y lanzando DomainException apropiada.
    /// Reintenta transacciones abortadas por serialización (40001) o bloqueo mutuo (40P01),
    /// ya que cada acción crea su propio DbContext y su propia transacción.
    /// </summary>
    public static async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await action();
            }
            catch (Exception ex) when (IsRetryable(ex) && attempt < MaxConcurrencyAttempts)
            {
                // Se reejecuta la operación completa con una transacción nueva.
            }
            catch (DbUpdateException ex)
            {
                throw Translate(ex);
            }
            catch (PostgresException ex)
            {
                throw Translate(new DbUpdateException("Error de PostgreSQL", ex));
            }
        }
    }

    public static async Task ExecuteAsync(Func<Task> action)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await action();
                return;
            }
            catch (Exception ex) when (IsRetryable(ex) && attempt < MaxConcurrencyAttempts)
            {
                // Se reejecuta la operación completa con una transacción nueva.
            }
            catch (DbUpdateException ex)
            {
                throw Translate(ex);
            }
            catch (PostgresException ex)
            {
                throw Translate(new DbUpdateException("Error de PostgreSQL", ex));
            }
        }
    }

    private static bool IsRetryable(Exception exception)
    {
        var pg = exception as PostgresException ?? exception.InnerException as PostgresException;
        return pg?.SqlState is "40001" or "40P01";
    }
}
