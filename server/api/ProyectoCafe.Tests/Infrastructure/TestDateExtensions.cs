using ProyectoCafe.Application.Common;

namespace ProyectoCafe.Tests.Infrastructure;

internal static class TestDateExtensions
{
    public static DateOnly ToDateOnly(this DateTime value) =>
        DateOnly.FromDateTime(value);

    public static DateOnly? ToDateOnly(this DateTime? value) =>
        value.HasValue ? DateOnly.FromDateTime(value.Value) : null;

    public static DateOnly ToDateOnly(this DateOnly value) => value;

    public static DateOnly? ToDateOnly(this DateOnly? value) => value;

    public static DateTime ToUtcStartOfBusinessDay(this DateOnly value) =>
        BusinessTime.ToUtcStartOfBusinessDay(value);
}
