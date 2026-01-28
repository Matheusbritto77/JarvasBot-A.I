@echo off
:: ============================================================
::   JARVIS AI - COMPILADOR PARA WINDOWS EXE
::   Compila a UI + Wrapper em um único executável
:: ============================================================

cd /d "%~dp0"
title JARVIS - Compilando para Windows EXE
color 0B

echo.
echo   ====================================================
echo        JARVIS AI - COMPILADOR PARA WINDOWS
echo   ====================================================
echo.

:: Verificar Python
python --version >nul 2>&1
if errorlevel 1 (
    echo [ERRO] Python nao encontrado! Instale de python.org
    pause
    exit /b 1
)

:: Criar/Ativar venv
if not exist "venv" (
    echo [*] Criando ambiente virtual Python...
    python -m venv venv
)
call venv\Scripts\activate.bat

:: Instalar dependências
echo [*] Instalando dependencias básicas...
python -m pip install --upgrade pip --quiet
pip install requests html2text customtkinter Pillow pyinstaller --quiet

:: Compilar Wrapper C# primeiro
echo.
echo [1/4] Compilando JarvisWrapper (C#)...
if exist "JarvisWrapper\JarvisWrapper.csproj" (
    cd JarvisWrapper
    dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ..\publish 2>nul
    cd ..
)

:: Verificar se wrapper existe
if not exist "publish\JarvisWrapper.exe" (
    echo [ERRO] JarvisWrapper.exe nao encontrado em publish\
    pause
    exit /b 1
)

:: Criar ZIP do wrapper
echo.
echo [2/4] Empacotando JarvisWrapper em ZIP...
if exist "wrapper.zip" del "wrapper.zip"
powershell -Command "Compress-Archive -Path 'publish\*' -DestinationPath 'wrapper.zip' -Force"

:: Compilar usando o script Python (Ultra Robusto)
echo.
echo [3/4] Iniciando processo de compilacao Python...
python build_exe.py

if errorlevel 1 (
    echo.
    echo [ERRO] Falha na compilacao. Verifique as mensagens acima.
    pause
    exit /b 1
)

:: Limpar
echo.
echo [4/4] Limpando arquivos temporarios...
rmdir /s /q "build" 2>nul
del "jarvis.spec" 2>nul
del "wrapper.zip" 2>nul
del "build_exe.py" 2>nul

echo.
echo   ====================================================
echo        COMPILACAO CONCLUIDA COM SUCESSO!
echo   ====================================================
echo   Local: %cd%\dist\JarvisAI.exe
echo.
explorer "dist"
pause
