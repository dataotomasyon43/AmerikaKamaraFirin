# Kullanım kılavuzu resimlerini (TR ve EN, modern ve klasik) demo veriyle AmerikaKamaraFirin\Kilavuz\img klasörüne alır.
# Geliştirici aracı. PLC'ye bağlanmaz, hiçbir şey yazmaz: değerler uydurma, demo dosyaları %TEMP% altındaki çıktı klasöründe kalır.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'AmerikaKamaraFirin\Kilavuz\img'
$bin = Join-Path $env:TEMP 'myg-screenshots\AmerikaKamaraFirin-kilavuz'

dotnet build (Join-Path $PSScriptRoot 'Screenshots\Screenshots.csproj') -c Release -o $bin --nologo -v q -clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { throw 'Derleme başarısız' }
foreach ($kultur in 'tr-TR', 'en-US') {
    & (Join-Path $bin 'AmerikaKamaraFirin.Screenshots.exe') --kilavuz $out $kultur | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Kılavuz resimleri alınamadı ($kultur)" }
}
Write-Host "Kılavuz resimleri: $out"
