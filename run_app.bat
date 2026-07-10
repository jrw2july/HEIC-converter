@echo off
setlocal

set "SCRIPT_DIR=%~dp0"
set "BUNDLED_PY=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe"

if exist "%BUNDLED_PY%" (
  "%BUNDLED_PY%" "%SCRIPT_DIR%app.py"
) else (
  py -3 "%SCRIPT_DIR%app.py" || python "%SCRIPT_DIR%app.py"
)

if errorlevel 1 pause
