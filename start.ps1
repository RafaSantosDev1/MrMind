#!/usr/bin/env pwsh
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$BackendProject = Join-Path $RootDir 'backend/src/IdeaHub.Api'
$FrontendDir = Join-Path $RootDir 'frontend'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error 'dotnet CLI não encontrado no PATH. Instala o .NET 8 SDK.'
}

if (-not (Get-Command npm -ErrorAction SilentlyContinue)) {
    Write-Error 'npm não encontrado no PATH. Instala o Node.js.'
}

if (-not (Test-Path (Join-Path $FrontendDir 'node_modules'))) {
    Write-Host '[MrMind] A instalar dependências do frontend...' -ForegroundColor Cyan
    Push-Location $FrontendDir
    try {
        npm install
    }
    finally {
        Pop-Location
    }
}

Write-Host '[MrMind] A iniciar Backend (.NET + SQLite) em http://localhost:5050 ...' -ForegroundColor Cyan
$backendProc = Start-Process -FilePath 'dotnet' `
    -ArgumentList @('run', '--project', $BackendProject, '--launch-profile', 'http') `
    -WorkingDirectory $RootDir `
    -NoNewWindow `
    -PassThru

try {
    $ready = $false
    for ($i = 0; $i -lt 30; $i++) {
        if ($backendProc.HasExited) {
            throw "O backend terminou inesperadamente com código $($backendProc.ExitCode)."
        }

        try {
            $res = Invoke-RestMethod -Uri 'http://localhost:5050/health' -TimeoutSec 2
            if ($res.status -eq 'ok') {
                $ready = $true
                break
            }
        }
        catch {
            Start-Sleep -Milliseconds 500
        }
    }

    if ($ready) {
        Write-Host '[MrMind] Backend pronto em http://localhost:5050 (Swagger: /swagger)' -ForegroundColor Green
    }
    else {
        Write-Warning '[MrMind] Backend ainda a arrancar; a avançar para o frontend...'
    }

    Write-Host '[MrMind] A iniciar Frontend (Angular) em http://localhost:4200 ...' -ForegroundColor Cyan
    Write-Host '[MrMind] Prima Ctrl+C para parar ambos os serviços.' -ForegroundColor Yellow

    Push-Location $FrontendDir
    try {
        npm start
    }
    finally {
        Pop-Location
    }
}
finally {
    if ($backendProc -and -not $backendProc.HasExited) {
        Write-Host '[MrMind] A encerrar Backend...' -ForegroundColor DarkGray
        Stop-Process -Id $backendProc.Id -Force -ErrorAction SilentlyContinue
    }
}
