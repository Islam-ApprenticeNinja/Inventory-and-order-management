$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

Write-Host "Starting ASP.NET Core API (http://localhost:5126) and Vite Frontend (http://localhost:5173)..." -ForegroundColor Cyan

$apiProc = Start-Process -FilePath "dotnet" `
    -ArgumentList "run --project `"$root\backend\src\Inventory.API\Inventory.API.csproj`" --launch-profile http" `
    -PassThru

$webProc = Start-Process -FilePath "npm" `
    -ArgumentList "run dev" `
    -WorkingDirectory (Join-Path $root "frontend") `
    -PassThru

Write-Host "Backend Swagger: http://localhost:5126/swagger" -ForegroundColor Green
Write-Host "Frontend App:    http://localhost:5173" -ForegroundColor Green
Write-Host "Press Enter to stop both servers..."

try {
    [void][System.Console]::ReadLine()
} finally {
    if ($apiProc -and -not $apiProc.HasExited) { Stop-Process -Id $apiProc.Id -Force -ErrorAction SilentlyContinue }
    if ($webProc -and -not $webProc.HasExited) { Stop-Process -Id $webProc.Id -Force -ErrorAction SilentlyContinue }
}
