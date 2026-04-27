@echo off
setlocal enabledelayedexpansion

set SLN=%~dp0WorldMaker.sln
set CONFIG=Release

echo [1/3] Restore...
dotnet restore "%SLN%"
if errorlevel 1 ( echo FAIL: restore && exit /b 1 )

echo [2/3] Build (%CONFIG%)...
dotnet build "%SLN%" -c %CONFIG% --no-restore
if errorlevel 1 ( echo FAIL: build && exit /b 1 )

echo [3/3] Publish...
dotnet publish "%SLN%" -c %CONFIG% --no-build -o "%~dp0publish"
if errorlevel 1 ( echo FAIL: publish && exit /b 1 )

echo.
echo OK: артефакты в %~dp0publish
