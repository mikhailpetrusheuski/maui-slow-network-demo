# Usage: .\demo.ps1 start | size | cache | herd | dns | stop
param([Parameter(Mandatory)][ValidateSet('start','size','cache','herd','dns','stop')][string]$Step)
$base = 'http://localhost:8080'

function Start-Demo {
    docker rm -f net-demo 2>$null | Out-Null
    docker run -d --rm --name net-demo -p 127.0.0.1:8080:8080 net-demo | Out-Null
    foreach ($i in 1..40) { curl.exe -sf -o NUL "$base/stats"; if ($LASTEXITCODE -eq 0) { return }; Start-Sleep -Milliseconds 250 }
    throw 'The demo did not start.'
}

switch ($Step) {
    'start' { docker build -q -t net-demo $PSScriptRoot; Start-Demo; 'ready' }
    'size'  {
        'Network limited to 100 KB per second'
        curl.exe -s -o NUL --limit-rate 100K -w 'before: %{size_download} bytes in %{time_total} s\n' "$base/before/cover"
        curl.exe -s -o NUL --limit-rate 100K -w 'after:  %{size_download} bytes in %{time_total} s\n' "$base/after/cover?w=360"
    }
    'cache' {
        $etag = (curl.exe -s -D - -o NUL "$base/after/cover?w=360" | Select-String '^ETag: (.+)$').Matches[0].Groups[1].Value.Trim()
        "ETag from the first response: $etag"
        # The ETag goes through a file, because quoting differs between PowerShell versions.
        $file = New-TemporaryFile
        "If-None-Match: $etag" | Set-Content $file
        curl.exe -s -o NUL -H "@$file" -w 'after,  second request: HTTP %{http_code}, %{size_download} bytes\n' "$base/after/cover?w=360"
        curl.exe -s -o NUL -H "@$file" -w 'before, second request: HTTP %{http_code}, %{size_download} bytes\n' "$base/before/cover"
        Remove-Item $file
    }
    'herd'  {
        Start-Demo   # restart, so the image is not generated yet
        curl.exe -s --parallel --parallel-immediate --parallel-max 20 -o NUL "$base/after/cover?w=360&n=[1-20]"
        '20 requests at the same time'
        curl.exe -s "$base/stats"
    }
    'dns'   {
        '--- DNS works'; docker run --rm net-demo dns
        ''; '--- DNS does not answer'; docker run --rm --dns 192.0.2.1 net-demo dns
    }
    'stop'  { docker stop net-demo | Out-Null; 'stopped' }
}
