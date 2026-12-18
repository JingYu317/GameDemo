import json,subprocess,concurrent.futures,hashlib
from pathlib import Path
base=Path(__file__).resolve().parent
def get(url,path):
    if not path.exists():subprocess.run(['curl.exe','-fLsS','--retry','2','--max-time','65','-A','NightShiftProject/1',url,'-o',str(path)],check=True)
def asset(a):
 try:
    f=base/a;f.mkdir(exist_ok=True)
    get('https://api.polyhaven.com/files/'+a,f/'data.json')
    m=json.loads((f/'data.json').read_text())
    print(a,list(m),flush=True)
    for k in ('fbx','Diffuse','nor_gl','arm'):
        if k not in m:continue
        v=m[k].get('2k',{})
        u=v.get('fbx') or v.get('jpg') or v.get('png')
        if not u:continue
        p=f/(k+Path(u['url']).suffix)
        get(u['url'],p)
        assert p.stat().st_size==u['size']
 except Exception as e: print(a,e,flush=True)
with concurrent.futures.ThreadPoolExecutor(6) as t:list(t.map(asset,'drill_press_01 hanging_industrial_lamp old_military_compressor industrial_storage_cart steel_frame_shelves_01 utility_box_01 portable_generator Barrel_01 modular_factory_facade modular_industrial_pipes_01 old_drill_press'.split()))
