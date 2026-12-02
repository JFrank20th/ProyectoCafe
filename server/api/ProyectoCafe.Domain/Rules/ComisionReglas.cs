using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Domain.Rules;

/// <summary>
/// Fórmulas puras de la comisión de una venta. La base y el monto se congelan
/// al registrar la venta; las ventas históricas no se recalculan.
/// </summary>
public static class ComisionReglas
{
    /// <summary>
    /// Calcula la base y el monto de la comisión. Para
    /// <see cref="ModalidadComision.PorcentajeUtilidad"/> el costo de producción
    /// es obligatorio: si falta, la venta debe rechazarse antes de llegar aquí.
    /// </summary>
    public static (decimal Base, decimal Monto) Calcular(
        ModalidadComision modalidad,
        decimal valor,
        decimal totalVenta,
        int unidadesVendidas,
        decimal? costoProduccionAplicado)
    {
        var valorNormalizado = valor < 0m ? 0m : valor;
        var total = CosteoReglas.RedondearMoneda(totalVenta);

        var baseCalculo = modalidad switch
        {
            ModalidadComision.PorcentajeVenta => total,
            ModalidadComision.ValorFijoPorVenta => total,
            ModalidadComision.ValorFijoPorUnidad => Math.Max(0, unidadesVendidas),
            ModalidadComision.PorcentajeUtilidad => CosteoReglas.RedondearMoneda(
                total - (costoProduccionAplicado ?? 0m)),
            _ => throw new ArgumentOutOfRangeException(
                nameof(modalidad),
                modalidad,
                "La modalidad de comisión no es válida."),
        };

        var monto = modalidad switch
        {
            ModalidadComision.PorcentajeVenta =>
                CosteoReglas.RedondearMoneda(total * valorNormalizado / 100m),
            ModalidadComision.ValorFijoPorVenta =>
                CosteoReglas.RedondearMoneda(valorNormalizado),
            ModalidadComision.ValorFijoPorUnidad =>
                CosteoReglas.RedondearMoneda(
                    valorNormalizado * Math.Max(0, unidadesVendidas)),
            ModalidadComision.PorcentajeUtilidad =>
                CosteoReglas.RedondearMoneda(baseCalculo * valorNormalizado / 100m),
            _ => 0m,
        };

        // Una comisión nunca es negativa. Si la utilidad es negativa, el monto
        // queda en cero y la base conserva el resultado real para auditoría.
        return (baseCalculo, Math.Max(0m, monto));
    }
}
