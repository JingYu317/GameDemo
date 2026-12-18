"""Render a single sample-locked diesel, brake and hydraulic cue."""
from pathlib import Path
import numpy as np, wave
rate=48000
t=np.arange(3*rate)/rate
rng=np.random.default_rng(410)
def ramp(x):return np.clip(x,0,1)
def noise(n):return np.convolve(rng.normal(size=len(t)),np.ones(n)/np.sqrt(n),'same')
def tone(hz):return np.sin(2*np.pi*np.cumsum(hz+0*t)/rate)
rpm=34+4*ramp(t/.44)-16*ramp((t-1.81)/.49)-7*ramp((t-2.68)/.23)
motor=sum(tone(rpm*k)/k**.88 for k in range(1,13))
diesel=np.tanh(.65*motor+.09*noise(42)+.045*noise(6)*(1+tone(rpm*2)))*ramp(t/.36)*(.81-.4*ramp((t-1.84)/.46))*ramp((2.87-t)/.23)
brake=(.29*noise(48)+.12*noise(7)+.06*tone(474+74*ramp((t-1.8)/.4)+3*tone(13)))*ramp((t-1.8)/.07)*ramp((2.31-t)/.34)
lift=(.07*(noise(8)-noise(31))+.042*tone(350+103*ramp((t-2.3)/.45)))*ramp((t-2.3)/.082)*ramp((2.87-t)/.13)
for start,gain in [(2.836,.36),(2.88,.65)]:
 u=t-start
 lift+=gain*(tone(104)+.38*tone(617)+.24*noise(6))*np.exp(-np.maximum(u,0)*48)*ramp(u/.001)
out=np.tanh(diesel+brake+lift)*ramp((3-t)/.035)
with wave.open(str(Path(__file__).resolve().parents[2]/'Windows/Assets/Demo/Resources/NightShift/Lobby/Arrival.wav'),'wb') as w:
 w.setparams((1,2,rate,len(t),'NONE',''));w.writeframes((out*26500).astype('<i2').tobytes())
