if (args is ["dns"]) return await DnsDemo.RunAsync();

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddSingleton<Covers>();
var app = builder.Build();

// Before: the original upload, one hour of caching, no validator.
app.MapGet("/before/cover", (Covers covers, HttpResponse response) =>
{
    response.Headers.CacheControl = "max-age=3600";
    return Results.Bytes(covers.Original, "image/jpeg");
});

// After: a small WebP, cached for a year, with an ETag.
app.MapGet("/after/cover", async (int? w, Covers covers, HttpContext http) =>
{
    var (bytes, etag) = await covers.GetRenditionAsync(w ?? 360, http.RequestAborted);
    http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    return Results.Bytes(bytes, "image/webp", entityTag: etag);
});

app.MapGet("/stats", (Covers covers) => $"images generated: {covers.Generated}\n");
app.Run();
return 0;
