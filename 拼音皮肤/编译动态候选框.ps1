$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$lib="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$lib\csc.exe" /nologo /utf8output /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:MoonPinyin.next.exe" "/lib:$lib\WPF" /r:WindowsBase.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:..\Assets\moon.ico /resource:龙娘趴键盘.png,sprite Sprite.cs MoonPinyin.cs ..\Source\DragonStyle.cs
if($LASTEXITCODE -ne 0){throw "compile failed"}


