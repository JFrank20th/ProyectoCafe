namespace ProyectoCafe.Application.Common;

/// <summary>
/// Abstracción central de tiempo del negocio. Los instantes se obtienen en UTC
/// desde <see cref="TimeProvider"/> y las fechas de negocio (día calendario) se
/// calculan en la zona fija America/Bogota (UTC-5, sin horario de verano).
/// </summary>
public static class BusinessTime
{
    public static readonly TimeZoneInfo BusinessTimeZone =
        TimeZoneInfo.CreateCustomTimeZone(
            "America/Bogota",
            TimeSpan.FromHours(-5),
            "America/Bogota",
            "America/Bogota");

    /// <summary>Instante actual en UTC.</summary>
    public static DateTime GetUtcNow(TimeProvider timeProvider) =>
        NormalizeUtc(timeProvider.GetUtcNow().UtcDateTime);

    /// <summary>Fecha de negocio actual (día calendario en America/Bogota).</summary>
    public static DateOnly GetToday(TimeProvider timeProvider) =>
        ToBusinessDate(GetUtcNow(timeProvider));

    /// <summary>Convierte un instante UTC a la fecha de negocio en America/Bogota.</summary>
    public static DateOnly ToBusinessDate(DateTime utcInstant) =>
        DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(NormalizeUtc(utcInstant), BusinessTimeZone));

    /// <summary>
    /// Convierte una fecha de negocio al inicio del día en UTC
    /// (00:00 en America/Bogota = 05:00 UTC del mismo día).
    /// </summary>
    public static DateTime ToUtcStartOfBusinessDay(DateOnly businessDate)
    {
        var localMidnight = DateTime.SpecifyKind(
            businessDate.ToDateTime(TimeOnly.MinValue),
            DateTimeKind.Unspecified);

        return NormalizeUtc(
            TimeZoneInfo.ConvertTimeToUtc(localMidnight, BusinessTimeZone));
    }

    /// <summary>
    /// Convierte una fecha de negocio al límite exclusivo del día en UTC
    /// (00:00 del día siguiente en Bogotá = 05:00 UTC del día siguiente).
    /// </summary>
    public static DateTime ToUtcEndOfBusinessDayExclusive(DateOnly businessDate) =>
        businessDate == DateOnly.MaxValue
            ? DateTime.MaxValue
            : ToUtcStartOfBusinessDay(businessDate.AddDays(1));

    /// <summary>
    /// Normaliza un valor DateTime a UTC: los locales se convierten y los
    /// valores sin tipo se asumen ya expresados en UTC.
    /// </summary>
    public static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
