from pathlib import Path
import shutil
exec(Path(__file__).with_name('fetch.py').read_text(encoding='utf-8-sig').split('with concurrent')[0])
u=base.parents[1]/'Assets/Demo/Resources/NightShift/Shear02'
def fetch(n):
 if n in ['metal_tool_chest','tool_cart','small_lpg_tank','metal_toolbox']:
    asset(n)
    (u/n).mkdir(exist_ok=True)
    for f in (base/n).glob('*'):
        if f.suffix in ('.jpg','.fbx'):shutil.copy(f,u/n/(n+'.fbx' if f.suffix=='.fbx' else f.name))
 else:
    get('https://api.polyhaven.com/files/'+n,base/(n+'.json'))
    j=json.loads((base/(n+'.json')).read_text())
    if 'hdri' in j:get(j['hdri']['2k']['hdr']['url'],u/'Shop.hdr')
    else:
        (u/'Coat').mkdir(exist_ok=True)
        for t in ('Diffuse','nor_gl','arm'):get(j[t]['4k']['jpg']['url'],u/'Coat'/(t+'.jpg'))
with concurrent.futures.ThreadPoolExecutor(6) as t:list(t.map(fetch,'metal_tool_chest tool_cart small_lpg_tank metal_toolbox aircraft_workshop_01 rusty_painted_metal'.split()))
