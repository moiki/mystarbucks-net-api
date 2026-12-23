#!/usr/bin/env bash
# Levanta la API en Development y luego el frontend, abriendo el navegador en la URL del frontend (no en Scalar).
set -euo pipefail

cd "$(dirname "$0")"

API_PORT=5100
WEB_PORT=5173
API_PROJECT="src/Starbucks.Api"
WEB_DIR="src/Starbucks.Web"
API_URL="http://localhost:$API_PORT"
WEB_URL="http://localhost:$WEB_PORT"

export ASPNETCORE_ENVIRONMENT=Development

cleanup_port() {
  local port="$1"
  local pids
  pids=$(lsof -nP -tiTCP:"$port" -sTCP:LISTEN 2>/dev/null || true)
  if [ -n "$pids" ]; then
    echo "    Cerrando procesos en puerto $port"
    echo "$pids" | while read -r pid; do
      [ -n "$pid" ] || continue
      kill "$pid" 2>/dev/null || true
    done
    sleep 1
  fi
}

cleanup() {
  echo ""
  echo "==> Deteniendo aplicación..."
  if [ -n "${WEB_PID:-}" ] && kill -0 "$WEB_PID" 2>/dev/null; then
    kill "$WEB_PID" 2>/dev/null || true
  fi
  if [ -n "${API_PID:-}" ] && kill -0 "$API_PID" 2>/dev/null; then
    kill "$API_PID" 2>/dev/null || true
  fi
  # Por si dotnet watch/run dejó hijos.
  pkill -f "dotnet .*--project $API_PROJECT" 2>/dev/null || true
}
trap cleanup EXIT INT TERM

echo "==> Limpiando puertos anteriores"
cleanup_port "$API_PORT"
cleanup_port "$WEB_PORT"

echo "==> Levantando API en Development ($API_URL)"
# --no-launch-profile evita abrir Scalar (el perfil http tiene launchBrowser=true).
dotnet run --project "$API_PROJECT" --no-launch-profile --urls "$API_URL" > /tmp/starbucks-api-runapp.log 2>&1 &
API_PID=$!

echo "    Esperando a que la API responda..."
API_READY=0
for _ in $(seq 1 60); do
  if ! kill -0 "$API_PID" 2>/dev/null; then
    echo "    ❌ La API terminó antes de estar lista. Log:"
    tail -n 40 /tmp/starbucks-api-runapp.log || true
    exit 1
  fi
  if curl -sf -o /dev/null "$API_URL/openapi/v1.json"; then
    API_READY=1
    break
  fi
  sleep 1
done

if [ "$API_READY" -ne 1 ]; then
  echo "    ❌ La API no respondió a tiempo. Log:"
  tail -n 40 /tmp/starbucks-api-runapp.log || true
  exit 1
fi
echo "    API lista."

echo "==> Levantando frontend ($WEB_URL)"
(
  cd "$WEB_DIR"
  pnpm dev --host 127.0.0.1 --port "$WEB_PORT" --strictPort
) > /tmp/starbucks-web-runapp.log 2>&1 &
WEB_PID=$!

echo "    Esperando a que el frontend responda..."
WEB_READY=0
for _ in $(seq 1 60); do
  if ! kill -0 "$WEB_PID" 2>/dev/null; then
    echo "    ❌ El frontend terminó antes de estar listo. Log:"
    tail -n 40 /tmp/starbucks-web-runapp.log || true
    exit 1
  fi
  if curl -sf -o /dev/null "$WEB_URL"; then
    WEB_READY=1
    break
  fi
  sleep 1
done

if [ "$WEB_READY" -ne 1 ]; then
  echo "    ❌ El frontend no respondió a tiempo. Log:"
  tail -n 40 /tmp/starbucks-web-runapp.log || true
  exit 1
fi
echo "    Frontend listo."

echo "==> Abriendo navegador en $WEB_URL"
if command -v open >/dev/null 2>&1; then
  open "$WEB_URL"
elif command -v xdg-open >/dev/null 2>&1; then
  xdg-open "$WEB_URL"
else
  echo "    No se encontró comando para abrir el navegador. Abre manualmente: $WEB_URL"
fi

echo ""
echo "App corriendo:"
echo "  API:      $API_URL"
echo "  Frontend: $WEB_URL"
echo ""
echo "Presiona Ctrl+C para detener ambos procesos."

wait "$WEB_PID" "$API_PID"
