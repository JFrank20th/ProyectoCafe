using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Domain.Rules;

/// <summary>
/// Fórmulas compartidas para la liquidación de compras de café (materia prima).
/// Toda la aplicación debe usar estas reglas; no duplicar los cálculos.
/// </summary>
public static class CompraCafeReglas
{
    /// <summary>Peso fijo de una carga de café para el cálculo del valor base.</summary>
    public const decimal PesoCargaKg = 125m;

    /// <summary>
    /// Calcula el valor base de la compra:
    /// <c>pesoKg / 125 * precioCarga * porcentaje / 100 + pesoKg * valorAdicionalPorKg</c>,
    /// redondeado a 2 decimales.
    /// </summary>
    public static decimal CalcularValorBase(
        decimal pesoKg,
        decimal precioCarga,
        decimal porcentajePrecioCarga,
        decimal valorAdicionalPorKg) =>
        RedondearMoneda(
            pesoKg / PesoCargaKg * precioCarga * porcentajePrecioCarga / 100m
            + pesoKg * valorAdicionalPorKg);

    /// <summary>
    /// Calcula el monto de un incentivo sobre el valor base original (sin cascada),
    /// redondeado a 2 decimales.
    /// </summary>
    public static decimal CalcularMontoIncentivo(
        ModalidadIncentivoCompraCafe modalidad,
        decimal valor,
        decimal pesoKg,
        decimal valorBase) =>
        modalidad switch
        {
            ModalidadIncentivoCompraCafe.ValorFijoPorKg =>
                RedondearMoneda(valor * pesoKg),
            ModalidadIncentivoCompraCafe.PorcentajeSobreValorBase =>
                RedondearMoneda(valorBase * valor / 100m),
            _ => throw new ArgumentOutOfRangeException(
                nameof(modalidad),
                modalidad,
                "Modalidad de incentivo no soportada."),
        };

    /// <summary>
    /// Calcula la reducción de peso por secado: kilogramos con 3 decimales y
    /// porcentaje con 4 decimales sobre el peso inicial.
    /// </summary>
    public static (decimal ReduccionKg, decimal ReduccionPorcentaje) CalcularReduccion(
        decimal pesoInicialKg,
        decimal pesoFinalKg)
    {
        var diferenciaKg = pesoInicialKg - pesoFinalKg;
        var reduccionKg = RedondearPeso(diferenciaKg);
        var reduccionPorcentaje = pesoInicialKg > 0m
            ? RedondearPorcentaje(diferenciaKg / pesoInicialKg * 100m)
            : 0m;

        return (reduccionKg, reduccionPorcentaje);
    }

    /// <summary>Redondea un valor monetario a 2 decimales (AwayFromZero).</summary>
    public static decimal RedondearMoneda(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    /// <summary>Redondea un peso en kilogramos a 3 decimales (AwayFromZero).</summary>
    public static decimal RedondearPeso(decimal valor) =>
        Math.Round(valor, 3, MidpointRounding.AwayFromZero);

    /// <summary>Redondea un porcentaje a 4 decimales (AwayFromZero).</summary>
    public static decimal RedondearPorcentaje(decimal valor) =>
        Math.Round(valor, 4, MidpointRounding.AwayFromZero);
}
