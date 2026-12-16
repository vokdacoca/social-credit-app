param([string]$Version = "1.0.0")
# Compiles the app with the C# compiler built into Windows, then publishes it to .\updates
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$exe = "+1000000 social credit.exe"

"[assembly: System.Reflection.AssemblyVersion(`"$Version`")]" | Set-Content src\Version.cs -Encoding utf8
& $csc /nologo /codepage:65001 /target:winexe /optimize+ "/out:$exe" /win32icon:src\app.ico `
    /resource:src\background.jpg,background.jpg /r:System.Web.Extensions.dll /r:System.Security.dll `
    /r:Microsoft.CSharp.dll src\*.cs
if ($LASTEXITCODE -ne 0) { throw "Compilation failed" }

New-Item -ItemType Directory -Force updates | Out-Null
Copy-Item -LiteralPath $exe updates\update.bin -Force
$v = [Reflection.AssemblyName]::GetAssemblyName("$PSScriptRoot\$exe").Version.ToString()
$sha = (Get-FileHash updates\update.bin -Algorithm SHA256).Hash
Set-Content updates\version.txt "$v`n$sha" -Encoding ascii
"Built $exe v$v ($([math]::Round((Get-Item -LiteralPath $exe).Length / 1KB)) KB)"
