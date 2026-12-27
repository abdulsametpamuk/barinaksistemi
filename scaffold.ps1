# Veritabanından EF Core modellerini yeniden üretir (Database-First) ve
# scaffold'un iki bilinen hatasını düzeltir. Şema değişince bunu çalıştırın:
#     powershell -ExecutionPolicy Bypass -File .\scaffold.ps1
#
# Düzeltmeler:
#  1) "cins" tablosu İngilizce tekilleştirme yüzünden "Cin" sınıfı oluyor -> "Cins".
#  2) basvuru.uq_basvuru_tek_onay FİLTRELİ unique index'i yüzünden EF, Hayvan-Basvuru
#     ilişkisini 1-1 sanıyor. Gerçekte 1-N (bir hayvana çok başvuru) -> düzeltilir.

$ErrorActionPreference = 'Stop'
$proje = Join-Path $PSScriptRoot 'src\BarinakApp'
Push-Location $proje
try {
    # Release ile derlenir: Debug'da çalışan uygulama dosyaları kilitlese de scaffold çalışır.
    dotnet ef dbcontext scaffold "Name=ConnectionStrings:DefaultConnection" `
        Npgsql.EntityFrameworkCore.PostgreSQL `
        -o Models -c AppDbContext --context-dir Data `
        --namespace BarinakApp.Models --context-namespace BarinakApp.Data `
        --no-onconfiguring --force --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'Scaffold başarısız.' }

    $utf8 = New-Object System.Text.UTF8Encoding($true)
    function Edit-Dosya($yol, [scriptblock]$donustur) {
        $icerik = [IO.File]::ReadAllText($yol)
        $yeni = & $donustur $icerik
        [IO.File]::WriteAllText($yol, $yeni, $utf8)
    }

    # 1) Cin -> Cins
    if (Test-Path 'Models\Cin.cs') {
        Move-Item 'Models\Cin.cs' 'Models\Cins.cs' -Force
    }
    Get-ChildItem Models\*.cs, Data\*.cs | ForEach-Object {
        Edit-Dosya $_.FullName { param($s) $s -replace '\bCin\b', 'Cins' }
    }

    # 2) Hayvan-Basvuru: 1-1 -> 1-N
    Edit-Dosya (Resolve-Path 'Models\Hayvan.cs') {
        param($s)
        $s -replace 'public virtual Basvuru\? Basvuru \{ get; set; \}',
                    'public virtual ICollection<Basvuru> Basvurus { get; set; } = new List<Basvuru>();'
    }
    Edit-Dosya (Resolve-Path 'Data\AppDbContext.cs') {
        param($s)
        $s = $s -replace 'HasOne\(d => d\.Hayvan\)\.WithOne\(p => p\.Basvuru\)',
                         'HasOne(d => d.Hayvan).WithMany(p => p.Basvurus)'
        $s -replace 'HasForeignKey<Basvuru>\(d => d\.HayvanId\)', 'HasForeignKey(d => d.HayvanId)'
    }

    # Kontrol: düzeltmeler uygulanmış olmalı
    $ctx = [IO.File]::ReadAllText((Resolve-Path 'Data\AppDbContext.cs'))
    if ($ctx -match 'WithOne\(p => p\.Basvuru\)' -or $ctx -match '\bCin\b') {
        throw 'Düzeltmeler uygulanamadı; scaffold çıktısı değişmiş olabilir, scaffold.ps1 güncellenmeli.'
    }
    Write-Host 'Scaffold + düzeltmeler tamam.' -ForegroundColor Green
}
finally { Pop-Location }
