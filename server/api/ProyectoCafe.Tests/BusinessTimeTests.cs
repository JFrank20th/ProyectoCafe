using ProyectoCafe.Application.Common;

namespace ProyectoCafe.Tests;

public sealed class BusinessTimeTests
{
    [Fact]
    public void ZonaNegocio_EsAmericaBogotaFijaUtcMenos5()
    {
        Assert.Equal("America/Bogota", BusinessTime.BusinessTimeZone.Id);
        Assert.Equal(TimeSpan.FromHours(-5), BusinessTime.BusinessTimeZone.BaseUtcOffset);
    }

    [Theory]
    [InlineData(2026, 11, 30, 4, 59, 59, 2026, 11, 29)]
    [InlineData(2026, 11, 30, 5, 0, 0, 2026, 11, 30)]
    [InlineData(2026, 11, 30, 23, 59, 59, 2026, 11, 30)]
    public void FechaHoyNegocio_UsaAmericaBogota(
        int utcYear,
        int utcMonth,
        int utcDay,
        int utcHour,
        int utcMinute,
        int utcSecond,
        int expectedYear,
        int expectedMonth,
        int expectedDay)
    {
        var utc = new DateTimeOffset(
            utcYear,
            utcMonth,
            utcDay,
            utcHour,
            utcMinute,
            utcSecond,
            TimeSpan.Zero);
        var provider = new FixedTimeProvider(utc);

        Assert.Equal(
            new DateOnly(expectedYear, expectedMonth, expectedDay),
            BusinessTime.GetToday(provider));
        Assert.Equal(
            new DateOnly(expectedYear, expectedMonth, expectedDay),
            BusinessTime.ToBusinessDate(utc.UtcDateTime));
    }

    [Fact]
    public void LimitesDiaNegocio_ConviertenInicioYFinExclusivoAUtc()
    {
        var fecha = new DateOnly(2026, 11, 30);

        var inicio = BusinessTime.ToUtcStartOfBusinessDay(fecha);
        var finExclusivo = BusinessTime.ToUtcEndOfBusinessDayExclusive(fecha);

        Assert.Equal(new DateTime(2026, 11, 30, 5, 0, 0, DateTimeKind.Utc), inicio);
        Assert.Equal(DateTimeKind.Utc, inicio.Kind);
        Assert.Equal(new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc), finExclusivo);
        Assert.Equal(DateTimeKind.Utc, finExclusivo.Kind);
        Assert.Equal(TimeSpan.FromHours(24), finExclusivo - inicio);
    }

    [Fact]
    public void LimiteFinExclusivo_FechaMaxima_NoDesborda()
    {
        Assert.Equal(
            DateTime.MaxValue,
            BusinessTime.ToUtcEndOfBusinessDayExclusive(DateOnly.MaxValue));
    }

    [Fact]
    public void NormalizeUtc_ValorSinTipo_SeAsumeUtc()
    {
        var sinTipo = new DateTime(2026, 11, 30, 10, 15, 0, DateTimeKind.Unspecified);

        var normalized = BusinessTime.NormalizeUtc(sinTipo);

        Assert.Equal(sinTipo, normalized);
        Assert.Equal(DateTimeKind.Utc, normalized.Kind);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
