using ProyectoCafe.Application.Services;

namespace ProyectoCafe.Tests;

public sealed class DashboardPeriodoTests
{
    [Theory]
    [InlineData("7d", "2026-11-24", "2026-11-30", "2026-11-17", "2026-11-23")]
    [InlineData("30d", "2026-11-01", "2026-11-30", "2026-10-02", "2026-10-31")]
    [InlineData("90d", "2026-09-02", "2026-11-30", "2026-06-04", "2026-09-01")]
    [InlineData("mes", "2026-11-01", "2026-11-30", "2026-10-02", "2026-10-31")]
    public void TryResolver_CalculaRangoYComparativo(
        string codigo,
        string desde,
        string hasta,
        string comparativoDesde,
        string comparativoHasta)
    {
        var hoy = new DateOnly(2026, 11, 30);

        var result = DashboardPeriodos.TryResolver(codigo, hoy, out var periodo);

        Assert.True(result);
        Assert.NotNull(periodo);
        Assert.Equal(codigo, periodo!.Codigo);
        Assert.Equal(DateOnly.Parse(desde), periodo.Desde);
        Assert.Equal(DateOnly.Parse(hasta), periodo.Hasta);
        Assert.Equal(DateOnly.Parse(comparativoDesde), periodo.ComparativoDesde);
        Assert.Equal(DateOnly.Parse(comparativoHasta), periodo.ComparativoHasta);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("30D")]
    public void TryResolver_SinCodigoUsaPeriodoPredeterminado(string? codigo)
    {
        var hoy = new DateOnly(2026, 11, 30);

        var result = DashboardPeriodos.TryResolver(codigo, hoy, out var periodo);

        Assert.True(result);
        Assert.Equal(DashboardPeriodos.Predeterminado, periodo!.Codigo);
        Assert.Equal(new DateOnly(2026, 11, 1), periodo.Desde);
        Assert.Equal(hoy, periodo.Hasta);
    }

    [Theory]
    [InlineData("1d")]
    [InlineData("semana")]
    [InlineData("31d")]
    [InlineData("2026-11-01")]
    public void TryResolver_CodigoInvalido_DevuelveFalse(string codigo)
    {
        var result = DashboardPeriodos.TryResolver(
            codigo,
            new DateOnly(2026, 11, 30),
            out var periodo);

        Assert.False(result);
        Assert.Null(periodo);
    }

    [Fact]
    public void TryResolver_MesCambiaDeAnio_CalculaComparativoAnterior()
    {
        var hoy = new DateOnly(2026, 1, 5);

        var result = DashboardPeriodos.TryResolver("mes", hoy, out var periodo);

        Assert.True(result);
        Assert.Equal(new DateOnly(2026, 1, 1), periodo!.Desde);
        Assert.Equal(hoy, periodo.Hasta);
        Assert.Equal(new DateOnly(2025, 12, 27), periodo.ComparativoDesde);
        Assert.Equal(new DateOnly(2025, 12, 31), periodo.ComparativoHasta);
    }

    [Fact]
    public void TryResolver_MesEnPrimerDiaDeMarzoBisiesto_UsaFebrero29()
    {
        var hoy = new DateOnly(2028, 3, 1);

        var result = DashboardPeriodos.TryResolver("mes", hoy, out var periodo);

        Assert.True(result);
        Assert.Equal(new DateOnly(2028, 3, 1), periodo!.Desde);
        Assert.Equal(hoy, periodo.Hasta);
        Assert.Equal(new DateOnly(2028, 2, 29), periodo.ComparativoDesde);
        Assert.Equal(new DateOnly(2028, 2, 29), periodo.ComparativoHasta);
    }

    [Theory]
    [InlineData("7d")]
    [InlineData("30d")]
    [InlineData("90d")]
    [InlineData("mes")]
    public void TryResolver_ComparativoTieneLosMismosDiasEInmediatamenteAntes(
        string codigo)
    {
        var hoy = new DateOnly(2026, 11, 30);

        var result = DashboardPeriodos.TryResolver(codigo, hoy, out var periodo);

        Assert.True(result);
        var diasActuales = periodo!.Hasta.DayNumber - periodo.Desde.DayNumber + 1;
        var diasComparativo =
            periodo.ComparativoHasta.DayNumber - periodo.ComparativoDesde.DayNumber + 1;

        Assert.Equal(diasActuales, diasComparativo);
        Assert.Equal(periodo.Desde.AddDays(-1), periodo.ComparativoHasta);
    }

    [Fact]
    public void TryResolver_LimitesInclusivos_IncluyenHoyYElPrimerDia()
    {
        var hoy = new DateOnly(2026, 11, 30);

        var result = DashboardPeriodos.TryResolver("7d", hoy, out var periodo);

        Assert.True(result);
        Assert.Equal(new DateOnly(2026, 11, 24), periodo!.Desde);
        Assert.Equal(hoy, periodo.Hasta);
        Assert.Equal(7, periodo.Hasta.DayNumber - periodo.Desde.DayNumber + 1);
    }
}
