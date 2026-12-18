
group='Signature'
def spine(x,y,z,span):
    local(x,y)
    for j in [-1,1]:
        u=j*(span/2-.34)
        for v in [-1,1]:box(u+v*.26,0,z/2,.12,.71,z,'rim')
        box(u,0,z/2,.51,.16,z,'ink')
        for h in [.5,1.8,z-.47]:box(u,0,h,.74,.78,.18,'patrol')
        link((u,0,z-1.86),(u-j*1.8,0,z),.14,.32,'rim')
    box(0,0,z,span,.73,.56,'trim')
    for q in range(int(span)):box(q-span/2+.49,-.4,z,.25,.07,.49,'ink',rot=Matrix.Rotation(.52,3,'Y'))
    for q in [-1,1]:box(q*span/4,-.43,z-.17,span*.23,.09,.105,'warm')
def transformers(x,y,n):
    local(x,y)
    for i in range(n):
        a=(i-(n-1)/2)*1.13
        drum(a,0,.23,.49,4.31,'ink')
        for q in range(12):drum(a,0,.6+q*.31,.54,.15,'rust' if q%3 else 'rim')
        drum(a,0,4.34,.19,.74,'teal')
        tube((a,0,5.02),(a,1.08,5.02),.14,'rim')
    tube((-n*.58,1.08,5.02),(n*.58,1.08,5.02),.16,'rust')
def rails(x,y,w):
    local(x,y)
    box(0,0,.007,w,2.41,.011,'ink')
    for n in range(int(w*1.5)):box((n+.5)/1.5-w/2,0,.016,.33,2.28,.008,'rust')
    for j in [-1,1]:
        box(0,j*.71,.028,w,.135,.025,'rim')
        box(0,j*1.45,.012,w,.12,.014,'paint')
        for n in range(int(w)):box(n+.5-w/2,j*1.68,.01,.6,.13,.018,'paint')
if k==1:
    if stage==11:transformers(0,1.96,5)
    if stage==2:
        spine(0,2.31,5.26,8.33)
        local(0,0)
        for j in (-1,1):
            drum(j*1.24,1.6,3.2,.29,2.44,'rim')
            drum(j*1.24,1.6,4.13,.48,1.23,'trim')
    if stage==30:spine(0,2.14,5.3,8.55)
for j in (-1,1):
    u=j*(W-3)
    if stage==11:
        transformers(u,H+1.56,3)
        local(0,0)
        for q in range(3):
            x=j*(W-5-.31*q)
            box(x,0,.011,.19,H*2-.48,.018,'ink')
            for l in range(-H+1,H,2):
                box(x,l,.023,.061,1.62,.014,'teal' if q==1 else 'aqua')
                if l%4==1:box(x,l,.03,.298,.13,.03,'rim')
    if stage==2:
        spine(j*6,H+2.84,5.2,7.97)
        local(j*5.92,H+1.34)
        for v in (-1,1):
            drum(v*.63,0,2.92,.245,2.34,'rim')
            drum(v*.63,0,3.92,.384,1.13,'arm')
        local(0,0)
        for v in [-1,1]:
            for n in range(10):box(j*(W-5.25)+.38*(n-5),v*(H-4.85),.013,.17,.55,.015,'paint',0,37)
    if stage==30:
        local(u,H+1.61)
        box(0,0,1.49,4,2.57,2.84,'trim',.15)
        for q in [-1,1]:
            box(q*.96,-1.32,1.86,1.61,.13,1.18,'ink')
            box(q*.96,-1.41,1.86,1.47,.07,.95,'aqua')
            box(q*.96,-1.46,2.27,1.37,.04,.09,'warm')
        for q in range(7):box(0,q*.31-.94,2.93,3.22,.13,.18,'gun')
        if k!=5:rails(j*(W+2)/2,j*(H-4.86),W-2.14)
if idx==9 and stage!=30 or idx==11:
    if stage==2:
        for j in (-1,1):
            local(0,j*8)
            for q in (-1,1):box(0,q*1.53,.012,24,.16,.02,'paint')
            for n in range(24):
                box(n-11.5,0,.011,.45,2.78,.014,'ink')
                for v in (-1,1):box(n-11.5,v*1.28,.024,.32,.27,.014,'patrol',0,30)
            pool(0,0,6,1.75)
    if stage==11:
        for j in [-1,1]:
            for v in [-1,1]:
                local(j*10,v*8)
                for q in range(4):
                    box(-j*(q+.5),q*v*.38,.015,12-2*q,.15,.017,'aqua')
                    box(-j*6,v*(3+q*.38),.016,.19,6,.02,'aqua')
                pool(0,0,5,2.34,True)
        transformers(0,H+1.78,6)
    if stage==30:
        rails(0,-6,38);rails(0,6,38)
        spine(0,H+2.5,5.91,13)
        local(0,H+1.1)
        box(0,0,3.62,8,.59,2.94,'black',.18)
        for i in range(5):
            for j in range(17):
                box((j-8)*.41,-.33,2.73+.42*i,.19 if (j*i)%3 else .32,.045,.16,'amber' if j<13 else 'teal')
        for j in [-1,1]:pool(j*7,0,6,2.26)
local(0,0)
if exits==1 and '5' in node['doors']:
    for v in [-1,1]:
        local(W+.17,v*4.7)
        box(0,0,1.94,2.21,1.17,3.85,'ink',.16)
        for n in range(6):box(-1.12,0,n*.56+.46,.16,1.12,.27,'patrol')
        drum(0,0,3.87,.37,.39,'led')
local(0,0)

