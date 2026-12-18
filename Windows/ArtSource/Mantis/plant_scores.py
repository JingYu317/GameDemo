"""Render stereo PCM assets. Requires numpy only."""
import numpy as np, wave
from pathlib import Path
out=Path(__file__).resolve().parents[2]/'Assets/Demo/Resources/NightShift/Kilns'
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
# 8-bar parts; wrap every note's tail to the next downbeat.
for chapter,(tempo,final,rootHz,notes,hits) in enumerate([
 (118,138,36.71,[0,0,3,1,0,-2,7,5],[0,3,6,8,11,14]),
 (122,142,32.7,[0,7,0,5,3,1,0,-2],[0,5,7,8,10,13]),
 (120,140,41.2,[0,-2,3,0,-5,0,1,-2],[0,2,6,9,11,15]),
 (124,144,34.65,[0,1,0,6,0,1,5,3],[0,3,5,8,10,14]),
 (119,139,38.89,[0,3,7,5,0,7,-2,1],[0,4,6,8,12,15]),
 (124,145,30.87,[0,0,1,6,5,3,1,7],[0,2,5,7,8,11,13,15])]):
 for layer,bpm in enumerate((tempo,tempo,final)):
    beat=60/bpm
    mix=times(32*beat)*0
    def add(pos,x,gain):
        n=round(pos*beat*R)
        mix[(n+np.arange(len(x)))%len(mix)]+=x*gain
    t=times(.59)
    kick=sin(osc(49+149*exp(-43*t)))*exp(-10*t)+.23*noise(t,1300,5300)*exp(-t*140)
    snare=(.56*noise(t,570,4800)+sin(2*pi*187*t))*exp(-t*15)
    for bar in range(8):
        root=rootHz*2**(notes[bar]/12)
        for j in range(16):
            pos=bar*4+j/4
            if layer!=1:
                if j in hits or (layer==2 and j not in (4,12,7,15)):add(pos,kick,.87)
                if j in (4,12) or (bar%4==3 and j>=13):add(pos,snare,.68)
                if j%2==0 or layer==2:add(pos,noise(t,5900,10400)*exp(-t*(18 if j==14 else 54)),.096)
            if j in hits or j in (2,10) or (layer==2 and j in (5,7,13)):
                f=root*2**([0,0,0,12,0,0,7,0,0,0,0,3,0,0,7,5][j]/12)
                p=2*pi*f*t
                env=np.minimum(1,t*550)*exp(-t*(8 if j in (0,6,14) else 19))
                if layer==0:add(pos,(sin(p)+.35*fm(p*2,.44))*env,.62)
                else:
                    chord=np.tanh(4*(sin(p*2)+.56*sin(p*3.006)+.24*sin(p*4.02)+.12*noise(t,1600,3300)))
                    add(pos,(chord+.62*sin(p))*env,.74 if layer==1 else .43)
            if layer==1 and j in (2,7,10,15):add(pos,fm(2*pi*(720+chapter*89)*t,1.38)*exp(-t*16),.18)
            if layer==2 and j in (0,8):
                add(pos,sin(osc(510+105*sin(13*t)))*sin(pi*t/.59)**3,.125)
    master(f'Plant{chapter}_{layer}',mix,True)

