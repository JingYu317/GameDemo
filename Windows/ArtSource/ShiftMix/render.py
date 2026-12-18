"""Shift mix. Run with Python 3, numpy, scipy and soundfile. Sources are the shipped pre-mix stems."""
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy import signal as sig
from functools import lru_cache
base=Path(__file__).resolve().parent
out=base.parents[1]/'Assets/Demo/Resources/NightShift/Audio'
S=44100
pi=np.pi
sin=np.sin
exp=np.exp
rng=np.random.default_rng(1747)
def time(d): return np.arange(round(d*S))/S
def filt(x,lo,hi):
    return sig.sosfilt(sig.butter(2,[lo,hi],fs=S,btype='band',output='sos'),x,axis=0)
def unit(x): return x/(np.max(np.abs(x))+1e-10)
def air(t,lo,hi): return unit(filt(rng.normal(size=len(t)),lo,hi))
def env(t,a,d): return (1-exp(-t/a))*exp(-t/d)
def pitch(t,f,slide=0,tau=.04): return 2*pi*(t*f+slide*tau*(1-exp(-t/tau)))
@lru_cache(None)
def read(n):
    x,r=sf.read(base/'Sources'/(n+'.wav'),always_2d=True)
    x=sig.resample_poly(x.mean(1),S,r)
    start=np.flatnonzero(abs(x)>np.max(abs(x))*.045)
    return unit(x[max(0,start[0]-80):] if len(start) else x)
def sample(n,rate=1):
    x=read(n)
    return np.interp(np.arange(0,len(x),rate),np.arange(len(x)),x)
def lay(x,y,delay=0,g=1):
    j=round(delay*S)
    n=min(len(y),len(x)-j)
    if n>0:x[j:j+n]+=y[:n]*g
def steel(t,f,d):
    x=sum(sin(pitch(t,f*k)+.3*i)*env(t,.0008,d/(1+i*.54))/(1+i*.6)
          for i,k in enumerate([1,1.481,2.71,4.18,6.55,8.13]) if f*k<15500)
    return unit(x)
def slam(t,f,d):
    p=pitch(t,f,118,.023)
    return np.tanh(1.8*sin(p)+.57*sin(1.998*p)+.28*sin(3.09*p))*env(t,.0014,d)
def room(x,amount,sec):
    t=time(sec)
    ir=air(t,180,6100)*exp(-5*t/sec)
    ir[:720]=0
    return x+amount*sig.fftconvolve(x,ir/np.linalg.norm(ir))[:len(x)]
def save(path,x,g):
    x=filt(x,29,17300)
    x=np.tanh(x*1.64)
    x=unit(x)*g
    x[:48]*=np.linspace(0,1,48)
    x[-min(len(x),1640):]*=np.linspace(1,0,min(len(x),1640))
    sf.write(path,x,S,subtype='PCM_16')
