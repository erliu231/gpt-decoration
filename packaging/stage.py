from pathlib import Path
import re, shutil, subprocess, zipfile
root=Path(__file__).resolve().parents[1]
work=root.parent/'release-work'
out=work/'stage'
src=work/'Source'
shutil.copytree(root/'Source',src,dirs_exist_ok=True)
shutil.copytree(root/'Assets',out/'Assets',dirs_exist_ok=True)
for name in ['双龙主题/琥珀壁纸','星海之约/壁纸']:
    shutil.copytree(root/name,out/name,dirs_exist_ok=True)
for name in ['悬浮键盘/MoonKeys.exe','悬浮键盘/使用说明.txt']:
    (out/'悬浮键盘').mkdir(exist_ok=True)
    shutil.copy2(root/name,out/name)
for p in src.glob('*.cs'):
    s=p.read_text('utf-8-sig').replace('MoonDragonDesk','GPTDecorationPublic').replace('MoonDragon.Switch.','GPTDecoration.Switch.').replace('MoonDragon_ChatGPT_Entry_YZ','GPTDecorationPublic_Entry')
    if p.name=='App.cs':
        s=s.replace('if(!check&&args.Contains("--chatgpt"))','if(!check)')
    if p.name=='Entry.cs':
        s=re.sub(r'^  try\{ActivateOfficial.*$','',s,flags=re.M)
        s=s.replace('Item(menu,"打开 ChatGPT",()=>EndEntry());','Item(menu,"打开安装目录",()=>Process.Start("explorer.exe",root));')
        s=s.replace('opts=ReadLatest(Local("settings.json"),opts);','opts=ReadLatest(Local("settings.json"),opts);opts.Pet=true;')
    if p.name=='StyleSwitch.cs':
        s=re.sub(r'^  if\(!File.Exists\((CandidateMaster|Path.Combine\(LivelyFolder).*$', '',s,flags=re.M)
        for method in ['SetCandidate','SetMovingWallpaper','SetAppearance']:
            s,n=re.subn(r'( static void '+method+r'\([^\n]+\{).*?\n \}',r'\1 }',s,flags=re.S)
            assert n==1
        s=re.sub(r'   while\(InputRefresh.Selecting\(\)\).*?\n   \}', '',s,flags=re.S)
    p.write_text(s,encoding='utf-8-sig')
line=next(x for x in (src/'build.ps1').read_text('utf-8-sig').splitlines() if 'csc.exe' in x)
args=line[line.index('/utf8output'):].replace('"/out:$OutputName"','/out:stage/GPTDecoration.exe').replace('Assets\\moon.ico','stage/Assets/moon.ico').replace('"/lib:$frame\\WPF"','/lib:C:/Windows/Microsoft.NET/Framework64/v4.0.30319/WPF').split()
subprocess.run(['C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe']+args,cwd=work,check=True)

