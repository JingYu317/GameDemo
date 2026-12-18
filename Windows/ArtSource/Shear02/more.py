from pathlib import Path
exec(Path(__file__).with_name('fetch.py').read_text(encoding='utf-8-sig').split('def asset')[0])
def job(a):
    folder,prefix=a
    f=base/folder
    m=json.loads((f/'data.json').read_text())
    for key in ('diff','arm','nor_gl'):
        v=m[prefix+'_'+key]['2k'];u=v.get('jpg') or v['png']
        get(u['url'],f/(prefix+'_'+key+Path(u['url']).suffix))
with concurrent.futures.ThreadPoolExecutor(6) as t:list(t.map(job,[('Barrel_01','explosive'),('modular_factory_facade','garage'),('modular_factory_facade','trim_01'),('modular_industrial_pipes_01','group01')]))