def effects(path):
    n=path.stem
    if n.startswith('bay_'):
        # Wrap the fan, steam and eddy tails at the sample boundary.
        t=time(8); f={'bay_steam':102,'bay_motor':48,'bay_furnace':36}[n]
        y=air(t,53,420 if f<60 else 5800)
        y=(y+.24*sin(pitch(t,f))+.13*sin(pitch(t,f*2+1)))*(.66+.17*sin(t*pi)+.17*sin(t*.75*pi))
        x=y+np.resize(read(n),len(t))*.18
        x[:220]=x[:220]*np.linspace(0,1,220)+x[-1]*np.linspace(1,0,220)
        sf.write(path,unit(x)*.50,S)
        return
    heavy=n in 'ram_contact ram_aftershock crane_hit crane_hot explode grenade hit_grenade yard_heavy yard_break break bell_drop dispatch_launch breakout_power yard_furnace forklift_shear'.split()
    alert=n in 'warn boss_warn breakout_alarm crane_lock'.split()
    ui=n in 'dispatch_latch dispatch_tick dispatch_switch ui equip objective pickup success core'.split()
    step='step' in n or 'grate' in n
    move=n.startswith(('unlatch','vent','overheat')) or n in 'dash pull reel_in wheel_cast yard_swing ram_windup yard_servo yard_grit'.split()
    f=rng.uniform(.91,1.1)
    d=1.4 if heavy else .28 if step else min(1.65,max(.24,len(read(n))/S*1.13))
    t=time(d); x=np.zeros_like(t)
    # Original recordings retain their distinctive product / tool attacks, never used for the new score melody.
    lay(x,sample(n,.98 if ui or alert else .91),0,.37 if heavy else .58 if step else .39)
    if heavy:
        deep=n in ['ram_aftershock','crane_hot','explode','dispatch_launch','bell_drop']
        x+=slam(t,43 if deep else 57,.205 if deep else .141)*.87
        x+=.82*air(t,95,1350)*env(t,.002,.24)+.46*steel(t,109*f if deep else 161*f,.28)
        lay(x,sample('yard_clank',.63*f),.009,.78)
        lay(x,sample('yard_heavy',.73*f),.042,.65)
        lay(x,air(t,1300,7400)*env(t,.023,.24),.045,.33)
        for j in range(6):
            lay(x,sample('yard_rattle' if j%2 else 'yard_hit',rng.uniform(.82,1.7)),.079+j**1.46*.034,.33/(1+j*.31))
    elif step:
        x+=.5*slam(t,96*f,.048)+air(t,380,1980)*env(t,.013,.045)*.42
        lay(x,sample('yard_rattle',1.56*f),.052,.23)
    elif alert:
        for j in range(3 if n=='boss_warn' else 2):
            p=pitch(t,(570 if n=='boss_warn' else 850)*(1+j*.122),-107,.024)
            lay(x,np.tanh(sin(p)*1.4+.23*sin(p*2))*env(t,.007,.055),j*.152,.49)
        x+=steel(t,397,.12)*.25
    elif ui:
        lay(x,sample('yard_servo',1.55*f),0,.41)
        x+=steel(t,726 if n=='pickup' else 436*f,.062)*.35
        if n in ('success','core','objective','equip'):
            for j,hz in enumerate([293.66,440,587.33]): lay(x,steel(t,hz,.142),j*.078,.39)
    elif move:
        backwards=n in ('pull','ram_windup','reel_in')
        sweep=air(t,230,3600)*env(t,d*.14,d*.21)
        x+=1.72*(sweep[::-1] if backwards else sweep)
        x+=sin(pitch(t,197*f,-139 if backwards else 200,d*.27))*env(t,.034,d*.21)*.35
        lay(x,sample('yard_servo',.87*f),d*.65 if backwards else 0,.42)
    else:
        # Contacts separate the metal transient from the lower chassis resonance.
        arc='arc' in n or 'coil' in n or 'prism' in n
        rotary='saw' in n or n=='forklift_drive'
        x+=slam(t,(122 if arc else 78)*f,.063)*.46
        x+=steel(t,(394 if arc else 186)*f,.105)*.31
        x+=air(t,760,7100)*env(t,.001,.043)*.74
        if arc or rotary:
            phase=pitch(t,86 if rotary else 145,41,.12)
            x+=air(t,435,6700)*(1+.85*sin(phase))*env(t,.008,d*.32)*.56
        else:lay(x,sample('yard_clank',1.33*f),.026,.42)
    save(path,room(x,.26 if heavy else .118,.7 if heavy else .26),.9 if heavy else .56 if ui or step else .75)
for path in sorted(out.rglob('*.wav')):
    if not path.name.startswith('music_'): effects(path)
print('foley complete',flush=True)

# 32 bars, 120 bpm. Shared downbeats, double-time boss, half-time machine idle.
beat=.5
def hz(note):return 440*2**((note-69)/12)
@lru_cache(None)
def voice(name,note,length):
    f=hz(note);t=time(length)
    p=pitch(t,f,f*.027,.016)
    if name=='bass':
        x=np.tanh(1.52*sin(p)+.65*sin(p*2)+.28*sin(p*3+.2)+.23*sin(p*5))
        y=(x+.42*sin(p))*env(t,.003,length*1.35)
    if name=='bar':
        x=sin(p+1.6*sin(p*2.001)*exp(-t*7))+.22*sin(3.011*p)*exp(-t*3)
        y=(x*env(t,.003,.48)+steel(t,f*2,.195)*.19)
    if name=='chug':
        # Detuned power fifths through a bandlimited cabinet. Pick at the head of each stroke.
        strings=0
        for ratio in (1,1.4983,2.006):
            q=p*ratio+.008*sin(41*t)
            strings+=sum(sin(q*k+.027*k*k)*exp(-t*k*1.65)/k for k in range(1,13))
        x=np.tanh(2.9*strings*exp(-t*1.7)+air(t,900,5700)*exp(-t*85)*1.6)
        y=filt(x,103,3490)*env(t,.002,length*1.4)
    if name=='pad':
        y=sum(sin(p*(1+c*.0031)*k+.28*c)*k**-1.55 for c in (-1,0,1) for k in range(1,7))
        y*=np.minimum(1,t/.32)*np.minimum(1,(length-t)/.52)
    y*=np.clip((length-t)/min(.07,length*.18),0,1)
    return unit(y)
