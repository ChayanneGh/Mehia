using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mehia.Infrastructure.Data;

/// <summary>
/// Convierte cualquier DateTime a "UTC wall-clock" (Kind = Unspecified) antes de escribirlo
/// en columnas PostgreSQL "timestamp without time zone", y lo devuelve como Kind = Utc al leer.
///
/// Npgsql interpreta Kind = Utc como hora local de la sesión/servidor (America/La_Paz, UTC-4)
/// al enviarlo a una columna sin zona horaria; con Kind = Unspecified envía la hora literal.
/// Guardando siempre la hora UTC literal, SpecifyKind(..., Utc) al leer describe el instante real.
/// </summary>
internal static class UtcDateTimeNormalization
{
    public static DateTime ToStorage(DateTime value) =>
        DateTime.SpecifyKind(
            value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
            DateTimeKind.Unspecified);

    public static DateTime FromStorage(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => UtcDateTimeNormalization.ToStorage(value),
    value => UtcDateTimeNormalization.FromStorage(value));

public sealed class NullableUtcDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
    value => value.HasValue ? UtcDateTimeNormalization.ToStorage(value.Value) : null,
    value => value.HasValue ? UtcDateTimeNormalization.FromStorage(value.Value) : null);
