# Compila AlternarAudio.exe con el compilador que ya trae Windows (no hace falta instalar nada).
# Builds AlternarAudio.exe with the compiler that ships with Windows (nothing to install).
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$PSScriptRoot\AlternarAudio.exe" "/win32icon:$PSScriptRoot\assets\app.ico" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "$PSScriptRoot\*.cs"
exit $LASTEXITCODE
