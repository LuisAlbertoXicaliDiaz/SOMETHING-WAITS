# Compila el proyecto y ejecuta los tests EditMode en modo batch.
# Uso:  powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1
# Requisito: el proyecto NO debe estar abierto en el Editor.
param(
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$results = Join-Path $root "TestResults\editmode.xml"
$log = Join-Path $root "BuildLogs\editmode.log"
New-Item -ItemType Directory -Force (Split-Path $results), (Split-Path $log) | Out-Null
if (Test-Path $results) { Remove-Item $results }

if (-not (Test-Path $UnityPath)) { Write-Error "No se encuentra Unity en $UnityPath" }
if (Test-Path (Join-Path $root "Temp\UnityLockfile")) {
    try { [IO.File]::Open((Join-Path $root "Temp\UnityLockfile"), 'Open', 'ReadWrite', 'None').Close() }
    catch { Write-Error "El proyecto parece abierto en el Editor. Ciérralo y vuelve a intentarlo." }
}

Write-Host "Ejecutando tests EditMode (puede tardar varios minutos)..."
$p = Start-Process -FilePath $UnityPath -Wait -PassThru -NoNewWindow -ArgumentList @(
    "-batchmode", "-nographics",
    "-projectPath", "`"$root`"",
    "-runTests", "-testPlatform", "EditMode",
    "-testResults", "`"$results`"",
    "-logFile", "`"$log`""
)

$compileErrors = Select-String -Path $log -Pattern "error CS\d+" -ErrorAction SilentlyContinue
if ($compileErrors) {
    Write-Host "ERRORES DE COMPILACION:" -ForegroundColor Red
    $compileErrors | Select-Object -First 20 | ForEach-Object { Write-Host $_.Line }
    exit 2
}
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
