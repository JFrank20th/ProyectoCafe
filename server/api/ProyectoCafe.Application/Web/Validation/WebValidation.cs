using System.Text.Json;
using System.Text.RegularExpressions;

namespace ProyectoCafe.Application.Web.Validation;

public static partial class WebValidation
{
    private static readonly string[] BlockTypes = ["parrafo", "imagen", "cita", "galeria", "datos"];

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"^[0-9+()\-\s.]{7,30}$", RegexOptions.CultureInvariant)]
    private static partial Regex PhonePattern();

    public static bool IsValidSlug(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Length <= 120 &&
        SlugPattern().IsMatch(value);

    public static string? SlugError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "El slug es requerido.";
        }

        if (value.Length > 120)
        {
            return "El slug no puede exceder 120 caracteres.";
        }

        return SlugPattern().IsMatch(value)
            ? null
            : "El slug debe usar minúsculas, números y guiones (sin espacios ni caracteres especiales).";
    }

    public static string? ValidateRequired(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return $"{field} es requerido.";
        }

        return value.Length > maxLength
            ? $"{field} no puede exceder {maxLength} caracteres."
            : null;
    }

    public static string? ValidateOptional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        return value.Length > maxLength
            ? $"{field} no puede exceder {maxLength} caracteres."
            : null;
    }

    public static string? ValidateEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "El correo electrónico es requerido.";
        }

        if (value.Length > 150 || !EmailPattern().IsMatch(value.Trim()))
        {
            return "El correo electrónico no es válido.";
        }

        return null;
    }

    public static string? ValidatePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "El teléfono es requerido.";
        }

        var normalized = value.Trim();
        return normalized.Length <= 30 && PhonePattern().IsMatch(normalized)
            ? null
            : "El teléfono no es válido.";
    }

    public static string? ValidateStoryBlocks(JsonElement contenido)
    {
        if (contenido.ValueKind != JsonValueKind.Array)
        {
            return "El contenido de la historia debe ser una lista de bloques.";
        }

        var index = 0;
        foreach (var block in contenido.EnumerateArray())
        {
            if (block.ValueKind != JsonValueKind.Object)
            {
                return $"El bloque {index} debe ser un objeto.";
            }

            if (!block.TryGetProperty("tipo", out var tipo) && !block.TryGetProperty("Tipo", out tipo))
            {
                return $"El bloque {index} debe incluir la propiedad 'tipo'.";
            }

            if (tipo.ValueKind != JsonValueKind.String)
            {
                return $"El bloque {index} debe tener un 'tipo' de texto.";
            }

            var value = tipo.GetString();
            if (!BlockTypes.Contains(value, StringComparer.OrdinalIgnoreCase))
            {
                return $"El bloque {index} tiene un tipo no permitido: '{value}'.";
            }

            index++;
        }

        return null;
    }

    public static bool TryNormalizeTags(
        IEnumerable<string>? input,
        out string[] tags,
        out string? error)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var raw in input ?? [])
        {
            var tag = (raw ?? string.Empty).Trim();
            if (tag.Length == 0)
            {
                continue;
            }

            if (tag.Length > 40)
            {
                tags = [];
                error = "Cada etiqueta no puede exceder 40 caracteres.";
                return false;
            }

            if (seen.Add(tag))
            {
                result.Add(tag);
            }
        }

        if (result.Count > 20)
        {
            tags = [];
            error = "No se permiten más de 20 etiquetas.";
            return false;
        }

        tags = result.ToArray();
        error = null;
        return true;
    }

    public static string SerializeTags(IEnumerable<string> tags) =>
        JsonSerializer.Serialize(tags.ToArray());

    public static string[] DeserializeTags(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<string[]>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static JsonElement ParseJsonElement(string? json, JsonValueKind fallbackKind = JsonValueKind.Array)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            using var emptyDoc = fallbackKind == JsonValueKind.Object
                ? JsonDocument.Parse("{}")
                : JsonDocument.Parse("[]");
            return emptyDoc.RootElement.Clone();
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            using var fallback = fallbackKind == JsonValueKind.Object
                ? JsonDocument.Parse("{}")
                : JsonDocument.Parse("[]");
            return fallback.RootElement.Clone();
        }
    }

    public static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };
}
