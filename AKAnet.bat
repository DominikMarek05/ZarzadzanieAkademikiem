@echo off
start "Frontend" "C:\Program Files\Git\git-bash.exe" -c "cd ./frontend/AkademikUI/ && npm run dev; exec bash"
start "Backend" "C:\Program Files\Git\git-bash.exe" -c "cd ./backend/AkademikAPI/ && dotnet run; exec bash"

powershell -Command "while (-not ((Test-NetConnection localhost -Port 5173 -InformationLevel Quiet -WarningAction SilentlyContinue) -and (Test-NetConnection localhost -Port 5084 -InformationLevel Quiet -WarningAction SilentlyContinue))) { Start-Sleep -Milliseconds 500 }"

start http://localhost:5173