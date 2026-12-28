using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProyectoCafe.Application.Common;

namespace ProyectoCafe.Infrastructure.Data;

/// <summary>
/// Materializa los DateTime almacenados en datetime2 como UTC. Al escribir
/// normaliza el instante a UTC para conservar la semántica de instante único.
/// </summary>
public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            value => BusinessTime.NormalizeUtc(value),
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}
