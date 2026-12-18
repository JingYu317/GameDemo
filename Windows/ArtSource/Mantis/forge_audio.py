"""Render stereo PCM assets. Requires numpy only."""
import numpy as np, wave
from pathlib import Path
out=Path(__file__).resolve().parents[2]/'Assets/Demo/Resources/NightShift/Shear02/Forge'
out.mkdir(exist_ok=True)
R=44100
rng=np.random.default_rng(6702)
sin,exp,pi=np.sin,np.exp,np.pi
def times(d):return np.arange(round(R*d))/R
def noise(t,lo,hi):
    f=np.fft.rfftfreq(len(t),1/R)
    a=np.fft.rfft(rng.normal(size=len(t)))
    a*=np.minimum(1,(f/lo)**2)*np.minimum(1,(hi/(f+1))**3)
    x=np.fft.irfft(a,n=len(t))
    return x/x.std()
def osc(f):return 2*pi*np.cumsum(f)/R
def fm(p,depth):return sin(p+depth*sin(2.73*p+.52*sin(5.41*p)))
def sub(t):return sin(osc(32+98*exp(-t*16)))*exp(-t*4.5)
def master(name,x,loop=False,level=.84):
    x=np.tanh(1.45*x+.16*np.tanh(6*np.diff(x,prepend=0)))
    # Diffused early steel reflections and alternating late taps
    channels=[]
    for side in (0,1):
        wet=x.copy()
        for j,ms in enumerate((19,33,52,79,117,157,185,213,246,284,313)):
            n=int((ms+side*(j%3+1)*2)*R/1000)
            y=np.roll(x,n)
            if not loop:y[:n]=0
            wet+=y*((-1)**(j+side))*.163*exp(-ms/178)
        if not loop:
            wet*=np.clip(np.arange(len(x))/35,0,1)*np.clip(np.arange(len(x))[::-1]/1400,0,1)
        channels.append(wet)
    a=np.stack(channels,1);a*=level/max(.001,np.max(abs(a)))
    with wave.open(str(out/(name+'.wav')),'wb') as w:
        w.setparams((2,2,R,0,'NONE','NONE'));w.writeframes(np.int16(32767*a).tobytes())
    print(name,len(a)/R,round(20*np.log10(np.sqrt((a*a).mean())),2))
for k,name in enumerate(('Razor','Anvil','Arc','Fracture','Roar','Meltdown','Chime','Tear','Jet')):
    t=times([.69,1.35,.85,1.66,2.05,2.85,.31,.55,.85][k])
    clang=fm(osc((425+74*k)*(1+.9*exp(-t*16))),1.3)*exp(-t*11)
    grit=noise(t,1700,7000)*exp(-t*28)
    x=.21*clang+.29*grit+.31*sin(osc(89+180*exp(-t*53)))*exp(-t*19)
    if k not in (0,6,7,8): x+=1.15*sub(t)+noise(t,48,370)*.56*exp(-t*4)
    if k==0:x+=.44*fm(osc(280+2100*exp(-t*9)),1.13)*exp(-t*8)+noise(t,650,3800)*.4*exp(-((t-.07)/.056)**2)
    if k==2:x+=(noise(t,800,5500)*.39+.21*fm(osc(750+230*sin(46*t)),2))*exp(-6*t)*(.6+.4*sin(255*t))
    if k in (3,7):x+=.37*noise(t,880,9400)*exp(-t*9)*np.maximum(.04,sin(150*t+sin(530*t)))+.41*fm(osc(65+870*exp(-4*t)),.92)*exp(-t*3.6)
    if k in (4,5):
        p=osc(42+40*exp(-((t-.32)/.26)**2)+5*sin(t*31))
        x+=(np.tanh(3*fm(p,1.4))+.31*noise(t,150,2400))*exp(-1.8*t)
        if k==5:
            for delay in (.13,.31,.62):x+=np.roll(.59*sub(t)+noise(t,60,1500)*exp(-t*6)*.54,int(delay*R))
    if k==6:x+=.51*sin(osc(140+230*exp(-t*40)))*exp(-t*27)+.16*sin(2*pi*2431*t)*exp(-t*19)
    if k==8:x+=noise(t,185,2000)*.51*exp(-t*4)
    master(name,x)
for k in range(3):
    t=times(1)
    p=osc((118+50*k)*(1+5*t*t))
    master('Rise'+str(k+1),t**1.4*(.39*fm(p,.7)+.23*noise(t,420,3200)+.27*sin(p*1.014)))
# 8-bar parts; wrap every note's tail to the next downbeat.
for layer,bpm in enumerate((120,120,140)):
    beat=60/bpm
    mix=times(32*beat)*0
    def add(pos,x,gain):
        n=round(pos*beat*R)
        mix[(n+np.arange(len(x)))%len(mix)]+=x*gain
    t=times(.59)
    kick=sin(osc(49+149*exp(-43*t)))*exp(-10*t)+.23*noise(t,1300,5300)*exp(-t*140)
    snare=(.56*noise(t,570,4800)+sin(2*pi*187*t))*exp(-t*15)
    for bar in range(8):
        root=[36.71,36.71,43.65,38.89,36.71,32.7,43.65,34.65][bar]
        for j in range(16):
            pos=bar*4+j/4
            if layer!=1:
                if j in (0,6,8,11,14) or (layer==2 and j not in (4,12,7,15)):add(pos,kick,.87)
                if j in (4,12) or (bar%4==3 and j>=13):add(pos,snare,.68)
                if j%2==0 or layer==2:add(pos,noise(t,5900,10400)*exp(-t*(18 if j==14 else 54)),.096)
            if j in (0,2,3,6,8,10,11,14) or (layer==2 and j in (5,7,13)):
                f=root*2**([0,0,0,12,0,0,7,0,0,0,0,3,0,0,7,5][j]/12)
                p=2*pi*f*t
                env=np.minimum(1,t*550)*exp(-t*(8 if j in (0,6,14) else 19))
                if layer==0:add(pos,(sin(p)+.35*fm(p*2,.44))*env,.62)
                else:
                    chord=np.tanh(4*(sin(p*2)+.56*sin(p*3.006)+.24*sin(p*4.02)+.12*noise(t,1600,3300)))
                    add(pos,(chord+.62*sin(p))*env,.74 if layer==1 else .43)
            if layer==1 and j in (2,7,10,15):add(pos,fm(2*pi*956*t,1.38)*exp(-t*16),.18)
            if layer==2 and j in (0,8):
                add(pos,sin(osc(510+105*sin(13*t)))*sin(pi*t/.59)**3,.125)
    master(['Drive120','Foundry120','Redline140'][layer],mix,True)

