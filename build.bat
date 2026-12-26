@echo off
setlocal
cd /d "%~dp0"
set CSC=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /platform:x64 /optimize+ /target:winexe /out:EkranKarartma.exe EkranKarartma.cs || exit /b 1
"%CSC%" /nologo /codepage:65001 /platform:x64 /target:exe /out:testler.exe Testler.cs || exit /b 1
echo Derlendi: EkranKarartma.exe, testler.exe
