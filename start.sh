#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BACKEND_PROJECT="$ROOT_DIR/backend/src/IdeaHub.Api"
FRONTEND_DIR="$ROOT_DIR/frontend"
BACKEND_PID=""

cleanup() {
  if [[ -n "${BACKEND_PID}" ]] && kill -0 "${BACKEND_PID}" 2>/dev/null; then
    echo "[MrMind] A encerrar Backend (PID ${BACKEND_PID})..."
    kill "${BACKEND_PID}" 2>/dev/null || true
    wait "${BACKEND_PID}" 2>/dev/null || true
  fi
}
trap cleanup EXIT INT TERM

if ! command -v dotnet >/dev/null 2>&1; then
  echo "Erro: dotnet CLI não encontrado no PATH." >&2
  exit 1
fi

if ! command -v npm >/dev/null 2>&1; then
  echo "Erro: npm não encontrado no PATH." >&2
  exit 1
fi

if [[ ! -d "$FRONTEND_DIR/node_modules" ]]; then
  echo "[MrMind] A instalar dependências do frontend..."
  (cd "$FRONTEND_DIR" && npm install)
fi

echo "[MrMind] A iniciar Backend (.NET + SQLite) em http://localhost:5050 ..."
dotnet run --project "$BACKEND_PROJECT" --launch-profile http &
BACKEND_PID=$!

if command -v curl >/dev/null 2>&1; then
  for _ in $(seq 1 30); do
    if ! kill -0 "$BACKEND_PID" 2>/dev/null; then
      echo "Erro: o backend terminou inesperadamente." >&2
      exit 1
    fi
    if curl -fsS "http://localhost:5050/health" >/dev/null 2>&1; then
      echo "[MrMind] Backend pronto em http://localhost:5050 (Swagger: /swagger)"
      break
    fi
    sleep 0.5
  done
fi

echo "[MrMind] A iniciar Frontend (Angular) em http://localhost:4200 ..."
echo "[MrMind] Prima Ctrl+C para parar ambos os serviços."
(cd "$FRONTEND_DIR" && npm start)
