# MAUI Slow Network Demo

A small .NET 10 demo of three changes that help a mobile app on slow networks: right-sized images, caching with an ETag, and a DNS fallback that still works when DNS does not.

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/)

Read the write-up: [What It Took to Make a Mobile App Usable on the World's Worst Networks, Without Buying Anything](https://medium.com/@mikhail.petrusheuski/what-it-took-to-make-a-mobile-app-usable-on-the-worlds-worst-networks-without-buying-anything-3a81cb1d15ea).

This is the server and network code only, reduced to the ideas from the article. It is not a .NET MAUI app and not the production code.

## Run it

You need Docker and PowerShell on Windows. The script calls `curl.exe`, which is part of Windows.

```powershell
.\demo.ps1 start
.\demo.ps1 size
.\demo.ps1 cache
.\demo.ps1 herd
.\demo.ps1 dns
.\demo.ps1 stop
```

| Step | What it shows | Result on my machine |
| --- | --- | --- |
| `size` | The original image and a 360-pixel WebP, both at 100 KB per second | 1.6 MB in 16.2 s, 52 KB in 0.7 s |
| `cache` | A second request with `If-None-Match` | 304 and 0 bytes; without an ETag, the full 1.6 MB again |
| `herd` | 20 requests at once for an image that does not exist yet | The image is generated once |
| `dns` | A DNS-over-HTTPS fallback in a container where DNS does not answer | The plain `HttpClient` fails, the one with pinned addresses works |

On Linux or macOS, the DNS step is:

```bash
docker build -t net-demo .
docker run --rm net-demo dns
docker run --rm --dns 192.0.2.1 net-demo dns
```

## What is here

| Path | Purpose |
| --- | --- |
| `Program.cs` | The "before" and "after" endpoints and their cache headers |
| `Covers.cs` | Resizes with SkiaSharp, allows three widths, and generates each one once |
| `DnsDemo.cs` | The fallback that needs DNS, and the version that uses `SocketsHttpHandler.ConnectCallback` |
| `demo.ps1` | Runs each step |

## Before you copy it

- The test image is generated, so your sizes will differ.
- Images are kept in memory here. A real service should store them and return the original if resizing fails.
- Use `immutable` only when the content behind a URL never changes.
- In a .NET MAUI app, check that your `HttpClient` uses `SocketsHttpHandler`. The default on Android and iOS can be a native handler, which has no `ConnectCallback`.
- Public DNS addresses can be blocked on some networks. Test on a real device and a real network.
