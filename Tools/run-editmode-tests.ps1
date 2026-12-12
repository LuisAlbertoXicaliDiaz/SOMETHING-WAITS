# Compila el proyecto y ejecuta tests en modo batch.
# Uso:
#   powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1                    (EditMode)
#   powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1 -Platform PlayMode
#   powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1 -BuildPrototypeAssets
#   powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1 -Platform PlayMode -Graphics   (incluye los tests de imagen)
#   ... -Filter FlashlightVisualTests   (solo los tests cuyo nombre coincida)
# Requisito: el proyecto NO debe estar abierto en el Editor.
param(
    [ValidateSet("EditMode", "PlayMode")]
    [string]$Platform = "EditMode",
    [switch]$BuildPrototypeAssets,
    [switch]$Graphics,
    [string]$Filter = "",
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$tag = $Platform.ToLower()
$results = Join-Path $root "TestResults\$tag.xml"
$log = Join-Path $root "BuildLogs\$tag.log"
New-Item -ItemType Directory -Force (Split-Path $results), (Split-Path $log) | Out-Null
if (Test-Path $results) { Remove-Item $results }

if (-not (Test-Path $UnityPath)) { Write-Error "No se encuentra Unity en $UnityPath" }
$lock = Join-Path $root "Temp\UnityLockfile"
if (Test-Path $lock) {
    try { [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None').Close() }
    catch { Write-Error "El proyecto parece abierto en el Editor. Ciérralo y vuelve a intentarlo." }
}

function Test-CompileErrors([string]$logPath) {
    $errors = Select-String -Path $logPath -Pattern "error CS\d+" -ErrorAction SilentlyContinue
    if ($errors) {
        Write-Host "ERRORES DE COMPILACION:" -ForegroundColor Red
        $errors | Select-Object -First 20 | ForEach-Object { Write-Host $_.Line }
        exit 2
    }
}

if ($BuildPrototypeAssets) {
    $buildLog = Join-Path $root "BuildLogs\build-assets.log"
    Write-Host "Regenerando assets del prototipo..."
    # Sin -Wait: Start-Process -Wait esperaría también al servidor de compilación que Unity deja vivo.
    $b = Start-Process -FilePath $UnityPath -PassThru -NoNewWindow -ArgumentList @(
        "-batchmode", "-nographics", "-quit",
        "-projectPath", "`"$root`"",
        "-executeMethod", "SomethingWaits.DebugTools.Editor.PrototypeAssetBuilder.BuildAll",
        "-logFile", "`"$buildLog`""
    )
    $null = $b.Handle  # necesario para que ExitCode esté disponible tras WaitForExit
    $b.WaitForExit()
    Test-CompileErrors $buildLog
    if ($b.ExitCode -ne 0) { Write-Host "Fallo al generar assets (código $($b.ExitCode)). Revisa $buildLog" -ForegroundColor Red; exit 4 }
    Write-Host "Assets regenerados."
}

Write-Host "Ejecutando tests $Platform (puede tardar varios minutos)..."
$testArgs = @(
    "-batchmode",
    "-projectPath", "`"$root`"",
    "-runTests", "-testPlatform", $Platform,
    "-testResults", "`"$results`"",
    "-logFile", "`"$log`""
)
if (-not $Graphics) { $testArgs += "-nographics" }
if ($Filter) { $testArgs += @("-testFilter", "`"$Filter`"") }
$p = Start-Process -FilePath $UnityPath -PassThru -NoNewWindow -ArgumentList $testArgs
$null = $p.Handle
$p.WaitForExit()

Test-CompileErrors $log
if (-not (Test-Path $results)) {
    Write-Host "No se generaron resultados (código de salida $($p.ExitCode)). Revisa $log" -ForegroundColor Red
    exit 3
}

[xml]$xml = Get-Content $results
$run = $xml.'test-run'
Write-Host ("Resultado: {0} | total {1} | pasan {2} | fallan {3} | omitidos {4}" -f $run.result, $run.total, $run.passed, $run.failed, $run.skipped)
$xml.SelectNodes("//test-case[@result='Failed']") | ForEach-Object {
    Write-Host ("FALLA: {0}`n  {1}" -f $_.fullname, $_.failure.message.'#cdata-section') -ForegroundColor Red
}
exit $p.ExitCode
