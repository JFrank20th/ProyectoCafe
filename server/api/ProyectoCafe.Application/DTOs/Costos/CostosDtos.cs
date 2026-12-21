namespace ProyectoCafe.Application.DTOs.Costos;

public sealed class UpsertParametroCosteoRequest
{
    public decimal? MargenObjetivoPorcentaje { get; set; }

    public int? DiasAlertaCostoPendiente { get; set; }

    public DateTime? FechaInicioCosteo { get; set; }
}

public sealed class ParametroCosteoDto
{
    public required int ParametroCosteoId { get; set; }
    public required decimal MargenObjetivoPorcentaje { get; set; }
    public required int DiasAlertaCostoPendiente { get; set; }
    public required DateTime FechaInicioCosteo { get; set; }
    public int? CreadoPorUsuarioId { get; set; }
    public int? ActualizadoPorUsuarioId { get; set; }
    public required DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}
