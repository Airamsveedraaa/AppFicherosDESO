$ErrorActionPreference = "Stop"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "   GENERANDO RELEASE - SIMULADOR FICHEROS " -ForegroundColor Cyan
Write-Host "========================================="
Write-Host ""

# Configuracion
$Version     = "1.0.0"
$ProjectRoot = Resolve-Path "$PSScriptRoot\.."
$Project     = "$ProjectRoot\FileSystemVisualizer\FileSystemVisualizer.csproj"
$PublishDir  = "$ProjectRoot\FileSystemVisualizer\bin\Release\net9.0-windows\win-x64\publish"
$OutputDir   = "$ProjectRoot\Release_Build"
$AppDir      = "$OutputDir\SimuladorFicheros"
$ZipPath     = "$OutputDir\SimuladorFicheros_v$Version.zip"

# 1. Limpiar releases anteriores
if (Test-Path $OutputDir) {
    Write-Host "[-] Limpiando directorio de salida anterior..." -ForegroundColor Yellow
    Remove-Item -Recurse -Force $OutputDir
}
if (Test-Path $PublishDir) { Remove-Item -Recurse -Force $PublishDir }
New-Item -ItemType Directory -Force -Path $AppDir | Out-Null

# 2. Tests (si fallan, no se publica)
Write-Host "[*] Ejecutando tests..." -ForegroundColor Green
dotnet test "$ProjectRoot\FileSystemVisualizer.Tests" --nologo -v q
if ($LASTEXITCODE -ne 0) { Write-Error "Los tests fallan: no se genera la release."; exit $LASTEXITCODE }

# 3. Publicar: un unico .exe autocontenido (no hace falta instalar .NET)
Write-Host "[*] Publicando el ejecutable (Release, win-x64, autocontenido)..." -ForegroundColor Green
dotnet publish $Project -c Release --nologo
if ($LASTEXITCODE -ne 0) { Write-Error "Fallo en la publicacion."; exit $LASTEXITCODE }

$Exe = "$PublishDir\SimuladorFicheros.exe"
if (-not (Test-Path $Exe)) { Write-Error "No se encuentra el .exe en $Exe"; exit 1 }

# 4. Montar la carpeta de la release
Write-Host "[*] Copiando ejecutable, guias e instalador..." -ForegroundColor Green
Copy-Item $Exe $AppDir
Copy-Item "$ProjectRoot\scripts\Setup.bat" "$AppDir\INSTALAR (Crear Acceso Directo).bat"
Copy-Item "$ProjectRoot\GUIA_DE_USUARIO.md" $AppDir -ErrorAction SilentlyContinue
Copy-Item "$ProjectRoot\GUIA_RAPIDA.md" $AppDir -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path "$AppDir\docs\img" | Out-Null
Copy-Item "$ProjectRoot\docs\img\*" "$AppDir\docs\img" -ErrorAction SilentlyContinue

# 5. ZIP
Write-Host "[*] Comprimiendo en ZIP: $ZipPath" -ForegroundColor Green
Start-Sleep -Seconds 2
Compress-Archive -Path "$AppDir\*" -DestinationPath $ZipPath -Force

$sizeMb = [math]::Round((Get-Item $Exe).Length / 1MB, 1)
Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host " [EXITO] Ejecutable: $AppDir\SimuladorFicheros.exe ($sizeMb MB)" -ForegroundColor Cyan
Write-Host " [EXITO] Paquete:    $ZipPath" -ForegroundColor Cyan
Write-Host "========================================="
Write-Host "Para compartirlo: sube el ZIP a Releases de GitHub. Quien lo descargue solo tiene que:"
Write-Host "1. Descomprimirlo."
Write-Host "2. Abrir SimuladorFicheros.exe (o ejecutar el .bat para tener el icono en el escritorio)."
if (-not $env:NO_EXPLORER) { explorer $OutputDir }
