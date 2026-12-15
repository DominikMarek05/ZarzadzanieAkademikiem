@echo off
start "Test" "C:\Program Files\Git\git-bash.exe" -c "dotnet test; exec bash"