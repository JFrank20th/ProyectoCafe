using ImageMagick;
using Microsoft.Extensions.Logging;
using ProyectoCafe.Application.Web.Abstractions;

namespace ProyectoCafe.Infrastructure.Media;

/// <summary>
/// Alternativa permisiva compatible con ImageSharp: ImageSharp 3.2+/4.x exige
/// una clave de licencia Six Labors en tiempo de compilación y no hay clave
/// aprobada para el proyecto. Se usa Magick.NET (Apache-2.0) para validar,
/// recodificar variantes WebP/AVIF y JPEG OG; el comportamiento y los límites
/// son equivalentes. Ver DOCS/ENV.md.
/// </summary>
public sealed class MagickImageProcessor(ILogger<MagickImageProcessor> logger) : IImageProcessor
{
    private static readonly uint[] VariantWidths = [480, 960, 1600, 2400];
    private static readonly MagickFormat[] AllowedFormats = [MagickFormat.Jpeg, MagickFormat.Png, MagickFormat.WebP];

    private readonly ILogger<MagickImageProcessor> _logger = logger;

    public Task<ProcessedImageResult> ProcessAsync(
        ReadOnlyMemory<byte> content,
        bool generateOg,
        ImageProcessingRequest request,
        CancellationToken ct) =>
        Task.Run(() => Process(content.ToArray(), generateOg, request, ct), ct);

    private ProcessedImageResult Process(
        byte[] content,
        bool generateOg,
        ImageProcessingRequest request,
        CancellationToken ct)
    {
        if (content.Length == 0)
        {
            throw new ImageProcessingException("El archivo está vacío.");
        }

        if (content.Length > request.MaxBytes)
        {
            throw new ImageProcessingException(
                $"El archivo supera el máximo permitido de {request.MaxBytes / (1024 * 1024)} MB.");
        }

        MagickImageInfo info;
        try
        {
            info = new MagickImageInfo(content);
        }
        catch (MagickException)
        {
            throw new ImageProcessingException("El archivo no es una imagen válida.");
        }

        if (!AllowedFormats.Contains(info.Format))
        {
            throw new ImageProcessingException("Formato de imagen no permitido. Usa JPEG, PNG o WebP.");
        }

        if (info.Width == 0 || info.Height == 0 ||
            info.Width > request.MaxDimension || info.Height > request.MaxDimension)
        {
            throw new ImageProcessingException(
                $"Las dimensiones máximas permitidas son {request.MaxDimension} px por lado.");
        }

        if ((long)info.Width * info.Height > request.MaxPixels)
        {
            throw new ImageProcessingException("La imagen supera el límite de píxeles permitido.");
        }

        try
        {
            using var image = new MagickImage(content);
            image.AutoOrient();
            image.Strip();
            image.Orientation = Orientation.TopLeft;

            var originalWidth = (int)image.Width;
            var originalHeight = (int)image.Height;
            var blurHash = ComputeBlurHash(image);

            var variants = new List<ProcessedImageVariant>();
            foreach (var width in VariantWidths)
            {
                ct.ThrowIfCancellationRequested();
                var height = (uint)Math.Max(1, (int)Math.Round(originalHeight * (width / (double)originalWidth)));

                using var resized = image.Clone();
                resized.Resize(width, height);
                resized.Strip();
                resized.Orientation = Orientation.TopLeft;

                var webp = Encode(resized, MagickFormat.WebP, 78);
                variants.Add(new ProcessedImageVariant
                {
                    Width = (int)width,
                    Height = (int)height,
                    Format = "webp",
                    Mime = "image/webp",
                    Content = webp,
                });

                ct.ThrowIfCancellationRequested();
                var avif = Encode(resized, MagickFormat.Avif, 45);
                variants.Add(new ProcessedImageVariant
                {
                    Width = (int)width,
                    Height = (int)height,
                    Format = "avif",
                    Mime = "image/avif",
                    Content = avif,
                });
            }

            ProcessedImageVariant? og = null;
            if (generateOg)
            {
                using var ogImage = image.Clone();
                // Recorte central 1200x630: resize cubriendo y luego crop.
                var scale = Math.Max(1200.0 / ogImage.Width, 630.0 / ogImage.Height);
                var scaledWidth = (uint)Math.Max(1200, (int)Math.Ceiling(ogImage.Width * scale));
                var scaledHeight = (uint)Math.Max(630, (int)Math.Ceiling(ogImage.Height * scale));
                ogImage.Resize(scaledWidth, scaledHeight);
                ogImage.Crop(1200, 630, Gravity.Center);
                ogImage.ResetPage();
                ogImage.Strip();
                ogImage.Orientation = Orientation.TopLeft;
                og = new ProcessedImageVariant
                {
                    Width = 1200,
                    Height = 630,
                    Format = "jpg",
                    Mime = "image/jpeg",
                    Content = Encode(ogImage, MagickFormat.Jpeg, 82),
                };
            }

            return new ProcessedImageResult
            {
                OriginalWidth = originalWidth,
                OriginalHeight = originalHeight,
                Format = info.Format.ToString().ToLowerInvariant(),
                Mime = info.Format switch
                {
                    MagickFormat.Jpeg => "image/jpeg",
                    MagickFormat.Png => "image/png",
                    MagickFormat.WebP => "image/webp",
                    _ => "application/octet-stream",
                },
                BlurHash = blurHash,
                Variants = variants,
                Og = og,
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ImageProcessingException)
        {
            throw;
        }
        catch (MagickException ex)
        {
            _logger.LogWarning(ex, "Imagen inválida o no procesable.");
            throw new ImageProcessingException("No se pudo procesar la imagen.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado procesando imagen.");
            throw new ImageProcessingException("No se pudo procesar la imagen.");
        }
    }

    private static byte[] Encode(IMagickImage<byte> image, MagickFormat format, uint quality)
    {
        using var output = image.Clone();
        output.Format = format;
        output.Quality = quality;
        return output.ToByteArray();
    }

    private static string ComputeBlurHash(IMagickImage<byte> image)
    {
        using var small = image.Clone();
        small.Resize(new MagickGeometry(32, 32) { IgnoreAspectRatio = true });
        var width = (int)small.Width;
        var height = (int)small.Height;
        using var pixels = small.GetPixels();
        var rgb = pixels.ToByteArray(PixelMapping.RGB) ?? [];
        return BlurHashEncoder.Encode(rgb, width, height, 4, 3);
    }
}
