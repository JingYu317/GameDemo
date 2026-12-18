def edges(x,y,w,d):
    # Flush inlaid service channels avoid the route lettering and encounter centre.
    for j in (-1,1):
        local(x,y+j*(d/2-1.49))
        span=w-3.6
        if stage in (8,16,19,24,25,30):
            box(0,0,.005,span,1.33,.008,'black')
            for k in range(int(span/.51)):
                box(.51*k-span/2+.29,0,.011,.21,1.22,.005,'gun')
            for k in (-1,1):box(0,k*.43,.016,span,.079,.004,'rim' if stage!=16 else 'aqua')
            if stage in (24,25):
                for k in (-1,1):box(0,k*.43-j*.77,.019,5.64,.086,.004,'trim',0,-j*16)
        elif stage in (4,11,13,18,20,26,28):
            for k in range(3):
                u=(k-1)*.22
                box(0,u,.006,span-2,.099,.009,'trim' if k==1 else 'gun')
                for end in (-1,1):drum((span/2-1)*end,u,.011,.092,.004,'rim',8)
            for k in (-1,0,1):
                box(k*span*.32,0,.015,.72,.86,.005,'ink')
                for q in (-1,1):box(k*span*.32+q*.16,0,.02,.089,.63,.004,'trim')
        elif stage in (3,10,12,15,17,29):
            for k in (-1,1):
                u=span*.31*k
                box(u,0,.005,4.42,1.05,.007,'ink')
                box(u,0,.011,4.31,.36,.004,'accent' if stage in (3,10) else 'trim')
                for a in range(16):box(u+.264*(a-7.5),0,.018,.153,.97,.007,'gun')
                pool(u,0,3,.95,stage in (15,17))
        elif stage in (21,22,23,6):
            for k in range(int(span*2)):
                box(k*.5-span/2,0,.01,.084,.85 if k%4==0 else .31,.008,'paint')
            for k in (-1,1):
                for q in range(3):
                    box(k*(span/2-.66)+.36*q,j*.6,.012,.21,.57,.007,'road',0,-j*27)
        else:
            for k in (-1,1):
                for q in range(8):
                    box(k*(span*.37+.28*(q-4)),0,.008,.16,.88,.008,'trim' if stage!=7 else 'gun',0,j*k*36)
            box(0,0,.011,span*.48,.091,.006,'rim')
    local(0,0)
    if d==16:
        stamp(P['code'],x+2.3,y+4.97,.98,col='road')

