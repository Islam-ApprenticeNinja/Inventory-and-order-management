#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

echo "==> Restoring .NET tools and backend dependencies..."
cd "$ROOT_DIR/backend"
dotnet tool restore
dotnet restore InventoryManagement.slnx
dotnet build InventoryManagement.slnx

echo "==> Installing frontend npm dependencies..."
cd "$ROOT_DIR/frontend"
npm install
npm run build

echo ""
echo "Setup complete!"
echo "SQLite database initialization runs automatically on first backend launch."
echo "Run ./scripts/start.sh to launch both backend and frontend."
