from pathlib import Path
import json
root=Path(__file__).resolve().parent
docs=root.parents[2]/'Docs/BranchB'
shapes='方环街田折桥'
types='入口 战斗 机关 维修 精英 整备 首领'.split()
for stage,title,seq in [(2,'剪切车间','方环街田方折桥街田方'),(11,'配电间','街田折桥环街田桥折方'),(30,'末班发车站','折街桥田环桥方街折田街方')]:
    pool=['0','12','23','31','4','21','43','12']+(['2','4'] if stage==30 else [])+['5','6']
    # chapter insertion after mid-elite
    if stage==30:pool[5:10]=['2','4','21','43','12']
    nodes=[]
    svg=['<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="1260"><rect width="100%" height="100%" fill="#101921"/><g font-family="Microsoft YaHei" fill="white">',f'<text x="60" y="65" font-size="32">SEC {stage:02}　{title}　/　{len(seq)} 站</text>']
    for i,(code,k) in enumerate(zip(pool,seq)):
        y=128+89*i
        assert not i or k!=seq[i-1]
        node=dict(shape=shapes.index(k),doors=code,width=44 if i==len(seq)-1 else 38 if i>=4 else 32,depth=36 if i==len(seq)-1 else 32 if i>=4 else 28)
        nodes.append(node)
        svg.append(f'<text x="60" y="{y+6}" font-size="23">{i+1:02}　{dict(zip(shapes,"方形主厅 中央环岛 双车道 联控舱 转角台 地沟桥".split()))[k]}</text>')
        for j,c in enumerate(code):
            x=700 if len(code)==1 else 486+j*428
            color=['fbb652','9fb8cb','ff7052','45eadb','ffc059','6fe28a','ff6333'][int(c)]
            svg.append(f'<path d="M700 {y-44}L{x} {y} 700 {y+44}" fill="none" stroke="#62809a" stroke-width="3"/><rect x="{x-128}" y="{y-25}" width="256" height="50" rx="6" fill="#203040" stroke="#{color}"/><text text-anchor="middle" x="{x}" y="{y+8}" fill="#{color}" font-size="22">{types[int(c)]}　{node["width"]}×{node["depth"]} m</text>')
    svg.append('<text x="60" y="1220" font-size="19">每行走一间　·　双节点对应北门 / 南门　·　每次选择后汇入下一层</text></g></svg>')
    (docs/f'{stage:02}.svg').write_text(''.join(svg),encoding='utf8')
    (docs/f'{stage:02}.json').write_text(json.dumps(dict(stage=stage,nodes=nodes),indent=1))
