<#
.SYNOPSIS
    Genera un archivo storageState.json con las cookies y localStorage
    de una sesión autenticada, listo para ser usado por:
      - El servidor MCP  (perfil "playwright-auth" en mcp.json)
      - Las pruebas C#   (AuthStateTests.cs)

.DESCRIPTION
    Este script abre un navegador HEADED (visible al usuario) y navega
    al sitio objetivo. Debes hacer login manualmente en los 90 segundos
    que el script espera. Luego guarda la sesión en .auth/storageState.json.

    El archivo storageState.json contiene:
      • Cookies (sesión, autenticación, CSRF tokens)
      • localStorage  
      • sessionStorage

    IMPORTANTE: No subas .auth/ a git. Ya está en .gitignore.

.PARAMETER TargetUrl
    URL del sitio donde harás login manualmente.
    Por defecto usa https://practicetestautomation.com/practice-test-login/
    (usuario: student | contraseña: Password123)

.PARAMETER TimeoutSeconds
    Segundos que el script espera a que hagas login manualmente.
    Por defecto: 90 segundos.

.PARAMETER Browser
    Navegador a usar: chromium, firefox, webkit. Por defecto: chromium.

.EXAMPLE
    .\scripts\New-AuthState.ps1
    
    .\scripts\New-AuthState.ps1 -TargetUrl "https://github.com/login" -TimeoutSeconds 120
    
    .\scripts\New-AuthState.ps1 -TargetUrl "https://app.tuempresa.com/login" -Browser firefox

.NOTES
    Requiere: Node.js + @playwright/mcp instalado (npm install ya lo hizo)
              .NET 8 SDK + proyecto PlaywrightDemo compilado
#>

