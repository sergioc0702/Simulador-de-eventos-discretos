using System.IO;
using System.Windows.Media.Imaging;
using Simulador.Application;

namespace Simulador.Desktop.Rendering;

internal static class PlanBitmap
{
    internal static PlanBackground Import(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length is 0 or > PlanBackground.MaxBytes)
            throw new ArgumentException("Elige una imagen PNG o JPEG de hasta 8 MB.");
        var bytes = new byte[(int)file.Length];
        file.ReadExactly(bytes);
        var image = Decode(bytes);
        return new(bytes, image.PixelWidth, image.PixelHeight, 20d / Math.Max(image.PixelWidth, image.PixelHeight));
    }

    internal static BitmapSource Decode(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        if (decoder is not (PngBitmapDecoder or JpegBitmapDecoder) || decoder.Frames.Count == 0)
            throw new ArgumentException("Elige una imagen PNG o JPEG.");
        var frame = decoder.Frames[0];
        if ((long)frame.PixelWidth * frame.PixelHeight > PlanBackground.MaxPixels)
            throw new ArgumentException("Reduce la imagen a 16 megapíxeles o menos.");
        var image = new WriteableBitmap(frame);
        image.Freeze();
        return image;
    }
}
