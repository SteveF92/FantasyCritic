using System;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace FantasyCritic.UiTests.Screenshots;

/// <summary>
/// How two PNGs differ, pixel for pixel. A pixel whose channels all differ by <see cref="FaintLimit"/> or less is counted
/// as faint: Chrome sometimes draws an edge one shade apart from one load to the next, and no CSS change is that small.
/// Images of different sizes differ by every pixel outside the area they share.
/// </summary>
public sealed record PixelComparison(int ChangedPixels, int FaintPixels, int Width, int Height, byte[]? DiffPng)
{
    public const int FaintLimit = 2;

    private const uint Changed = 0xFFE60000;
    private const uint Faint = 0xFFFFA000;

    public bool IsSame => ChangedPixels == 0 && FaintPixels == 0;

    public bool IsFaintOnly => ChangedPixels == 0 && FaintPixels > 0;

    public static PixelComparison Compare(byte[] basePng, byte[] headPng)
    {
        using var baseImage = Decode(basePng);
        using var headImage = Decode(headPng);
        var width = Math.Max(baseImage.Width, headImage.Width);
        var height = Math.Max(baseImage.Height, headImage.Height);
        var sameSize = baseImage.Width == headImage.Width && baseImage.Height == headImage.Height;

        var basePixels = MemoryMarshal.Cast<byte, uint>(baseImage.GetPixelSpan());
        var headPixels = MemoryMarshal.Cast<byte, uint>(headImage.GetPixelSpan());
        if (sameSize && basePixels.SequenceEqual(headPixels))
        {
            return new PixelComparison(0, 0, width, height, null);
        }

        // The diff shows the base image faded, with changed pixels in red and faint ones in amber.
        var diff = new int[width * height];
        var changed = 0;
        var faint = 0;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                uint pixel;
                if (x >= baseImage.Width || y >= baseImage.Height || x >= headImage.Width || y >= headImage.Height)
                {
                    pixel = Changed;
                    changed++;
                }
                else
                {
                    var basePixel = basePixels[(y * baseImage.Width) + x];
                    var headPixel = headPixels[(y * headImage.Width) + x];
                    if (basePixel == headPixel)
                    {
                        pixel = Faded(basePixel);
                    }
                    else if (LargestChannelDifference(basePixel, headPixel) <= FaintLimit)
                    {
                        pixel = Faint;
                        faint++;
                    }
                    else
                    {
                        pixel = Changed;
                        changed++;
                    }
                }

                diff[(y * width) + x] = unchecked((int)pixel);
            }
        }

        using var diffImage = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        Marshal.Copy(diff, 0, diffImage.GetPixels(), diff.Length);
        using var encoded = diffImage.Encode(SKEncodedImageFormat.Png, 100);
        return new PixelComparison(changed, faint, width, height, encoded.ToArray());
    }

    /// <summary>
    /// Decodes to tightly packed BGRA, so a pixel is one 32-bit value and a row is exactly its width.
    /// </summary>
    private static SKBitmap Decode(byte[] png)
    {
        using var decoded = SKBitmap.Decode(png) ?? throw new InvalidOperationException("A screenshot could not be decoded as a PNG.");
        var packed = new SKBitmap(new SKImageInfo(decoded.Width, decoded.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
        if (!decoded.CopyTo(packed, SKColorType.Bgra8888) || packed.RowBytes != packed.Width * 4)
        {
            packed.Dispose();
            throw new InvalidOperationException("A screenshot could not be converted to BGRA.");
        }

        return packed;
    }

    private static int LargestChannelDifference(uint first, uint second)
    {
        var largest = 0;
        for (var shift = 0; shift < 32; shift += 8)
        {
            largest = Math.Max(largest, Math.Abs((int)((first >> shift) & 0xFF) - (int)((second >> shift) & 0xFF)));
        }

        return largest;
    }

    private static uint Faded(uint bgra)
    {
        var blue = bgra & 0xFF;
        var green = (bgra >> 8) & 0xFF;
        var red = (bgra >> 16) & 0xFF;
        var grey = ((red * 30) + (green * 59) + (blue * 11)) / 100;
        var faded = 255 - ((255 - grey) / 4);
        return 0xFF000000 | (faded << 16) | (faded << 8) | faded;
    }
}
