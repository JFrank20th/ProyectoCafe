using ProyectoCafe.Domain.Entities;

namespace ProyectoCafe.Domain.Rules;

/// <summary>Identifica el SKU de costeo: presentación y tipo de café.</summary>
public readonly record struct SkuCosteo(int PresentacionCafeId, int TipoCafeId);

/// <summary>Base de reparto de un SKU para una distribución de costo.</summary>
public sealed record BaseDistribucionCosto(SkuCosteo Sku, decimal Base);

/// <summary>Monto de costo asignado a un SKU.</summary>
public sealed record AsignacionCostoSku(SkuCosteo Sku, decimal Monto);

/// <summary>
/// Resultado puro de una distribución. Cuando <see cref="EsExitoso"/> es falso
/// no se debe usar ninguna asignación: la operación no dividió por cero.
/// </summary>
public sealed class ResultadoDistribucionCosto
{
    private ResultadoDistribucionCosto(
        bool esExitoso,
        IReadOnlyList<AsignacionCostoSku> asignaciones,
        string? mensajeError)
    {
        EsExitoso = esExitoso;
        Asignaciones = asignaciones;
        MensajeError = mensajeError;
    }

    public bool EsExitoso { get; }

    public IReadOnlyList<AsignacionCostoSku> Asignaciones { get; }

    public string? MensajeError { get; }

    public static ResultadoDistribucionCosto Exito(
        IReadOnlyList<AsignacionCostoSku> asignaciones) =>
        new(true, asignaciones, null);

    public static ResultadoDistribucionCosto Error(string mensaje) =>
        new(false, Array.Empty<AsignacionCostoSku>(), mensaje);
}

