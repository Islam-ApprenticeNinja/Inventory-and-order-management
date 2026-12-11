$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

Write-Host "==> Restoring .NET tools and backend dependencies..." -ForegroundColor Cyan
Push-Location (Join-Path $root "backend")
dotnet tool restore
dotnet restore InventoryManagement.slnx
dotnet build InventoryManagement.slnx
Pop-Location

Write-Host "==> Installing frontend npm dependencies..." -ForegroundColor Cyan
Push-Location (Join-Path $root "frontend")
npm install
npm run build
Pop-Location

Write-Host ""
Write-Host "Setup complete!" -ForegroundColor Green
Write-Host "Database initialization (SQLite + EF Core migrations + demo seed) runs automatically on first API launch."
Write-Host "Run .\scripts\start.ps1 to launch both backend and frontend."
