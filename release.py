"""Build a versioned Windows release from a clean checkout."""
import hashlib,io,os,re,shutil,subprocess,urllib.request,zipfile
from pathlib import Path
src=Path(__file__).resolve().parent
os.chdir(src)
out=src/'out'
stage=out/'app'
version=re.search(r'VersionString="(\d+\.\d+\.\d+)"',Path('Source/Update.cs').read_text(encoding='utf-8'))[1]
ref=os.environ.get('GITHUB_REF','')
if ref and ref not in ('refs/tags/v'+version,'refs/heads/main'):
    raise SystemExit('Expected tag v'+version)
def download(key,url,expected):
    cached=out/key
    if not cached.exists():
        with urllib.request.urlopen(url,timeout=90) as result:
            cached.write_bytes(result.read())
    content=cached.read_bytes()
    if hashlib.sha256(content).hexdigest()!=expected:
        raise ValueError('Dependency changed: '+key)
    return content
def stage_files():
    if stage.exists():shutil.rmtree(stage)
    stage.mkdir(parents=True)
    for name in ['Aurum.ico','panel.html','START.txt']:
        shutil.copy2(src/name,stage/name)
    for d in ['Source','Licenses']:
        shutil.copytree(src/d,stage/d,ignore=shutil.ignore_patterns('bin','obj'))
    nuget='https://api.nuget.org/v3-flatcontainer/'
    web=download('web',nuget+'microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg','ef128016dd1e51c59178c827ed5b8aa3322c57afa8675d930f8109505542ad74')
    tess=download('tess',nuget+'tesseract/5.2.0/tesseract.5.2.0.nupkg','202d82fc7c7d8384df7da57206d5e1f456ccdabd648c46e67cdfaa3a911d4795')
    for blob,paths in [(web,['lib/net462/Microsoft.Web.WebView2.Core.dll','lib/net462/Microsoft.Web.WebView2.WinForms.dll','runtimes/win-x64/native/WebView2Loader.dll']),(tess,['x64/leptonica-1.82.0.dll','x64/tesseract50.dll'])]:
        with zipfile.ZipFile(io.BytesIO(blob)) as z:
            for n in paths:(stage/Path(n).name).write_bytes(z.read(n))
    nd=stage/'runtimes/win-x64/native'
    nd.mkdir(parents=True)
    shutil.copy(stage/'WebView2Loader.dll',nd)
    (stage/'tessdata').mkdir()
    (stage/'tessdata/eng.traineddata').write_bytes(download('eng','https://raw.githubusercontent.com/tesseract-ocr/tessdata_fast/main/eng.traineddata','7d4322bd2a7749724879683fc3912cb542f19906c83bcc1a52132556427170b2'))
    repo=os.environ.get('GITHUB_REPOSITORY','')
    if repo:(stage/'github.txt').write_text(repo,encoding='utf-8')
def package():
    if not (stage/'Aurum-Remnants.exe').is_file():raise RuntimeError('No EXE')
    file=out/'Aurum-Remnants-Win11-x64.zip'
    with zipfile.ZipFile(file,'w',compression=zipfile.ZIP_DEFLATED) as z:
        for p in sorted(stage.rglob('*')):
            if p.is_file() and not set(p.relative_to(stage).parts)&{'bin','obj'}:
                z.write(p,p.relative_to(stage))
    Path(str(file)+'.sha256').write_text(hashlib.sha256(file.read_bytes()).hexdigest()+'  '+file.name+'\n')
if __name__=='__main__':
    stage_files()
    subprocess.run(['dotnet','build',str(stage/'Source/Aurum.csproj'),'-c','Release','-p:Version='+version],check=True)
    shutil.copy2(stage/'Source/bin/Release/net48/Aurum-Remnants.exe',stage)
    package()
    compiler=shutil.which("iscc") or str(Path(os.environ["ProgramFiles(x86)"])/"Inno Setup 6"/"ISCC.exe")
    subprocess.run([compiler,"/Qp","/DMyVersion="+version,"setup.iss"],check=True)
    setup=out/"Aurum-Remnants-Setup.exe"
    Path(str(setup)+".sha256").write_text(hashlib.sha256(setup.read_bytes()).hexdigest()+"  "+setup.name+"\n")
    if os.environ.get("GITHUB_OUTPUT"):
        with open(os.environ["GITHUB_OUTPUT"],"a",encoding="utf-8") as f:print("tag=v"+version,file=f)
