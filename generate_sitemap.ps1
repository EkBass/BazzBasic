# Run as: powershell -ExecutionPolicy Bypass -File generate_sitemap.ps1
$base    = "https://ekbass.github.io/BazzBasic/"
$root    = Join-Path $PSScriptRoot "docs"
$ErrorActionPreference = 'Stop'
# Only published HTML pages belong in the sitemap.
$pages = @('index.html', 'BazzBasic-Manual.html', 'communities.html',
           'examples.html', 'gallery.html', 'news.html', 'start.html')
$entries = foreach ($page in $pages) {
    $file = Get-Item -LiteralPath (Join-Path $root $page)
    $url = if ($page -eq 'index.html') { $base } else { $base + $page }
    [pscustomobject]@{ Loc = $url; Mod = $file.LastWriteTime }
}

$sb = [System.Text.StringBuilder]::new()
[void]$sb.AppendLine('<?xml version="1.0" encoding="UTF-8"?>')
[void]$sb.AppendLine('<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">')
foreach ($e in $entries) {
    $loc = [System.Security.SecurityElement]::Escape($e.Loc)
    [void]$sb.AppendLine('  <url>')
    [void]$sb.AppendLine("    <loc>$loc</loc>")
    [void]$sb.AppendLine("    <lastmod>$($e.Mod.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture))</lastmod>")
    [void]$sb.AppendLine('  </url>')
}
[void]$sb.AppendLine('</urlset>')

# UTF-8 without BOM, LF line endings
[System.IO.File]::WriteAllText("$root\sitemap.xml", $sb.ToString().Replace([Environment]::NewLine, [string][char]10), [System.Text.UTF8Encoding]::new($false))
Write-Host "sitemap.xml: $($entries.Count) URLs"