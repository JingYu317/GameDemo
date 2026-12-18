from pathlib import Path
import wave,numpy as np
root=Path(__file__).resolve().parents[1]
out=root/'Windows/Assets/Demo/Resources/NightShift/Impact'
out.mkdir(exist_ok=True)
V=root/'assets/video';V.mkdir(exist_ok=True)
sr=48000
rng=np.random.default_rng(173)
def save(p,a):
 with wave.open(str(p)+'.wav','wb') as w:
  w.setparams((1,2,sr,0,'NONE',''));w.writeframes((a*27000).astype('<i2').tobytes())
mix=np.zeros(20*sr)
def make(id,d,k):
 t=np.arange(round(d*sr))/sr
 n=rng.normal(0,1,len(t))
 low=np.convolve(n,np.ones(38)/6.2,'same')
 def tone(f):return np.sin(np.cumsum(np.broadcast_to(f,t.shape))*2*np.pi/sr)
 def burst(x,start,rate):return x*np.exp(-rate*np.maximum(0,t-start))*(t>=start)
 f=(335+32*k)
 metal=sum(tone(f*p) for p in [1,2.73,5.41,8.29])/3
 click=burst(n+.6*metal,0,132)
 bass=tone(32+98*np.exp(-19*t))
 air=low*.55+n*.16
 motor=sum(tone((32+3*np.sin(2*np.pi*t))*p) for p in [1,2,4,7])/4+air*.21
 body=burst(bass+low*.55,.042,4.8/d)
 tail=burst(metal+air,.092,6/d)
 a=.64*click+body+tail*.46
 if id=='engine':a=motor
 if id=='hook':a=click+tone(610+230*np.sin(29*t))*.36+burst(metal+n,.112,27)
 if id=='rip':a=burst(metal+n,0,54)+burst(bass*1.6+low,.05,4)+tail
 if id=='air':a=burst(air,0,5)+burst(metal*.6+low,.18,16)+burst(n,.24,48)
 if id=='arc':a=tone(104)*.42+burst(n+low,.047,54)+n*.24*(tone(62)>.3)+body
 if id=='cut':a=burst((metal+n*.33)*tone(41),0,5)+body+tail
 if id=='fracture':a+=burst(n*.54+metal,.114,6)+burst(n,.16,7)*.22
 a=np.tanh(a*1.47)
 for s,g in [(0.037,.16),(.078,.12),(.187,.08),(.25,.047)]:
  h=int(sr*s)
  if len(a)>h:a[h:]+=a[:-h]*g
 if id!='engine':a*=np.minimum(1,(d-t)*16)
 else:a[-1200:]=a[-1200:]*(1-np.arange(1200)/1200)+a[:1200]*(np.arange(1200)/1200);a=a[1200:]
 return a/max(1,abs(a).max())
clips={}
for name,d in dict(engine=2.025,hook=.38,slam=1.42,cut=.71,arc=.58,rip=1.2,fracture=.83,gun=.24,clang=.38,air=.61,ram=.52).items():
 for i in range(3):
  a=make(name,d,i);save(out/(name+str(i)),a);clips[name]=a
def add(s,id,g):
 i=round(s*sr);a=clips[id][:len(mix)-i];mix[i:i+len(a)]+=a*g
for i in range(10):add(2*i,'engine',.18 if i<6 else .53)
for i in range(40):add(i*.5,'ram',.14 if i%4 else .32)
for s in (2.89,3.45,4.11,5.08):add(s,'hook',.6)
for i in range(12):add(5+i*.126,'slam',.38)
for s,id in [(3,'arc'),(6.64,'slam'),(7.62,'air'),(8.1,'cut'),(8.34,'fracture'),(9.21,'cut'),(10.6,'clang'),(11.41,'slam'),(12.45,'hook'),(13.3,'air'),(15.34,'fracture'),(15.56,'arc'),(16.4,'gun'),(16.62,'gun'),(17.34,'ram'),(18.48,'rip'),(19.21,'slam')]:add(s,id,.86)
mix[-12000:]*=np.linspace(1,0,12000)
save(root/'tmp/lore',np.tanh(mix*1.45))

