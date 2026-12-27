using System.Net;
using System.Net.Sockets;

public static class DnsDemo
{
    private const string Query = "https://cloudflare-dns.com/dns-query?name=example.com&type=A";

    private static readonly Dictionary<string, IPAddress[]> ProviderAddresses = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cloudflare-dns.com"] = [IPAddress.Parse("1.1.1.1"), IPAddress.Parse("1.0.0.1")]
    };

    public static async Task<int> RunAsync()
    {
        await TryAsync("1. Phone's own DNS     ", async ct => string.Join(", ", (await Dns.GetHostAddressesAsync("example.com", ct)).Take(1)));

        using var plain = new HttpClient();
        await TryAsync("2. Fallback, first try ", ct => AskAsync(plain, ct));

        using var pinned = new HttpClient(new SocketsHttpHandler { ConnectCallback = ConnectAsync });
        await TryAsync("3. Fallback, repaired  ", ct => AskAsync(pinned, ct));
        return 0;
    }

    // Replaces only the TCP connect. The URL, SNI, Host header and certificate check stay the same.
    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken ct)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            if (ProviderAddresses.TryGetValue(context.DnsEndPoint.Host, out var addresses))
                await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, ct);
            else
                await socket.ConnectAsync(context.DnsEndPoint, ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch { socket.Dispose(); throw; }
    }

    private static async Task<string> AskAsync(HttpClient client, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Query);
        request.Headers.Accept.ParseAdd("application/dns-json");
        using var response = await client.SendAsync(request, ct);
        return $"HTTP {(int)response.StatusCode}, {(await response.Content.ReadAsStringAsync(ct)).Length} bytes of DNS answer";
    }

    private static async Task TryAsync(string name, Func<CancellationToken, Task<string>> action)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try { Console.WriteLine($"{name} OK    {await action(cts.Token)}"); }
        catch (Exception e) { Console.WriteLine($"{name} FAIL  {(e is OperationCanceledException ? "timed out" : e.GetBaseException().Message)}"); }
    }
}
