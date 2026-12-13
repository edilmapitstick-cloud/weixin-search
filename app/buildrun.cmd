@echo off
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /lib:"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:Accessibility.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /out:Collector.exe Windows.cs Collect.cs Mini.cs Fields.cs Card.cs Stage.cs Export.cs Route.cs
if errorlevel 1 exit /b 1
