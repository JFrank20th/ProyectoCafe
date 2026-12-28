using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProyectoCafe.Application.Common;

namespace ProyectoCafe.API.Serialization;

/// <summary>
/// Serializa los instantes DateTime siempre como ISO 8601 UTC con sufijo Z y
/// normaliza a UTC los instantes recibidos (con o sin desplazamiento).
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException("Se esperaba una fecha ISO 8601 para un instante UTC.");
        }

        var raw = reader.GetString();
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new JsonException("La fecha del instante no puede estar vacía.");
        }

        if (!DateTimeOffset.TryParse(
                raw,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            throw new JsonException($"Fecha ISO 8601 inválida: '{raw}'.");
        }

        return DateTime.SpecifyKind(parsed.UtcDateTime, DateTimeKind.Utc);
    }

    public override void Write(
        Utf8JsonWriter writer,
        DateTime value,
        JsonSerializerOptions options)
    {
        var utc = BusinessTime.NormalizeUtc(value);
        writer.WriteStringValue(utc.ToString("O", CultureInfo.InvariantCulture));
    }
}

/// <summary>Variante nullable de <see cref="UtcDateTimeJsonConverter"/>.</summary>
public sealed class UtcNullableDateTimeJsonConverter : JsonConverter<DateTime?>
{
    private readonly UtcDateTimeJsonConverter _inner = new();

    public override DateTime? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        return _inner.Read(ref reader, typeof(DateTime), options);
    }

    public override void Write(
        Utf8JsonWriter writer,
        DateTime? value,
        JsonSerializerOptions options)
    {
        if (!value.HasValue)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStringValue(
            BusinessTime.NormalizeUtc(value.Value)
                .ToString("O", CultureInfo.InvariantCulture));
    }
}
