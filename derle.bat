@echo off
rem Windows ile gelen C# derleyicisini kullanir; Visual Studio gerekmez.
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" (echo .NET Framework 4 derleyicisi bulunamadi. & pause & exit /b 1)
if not exist bin mkdir bin
set KAYNAK=/resource:veritabani\01_tablolar.sql,01_tablolar.sql /resource:veritabani\02_ornek_veri.sql,02_ornek_veri.sql /resource:veritabani\03_ek_tablolar.sql,03_ek_tablolar.sql
"%CSC%" /nologo /codepage:65001 /platform:x64 /target:winexe /out:bin\EczaneStokSatis.exe %KAYNAK% /recurse:src\*.cs || (pause & exit /b 1)
"%CSC%" /nologo /codepage:65001 /platform:x64 /target:exe /out:bin\Testler.exe %KAYNAK% src\Siniflar\*.cs src\Veri\*.cs src\Formlar\QrKod.cs testler\*.cs || (pause & exit /b 1)
echo Derleme tamam: bin\EczaneStokSatis.exe
