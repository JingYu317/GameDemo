
group='Sublevel'
local(0,0)
box(0,0,-5,106,84,.8,'void')
for s in [-1,1]:
    local(0,0)
    box(s*(W+8),0,-2.78,15,2*H+18,.49,'ink')
    box(0,s*(H+8),-3,2*W+2,15,.46,'black')
    for i in range(6):
        a=s*(W+6.3+i*.56)
        tube((a,-H-6,-1.57),(a,H+6,-1.57),.24,'rust' if i%3==0 else 'gun')
        z=s*(H+2+i*.59)
        tube((-W-5,z,-1.8),(W+5,z,-1.8),.25,'rust' if i%3==0 else 'gun')
    for x in range(-W,W,4):
        local(x,s*(H+3.5))
        box(0,0,-1.4,.35,5.95,.28,'gun')
        box(0,-s*.81,-1.24,.41,1.4,.1,'teal')
        link((0,0,-1.72),(3.89,3*s,-1.72),.2,.27,'rim')
    for y in range(-H,H,4):
        local(s*(W+7.9),y)
        box(0,0,-1.22,5.51,.44,.42,'gun')
        box(0,0,-.96,2.14,.25,.09,'amber')
        local(s*(W+11),y)
        box(0,0,-.96,2.9,3.82,3.4,'gun',.18)
        for j in range(8):box(0,(j-4)*.38,.77,2.16,.22,.18,'black')
    if s<0:
        for y in range(-H,H,6):
            cabinet(-W-2,y,90)
            local(-W-2,y);box(0,0,-.48,3.3,5.94,.95,'ink')
    for x in range(-W,W,6):
        local(x,s*(H+7.5))
        box(0,0,-1.21,5.83,3.85,2.51,'gun',.16)
        for j in range(9):box(.57*(j-4),0,.08,.35,3,.14,'ink')
local(0,0)
box(W+2.52,0,-.19,5.08,H*2,.35,'gun')
for j in [-1,1]:
    local(W+2.4,j*7);pool(0,0,4,2.3,True)
    for i in range(9):box(.51*i-2,0,.003,.38,7.36,.024,'ink')
    for u in (-1,1):
        box(0,3.73*u,.48,5,.41,1.03,'gun')
        box(0,3.73*u,1.04,5,.17,.11,'patrol')
        for q in range(5):box(q-2,3.31*u,.024,.5,.16,.019,'teal')
    box(2.49,0,1.14,.49,7.4,2.3,'black')
    for q in range(9):box(2.19,0,.25+.21*q,.17,7.22,.09,'gun')
    box(2.06,0,2.19,.13,4,.11,'warm')
local(0,0)
for z in (-H+2,H-2):box(W+2.32,z,.56,4.68,3.77,1.18,'ink')

