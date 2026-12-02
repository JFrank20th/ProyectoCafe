namespace ProyectoCafe.Domain.Entities;

/// <summary>
/// Parámetros globales del módulo de costos. Es una fila única identificada por
/// <see cref="ParametroCosteoId"/> = 1.
/// </summary>
public sealed class ParametroCosteo
{
    public const int FilaUnicaId = 1;

    public int ParametroCosteoId { get; set; } = FilaUnicaId;

    public decimal MargenObjetivoPorcentaje { get; set; } = 30m;

    public int DiasAlertaCostoPendiente { get; set; } = 7;

    public decimal UmbralVariacionPorcentaje { get; set; } = 10m;

    /// <summary>
    /// Fecha a partir de la cual aplican las alertas y márgenes. Excluye los
    /// históricos anteriores al inicio del costeo.
    /// </summary>
    public DateTime FechaInicioCosteo { get; set; }

    public int? CreadoPorUsuarioId { get; set; }

    public int? ActualizadoPorUsuarioId { get; set; }

    public DateTime CreadoEn { get; set; }

    public DateTime? ActualizadoEn { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
