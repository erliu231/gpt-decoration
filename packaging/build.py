from pathlib import Path
import subprocess,shutil,struct,zipfile
root=Path(__file__).resolve().parents[1]
w=root.parent/'release-work'
subprocess.run(['python',str(root/'packaging/stage.py')],check=True)
for name,flags in [('stage/Uninstall.exe',['/define:UNINSTALL']),('setup.exe',[])]:
    subprocess.run(['C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe','/nologo','/codepage:65001','/target:winexe','/platform:x64','/optimize+','/r:System.IO.Compression.dll','/r:Microsoft.CSharp.dll','/win32icon:stage/Assets/moon.ico','/out:'+name]+flags+[str(root/'packaging/Setup.cs')],cwd=w,check=True)
with zipfile.ZipFile(w/'payload.zip','w',zipfile.ZIP_STORED) as z:
    for f in (w/'stage').rglob('*'):
        rel=f.relative_to(w/'stage')
        if f.is_file() and rel.parts[0] in ('Assets','星海之约','悬浮键盘','双龙主题','Uninstall.exe','GPTDecoration.exe') and '预览' not in rel.parts:
            z.write(f,rel.as_posix())
with (w/'GPT-Decoration-1.0.0-x64.exe').open('wb') as dest:
    with (w/'setup.exe').open('rb') as src: shutil.copyfileobj(src,dest)
    start=dest.tell()
    with (w/'payload.zip').open('rb') as src: shutil.copyfileobj(src,dest)
    dest.write(struct.pack('<q',start))
