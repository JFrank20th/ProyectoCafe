using ImageMagick;
using Microsoft.Extensions.Logging.Abstractions;
using ProyectoCafe.Application.Web.Abstractions;
using ProyectoCafe.Infrastructure.Media;

namespace ProyectoCafe.Tests;

public sealed class WebMediaProcessorTests
{
    private readonly MagickImageProcessor _processor = new(NullLogger<MagickImageProcessor>.Instance);

    [Fact]
    public async Task Process_GeneratesWebpAndAvifVariants_StripsExif_AndCreatesOgJpeg()
    {
        var input = CreateImageBytes(1200, 800, withExif: true);

        var result = await _processor.ProcessAsync(
            input,
            generateOg: true,
            new ImageProcessingRequest(),
            CancellationToken.None);

        Assert.Equal(1200, result.OriginalWidth);
        Assert.Equal(800, result.OriginalHeight);
        Assert.False(string.IsNullOrWhiteSpace(result.BlurHash));
        Assert.Equal(8, result.Variants.Count);
        Assert.Equal(new[] { 480, 960, 1600, 2400 }, result.Variants.Select(v => v.Width).Distinct().Order().ToArray());
        Assert.Equal(2, result.Variants.Select(v => v.Format).Distinct().Count());

        foreach (var variant in result.Variants)
        {
            Assert.NotEmpty(variant.Content);
            var info = new MagickImageInfo(variant.Content);
            if (variant.Format == "webp")
            {
                Assert.Equal(MagickFormat.WebP, info.Format);
                Assert.Equal("image/webp", variant.Mime);
            }
            else
            {
                Assert.Equal(MagickFormat.Avif, info.Format);
                Assert.Equal("image/avif", variant.Mime);
            }

            using var decoded = new MagickImage(variant.Content);
            var exif = decoded.GetExifProfile();
            Assert.True(exif is null || !exif.Values.Any(v => v.Tag == ExifTag.Artist));
        }

        Assert.NotNull(result.Og);
        Assert.Equal(1200, result.Og!.Width);
        Assert.Equal(630, result.Og.Height);
        Assert.Equal("image/jpeg", result.Og.Mime);
        var ogInfo = new MagickImageInfo(result.Og.Content);
        Assert.Equal(MagickFormat.Jpeg, ogInfo.Format);
    }

    [Fact]
    public async Task Process_RejectsNonImageAndSizeAndDimensionLimits()
    {
        var notImage = await Assert.ThrowsAsync<ImageProcessingException>(() =>
            _processor.ProcessAsync("no-es-imagen"u8.ToArray(), false, new ImageProcessingRequest(), CancellationToken.None));
        Assert.Contains("imagen", notImage.Message, StringComparison.OrdinalIgnoreCase);

        var input = CreateImageBytes(1200, 800, withExif: false);

        await Assert.ThrowsAsync<ImageProcessingException>(() =>
            _processor.ProcessAsync(input, false, new ImageProcessingRequest { MaxBytes = 32 }, CancellationToken.None));

        await Assert.ThrowsAsync<ImageProcessingException>(() =>
            _processor.ProcessAsync(input, false, new ImageProcessingRequest { MaxDimension = 500 }, CancellationToken.None));

        await Assert.ThrowsAsync<ImageProcessingException>(() =>
            _processor.ProcessAsync(input, false, new ImageProcessingRequest { MaxPixels = 1000 }, CancellationToken.None));
    }

    [Fact]
    public async Task Process_RejectsDisallowedFormat()
    {
        using var image = new MagickImage(MagickColors.Beige, 64, 64);
        using var stream = new MemoryStream();
        image.Write(stream, MagickFormat.Gif);

        await Assert.ThrowsAsync<ImageProcessingException>(() =>
            _processor.ProcessAsync(stream.ToArray(), false, new ImageProcessingRequest(), CancellationToken.None));
    }

    private static byte[] CreateImageBytes(int width, int height, bool withExif)
    {
        using var image = new MagickImage(MagickColors.SaddleBrown, (uint)width, (uint)height);
        if (withExif)
        {
            var exif = new ExifProfile();
            exif.SetValue(ExifTag.Artist, "artista-secreto");
            image.SetProfile(exif);
        }

        image.Format = MagickFormat.Jpeg;
        return image.ToByteArray();
    }
}
