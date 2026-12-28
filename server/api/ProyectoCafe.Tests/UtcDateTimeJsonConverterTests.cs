using System.Text.Json;
using ProyectoCafe.API.Serialization;

namespace ProyectoCafe.Tests;

public sealed class UtcDateTimeJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new UtcDateTimeJsonConverter());
        options.Converters.Add(new UtcNullableDateTimeJsonConverter());
        return options;
    }

    [Fact]
    public void Serializar_DateTimeSinTipo_SaleComoIsoUtcConSufijoZ()
    {
        var payload = new
        {
            FechaVenta = new DateTime(2026, 11, 30, 15, 30, 45, DateTimeKind.Unspecified),
            FechaOpcional = (DateTime?)null,
        };

        var json = JsonSerializer.Serialize(payload, Options);
        using var document = JsonDocument.Parse(json);

        var fechaVenta = document.RootElement.GetProperty("fechaVenta").GetString();
        Assert.Equal("2026-11-30T15:30:45.0000000Z", fechaVenta);
        Assert.EndsWith("Z", fechaVenta, StringComparison.Ordinal);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("fechaOpcional").ValueKind);
    }

    [Fact]
    public void Serializar_DateTimeLocal_SaleComoUtcConSufijoZ()
    {
        var local = new DateTime(2026, 11, 30, 10, 30, 0, DateTimeKind.Local);

        var json = JsonSerializer.Serialize(new { Fecha = local }, Options);
        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            local.ToUniversalTime().ToString("O"),
            document.RootElement.GetProperty("fecha").GetString());
        Assert.EndsWith("Z", document.RootElement.GetProperty("fecha").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2026-11-30T10:30:00-05:00", 2026, 11, 30, 15, 30, 0)]
    [InlineData("2026-11-30T15:30:00Z", 2026, 11, 30, 15, 30, 0)]
    [InlineData("2026-11-30T15:30:00", 2026, 11, 30, 15, 30, 0)]
    public void Deserializar_Instante_NormalizaAUtc(
        string raw,
        int year,
        int month,
        int day,
        int hour,
        int minute,
        int second)
    {
        var json = $$"""{"fecha":"{{raw}}"}""";

        var payload = JsonSerializer.Deserialize<FechaDto>(json, Options);

        Assert.NotNull(payload);
        Assert.Equal(
            new DateTime(year, month, day, hour, minute, second, DateTimeKind.Utc),
            payload!.Fecha);
        Assert.Equal(DateTimeKind.Utc, payload.Fecha.Kind);
    }

    [Fact]
    public void SerializarYDeserializar_DateOnly_UsaFormatoSinDesplazamiento()
    {
        var payload = new FechaNegocioDto
        {
            FechaCompra = new DateOnly(2026, 11, 30),
            FechaPago = new DateOnly(2026, 12, 1),
        };

        var json = JsonSerializer.Serialize(payload, Options);
        using var document = JsonDocument.Parse(json);

        var fechaCompra = document.RootElement.GetProperty("fechaCompra").GetString();
        var fechaPago = document.RootElement.GetProperty("fechaPago").GetString();
        Assert.Equal("2026-11-30", fechaCompra);
        Assert.Equal("2026-12-01", fechaPago);
        Assert.DoesNotContain("T", fechaCompra!, StringComparison.Ordinal);
        Assert.DoesNotContain("Z", fechaCompra!, StringComparison.Ordinal);

        var roundTrip = JsonSerializer.Deserialize<FechaNegocioDto>(json, Options);
        Assert.NotNull(roundTrip);
        Assert.Equal(payload.FechaCompra, roundTrip!.FechaCompra);
        Assert.Equal(payload.FechaPago, roundTrip.FechaPago);
    }

    [Fact]
    public void DateOnly_PorDefectoDelSerializador_EmiteYyyyMmDd()
    {
        var json = JsonSerializer.Serialize(new FechaNegocioDto
        {
            FechaCompra = new DateOnly(2026, 11, 5),
        });

        Assert.Contains("\"FechaCompra\":\"2026-11-05\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("2026-11-05T", json, StringComparison.Ordinal);
    }

    private sealed class FechaDto
    {
        public DateTime Fecha { get; init; }
    }

    private sealed class FechaNegocioDto
    {
        public DateOnly FechaCompra { get; init; }

        public DateOnly? FechaPago { get; init; }
    }
}
