import concurrent.futures as cf,json,subprocess,hashlib
from pathlib import Path
root=Path(__file__).resolve().parents[3]/'assets/models/cc0_library/env'
root.mkdir(exist_ok=True,parents=True)
def fetch(url,path,md5=None):
 path.parent.mkdir(parents=True,exist_ok=True)
 if not path.exists() or md5 and hashlib.md5(path.read_bytes()).hexdigest()!=md5:
  tmp=path.with_suffix(path.suffix+'.part')
  subprocess.run(['curl.exe','--retry','2','--max-time','60','-fLsS','-A','NightShiftArt/1.0',url,'-o',str(tmp)],check=True)
  if md5:assert hashlib.md5(tmp.read_bytes()).hexdigest()==md5,url
  tmp.replace(path)
 return path
api='https://api.polyhaven.com/'
catalog=json.loads(fetch(api+'assets?t=models',root/'catalog.json').read_text())
def download(k):
 try:
  assert k in catalog
  folder=root/k
  spec=json.loads(fetch(api+'files/'+k,folder/'meta.json').read_text())['gltf']['2k']['gltf']
  entries={k+'.gltf':spec,**spec['include']}
  for file,m in entries.items():
   path=(folder/file).resolve()
   assert folder in path.parents
   fetch(m['url'],path,m['md5'])
  data=json.loads((folder/(k+'.gltf')).read_text())
  print(k,len(data['meshes']),len(data['materials']),[im['uri'] for im in data['images']][:4],flush=True)
  return [k,'https://polyhaven.com/a/'+k,sum(m['size'] for m in entries.values())]
 except Exception as ex: print('FAILED',k,repr(ex),flush=True)
with cf.ThreadPoolExecutor(6) as t:
 items=list(t.map(download,'Barrel_01 wooden_crate_01 wooden_crate_02 industrial_storage_cart old_military_compressor portable_generator metal_tool_chest industrial_caged_sconce portable_welding_cart metal_toolbox steel_frame_shelves_01 hanging_industrial_lamp power_box_01 utility_box_01 modular_industrial_pipes_01 concrete_road_barrier_02 medical_box propane_tank tool_cart industrial_wall_lamp'.split()))
(root/'manifest.json').write_text(json.dumps(items,indent=2))


