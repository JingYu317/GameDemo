# One landmark workshop per ShiftTicket.Place. Coordinates are local metres.
def wheel(x,y,z,r,mat,face='black',dial=False):
    for rr,d,m0 in [(r,0,'ink'),(.94*r,-.13,mat),(.78*r,-.2,face)]:
        tube((x,y+d,z),(x,y+.19,z),rr,m0,24)
    for k in range(12):
        t=k*pi/6
        a=.57 if dial else .82
        link((x+r*a*cos(t),y-.23,z+r*a*sin(t)),(x+r*.94*cos(t),y-.23,z+r*.94*sin(t)),.047,.055,'rim' if not dial else 'black')
    if dial:link((x,y-.26,z),(x+.43*r,y-.26,z+.42*r),.083,.05,'signal')
    tube((x,y-.27,z),(x,y-.18,z),r*.14,'rim')
def track(x,y,w,k):
    box(x,y,.36,w,1.52,.14,'black')
    for j in range(int(w/.42)):box(x-w/2+.24+.42*j,y,.46,.15,1.44,.12,'rust')
    for j in [-1,1]:box(x,y+.47*j,.58,w,.1,.17,'rim')
def roller(x,y,z,w,n):
    for j in (-1,1):box(x,y+.91*j,z-.06,w,.13,.34,'gun')
    for k in range(n):
        u=x+w*((k+.5)/n-.5)
        tube((u,y-.94,z),(u,y+.94,z),min(.18,.42*w/n),'rim')
def screen(x,y,z,w,h,seed):
    box(x,y,z,w,.2,h,'ink',.045)
    box(x,y-.104,z,w*.92,.022,h*.83,'aqua' if seed%2 else 'blue')
    for k in range(8):
        a=.07+.5*abs(sin(seed+k*.44))
        box(x+(k-3.5)*w*.103,y-.124,z+h*(a*.5-.29),w*.07,.021,h*a,'accent' if k<6 else 'warm')
def gantry(height):
    for j in [-1,1]:
        box(j*1.72,0,height/2,.39,1.33,height,'gun',.07)
        box(j*1.72,-.675,height/2,.17,.07,height-.3,'trim')
    box(0,0,height,4.18,1.59,.57,'trim',.08)
    for k in range(-4,5):box(k*.39,-.815,height,.21,.075,.47,'ink',rot=Matrix.Rotation(.5,3,'Y'))
