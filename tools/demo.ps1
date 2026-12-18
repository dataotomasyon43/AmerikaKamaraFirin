# Amerika Kamara Fırın arayüzünü uydurma verilerle canlı açar (demo). PLCye BAĞLANMAZ, hiçbir şey yazmaz.
# Sağdaki "Demo kontrol" penceresinden başlat / duraklat / sıfırla; pencere kapanınca demo biter.
$ErrorActionPreference = Stop
$bin = Join-Path $env:TEMP myg-demo\AmerikaKamaraFirin
dotnet build (Join-Path $PSScriptRoot Screenshots\Screenshots.csproj) -c Release -o $bin --nologo -v q
if ($LASTEXITCODE -ne 0) { throw Derleme başarısız }
Start-Process (Join-Path $bin AmerikaKamaraFirin.Screenshots.exe) -ArgumentList --canli -WorkingDirectory $bin
