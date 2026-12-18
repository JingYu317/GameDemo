using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace NightShift {
 public sealed partial class DemoGame {
    EnemyArmor steelBody;
    int steelPhase,steelRound,steelIndex,steelLast;
    float steelLock,steelDash,trialLanding;
    bool stormUnlocked,stormPriority;
    readonly List<int> steelBag=new List<int>(5);
    readonly System.Random steelRng=new System.Random();
    static readonly int[][] steelPools={new[]{1,2,3,4,5},new[]{6,7,8,9,10},new[]{11,12,13,14}};
    static readonly bool steelTrial=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-mantisTrial")>=0;

    static readonly bool steelArena=steelTrial&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-steelArena")>=0;
    void ClearSteel(){
        if(steelBody!=null){Sound?.ForgeEnd(steelBody.IsDead);steelBody.PhaseFloor=0;}
        steelBody=null;
        steelLock=steelDash=trialLanding=0;
        steelPhase=steelRound=steelIndex=steelLast=0;
        stormUnlocked=stormPriority=false;
        steelBag.Clear();
    }
    void InitSteel(EnemyArmor body){
        ClearSteel();
        steelBody=body;
        steelPhase=1;
        Sound?.ForgePhase(1);
        body.PhaseFloor=body.MaxHealth*.50f;
        mantisFx=RunWorld.GetComponent<ShearFX>();
        mantisFx.Spectrum(1);
        ShuffleSteel();
    }
    void SteelLog(string line){
        if(steelTrial||Debug.isDebugBuild)Debug.Log($"[S02] {elapsed:F2} {line}");
    }
    void ShuffleSteel(){
        steelBag.Clear();
        steelBag.AddRange(steelPools[steelPhase-1]);
        if(steelPhase==2)steelBag.AddRange(steelPools[2]);if(stormUnlocked)steelBag.Add(15);
        for(int n=steelBag.Count-1;n>0;n--){
            int k=steelRng.Next(n+1);
            (steelBag[k],steelBag[n])=(steelBag[n],steelBag[k]);
        }
        if(steelBag[0]==steelLast)(steelBag[0],steelBag[1])=(steelBag[1],steelBag[0]);
        steelIndex=0;steelRound++;
        SteelLog($"P{steelPhase} BAG {steelRound} [{string.Join(",",steelBag)}]");
    }
    void SetSteelTrial(DemoEnemy boss,int phase){
        StopFactoryCast();
        if(phase==1)InitSteel(boss.Body);
        else {ClearSteel();steelBody=boss.Body;}
        boss.Body.SetTrialHealth(1);
        factoryRest=factoryCooldown=factoryExposed=0;
        bossPhaseTwoTriggered=bossPhaseThreeTriggered=false;
        if(phase==1)return;
        BeginSteelGate(boss,phase);
        trialLanding=.49f;
    }
    void BeginSteelGate(DemoEnemy boss,int phase){
        StopFactoryCast();
        steelPhase=phase;if(phase==2){Note02("双镰过热  ·  引至主压床",2);reserveFuel=true;}
        Sound?.ForgePhase(phase);
        steelLock=1.2f;
        steelDash=factoryRest=factoryExposed=factoryCooldown=0;
        steelRound=steelLast=0;
        followQueued=isFollow=false;
        bossPhaseTwoTriggered=true;
        bossPhaseThreeTriggered=phase==3;
        float ratio=phase==2?.50f:.33f;
        steelBody.PhaseFloor=steelBody.MaxHealth*ratio;
        if(steelBody.Health>steelBody.PhaseFloor)steelBody.SetTrialHealth(ratio);
        ShuffleSteel();
        Sound?.Play("armor_pulse",.82f);
        Sound?.Play("breakout_alarm",phase==3?.68f:.48f);
        cameraShake=Mathf.Max(cameraShake,.68f);
        mantisFx.EnableHeat(GameCamera.GetUniversalAdditionalCameraData());
        mantisFx.Spectrum(phase);
        SteelPunch(boss.transform.position,.07f);
        mantisFx.Temper(boss.transform.position,boss.transform.forward,4.3f);
        mantisFx.PhasePulse(boss.transform.position);
        SteelLog($"LOCK P{phase} hp={steelBody.HealthNormalized:F2} duration=1.20");
    }
    void ReadSteelKeys(DemoEnemy boss){
        var kb=Keyboard.current;
        if((steelTrial||Debug.isDebugBuild)&&kb!=null){
            int key=kb.f1Key.wasPressedThisFrame?1:kb.f2Key.wasPressedThisFrame?2:0;
            if(key!=0){SteelLog($"TRIAL F{key}");SetSteelTrial(boss,key);}
        }
    }
    bool TickSteelGate(DemoEnemy boss,float dt){
        if(steelLock<=0 && steelPhase<2 && steelBody.Health<=steelBody.PhaseFloor){
            BeginSteelGate(boss,steelPhase+1);
            // This frame's dt elapsed before the gate was raised.
            return true;
        }
        if(steelLock>0){
            float k=1-steelLock/1.2f;
            if(boss.Performer)boss.Performer.MantisPose(3,-.99f+.98f*Mathf.Sin(k*Mathf.PI),1);
            if(boss.CastLight)boss.CastLight.intensity=7+25*Mathf.Sin(k*Mathf.PI);
            steelLock=Mathf.Max(0,steelLock-dt);
            if(steelLock<=0){
                if(boss.Performer)boss.Performer.MantisPose(0,0,1);
                if(boss.CastLight)boss.CastLight.intensity=steelPhase==3?8:5;
                steelBody.PhaseFloor=0;
                if(trialLanding>0)steelBody.SetTrialHealth(trialLanding);
                trialLanding=0;
                SteelLog($"UNLOCK P{steelPhase} hp={steelBody.HealthNormalized:F3}");
            }
            return true;
        }
        if(steelPhase>=2&&!stormUnlocked&&steelBody.HealthNormalized<=.100001f){
            stormUnlocked=stormPriority=true;
            steelBag.Insert(steelIndex,15);
            steelDash=0;
        }
        if(stormPriority&&!factoryCastLive&&!FactoryWeak)factoryCooldown=factoryRest=0;
        return false;
    }

    bool ScheduleSteel(DemoEnemy boss,Vector3 player,float dt){
        if(steelIndex==steelBag.Count)ShuffleSteel();
        int id=steelBag[steelIndex];
        bool melee=id==1||id==4||id==6||id==7||id==11;
        var at=boss.transform.position;
        if(melee && (player-at).sqrMagnitude>5.8f*5.8f && steelDash<1.45f){
            if(steelDash==0){
                Sound?.Play("ram_windup",.56f);
                SteelLog($"CLOSE id={id} distance={(player-at).magnitude:F1}");
            }
            steelDash+=dt;
            if(steelPhase==1)lineA?.BreakPillars(at,Vector3.MoveTowards(at,player,4));Vector3 target=TryCampaignDetour(at,4,out var corner)?corner:player;
            Vector3 delta=target-at;delta.y=0;
            if(delta.sqrMagnitude>.001f)boss.transform.rotation=Quaternion.LookRotation(delta);
            boss.transform.position=MoveBody(at,Vector3.ClampMagnitude(delta,dt*26),1.28f);
            return false;
        }
        steelDash=0;
        factorySerial++;
        factoryClock=factoryDamageLock=factoryImpactLock=0;
        signature=Signature.None;
        finisherConnected=ramBlocked=evadeScored=followQueued=isFollow=false;
        evadeUntil=bossBannerTimer=0;
        StartMantis(boss,player,id);
        // Consume only after the cast has a valid timeline.
        if(factoryZones.Count==0)throw new System.InvalidOperationException("Missing S02 timeline "+id);
        steelLast=id;steelIndex++;stormPriority=false;
        SteelLog($"P{steelPhase} B{steelRound} {steelIndex}/{steelBag.Count} CAST {id:D2} {factoryAction} zones={factoryZones.Count}");
        return true;
    }
 }
}
