#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

echo "Starting ASP.NET Core API (http://localhost:5126)..."
dotnet run --project "$ROOT_DIR/backend/src/Inventory.API/Inventory.API.csproj" --launch-profile http &
API_PID=$!

echo "Starting Vite Frontend (http://localhost:5173)..."
(cd "$ROOT_DIR/frontend" && npm run dev) &
WEB_PID=$!

cleanup() {
  kill "$API_PID" "$WEB_PID" 2>/dev/null || true
}
trap cleanup EXIT INT TERM

echo "Backend Swagger: http://localhost:5126/swagger"
echo "Frontend App:    http://localhost:5173"
wait
