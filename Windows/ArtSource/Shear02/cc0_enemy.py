from pathlib import Path
import hashlib, json, subprocess, urllib.parse, concurrent.futures as cf, base64
s=Path(__file__).resolve().parent
base=s.parents[2]/'assets/models/cc0_library/enemies'
repo='https://api.github.com/repos/agentkaerf/FreeModels'
def curl(url,p):
 subprocess.run(['curl.exe','--max-time','24','--retry','1','-fLsS','-A','NightShiftArt/1.0',url,'-o',str(p)],check=True)
tree=s/'quater_tree.json'
if not tree.exists():curl(repo+'/git/trees/main?recursive=1',tree)
T=json.loads(tree.read_text())
pool={i['path']:i for i in T['tree'] if i['type']=='blob'}
def get(k):
 info=pool[k];f=base/k
 f.parent.mkdir(parents=True,exist_ok=True)
 def ok():
  return f.exists() and hashlib.sha1(b'blob '+str(info['size']).encode()+b'\0'+f.read_bytes()).hexdigest()==info['sha']
 if not ok():
  path=urllib.parse.quote(k)
  for url in ['https://raw.githubusercontent.com/agentkaerf/FreeModels/main/'+path,repo+'/git/blobs/'+info['sha'],'https://cdn.jsdelivr.net/gh/agentkaerf/FreeModels@main/'+path]:
   try:
    curl(url,f)
    if 'api.github' in url:f.write_bytes(base64.b64decode(json.loads(f.read_text())['content']))
    if ok():break
   except Exception:pass
 print(ok(),k,flush=True)
def wanted(k):
 return k.startswith('Animated Mech') and ('Textured/glTF/' in k or k.endswith(('License.txt','Preview.jpg'))) or k.startswith('Sci-Fi Essentials') and ('/Enemy_' in k or '/T_Enemies' in k or 'License' in k or 'LICENSE' in k) or k=='README.md'
with cf.ThreadPoolExecutor(7) as ex:list(ex.map(get,filter(wanted,pool)))

