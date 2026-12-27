using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.Net.Http.Headers;
using SkiaSharp;

public sealed class Covers
{
    // An open resize parameter lets anyone fill your storage, so only three widths exist.
    private static readonly int[] Widths = [360, 720, 1080];

    private readonly ConcurrentDictionary<int, (byte[], EntityTagHeaderValue)> _renditions = new();
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _locks = new();
    private int _generated;

    public byte[] Original { get; } = CreatePhoneScreenshot();
    public int Generated => _generated;

    public async Task<(byte[] Bytes, EntityTagHeaderValue ETag)> GetRenditionAsync(int width, CancellationToken ct)
    {
        width = Widths.FirstOrDefault(w => w >= width, Widths[^1]);
        if (_renditions.TryGetValue(width, out var ready)) return ready;

        // One request does the work. The others wait and reuse the result.
        var gate = _locks.GetOrAdd(width, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (_renditions.TryGetValue(width, out ready)) return ready;
            var bytes = Resize(Original, width);
            var etag = new EntityTagHeaderValue($"\"{Convert.ToHexString(SHA256.HashData(bytes))[..16]}\"");
            Interlocked.Increment(ref _generated);
            return _renditions[width] = (bytes, etag);
        }
        finally { gate.Release(); }
    }

    private static byte[] Resize(byte[] original, int width)
    {
        using var source = SKBitmap.Decode(original);
        var height = source.Height * width / source.Width;
        using var small = source.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var data = small.Encode(SKEncodedImageFormat.Webp, 80);
        return data.ToArray();
    }

    // Generated test image, so the demo contains no user content.
    private static byte[] CreatePhoneScreenshot()
    {
        using var bitmap = new SKBitmap(2400, 2933);
        using var canvas = new SKCanvas(bitmap);
        var random = new Random(1);
        canvas.Clear(SKColors.CornflowerBlue);
        using var paint = new SKPaint { IsAntialias = true };
        for (var i = 0; i < 26_000; i++)
        {
            paint.Color = new SKColor((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), 160);
            canvas.DrawCircle(random.Next(2400), random.Next(2933), random.Next(3, 45), paint);
        }
        canvas.Flush();
        using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }
}