/// <summary>
/// Reglas de precisión compartidas por el módulo de costos. Toda la aplicación
/// debe redondear con estos métodos; no duplicar los cálculos en Application.
/// </summary>
public static class CosteoReglas
{
    /// <summary>Redondea un valor monetario a 2 decimales (AwayFromZero).</summary>
    public static decimal RedondearMoneda(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    /// <summary>Redondea un peso en kilogramos a 3 decimales (AwayFromZero).</summary>
    public static decimal RedondearKg(decimal valor) =>
        Math.Round(valor, 3, MidpointRounding.AwayFromZero);

    /// <summary>Alias de <see cref="RedondearKg"/> para pesos expresados en kg.</summary>
    public static decimal RedondearPeso(decimal valor) => RedondearKg(valor);

    /// <summary>Redondea un porcentaje o tarifa a 4 decimales (AwayFromZero).</summary>
    public static decimal RedondearPorcentaje(decimal valor) =>
        Math.Round(valor, 4, MidpointRounding.AwayFromZero);

    /// <summary>Alias explícito para tarifas: 4 decimales (AwayFromZero).</summary>
    public static decimal RedondearTarifa(decimal valor) => RedondearPorcentaje(valor);

    /// <summary>Redondea un costo unitario a 6 decimales (AwayFromZero).</summary>
    public static decimal RedondearCostoUnitario(decimal valor) =>
        Math.Round(valor, 6, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Peso base para repartir el costo de una compra: usa el peso final cuando
    /// el secado está completo y es mayor que cero; en cualquier otro caso usa
    /// el peso inicial.
    /// </summary>
    public static decimal CalcularPesoBaseCompra(
        decimal pesoInicialKg,
        decimal pesoFinalKg,
        bool secadoCompleto) =>
        secadoCompleto && pesoFinalKg > 0m ? pesoFinalKg : pesoInicialKg;

    /// <summary>
    /// Costo por kilogramo de una compra consumida por un lote. Devuelve 0
    /// cuando el peso base no es positivo, evitando divisiones por cero.
    /// </summary>
    public static decimal CalcularCostoKgCompra(
        decimal totalPagar,
        decimal pesoInicialKg,
        decimal pesoFinalKg,
        bool secadoCompleto)
    {
        if (totalPagar < 0m)
        {
            totalPagar = 0m;
        }

        var pesoBaseKg = CalcularPesoBaseCompra(
            pesoInicialKg,
            pesoFinalKg,
            secadoCompleto);

        if (pesoBaseKg <= 0m)
        {
            return 0m;
        }

        return RedondearTarifa(totalPagar / pesoBaseKg);
    }

    /// <summary>
    /// Calcula el monto de un concepto según la fórmula de la base. Las bases
    /// porcentuales esperan la tarifa expresada en porcentaje (5 = 5 %).
    /// </summary>
    public static decimal CalcularMontoConcepto(
        BaseCalculoConcepto baseCalculo,
        decimal tarifa,
        decimal baseCantidad,
        decimal costoMateriaPrima,
        decimal porcentajeDesperdicio)
    {
        if (tarifa < 0m)
        {
            tarifa = 0m;
        }

        var desperdicio = Math.Clamp(porcentajeDesperdicio, 0m, 100m);
        var factorDesperdicio = 1m + (desperdicio / 100m);

        return baseCalculo switch
        {
            BaseCalculoConcepto.FijoPorLote => RedondearMoneda(tarifa),
            BaseCalculoConcepto.PorKgMateriaPrima or
            BaseCalculoConcepto.PorKgProducido or
            BaseCalculoConcepto.PorUnidadEmpacada =>
                baseCantidad <= 0m
                    ? 0m
                    : RedondearMoneda(tarifa * baseCantidad * factorDesperdicio),
            BaseCalculoConcepto.PorcentajeCostoMateriaPrima =>
                costoMateriaPrima <= 0m
                    ? 0m
                    : RedondearMoneda(costoMateriaPrima * tarifa / 100m),
            BaseCalculoConcepto.PorcentajeVenta =>
                baseCantidad <= 0m
                    ? 0m
                    : RedondearMoneda(baseCantidad * tarifa / 100m),
            // La base Manual no se deriva: el monto se captura explícitamente.
            _ => 0m,
        };
    }

    /// <summary>
    /// Distribuye un monto entre varios SKU según el método indicado. Las bases
    /// son cantidades (kg, unidades o valor de venta). El redondeo monetario se
    /// hace por SKU y el residual se asigna al SKU de mayor monto para que la
    /// suma de las asignaciones sea exactamente el total.
    /// </summary>
    public static ResultadoDistribucionCosto DistribuirCosto(
        decimal montoTotal,
        IReadOnlyList<BaseDistribucionCosto> bases,
        MetodoDistribucionCosto metodo)
    {
        if (bases.Count == 0)
        {
            return ResultadoDistribucionCosto.Error(
                "No hay SKU para distribuir el costo.");
        }

        var total = RedondearMoneda(montoTotal);

        if (metodo == MetodoDistribucionCosto.NoDistribuir)
        {
            return ResultadoDistribucionCosto.Exito(Array.Empty<AsignacionCostoSku>());
        }

        if (metodo == MetodoDistribucionCosto.DirectoPresentacion)
        {
            var candidatos = bases.Where(b => b.Base > 0m).ToArray();
            if (candidatos.Length == 1)
            {
                return ResultadoDistribucionCosto.Exito(
                [
                    new AsignacionCostoSku(candidatos[0].Sku, total),
                ]);
            }

            if (candidatos.Length == 0 && bases.Count == 1)
            {
                // El costo es directo a un único SKU aunque todavía no tenga
                // producción; se conserva para que la hoja lo muestre.
                return ResultadoDistribucionCosto.Exito(
                [
                    new AsignacionCostoSku(bases[0].Sku, total),
                ]);
            }

            return ResultadoDistribucionCosto.Error(
                "El costo directo por presentación requiere exactamente un SKU.");
        }

        List<BaseDistribucionCosto> basesValidas;
        if (metodo == MetodoDistribucionCosto.PartesIguales)
        {
            // Partes iguales no depende del valor de la base, pero se exige una
            // base positiva para no distribuir sobre SKU sin producción.
            if (bases.Sum(b => b.Base) <= 0m)
            {
                return ResultadoDistribucionCosto.Error(
                    "La suma de las bases es cero; no se puede distribuir el costo.");
            }

            basesValidas = bases.Select(b => b with { Base = 1m }).ToList();
        }
        else
        {
            basesValidas = bases
                .Where(b => b.Base > 0m)
                .ToList();

            if (basesValidas.Count == 0)
            {
                return ResultadoDistribucionCosto.Error(
                    "La suma de las bases es cero; no se puede distribuir el costo.");
            }
        }

        var sumaBases = basesValidas.Sum(b => b.Base);
        if (sumaBases <= 0m)
        {
            return ResultadoDistribucionCosto.Error(
                "La suma de las bases es cero; no se puede distribuir el costo.");
        }

        var asignaciones = basesValidas
            .Select(b => new AsignacionCostoSku(
                b.Sku,
                RedondearMoneda(total * b.Base / sumaBases)))
            .ToList();

        var residual = total - asignaciones.Sum(a => a.Monto);
        if (residual != 0m)
        {
            var indiceMayor = 0;
            for (var i = 1; i < asignaciones.Count; i++)
            {
                if (Math.Abs(asignaciones[i].Monto) > Math.Abs(asignaciones[indiceMayor].Monto))
                {
                    indiceMayor = i;
                }
            }

            asignaciones[indiceMayor] = asignaciones[indiceMayor] with
            {
                Monto = asignaciones[indiceMayor].Monto + residual,
            };
        }

        return ResultadoDistribucionCosto.Exito(asignaciones);
    }
}
