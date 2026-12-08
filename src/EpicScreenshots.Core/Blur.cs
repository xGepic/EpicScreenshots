namespace EpicScreenshots.Core;

public static class Blur
{
    /// Fixed strong blur for Blur Boxes: three box-blur passes each way (close to a Gaussian, sigma ~ 18 px),
    /// enough to wipe out text. No user parameter by design.
    public static RawBitmap Strong(RawBitmap source)
    {
        const int radius = 18;
        var a = (byte[])source.Bgra.Clone();
        var b = new byte[a.Length];
        for (var pass = 0; pass < 3; pass++)
        {
            BoxPass(a, b, source.Width, source.Height, radius, horizontal: true);
            BoxPass(b, a, source.Width, source.Height, radius, horizontal: false);
        }
        return new RawBitmap(source.Width, source.Height, a);
    }

    /// Sliding-window mean along rows or columns, edges clamped.
    static void BoxPass(byte[] src, byte[] dst, int w, int h, int r, bool horizontal)
    {
        int lines = horizontal ? h : w, len = horizontal ? w : h;
        int Index(int line, int i) => (horizontal ? line * w + i : i * w + line) * 4;
        var window = 2 * r + 1;
        for (var line = 0; line < lines; line++)
            for (var c = 0; c < 4; c++)
            {
                var sum = 0;
                for (var i = -r; i <= r; i++) sum += src[Index(line, Math.Clamp(i, 0, len - 1)) + c];
                for (var i = 0; i < len; i++)
                {
                    dst[Index(line, i) + c] = (byte)(sum / window);
                    sum += src[Index(line, Math.Min(i + r + 1, len - 1)) + c] - src[Index(line, Math.Max(i - r, 0)) + c];
                }
            }
    }
}