def landmark(x,y,i):
    s=stage
    if s in (4,9,14,25,30):
        unit(x,y,i)
        local(x,y)
        if s==4:
            for j in (-1,1):
                for k in range(3):link((j*.81,.1,3.93),(j*2,.4*k,4.48-.23*k),.09,.09,['signal','arm','blue'][k])
        if s==9:
            drum(0,0,2.04,.44,2.09,'rim')
            box(0,0,1.49,2.42,2,1.1,'black',.12)
            box(0,-1.02,1.42,2.46,.06,.26,'trim')
        if s==14:
            for j in (-1,1):
                drum(j*.64,0,3.91,.47,1.76,'signal')
                drum(j*.64,0,5.58,.53,.21,'ink')
                tube((j*.64,0,5.7),(j*1.72,0,5.7),.13,'rust')
                drum(j*1.72,0,.51,.13,5.19,'rust')
        if s==30:
            box(0,-1.42,2.48,2.4,.26,.39,'ink')
            for k in range(9):box((k-4)*.19,-1.57,2.48,.104,.05,.19,'amber')
            wheel(0,0,3.62,.94,'ink','alu',True)
            link((0,-.29,3.62),(0,-.29,4.24),.05,.045,'black')
        if s in (25,30):
            for j in (-1,1):wheel(j*.97,-1.22,.56,.47,'gun')
        return
    local(x,y);ao(0,0,4,3.4)
    box(0,0,.16,4.1,3.36,.34,'ink',.06)
    box(0,0,.342,3.98,3.18,.062,'gun')
    for j in [-1,1]:box(1.63*j,-1.6,.37,.5,.08,.08,'accent')
    pool(0,-1.58,4,1.95,s in (5,7,11,13,15,24,26,28))
    if s==2:
        gantry(3.32)
        roller(0,-.53,.93,3.02,9)
        box(0,-.58,1.15,2.77,2.18,.09,'alu')
        for j in (-1,1):drum(j*1.14,0,1.96,.18,1.47,'rim')
        rot=Matrix.Rotation(.23*(-1 if i%2 else 1),3,'Y')
        box(0,-.37,2.3,3.02,.54,.73,'trim',.046,rot=rot)
        box(0,-.42,1.79,2.97,.28,.4,'alu',rot=rot)
        for k in range(7):box((k-3)*.36,-.681,2.3,.17,.064,.19,'ink',rot=rot)
    elif s==3:
        box(0,.37,1.99,3.74,2.49,3.27,'rust',.18)
        for j in (-1,1):
            drum(1.34*j,.4,3.47,.39,1.3+i%2,'black')
            for k in range(4):box(j*1.56,-.91,.79+k*.78,.58,.43,.69,'gun',.05)
        box(0,-.92,1.64,2.67,.25,2.4,'ink')
        box(0,-1.06,1.64,2.31,.05,1.88,'accent')
        for k in range(6):box(k*.4-1,-1.11,1.16,.26,.09,.86+.62*abs(sin(k+i)),'amber')
        for k in range(4):box(0,-1.11,2.79+k*.21,2.64,.19,.14,'black')
        box(0,-1.36,.68,2.29,.73,.12,'accent')
    elif s==5:
        for j in (-1,1):
            box(j*1.55,0,1.88,.32,.62,3.19,'blue',.055)
            box(j*1.55,-.35,2,.078,.11,2.64,'teal')
            box(j*1.24,0,1.28,.93,2.42,.23,'trim')
            for k in (-1,1):wheel(j*.97,k*.67,1.76,.48,'ink','rim')
        box(0,.13,1.81,1.73,2.56,.81,'alu',.19)
        box(0,.47,2.48,1.67,1.18,.72,'blue',.15)
        for k in range(6):box((k-2.5)*.22,-1.17,1.85,.14,.04,.38,'ink')
        box(0,1.23,3.15,3.49,.24,.82,'aqua',.04)
        for u,v in ((.59,.16),(.16,.59)):box(0,1.09,3.15,u,.05,v,'teal')
    elif s in (6,10):
        gantry(4.29)
        for j in [-1,1]:tube((j*1.01,0,4.09),(j*1.01,0,2.12),.056,'rim')
        if s==6:
            box(0,0,2.23,2.63,.62,.43,'patrol',.06)
            for j in [-1,1]:
                tube((j*.94,0,2.12),(j*.94,0,1.77),.09,'black')
                for k in range(7):
                    a=pi+k*pi/7;b=a+pi/7
                    tube((j*.94+.27+.27*cos(a),0,1.77+.27*sin(a)),(j*.94+.27+.27*cos(b),0,1.77+.27*sin(b)),.085,'arm')
            box(0,0,.88,2.83,2.36,1.04,'blue',.04)
            for k in range(11):box(.25*(k-5),-1.2,.88,.074,.08,.94,'rim')
        else:
            for k in range(6):drum(0,0,.72+k*.31,.84+k*.083,.32,'rust' if k%2 else 'gun',24)
            drum(0,0,2.57,1.29,.08,'accent',24)
            drum(0,0,2.65,1.09,.05,'amber',24)
            for j in (-1,1):link((j*1.05,0,3.35),(j*1.39,0,1.53),.18,.27,'patrol')
    elif s==7:
        for j in (-1,1):
            box(j*.94,0,2.04,1.79,1.76,3.39,'black',.07)
            for z,r in [(1.38,.81),(2.97,.62)]:
                wheel(j*.94,-.91,z,r,'gun')
                wheel(j*.94,-1.18,z,.48*r,'aqua')
        for k in range(10):box((k-4.5)*.36,1.18,2.33,.29,.49,3.98,'gun',.09,45)
    elif s==8:
        roller(0,0,1.34,4.13,10)
        for j in [-1,1]:
            for z in (1.37,2.78):box(0,1.09*j,z,4.16,.21,.19,'trim')
            for k in range(4):link((-2+k,1.09*j,1.37+1.41*(k%2)),(-1+k,1.09*j,2.78-1.41*(k%2)),.18,.16,'rim')
            wheel(j*1.35,-1,.83,.46,'gun')
    elif s in (11,26):
        if s==26:
            for j in range(3):
                for k in range(2):screen((j-1)*1.29,.65,1.99+k*1.12,1.27,1.08,i+j+k)
            box(0,-.59,.86,3.82,1.25,1.02,'gun',.09)
            for j in range(4):
                screen((j-1.5)*.89,-.43,1.63,.81,.62,i+j)
                for k in range(5):box((j-1.5)*.89+.14*(k-2),-1,1.39,.085,.105,.056,['teal','amber','ink'][k%3])
        else:
            for j in (-1,0,1):
                box(j*1.28,0,1.98,1.23,1.95,3.27,'gun',.055)
                screen(j*1.28,-1,2.84,1.06,.78,i+j)
                for k in range(5):
                    box(j*1.28,-1.03,.72+k*.32,.91,.11,.27,'black')
                    box(j*1.28-.31,-1.1,.72+k*.32,.14,.09,.12,'led' if k==2 else 'teal')
                drum(j*1.28,0,3.54,.16,.61,'trim')
    elif s in (12,15,16):
        for j in (-1,1):
            u=j*1.04
            drum(u,.48,.36,.52,3.06,'rust' if s==12 else 'gun')
            for z in (.51,2.36,3.32):drum(u,.48,z,.63,.16,'trim')
            tube((u,.48,3.02),(u,-.81,3.02),.39,'rim')
            if s==15:
                tube((u,-.72,3.02),(u,-.72,1.58),.39,'blue')
                wheel(u,-.95,1.44,.91,'aqua')
                for k in range(8):
                    a=k*pi/4
                    link((u+.21*cos(a),-1.25,1.44+.21*sin(a)),(u+.64*cos(a+.53),-1.25,1.44+.64*sin(a+.53)),.15,.13,'rim')
            elif s==12:
                wheel(u,-.81,3.02,.65,'signal','gun')
                for k in range(3):
                    a=k*pi/3
                    link((u+.55*cos(a),-1.09,3.02+.55*sin(a)),(u-.55*cos(a),-1.09,3.02-.55*sin(a)),.083,.08,'signal')
            else:
                wheel(u,-.83,3.02,.49,'rust')
                drum(u,-.79,.58,.22,2.23,'aqua')
        if s==16:
            box(0,-.48,.48,3.88,2.24,.16,'aqua')
            for k in range(14):box((k-6.5)*.27,-1.26,.62,.085,.69,.11,'rim')
        else:tube((-1.83,.33,.74),(1.83,.33,.74),.36,'blue')
    elif s==13:
        for j in (-1,1):box(j*1.84,0,2,.16,2.64,3.46,'gun')
        for k in range(2):
            z=.4+1.69*k
            box(0,0,z,3.76,2.63,.14,'ink')
            for j in range(4):
                u=(j-1.5)*.84
                drum(u,0,z+.08,.39,1.26,'aqua')
                drum(u,0,z+1.34,.29,.19,'rim')
                for dz in (.18,1.1):drum(u,0,z+dz,.399,.13,'accent')
                box(u,-.399,z+.73,.39,.05,.09,'alu')
                if j%2:box(u,-.4,z+.73,.09,.05,.39,'alu')
    elif s==17:
        roller(0,0,.86,2.22,6)
        for j in (-1,1):
            drum(j*1.57,0,.35,.48,.62,'arm')
            chain=[(j*1.57,0,.93),(j*1.8,.39,2.82),(j*.74,0,2.21),(j*.26,-.73,1.2)]
            for k in range(3):
                link(chain[k],chain[k+1],.39 if k<2 else .14,.31,'arm' if k<2 else 'rim',.048)
                u,v,h=chain[k];tube((u,v-.24,h),(u,v+.24,h),.25,'gun')
            for k in range(9):
                a=k*pi/9
                link((j*.26,-.75,1.22),(j*.26+.67*cos(a),-.75-.28*sin(k),1.22+.64*sin(a)),.025,.024,'teal' if k%2 else 'warm')
        pool(0,-1.58,2.9,2.75,True)
    elif s==18:
        box(0,0,1.26,3.72,2.44,1.79,'patrol',.12)
        box(0,-1.24,1.31,3.22,.08,1.48,'black')
        for k in range(13):box(.217*(k-6),-1.3,1.29,.095,.07,1.19,'gun')
        wheel(-.83,-1.35,1.31,.66,'rim')
        for j in [-1,1]:
            drum(j*1.17,.63,2,.23,1.98,'gun')
            drum(j*1.17,.63,3.82,.29,.45,'black')
            for k in range(4):drum(j*(.24+.37*k),-.47,2,.164,.66,'rust')
        screen(.76,-1.35,1.46,1.15,.81,i)
    elif s==19:
        roller(0,0,.91,4.14,11)
        for j in range(4):
            box(0,.41*j-.63,1.26,3.74,.34,.37,'accent',.053)
            for u in [-1,1]:box(u*1.87,.41*j-.63,1.26,.047,.31,.32,'amber')
        for j in [-1,1]:
            box(0,j*1.26,1.08,4.01,.18,1.33,'rust')
            for k in range(6):box((k-2.5)*.68,j*1.37,1.1,.104,.12,1.42,'gun')
    elif s==20:
        for j in (-1,0,1):
            u=j*1.28
            for h in (1.12,3.18):
                tube((u,-.73,h),(u,1,h),.24,'rust')
                for k in range(6):tube((u,-.74+.27*k,h),(u,-.63+.27*k,h),.42,'alu')
                box(u,-.91,h,.52,.28,.45,'trim')
            box(u,1.11,2.12,.77,.32,3.69,'gun')
            link((u,-1.12,1.12),(u,-1.18,3.14 if j!=0 else 2.36),.22,.22,'patrol')
            wheel(u,-1.12,1.12,.24,'rim')
        for h in (1.12,3.18):box(0,1.38,h,3.99,.24,.22,'rust')
    elif s==21:
        box(0,.41,1.15,2.46,1.86,1.12,'patrol',.17)
        for j in [-1,1]:
            wheel(j*1.15,-.36,.96,.57,'ink','gun')
            box(j*.71,-.77,1.99,.24,.33,3.36,'gun')
            box(j*.68,-1.22,1.07,.25,1.71,.14,'alu')
            box(j*.97,.91,2.16,.12,.18,2.58,'ink')
            drum(j*.91,.61,3.41,.16,.27,'amber')
        box(0,.31,3.36,2.42,2.04,.17,'patrol')
        for k in range(5):box(0,-.85,1.38+.24*k,1.52,.12,.089,'rim')
    elif s in (22,23):
        for j in [-1,1]:
            if s==22:
                box(j*.96,.98,1.56,1.82,.51,2.38,'gun')
                for k in range(34):
                    a=k*pi/3;b=a+pi/3
                    tube((j*.96+.54*cos(a),.81-.046*k,1.63+.54*sin(a)),(j*.96+.54*cos(b),.764-.046*k,1.63+.54*sin(b)),.074,'rim',8)
                box(j*.96,-1.07,1.63,1.79,.38,2.16,'trim',.11,j*19)
                for k in range(3):box(j*.96,-1.3,.96+.67*k,1.73,.086,.19,'ink',0,j*19)
            else:
                for k in range(3):box(j*.96,.46,1+k*.92,1.88,1.26,.89,'gun',.055)
                wheel(j*.96,-.36,1.94,.91,'signal','alu')
                wheel(j*.96,-.68,1.94,.49,'signal','alu')
                for k in range(4):box(j*.96+.35*(k-1.5),-.29,3.07,.21,.14,.33,'patrol',rot=Matrix.Rotation(.44,3,'Y'))
    elif s==24:
        track(0,-.63,4,0)
        for j in [-1,1]:
            link((-1.9,-.67+j*.47,.68),(1.9,.83+j*.47,.68),.14,.16,'trim')
            drum(j*1.51,.61,.39,.109,2.64,'gun')
            box(j*1.51,.61,2.76,.75,.52,1.68,'black',.18)
            for k in range(3):tube((j*1.51,.24,2.26+k*.49),(j*1.51,.44,2.26+k*.49),.178,('teal','amber','led')[k] if k==(i+j)%3 else 'gun')
    elif s==27:
        for j in (-1,1):
            box(j*1.84,.37,2,.16,1.59,3.36,'patrol')
            for k in range(2):
                box(0,.37,.45+k*1.63,3.54,1.49,.11,'gun')
                wheel(j*.84,-.17,1.27+k*1.63,.74,'black','gun')
        for j in range(3):
            drum(j*.84-.88,-1.12,.37,.38,1.08,'blue' if j else 'signal')
            for z in (.49,1.21,1.44):drum(j*.84-.88,-1.12,z,.39,.07,'rim')
    elif s==28:
        for j in [-1,1]:
            drum(j*1.36,0,.38,.62,1.22,'gun')
            for k in range(4):drum(j*1.36,0,.61+k*.28,.66,.12,'accent')
        box(0,0,2.11,3.87,2.69,.22,'aqua',.08)
        for j in [-1,1]:
            box(0,j*1.32,2.13,3.62,.06,.09,'teal')
            box(j*.76,0,2.89,1.42,1.91,1.36,'rim',.08)
            for k in [-1,1]:box(j*.76+.41*k,0,2.89,.14,1.97,1.42,'ink')
    elif s==29:
        tube((0,-1,1.98),(0,1.22,1.98),1.47,'rust',32)
        wheel(0,-1,1.98,1.52,'gun','rim')
        wheel(0,-1.28,1.98,.84,'black','alu',True)
        for j in (-1,1):
            drum(j*1.36,.46,.36,.24,3.42,'gun')
            wheel(j*1.36,.22,3.83,.46,'ink','alu',True)
    else:raise ValueError(s)

