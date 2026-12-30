@echo off
setlocal EnableExtensions DisableDelayedExpansion
title Chave Forte - Preparacao para Windows
pushd "%~dp0" || exit /b 1
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
set "CSC=%FX%\csc.exe"
if not exist "%CSC%" goto semframework
call :localizar System.Numerics NUM
call :localizar System.Xaml XAML
call :localizar WindowsBase BASE
call :localizar PresentationCore CORE
call :localizar PresentationFramework PRESENTATION
if not defined NUM goto semframework
if not defined XAML goto semframework
if not defined BASE goto semframework
if not defined CORE goto semframework
if not defined PRESENTATION goto semframework
if not exist "src\MainWindow.xaml" goto incompleto
if not exist "tests\Checks.cs" goto incompleto
if not exist "bin" mkdir "bin"
if not exist "obj" mkdir "obj"
if not exist "bin" goto erro
if not exist "obj" goto erro
set "ICON="
if exist "src\ChaveForte.ico" set "ICON=/win32icon:src\ChaveForte.ico"
echo [1/4] Compilando os testes das regras...
"%CSC%" /nologo /codepage:65001 /optimize+ /warn:4 /platform:anycpu /target:exe /out:"obj\Verificar.exe" /reference:"%NUM%" "src\Catalog.cs" "src\Generator.cs" "tests\Checks.cs"
if errorlevel 1 goto erro
echo [2/4] Verificando os perfis e as restricoes...
"obj\Verificar.exe"
if errorlevel 1 goto erro
echo [3/4] Compilando Chave Forte...
"%CSC%" /nologo /codepage:65001 /optimize+ /warn:4 /platform:anycpu /target:winexe /out:"obj\ChaveForte.exe" %ICON% /win32manifest:"src\ChaveForte.exe.manifest" /reference:"%NUM%" /reference:"%XAML%" /reference:"%BASE%" /reference:"%CORE%" /reference:"%PRESENTATION%" /resource:"src\MainWindow.xaml",ChaveForte.Window "src\AssemblyInfo.cs" "src\Catalog.cs" "src\Generator.cs" "src\ClipboardGuard.cs" "src\App.cs"
if errorlevel 1 goto erro
echo [4/4] Verificando a interface do Windows...
"obj\ChaveForte.exe" --verificar
if errorlevel 1 goto erro
copy /b /y "obj\ChaveForte.exe" "bin\ChaveForte.exe" >nul
if errorlevel 1 goto erro
echo.
echo Tudo certo. Aplicativo em bin\ChaveForte.exe
if /I not "%~1"=="--somente-testar" start "" "%CD%\bin\ChaveForte.exe"
popd
exit /b 0

:localizar
set "%~2="
if exist "%FX%\%~1.dll" (
    set "%~2=%FX%\%~1.dll"
    exit /b 0
)
if exist "%FX%\WPF\%~1.dll" (
    set "%~2=%FX%\WPF\%~1.dll"
    exit /b 0
)
for /d %%D in ("%SystemRoot%\Microsoft.NET\assembly\GAC_MSIL\%~1\v4.0_4.0.0.0__*") do (
    if exist "%%~fD\%~1.dll" (
        set "%~2=%%~fD\%~1.dll"
        exit /b 0
    )
)
exit /b 1

:semframework
echo Nao foi possivel localizar o .NET Framework 4.8 com o compilador C# e WPF.
echo Consulte o README.md para conferir os requisitos do Windows.
goto fim

:incompleto
echo Extraia a pasta inteira do ZIP antes de abrir o arquivo Compilar.cmd.
goto fim

:erro
echo.
echo A verificacao nao terminou. Feche instancias abertas do programa.
echo Confira a mensagem acima e use uma pasta com permissao de escrita.
:fim
if /I not "%~1"=="--somente-testar" pause
popd
exit /b 1
