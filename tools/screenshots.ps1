# Amerika Kamara Fırın ekran görüntülerini demo veriyle docs\screenshots klasörüne alır.
# Geliştirici aracı: tools\ klasörü CI'da derlenmez, kurulum paketine ve release'e girmez.
# PLC'ye bağlanmaz, hiçbir şey yazmaz: tüm değerler uydurma demo değerlerdir; dosyalar %TEMP% altındaki çıktı klasörüne yazılır.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'docs\screenshots'
$bin = Join-Path $env:TEMP 'myg-screenshots\AmerikaKamaraFirin'

dotnet build (Join-Path $PSScriptRoot 'Screenshots\Screenshots.csproj') -c Release -o $bin --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Derleme başarısız' }
& (Join-Path $bin 'AmerikaKamaraFirin.Screenshots.exe') $out
if ($LASTEXITCODE -ne 0) { throw 'Ekran görüntüsü alınamadı' }
Remove-Item (Join-Path $env:TEMP 'myg-screenshots\AmerikaKamaraFirin-demo-veri') -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Ekran görüntüleri: $out"
