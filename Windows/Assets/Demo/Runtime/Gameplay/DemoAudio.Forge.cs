using UnityEngine;
using System.Collections.Generic;
namespace NightShift {
 public sealed partial class DemoAudio {
    readonly Dictionary<string,AudioClip> forgeClips=new Dictionary<string,AudioClip>();
    readonly AudioSource[] tracks=new AudioSource[3];
    readonly ForgeDuck[] gates=new ForgeDuck[3];
    AudioSource lift02,metal02;
    int section;
    float release02,lastPing=-1;
    bool muted02;
    void LoadForge(){
        if(metal02)return;
        foreach(string key in "Drive120 Foundry120 Redline140 Razor Anvil Arc Fracture Roar Meltdown Chime Tear Jet Rise1 Rise2 Rise3".Split(' ')){
            var clip=Resources.Load<AudioClip>("NightShift/Shear02/Forge/"+key);
            if(!clip){Debug.LogError("Missing Forge "+key);continue;}
            clip.LoadAudioData();forgeClips[key]=clip;
        }
        for(int i=0;i<3;i++){
            var obj=new GameObject("S02 music "+i);obj.transform.SetParent(transform,false);
            var src=tracks[i]=obj.AddComponent<AudioSource>();src.playOnAwake=false;
            src.clip=forgeClips[i==0?"Drive120":i==1?"Foundry120":"Redline140"];
            src.volume=0;src.loop=true;src.priority=18;
            gates[i]=obj.AddComponent<ForgeDuck>();
        }
        lift02=Source(false);metal02=Source(false);
        lift02.priority=metal02.priority=14;
    }
    internal void ForgePhase(int phase,int plant=-1){
        LoadForge();
        if(section==0){
            double start=AudioSettings.dspTime+.085;
            muted02=false;
            for(int i=0;i<3;i++){
                var s=tracks[i];
                var stem=plant<0?null:Resources.Load<AudioClip>($"NightShift/Kilns/Plant{plant}_{i}");
                if(plant>=0&&!stem)Debug.LogError($"Missing stem {plant}/{i}");
                s.clip=stem?stem:forgeClips[i==0?"Drive120":i==1?"Foundry120":"Redline140"];
                s.volume=0;
            }
            start=AudioSettings.dspTime+.085;
            foreach(var s in tracks)s.PlayScheduled(start);
        }
        section=phase;release02=0;Mix();
        if(phase>1)ForgeHit("Roar",.96f);
        Debug.Log($"[Forge] phase={section} stems={tracks.Length} assets={forgeClips.Count}");
    }
    internal void ForgeEnd(bool kill){
        if(section==0)return;
        ForgeCancel();
        Debug.Log($"[Forge] end kill={kill} rendered={gates[0].frames}/{gates[1].frames}/{gates[2].frames} duckSamples={gates[0].lowered}/{gates[1].lowered}/{gates[2].lowered}");
        foreach(var s in tracks)s.Stop();
        section=0;lift02.Stop();metal02.Stop();
        release02=kill?Time.unscaledTime+2.35f:0;
        if(kill)ForgeHit("Meltdown",1.15f);
        Mix();
    }
    void TickForge(){
        if(release02>0&&Time.unscaledTime>=release02){release02=0;Mix();}
        if(section==0)return;
        bool pause=bossSoundsPaused||requestedGain<.8f;
        if(muted02!=pause){
            if(pause){lift02.Pause();metal02.Pause();}else{lift02.UnPause();metal02.UnPause();}
        }
        for(int i=0;i<3;i++){
            var s=tracks[i];
            if(muted02!=pause){if(pause)s.Pause();else s.UnPause();}
            float level=i==0?(section<3?.86f:0):i==1?(section==2?.63f:0):(section==3?.88f:0);
            s.volume=Mathf.MoveTowards(s.volume,level*musicGain*backgroundGain*duck,Time.unscaledDeltaTime*1.45f);
        }
        muted02=bossSoundsPaused||requestedGain<.8f;
    }
    internal void ForgeRise(float duration){
        if(section==0)return;
        double end=AudioSettings.dspTime+duration;
        foreach(var gate in gates)System.Threading.Volatile.Write(ref gate.strike,end);
        lift02.Stop();lift02.clip=forgeClips["Rise"+section];
        lift02.volume=effects.volume*.68f;
        lift02.pitch=1/Mathf.Max(.34f,duration-.03f);
        lift02.Play();lift02.SetScheduledEndTime(end-.030);
    }
    internal void ForgeCancel(){
        if(!lift02)return;
        lift02.Stop();
        foreach(var gate in gates)System.Threading.Volatile.Write(ref gate.strike,0);
    }
    internal void ForgeHit(string key,float amount){
        if(!metal02||!forgeClips.TryGetValue(key,out var clip))return;
        if(key=="Tear"||key=="Chime"){
            if(Time.unscaledTime-lastPing<.055f)return;
            lastPing=Time.unscaledTime;
        }
        metal02.PlayOneShot(clip,amount*effects.volume);
    }
 }
}
