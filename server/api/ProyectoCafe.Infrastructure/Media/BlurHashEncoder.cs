namespace ProyectoCafe.Infrastructure.Media;

/// <summary>Codificador BlurHash mínimo (base83, componentes RGB lineales).</summary>
internal static class BlurHashEncoder
{
    private const string Base83Alphabet =
        "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz#$%*+,-.:;=?@[]^_{|}~";

    public static string Encode(byte[] rgb, int width, int height, int componentsX, int componentsY)
    {
        var pixelCount = width * height;
        if (rgb.Length < pixelCount * 3)
        {
            return string.Empty;
        }

        var linear = new double[pixelCount * 3];
        for (var i = 0; i < pixelCount; i++)
        {
            var source = i * 3;
            var target = i * 3;
            linear[target] = ToLinear(rgb[source]);
            linear[target + 1] = ToLinear(rgb[source + 1]);
            linear[target + 2] = ToLinear(rgb[source + 2]);
        }

        var factors = new double[componentsX * componentsY][];
        for (var j = 0; j < componentsY; j++)
        {
            for (var i = 0; i < componentsX; i++)
            {
                var normalisation = (i == 0 && j == 0) ? 1.0 : 2.0;
                var r = 0.0;
                var g = 0.0;
                var b = 0.0;

                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var basis = Math.Cos(Math.PI * i * (x + 0.5) / width) *
                                    Math.Cos(Math.PI * j * (y + 0.5) / height);
                        var index = (y * width + x) * 3;
                        r += basis * ToSrgb(linear[index]);
                        g += basis * ToSrgb(linear[index + 1]);
                        b += basis * ToSrgb(linear[index + 2]);
                    }
                }

                var scale = normalisation / pixelCount;
                factors[j * componentsX + i] = [r * scale, g * scale, b * scale];
            }
        }

        var dc = factors[0];
        var ac = factors.Skip(1).ToArray();
        var maxValue = 0.0;
        if (ac.Length > 0)
        {
            maxValue = ac.Max(f => Math.Max(Math.Abs(f[0]), Math.Max(Math.Abs(f[1]), Math.Abs(f[2]))));
        }

        var quantisedMax = Math.Clamp(
            (int)Math.Floor(Math.Min(82.0, Math.Floor(maxValue * 166.0 - 0.5))),
            0,
            82);

        var hash = new System.Text.StringBuilder();
        hash.Append(Encode83((componentsX - 1) + (componentsY - 1) * 9, 1));
        hash.Append(Encode83(quantisedMax, 1));

        var dcValue = quantisedMax > 0 ? 166.0 / quantisedMax : 1.0;
        var scaleDc = 1.0 / dcValue;
        var rDc = ToInt(dc[0] * scaleDc);
        var gDc = ToInt(dc[1] * scaleDc);
        var bDc = ToInt(dc[2] * scaleDc);
        hash.Append(Encode83((rDc << 16) + (gDc << 8) + bDc, 4));

        foreach (var factor in ac)
        {
            var r = ToAcInt(factor[0], quantisedMax);
            var g = ToAcInt(factor[1], quantisedMax);
            var b = ToAcInt(factor[2], quantisedMax);
            hash.Append(Encode83((r << 16) + (g << 8) + b, 2));
        }

        return hash.ToString();
    }

    private static int ToAcInt(double value, int quantisedMax)
    {
        if (quantisedMax == 0)
        {
            return 0;
        }

        var normalized = value / quantisedMax;
        var sign = normalized < 0 ? -1 : 1;
        var quantised = (int)Math.Floor(Math.Min(18.0, Math.Max(0.0, Math.Floor(Math.Abs(normalized) * 9.0 + 0.5))));
        if (sign < 0)
        {
            quantised = -quantised;
        }

        return Math.Clamp(quantised + 9, 0, 18);
    }

    private static double ToLinear(byte value)
    {
        var v = value / 255.0;
        return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
    }

    private static double ToSrgb(double value)
    {
        var v = Math.Clamp(value, 0.0, 1.0);
        return v <= 0.0031308 ? v * 12.92 : 1.055 * Math.Pow(v, 1.0 / 2.4) - 0.055;
    }

    private static int ToInt(double value) => Math.Clamp((int)Math.Floor(value * 255.0 + 0.5), 0, 255);

    private static string Encode83(int value, int length)
    {
        var buffer = new char[length];
        for (var i = length - 1; i >= 0; i--)
        {
            buffer[i] = Base83Alphabet[value % 83];
            value /= 83;
        }

        return new string(buffer);
    }
}
