param([string]$Name="MoonKeys.exe")
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
$lib="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$lib\csc.exe" /nologo /utf8output /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$Name" "/lib:$lib\WPF" /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:..\Assets\moon.ico /resource:..\Assets\night.png,night /resource:..\Assets\silver.png,silver /resource:..\Assets\moon.ico,moon Art.cs Keyboard.cs Input.cs Tests.cs ..\Source\DragonStyle.cs
if($LASTEXITCODE -ne 0){throw "Compilation failed"}
$test=Start-Process -FilePath "$PSScriptRoot\$Name" -ArgumentList '--check' -Wait -PassThru -WindowStyle Hidden
Get-Content -LiteralPath '.\键盘检查.txt' -Encoding UTF8
if ($test.ExitCode -ne 0){throw "Keyboard self-test failed"}

