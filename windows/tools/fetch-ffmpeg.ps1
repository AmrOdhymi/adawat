#!/usr/bin/env pwsh
# Downloads the ffmpeg and ffprobe that ship with Adawat for Windows: BtbN's GPL builds of FFmpeg 8.1
# (redistributable, no nonfree parts), pinned to one build so every release carries the same binaries.
# If GitHub has rotated the pinned release out of its downloads, the newest 8.1 GPL build is fetched
# instead, so packaging an installer never fails for a missing download.
#   windows/tools/fetch-ffmpeg.ps1   -> windows/build/ffmpeg/{win-arm64,win-x64}/{ffmpeg,ffprobe}.exe
[CmdletBinding()]
param(
    [ValidateSet('win-arm64', 'win-x64')]
    [string[]]$Runtime = @('win-arm64', 'win-x64'),
    [string]$Tag = 'autobuild-2026-12-18-12-47',
    [string]$Version = 'n8.1.4-43-gfc652537fd',
    [string]$Repo = 'FFmpeg-Builds/FFmpeg-Builds'
)

$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $out = Join-Path (Get-Location) 'build/ffmpeg'
    New-Item -ItemType Directory -Force -Path $out | Out-Null

    $archNames = @{ 'win-arm64' = 'winarm64'; 'win-x64' = 'win64' }
    $pinnedHashes = @{
        'win-arm64' = 'd4625601ed67b10d149ed6bb86d82d6ceb616d27ae2830fd6af3e952222d9e83'
        'win-x64'   = 'f7127b252fbcc3459b98633a28f674afd6ba5501ce30e16e3cedb47890dabc30'
    }
    $checksums = @()

    Add-Type -AssemblyName System.IO.Compression.FileSystem

    function Save-Download([string]$url, [string]$dest) {
        $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
        if ($curl) {
            for ($attempt = 1; $attempt -le 20; $attempt++) {
                & $curl.Source --location --fail --show-error --silent --connect-timeout 30 --max-time 180 --continue-at - --output $dest $url
                if ($LASTEXITCODE -eq 0) { return }
                if ($LASTEXITCODE -eq 22) { throw "HTTP error: $url" }
                if (-not (Test-Path $dest) -or (Get-Item $dest).Length -eq 0) {
                    Remove-Item $dest -Force -ErrorAction SilentlyContinue
                }
                Start-Sleep -Seconds 3
            }
            throw "Download failed after retries: $url"
        }
        Invoke-WebRequest -Uri $url -OutFile $dest -UseBasicParsing
    }

    foreach ($rid in $Runtime) {
        $arch = $archNames[$rid]
        $zipName = "ffmpeg-$Version-$arch-gpl-8.1.zip"
        $zip = Join-Path $out $zipName
        $sourceName = $zipName
        $isPinned = $true

        if ((Test-Path $zip) -and $pinnedHashes[$rid] -notmatch '^PENDING' -and
            (Get-FileHash -Algorithm SHA256 $zip).Hash.ToLowerInvariant() -ne $pinnedHashes[$rid]) {
            Write-Host "Cached $zipName failed its checksum; downloading again..."
            Remove-Item $zip -Force
        }

        if (-not (Test-Path $zip)) {
            $pinnedUrl = "https://github.com/$Repo/releases/download/$Tag/$zipName"
            Write-Host "Downloading $zipName..."
            try {
                Save-Download $pinnedUrl $zip
            }
            catch {
                if (Test-Path $zip) { Remove-Item $zip -Force -ErrorAction SilentlyContinue }
                Write-Host "Pinned FFmpeg release is no longer available; fetching the latest 8.1 GPL build..."
                $sourceName = "ffmpeg-n8.1-latest-$arch-gpl-8.1.zip"
                $latestUrl = "https://github.com/$Repo/releases/latest/download/$sourceName"
                $isPinned = $false
                Save-Download $latestUrl $zip
            }
        }

        $hash = (Get-FileHash -Algorithm SHA256 $zip).Hash.ToLowerInvariant()
        if ($isPinned -and $pinnedHashes[$rid] -notmatch '^PENDING' -and $hash -ne $pinnedHashes[$rid]) {
            Remove-Item $zip -Force -ErrorAction SilentlyContinue
            throw "Checksum mismatch for $zipName (got $hash)."
        }
        $checksums += "$hash  $sourceName"

        $target = Join-Path $out $rid
        if (Test-Path $target) { Remove-Item $target -Recurse -Force }
        New-Item -ItemType Directory -Force -Path $target | Out-Null

        $archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
        try {
            foreach ($name in 'ffmpeg.exe', 'ffprobe.exe') {
                $entry = $archive.Entries |
                    Where-Object { $_.FullName -match "(^|/)bin/$([regex]::Escape($name))$" } |
                    Select-Object -First 1
                if (-not $entry) { throw "$name was not found in $sourceName" }
                [System.IO.Compression.ZipFileExtensions]::ExtractToFile(
                    $entry, (Join-Path $target $name), $true)
            }

            $license = $archive.Entries |
                Where-Object { $_.Name -eq 'LICENSE.txt' } |
                Select-Object -First 1
            if (-not $license) { throw "LICENSE.txt was not found in $sourceName" }
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile(
                $license, (Join-Path $target 'LICENSE.txt'), $true)
        }
        finally {
            $archive.Dispose()
        }

        # The installed binaries are all the build needs; keeping ~200 MB zips around fills small disks.
        Remove-Item $zip -Force -ErrorAction SilentlyContinue

        Write-Host "Ready: $target"
    }

    $checksums | Set-Content (Join-Path $out 'SOURCES.sha256') -Encoding ASCII
    Get-Content (Join-Path $out 'SOURCES.sha256')
}
finally {
    Pop-Location
}