param(
    [string] $TargetUrl      = "https://practicetestautomation.com/practice-test-login/",
    [int]    $TimeoutSeconds = 90,
    [string] $Browser        = "chromium"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# ─── Rutas ────────────────────────────────────────────────────────────────────
$RepoRoot      = Split-Path $PSScriptRoot -Parent
$AuthDir       = Join-Path $RepoRoot ".auth"
$StateFile     = Join-Path $AuthDir "storageState.json"
$GeneratorPath = Join-Path $RepoRoot "scripts\GenerateAuthState.csx"

Write-Host ""
Write-Host "╔══════════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║         PLAYWRIGHT MCP — GENERADOR DE AUTH STATE            ║" -ForegroundColor Cyan
Write-Host "╚══════════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""
Write-Host "  Sitio:    $TargetUrl"                         -ForegroundColor Yellow
Write-Host "  Archivo:  $StateFile"                         -ForegroundColor Yellow
Write-Host "  Espera:   ${TimeoutSeconds}s para que hagas login manual"  -ForegroundColor Yellow
Write-Host "  Browser:  $Browser"                           -ForegroundColor Yellow
Write-Host ""

# ─── 1. Crear directorio .auth/ ───────────────────────────────────────────────
if (-not (Test-Path $AuthDir)) {
    New-Item -ItemType Directory -Path $AuthDir | Out-Null
    Write-Host "  ✅ Directorio .auth/ creado" -ForegroundColor Green
}

# ─── 2. Crear .gitignore para que .auth/ no se suba a git ────────────────────
$GitignorePath = Join-Path $RepoRoot ".gitignore"
$AuthIgnore    = ".auth/"
if (-not (Test-Path $GitignorePath) -or -not (Get-Content $GitignorePath | Select-String -Pattern [regex]::Escape($AuthIgnore) -Quiet)) {
    Add-Content -Path $GitignorePath -Value "`n# Playwright auth state (contiene cookies/tokens — no subir a git)`n$AuthIgnore"
    Write-Host "  ✅ .auth/ añadido a .gitignore" -ForegroundColor Green
}

# ─── 3. Generar storageState.json usando el proyecto C# ──────────────────────
Write-Host ""
Write-Host "  Abriendo navegador $Browser..." -ForegroundColor Cyan
Write-Host ""

# Usamos dotnet-script o directamente el dll de Playwright
# El script C# que generamos abajo hace todo el trabajo
$DllPath = Join-Path $RepoRoot "PlaywrightDemo\bin\Debug\net8.0\PlaywrightDemo.dll"
if (-not (Test-Path $DllPath)) {
    Write-Host "  🔨 Compilando PlaywrightDemo..." -ForegroundColor Yellow
    Push-Location (Join-Path $RepoRoot "PlaywrightDemo")
    dotnet build -c Debug --nologo -q
    Pop-Location
}

# Corremos el generador inline con PowerShell + Playwright binaries
$GeneratorScript = @"
using Microsoft.Playwright;
using System;
using System.Threading.Tasks;

var playwright = await Playwright.CreateAsync();
var browserType = playwright.$($Browser.Substring(0,1).ToUpper() + $Browser.Substring(1).ToLower());
var browser     = await browserType.LaunchAsync(new() { Headless = false, SlowMo = 100 });
var context     = await browser.NewContextAsync();
var page        = await context.NewPageAsync();

Console.WriteLine("  🌐 Navegando a: $TargetUrl");
await page.GotoAsync("$TargetUrl");
Console.WriteLine("  ⏳ Haz LOGIN en el navegador. Tienes $TimeoutSeconds segundos...");
Console.WriteLine("     (el script guarda la sesión automáticamente cuando termina)");

await Task.Delay(TimeSpan.FromSeconds($TimeoutSeconds));

await context.StorageStateAsync(new() { Path = @"$($StateFile.Replace('\','\\'))" });
Console.WriteLine("  ✅ storageState.json guardado en: $StateFile");

await context.CloseAsync();
await browser.CloseAsync();
"@

# Escribir script temporal
$TempScript = Join-Path $env:TEMP "pw_auth_generator.cs"
Set-Content -Path $TempScript -Value $GeneratorScript -Encoding UTF8

# Ejecutar con dotnet-script si está disponible, de lo contrario guiar al usuario
$hasDotnetScript = Get-Command dotnet-script -ErrorAction SilentlyContinue

if ($hasDotnetScript) {
    Write-Host "  Ejecutando con dotnet-script..." -ForegroundColor Cyan
    dotnet-script $TempScript
} else {
    # Alternativa: usar el runner de C# integrado del proyecto
    Write-Host "  Ejecutando AuthStateGenerator desde el proyecto C#..." -ForegroundColor Cyan
    Push-Location (Join-Path $RepoRoot "PlaywrightDemo")
    dotnet run --project . --configuration Debug -- generate-auth "$TargetUrl" "$StateFile" "$Browser" $TimeoutSeconds
    Pop-Location
}

Remove-Item $TempScript -Force -ErrorAction SilentlyContinue

# ─── 4. Verificar resultado ───────────────────────────────────────────────────
Write-Host ""
if (Test-Path $StateFile) {
    $size    = (Get-Item $StateFile).Length / 1KB
    $content = Get-Content $StateFile | ConvertFrom-Json
    $cookies = $content.cookies.Count
    Write-Host "╔══════════════════════════════════════════════════════════════╗" -ForegroundColor Green
    Write-Host "║                   ✅ AUTH STATE GENERADO                     ║" -ForegroundColor Green
    Write-Host "╚══════════════════════════════════════════════════════════════╝" -ForegroundColor Green
    Write-Host ""
    Write-Host "  Archivo: $StateFile"         -ForegroundColor Green
    Write-Host "  Tamaño:  $([math]::Round($size,1)) KB"   -ForegroundColor Green
    Write-Host "  Cookies: $cookies encontradas"            -ForegroundColor Green
    Write-Host ""
    Write-Host "  SIGUIENTE PASO — usa el perfil autenticado:" -ForegroundColor Cyan
    Write-Host "    • MCP:  servidor 'playwright-auth' en mcp.json"
    Write-Host "    • C#:   dotnet test --filter AuthStateTests"
    Write-Host ""
} else {
    Write-Host "  ⚠️  No se generó storageState.json." -ForegroundColor Red
    Write-Host "      Verifica que hiciste login dentro de los ${TimeoutSeconds}s." -ForegroundColor Red
}
