@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /win32icon:ikon.ico /win32manifest:uygulama.manifest /out:..\OlumSayaci.exe /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /res:kaliplar.txt,kaliplar.txt /res:overlay.html,overlay.html Sayac.cs Pencere.cs
