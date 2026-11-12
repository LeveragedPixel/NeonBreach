@echo off
rem Starts the latest Unity build of NEON BREACH in a window.
if not exist "%~dp0Build\NeonBreach.exe" (
  echo No build yet. Run Tools\build_and_test.ps1 first.
  pause
  exit /b 1
)
start "" "%~dp0Build\NeonBreach.exe"
