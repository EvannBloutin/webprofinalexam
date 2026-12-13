@echo off
cd /d "%~dp0"
dotnet run --project src\CampusLibrary --launch-profile CampusLibrary
