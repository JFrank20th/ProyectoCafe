using ProyectoCafe.Domain.Entities;
using ProyectoCafe.Domain.Rules;

namespace ProyectoCafe.Tests;

public sealed class CosteoReglasTests
{
    [Theory]
    [InlineData(2_000_000, 500, 400, false, 4000)]
    [InlineData(2_000_000, 500, 400, true, 5000)]
    [InlineData(1_800_000, 300, 250, true, 7200)]
    public void CalcularCostoKgCompra_UsaPesoFinalSoloConSecadoCompleto(
        decimal totalPagar,
        decimal pesoInicial,
        decimal pesoFinal,
        bool secadoCompleto,
        decimal esperado)
    {
        var costoKg = CosteoReglas.CalcularCostoKgCompra(
            totalPagar,
            pesoInicial,
            pesoFinal,
            secadoCompleto);

        Assert.Equal(esperado, costoKg);
    }

    [Fact]
    public void CalcularCostoKgCompra_SecadoCompletoConPesoFinalCero_UsaPesoInicial()
    {
        var costoKg = CosteoReglas.CalcularCostoKgCompra(
            1_000_000m,
            250m,
            0m,
            secadoCompleto: true);

        Assert.Equal(4000m, costoKg);
    }

    [Fact]
    public void CalcularCostoKgCompra_PesoBaseNoPositivo_DevuelveCero()
    {
        Assert.Equal(
            0m,
            CosteoReglas.CalcularCostoKgCompra(100m, 0m, 0m, false));

        Assert.Equal(
            0m,
            CosteoReglas.CalcularCostoKgCompra(100m, -5m, 0m, true));
    }

    [Fact]
    public void CalcularMontoConcepto_AplicaFormulaPorCadaBase()
    {
        Assert.Equal(
            50_000m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.FijoPorLote,
                50_000m,
                0m,
                0m,
                0m));

        Assert.Equal(
            16_000m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorKgMateriaPrima,
                200m,
                80m,
                0m,
                0m));

        Assert.Equal(
            101_976m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorKgProducido,
                1_500m,
                67.984m,
                0m,
                0m));

        Assert.Equal(
            73_800m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorUnidadEmpacada,
                600m,
                123m,
                0m,
                0m));

        Assert.Equal(
            22_200m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorcentajeCostoMateriaPrima,
                5m,
                0m,
                444_000m,
                0m));

        Assert.Equal(
            57_000m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorcentajeVenta,
                4m,
                1_425_000m,
                0m,
                0m));

        Assert.Equal(
            0m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.Manual,
                0m,
                1_000m,
                0m,
                0m));
    }

    [Fact]
    public void CalcularMontoConcepto_AgregaDesperdicioSoloEnBasesPorCantidad()
    {
        Assert.Equal(
            74_907m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorUnidadEmpacada,
                600m,
                123m,
                0m,
                1.5m));

        Assert.Equal(
            15_000m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorKgMateriaPrima,
                100m,
                150m,
                0m,
                0m));

        Assert.Equal(
            500m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.FijoPorLote,
                500m,
                0m,
                0m,
                50m));

        Assert.Equal(
            22_200m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorcentajeCostoMateriaPrima,
                5m,
                0m,
                444_000m,
                50m));
    }

    [Fact]
    public void CalcularMontoConcepto_RedondeaMonedaAwayFromZero()
    {
        Assert.Equal(
            1.01m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorKgMateriaPrima,
                1.005m,
                1m,
                0m,
                0m));

        Assert.Equal(
            2.68m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorKgProducido,
                2.675m,
                1m,
                0m,
                0m));
    }

    [Fact]
    public void CalcularMontoConcepto_BasesNoPositivas_DevuelvenCero()
    {
        Assert.Equal(
            0m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorKgMateriaPrima,
                100m,
                0m,
                0m,
                0m));

        Assert.Equal(
            0m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorcentajeCostoMateriaPrima,
                5m,
                0m,
                0m,
                0m));

        Assert.Equal(
            0m,
            CosteoReglas.CalcularMontoConcepto(
                BaseCalculoConcepto.PorcentajeVenta,
                5m,
                0m,
                0m,
                0m));
    }

    [Fact]
    public void Redondeos_UsanPrecisionDeLaSeccion51()
    {
        Assert.Equal(333.334m, CosteoReglas.RedondearKg(333.3335m));
        Assert.Equal(5.0001m, CosteoReglas.RedondearTarifa(5.00005m));
        Assert.Equal(1.234568m, CosteoReglas.RedondearCostoUnitario(1.2345675m));
        Assert.Equal(2.35m, CosteoReglas.RedondearMoneda(2.345m));
    }
}
