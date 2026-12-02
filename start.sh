#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
BACKEND_DIR="$SCRIPT_DIR/backend/AkademikAPI"
FRONTEND_DIR="$SCRIPT_DIR/frontend/AkademikUI"

BACKEND_PID=""

cleanup() {
    echo ""
    echo "Zatrzymywanie aplikacji..."
    if [ -n "$BACKEND_PID" ] && kill -0 "$BACKEND_PID" 2>/dev/null; then
        pkill -P "$BACKEND_PID" 2>/dev/null || true
        kill "$BACKEND_PID" 2>/dev/null || true
        wait "$BACKEND_PID" 2>/dev/null || true
    fi
    echo "Zatrzymano."
}

trap cleanup EXIT INT TERM

if ! command -v dotnet >/dev/null 2>&1; then
    echo "Błąd: nie znaleziono polecenia 'dotnet'." >&2
    exit 1
fi

if ! command -v npm >/dev/null 2>&1; then
    echo "Błąd: nie znaleziono polecenia 'npm'." >&2
    exit 1
fi

if [ ! -d "$FRONTEND_DIR/node_modules" ]; then
    echo "Instalowanie zależności frontendu (npm install)..."
    (cd "$FRONTEND_DIR" && npm install)
fi

echo "Uruchamianie backendu (.NET API -> http://localhost:5084)..."
(cd "$BACKEND_DIR" && dotnet run --launch-profile http) &
BACKEND_PID=$!

echo "Oczekiwanie na uruchomienie backendu..."
for _ in $(seq 1 40); do
    if ! kill -0 "$BACKEND_PID" 2>/dev/null; then
        echo "Błąd: backend zakończył działanie przedwcześnie." >&2
        exit 1
    fi
    if curl -s -o /dev/null "http://localhost:5084/api/faultreports/queue"; then
        break
    fi
    sleep 0.5
done

echo ""
echo "=================================================="
echo "  AKAnet uruchomiony!"
echo "  Frontend: http://localhost:5173"
echo "  Backend:  http://localhost:5084"
echo "  Scalar:   http://localhost:5084/scalar/v1"
echo "  Naciśnij Ctrl+C, aby zatrzymać oba serwery."
echo "=================================================="
echo ""

cd "$FRONTEND_DIR"
npm run dev -- --port 5173
