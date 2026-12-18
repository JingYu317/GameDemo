"""Original mechanical transients built from damped steel modes, filtered friction and short room returns."""
from pathlib import Path
import math, random, struct, wave
out=Path(__file__).resolve().parents[1]/'Assets/Demo/Resources/NightShift/Audio/Dispatch'
rate=32000
def sound(name,duration,modes,grit,slide,echo,seed):
    rng=random.Random(seed); samples=[]; low=0; phase=0
    for i in range(int(rate*duration)):
        t=i/rate; n=rng.uniform(-1,1); low+=.18*(n-low)
        tone=sum(a*math.sin(math.tau*f*t)*(1-math.exp(-t*580))*math.exp(-t*d) for f,a,d in modes)
        friction=(n-low)*grit*math.exp(-t*32)*(1-math.exp(-t*380))
        phase+=math.tau*slide[0]*math.exp(-t*slide[1])/rate
        value=tone+friction+slide[2]*math.sin(phase)*math.exp(-t*13)
        for sec,gain in echo:
            offset=int(sec*rate)
            if i>=offset:value+=gain*samples[i-offset]
        samples.append(value)
    peak=max(abs(s) for s in samples)
    with wave.open(str(out/(name+'.wav')),'wb') as w:
        w.setparams((1,2,rate,0,'NONE',''))
        w.writeframes(b''.join(struct.pack('<h',round(24000*s/peak*min(1,(len(samples)-i)/310))) for i,s in enumerate(samples)))
sound('heron_cut',.56,[(171,.59,12),(698,.36,15),(1341,.27,22),(3190,.11,35)],.69,(1040,17,.42),[(.043,.22),(.086,.09)],330)
sound('prism_latch',.71,[(446,.35,9),(671,.42,7),(1117,.19,11),(1814,.18,14)],.08,(223,2,.20),[(.071,.24)],91)
sound('echo_return',.92,[(122,.63,8),(323,.33,9),(407,.20,9),(744,.14,14)],.10,(481,6.4,.41),[(.105,.33),(.195,.17)],12)
sound('bell_drop',1.22,[(66,.91,8),(154,.68,5),(347,.4,5.4),(520,.3,6.9),(959,.32,8.4),(1683,.13,12)],.43,(149,8,.51),[(.086,.24),(.147,.17)],74)
sound('skate_flange',.43,[(309,.42,12),(1207,.27,16),(1733,.31,15)],.39,(600,4,.39),[(.052,.17)],561)
