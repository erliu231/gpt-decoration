param([string]$OutputName="MoonDragon.exe")
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$frame="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
& "$frame\csc.exe" /utf8output /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:Assets\moon.ico "/out:$OutputName" /resource:Source\Main.xaml,Main.xaml "/lib:$frame\WPF" /r:WindowsBase.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:PresentationCore.dll /r:PresentationFramework.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll Source\App.cs Source\Chat.cs Source\Pet.cs Source\Check.cs Source\Storage.cs Source\HD.cs Source\Entry.cs Source\Workspace.cs Source\DragonStyle.cs Source\StyleArt.cs Source\StyleSwitch.cs Source\CandidateArt.cs Source\Preview.cs Source\Edition.cs Source\ComicFrames.cs Source\Forms.cs Source\FormTests.cs Source\Roam.cs Source\RoamTests.cs
if($LASTEXITCODE -ne 0){throw 'Compilation error'}
$p=Start-Process -FilePath "$PWD\$OutputName" -ArgumentList '--check' -Wait -PassThru -WindowStyle Hidden
if($p.ExitCode -ne 0){Get-Content -LiteralPath '检查\error.txt' -Raw;throw 'Verification error'}
Get-Content -LiteralPath '检查\passed.txt' -Raw






