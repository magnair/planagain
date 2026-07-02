# Start Docker, Backend, and Frontend for YetAnotherWww

$rootDir = $PSScriptRoot

# Start PostgreSQL via Docker Compose
Write-Host "Starting PostgreSQL via Docker Compose..." -ForegroundColor Cyan
docker-compose -f "$rootDir\docker-compose.yml" up -d

# Start Backend in a new terminal
Write-Host "Starting Backend..." -ForegroundColor Cyan
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$rootDir\backend'; dotnet run"

# Start Frontend in a new terminal
Write-Host "Starting Frontend..." -ForegroundColor Cyan
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$rootDir\frontend'; npm run dev"

Write-Host "All services started!" -ForegroundColor Green