def score(title,index):
    N=S*64; mix=np.zeros((N,2)); send=np.zeros_like(mix)
    def put(x,pos,g,pan=0,wet=.12):
        k=round(pos*S)%N
        a=x[:,None]*g*np.sqrt([1-pan,1+pan])
        m=min(len(x),N-k)
        for dest,level in ((mix,1),(send,wet)):
            dest[k:k+m]+=level*a[:m]
            if m<len(a):dest[:len(a)-m]+=level*a[m:]
    t=time(.64)
    kick=slam(t,46,.099)+.49*air(t,1700,4400)*exp(-t*185)
    snare=.53*slam(t,173,.067)+1.49*air(t,460,8100)*env(t,.001,.094)
    lay(snare,sample('yard_hit',1.32),.008,.44)
    thump=sample('yard_heavy',.66)
    tick=sample('yard_servo',1.71)
    lever=sample('yard_rattle',1.24)
    bars=[38,38,34,36,38,41,34,33] # D minor, last bar leans into A
    if index==3:bars=[41,41,36,38,34,38,36,36]
    riff=[(0,0),(3,0),(6,12),(8,0),(10,7),(13,0)]
    for b in range(32):
        start=b*2; root=bars[b%8]; section=b//8
        breakdown=section==2 and b%8<4
        heavy=index in (1,2)
        fill=b%4==3
        # Late backbeat, alternating tool strokes and velocity, four-bar turnarounds.
        kicks=[[0,10],[0,3,6,10],[0,3,6,8,10,14],[0,6,10]][index]
        if breakdown:kicks=[0,10]
        for s in kicks:put(kick,start+s*.125,.56 if heavy else .34)
        for s in ([4,12] if heavy and not breakdown else [8]):
            put(snare,start+s*.125+.009,.43 if heavy else .24,.08,.29)
            put(thump,start+s*.125-.004,.27,-.18,.39)
        for s in range(0,16,1 if index==2 and not breakdown else 2):
            u=time(.21)
            put(air(u,5900,13800)*exp(-u*(19 if s==14 else 53)),start+s*.125+rng.uniform(0,.009),
                (.22 if s%4==2 else .105)*(.6 if index==0 else 1),.46 if s%4 else -.38)
        for s in [0,3,6,11,14]:
            put(lever if s in [3,11] else tick,start+s*.125,.098 if heavy else .19,(-.43 if s%2 else .48),.31)
        if fill:
            for j in range(3 if heavy else 2):
                put(slam(t,144-26*j,.071),start+1.625+j*.125,.32,(-.45+.4*j),.25)
        # Powertrain ostinato; leave breathing room on the front half of the bridge.
        notes=riff if heavy and not breakdown else [(0,0),(6,7),(10,0)]
        for s,add in notes:
            if fill and s>=13:continue
            n=root+add
            put(voice('bass',n,.227 if heavy else .54),start+s*.125,.33 if heavy else .24,0,.01)
            if heavy and not breakdown and (s in [0,6,10] or index==2):
                for side in [-1,1]:
                    put(voice('chug',n+12+side*.047,.36 if s==0 else .20),start+s*.125+.009*side,.17 if index==1 else .235,.72*side,.18)
        for j,offset in enumerate([12,19,24]):
            put(voice('pad',root+offset,2.5),start-.23,.123 if not heavy or breakdown else .074,(j-1)*.62,.48)
        if b%2==0:
            put(sample('yard_break',.58 if b%4==0 else .8),start,.19,-.38,.64)
        # Five-note alarm motif answered by a longer phrase rather than repeating one arpeggio.
        if b%2==0 and (index!=2 or b%8!=6):
            motif=[(0,62),(3,69),(6,65),(11,64),(14,62),(20,57),(25,60),(28,62)]
            if b%8==6:motif=[(0,65),(4,62),(10,60),(15,57),(22,61),(27,64)]
            if index==3:motif=[(0,69),(5,72),(9,76),(14,74),(20,72),(27,69)]
            for j,(s,n) in enumerate(motif):
                if section==0 and j in [1,4,6]:continue
                if section==2 and j%2:continue
                a=voice('bar',n+(12 if section==3 and s>=20 else 0),1.46)
                pos=start+s*.125
                put(a,pos,.146 if heavy else .19,.23,.57)
                put(a,pos+.375,.04,-.58,.44)
        if b%8==7:
            u=time(1.9)
            put(air(u,380,7100)*np.power(u/1.9,3),start,.25,.1,.17)
    for ch in range(2):
        u=time(1.75); ir=air(u,175,5800)*exp(-u*3.9);ir[:1200]=0
        tail=sig.fftconvolve(send[:,ch],ir/np.linalg.norm(ir))
        mix[:,ch]+=tail[:N];mix[:len(tail)-N,ch]+=tail[N:]
    mix=sig.sosfilt(sig.butter(2,32,'highpass',fs=S,output='sos'),np.vstack((mix[-S:],mix)),axis=0)[S:]
    mix=np.tanh(mix*(.188/np.std(mix))*1.31)*.87
    print(title,'rms',np.std(mix),'peak',np.max(abs(mix)),flush=True)
    sf.write(out/('music_'+title+'.wav'),mix,S)
for i,title in enumerate(['workshop','combat','boss','extraction']):score(title,i)

