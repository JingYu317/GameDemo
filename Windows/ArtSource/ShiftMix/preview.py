"""Audition the four arrangements at matched playheads. This is a montage, not a gameplay recording."""
from pathlib import Path
import numpy as np
import soundfile as sf
base=Path(__file__).resolve().parent
audio=base.parents[1]/'Assets/Demo/Resources/NightShift/Audio'
files={p.stem:p for p in audio.rglob('*.wav')}
s=44100
x=np.zeros((32*s,2))
t=np.arange(len(x))/s
for i,name in enumerate(['workshop','combat','boss','extraction']):
    a,_=sf.read(files['music_'+name],frames=len(t))
    w=np.minimum(np.clip((t-8*i+.22)/.44,0,1),np.clip((8*(i+1)+.22-t)/.44,0,1))
    x+=a*np.sqrt(w[:,None])*.61
for pos,name,g in [(1.2,'dispatch_tick',.36),(2.2,'dispatch_switch',.43),(4,'yard_step_a',.32),(4.39,'yard_step_b',.34),
                   (7.62,'dispatch_launch',.73),(9.5,'rivet',.44),(9.82,'hit_rivet',.51),(10.25,'dash',.56),
                   (11.28,'yard_swing',.6),(11.48,'yard_heavy',.62),(13,'ram_windup',.52),(13.52,'ram_contact',.78),
                   (13.63,'yard_rattle',.33),(15.4,'boss_warn',.72),(16.13,'unit_kiln',.44),(18.75,'crane_lock',.55),
                   (19.1,'ram_windup',.55),(19.56,'ram_contact',.76),(20.05,'ram_aftershock',.84),
                   (20.12,'yard_break',.51),(21.41,'vent',.41),(23.25,'explode',.79),(26.1,'pickup',.37),(29,'success',.58)]:
    a,_=sf.read(files[name]);k=round(pos*s)
    x[k:k+len(a)]+=a[:,None]*g
x*=np.minimum(1,np.minimum(t*8,(32-t)*1.5))[:,None]
sf.write(base.parents[2]/'Docs/失控车间-声场试听.wav',np.tanh(x*1.42)*.92,s)

