@echo off
setlocal EnableExtensions

rem ============================================================================
rem  ImportarLibrerias64.bat
rem  Copia las librerias DSS 6.4 que necesita FirmaDss.jar desde el paquete
rem  "dss-demo-bundle" de la Comision Europea a la carpeta lib\ de xades.
rem
rem  USO:
rem     ImportarLibrerias64.bat "<carpeta del paquete DSS>" ["<carpeta destino>"]
rem
rem  - <carpeta del paquete DSS>: la carpeta donde se descomprimio el bundle (o
rem    directamente su WEB-INF\lib). El script busca solo la carpeta con los jar
rem    y, si no hay jar sueltos, los extrae de webapps\ROOT.war (necesita tar,
rem    incluido en Windows 10/11).
rem  - <carpeta destino>: opcional. Por defecto, la carpeta lib\ que hay junto a
rem    src\ (es decir, wwwroot\lib\jar\xades\lib).
rem
rem  EJEMPLO:
rem     ImportarLibrerias64.bat "C:\Temp\dss-demo-bundle-6.4"
rem
rem  OJO: borra los *.jar que ya hubiera en la carpeta destino para no mezclar
rem  versiones (por ejemplo 6.1 con 6.4).
rem ============================================================================

if "%~1"=="" goto uso

set "ORIGEN=%~f1"
if "%~2"=="" (set "DESTINO=%~dp0..\lib") else (set "DESTINO=%~2")
for %%I in ("%DESTINO%") do set "DESTINO=%%~fI"

if not exist "%ORIGEN%\" (
    echo ERROR: no existe la carpeta del paquete DSS: "%ORIGEN%"
    goto fin_error
)

rem Si no nos han dado directamente la carpeta con los jar, la buscamos dentro
if exist "%ORIGEN%\dss-model-*.jar" goto origen_ok
set "ENCONTRADO="
for /r "%ORIGEN%" %%F in (dss-model-*.jar) do if not defined ENCONTRADO set "ENCONTRADO=%%~dpF"
rem En el bundle 6.x los jar no vienen sueltos: van dentro de
rem apache-tomcat-*\webapps\ROOT.war, que solo se despliega al arrancar Tomcat.
rem Si no hay jar sueltos, se extrae WEB-INF\lib del .war a una carpeta temporal.
if not defined ENCONTRADO call :extraer_war
if not defined ENCONTRADO (
    echo ERROR: no se han encontrado los jar de DSS ^(dss-model-*.jar^) dentro de "%ORIGEN%"
    echo        Pasa la carpeta donde descomprimiste dss-demo-bundle-6.4
    goto fin_error
)
set "ORIGEN=%ENCONTRADO:~0,-1%"

:origen_ok
echo Origen : %ORIGEN%
echo Destino: %DESTINO%
echo.

if not exist "%DESTINO%\" mkdir "%DESTINO%"
if errorlevel 1 (
    echo ERROR: no se pudo crear la carpeta destino
    goto fin_error
)

rem 1. Borrar los jar anteriores del destino para evitar conflictos de versiones
del /Q "%DESTINO%\*.jar" 2>nul

rem 2. Copiar DSS, especificaciones, BouncyCastle, xmlsec, jaxb y utilidades
set ERRORES=0
rem (un "for %%P in (dss-*.jar ...)" expandiria los comodines en la carpeta
rem  actual, no en el origen; por eso cada patron se pasa a :copiar tal cual)
call :copiar "dss-*.jar"
call :copiar "specs-*.jar"
call :copiar "bc*.jar"
call :copiar "xmlsec-*.jar"
call :copiar "jakarta.xml.bind-api-*.jar"
call :copiar "jaxb-*.jar"
call :copiar "txw2-*.jar"
call :copiar "stax2-api-*.jar"
call :copiar "woodstox-core-*.jar"
call :copiar "commons-*.jar"
call :copiar "guava-*.jar"
call :copiar "slf4j-api-*.jar"

echo.
if not exist "%DESTINO%\dss-model-*.jar" (
    echo ERROR: no se ha copiado ninguna libreria DSS
    goto fin_error
)
set N=0
for %%F in ("%DESTINO%\*.jar") do set /a N+=1
echo Copiadas %N% librerias a "%DESTINO%"
if %ERRORES% GTR 0 echo AVISO: %ERRORES% patrones no tenian ningun fichero en el origen ^(mira los avisos de arriba^)
echo.
echo Siguiente paso: compilar FirmaDss.jar ^(ver "Instalacion Se.md", apartado 4.3^)
endlocal
exit /b 0

:copiar
if not exist "%ORIGEN%\%~1" (
    echo AVISO: no hay ficheros %~1 en el origen
    set /a ERRORES+=1
    exit /b 0
)
copy /Y "%ORIGEN%\%~1" "%DESTINO%\" >nul
exit /b 0

:extraer_war
set "WAR="
for /r "%ORIGEN%" %%W in (*.war) do if not defined WAR set "WAR=%%~fW"
if not defined WAR exit /b 0
set "EXTRAIDO=%TEMP%\dss-war-lib"
if exist "%EXTRAIDO%\" rmdir /S /Q "%EXTRAIDO%"
mkdir "%EXTRAIDO%"
echo Extrayendo WEB-INF\lib de "%WAR%" ...
tar -xf "%WAR%" -C "%EXTRAIDO%" WEB-INF/lib
if errorlevel 1 (
    echo ERROR: no se pudo extraer "%WAR%" con tar
    exit /b 0
)
for /r "%EXTRAIDO%" %%F in (dss-model-*.jar) do if not defined ENCONTRADO set "ENCONTRADO=%%~dpF"
exit /b 0

:uso
echo Uso: %~nx0 "carpeta del paquete DSS" ["carpeta destino"]
echo Ejemplo: %~nx0 "C:\Temp\dss-demo-bundle-6.4"
exit /b 2

:fin_error
endlocal
exit /b 1
