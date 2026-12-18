using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        ShearFX plantFx;
        internal bool PlantActive => plantFx;
        int plantPhase, plantHits;
        float lastPlantPunch;
        void StartPlant()
        {
            plantFx=ShiftWorld.Node(RunWorld,"Boss performance",Vector3.zero).gameObject.AddComponent<ShearFX>();
            plantFx.game=this;
            plantFx.plant=true;
            plantFx.EnableHeat(GameCamera.GetUniversalAdditionalCameraData());
            roguelikeStageBoss.Performer?.FitPorts();
            plantHits=0;
            lastPlantPunch=-1;
            PlantPhase(1);
        }

        void PlantPhase(int rank)
        {
            var kit=CurrentBossKit30;
            plantPhase=rank;
            plantFx.SetPlant(rank,kit.Primary,kit.Secondary);
            Sound?.ForgePhase(rank,(roguelikeStageNumber-1)/5);
            if(rank==1)return;
            var boss=roguelikeStageBoss;
            var at=boss.transform.position;
            plantFx.Temper(at,Vector3.forward,4.8f);
            plantFx.PhasePulse(at);
            boss.Performer?.Surge();
            SteelPunch(at,.066f);
        }

        void RetirePlant()
        {
            if(plantPhase==0)return;
            Sound?.ForgeEnd(false);
            if(plantFx){
                plantFx.ReleaseLens();
                Destroy(plantFx.gameObject,2.7f);
            }
            plantFx=null;
            plantPhase=0;
        }

        void PlantStrike(FactoryZone zone, Vector3 at,bool first,bool last,bool heavy,bool ultimate,float proximity)
        {
            plantHits++;
            bool moving=zone.Shape is FactoryShape.Rush or FactoryShape.Saw or FactoryShape.Volley;
            var boss=roguelikeStageBoss;
            var axis=zone.B-zone.A;
            axis.y=0;
            if(axis.sqrMagnitude<.001f)axis=boss.transform.forward;
            var key=factoryKind switch {
                BossSkillKind.ScissorCrossSlash or BossSkillKind.PlasmaGatlingFan=>"Razor",
                BossSkillKind.TeslaArcFence or BossSkillKind.VolumetricLaserGrid or BossSkillKind.RailgunSnipeLance or BossSkillKind.GravitySingularity=>"Arc",
                BossSkillKind.CryoFrostBreath or BossSkillKind.AcidGeyserDeluge or BossSkillKind.SteamCycloneVortex=>"Jet",
                _=>"Anvil"
            };
            Sound?.PlantMaterial(factoryKind,CueBearing(at),cueBlows,proximity);
            Sound?.ForgeHit(key,(first?.86f:last?.72f:.48f)*proximity);
            if(boss.Performer)boss.Performer.Clap();
            plantFx.Temper(at,axis.normalized,Mathf.Clamp(zone.Radius,1.45f,moving?2.5f:4.8f));
            if((heavy||ultimate)&&(first||last)&&proximity>.52f && Time.time-lastPlantPunch>.58f){
                lastPlantPunch=Time.time;
                SteelPunch(at,ultimate?.067f:.051f);
            }
        }

        internal void PaintPlant(ShearFX fx)
        {
            if(plantFx!=fx || !roguelikeStageBoss || roguelikeStageBoss.Body.IsDead)return;
            var rig=roguelikeStageBoss.Performer;
            if(!rig)return;
            fx.Ports(rig,FactoryWeak,factoryCastLive?factoryKind:BossSkillKind.HydraulicShockSlam);
            if(!factoryCastLive)return;
            int moving=0;
            foreach(var z in factoryZones){
                float t=factoryClock-z.Fire;
                if(t<0 || t>=z.Life || moving>=5)continue;
                if(z.Shape is FactoryShape.Rush or FactoryShape.Volley or FactoryShape.Saw){
                    float u=t/z.Life;
                    fx.Wake(Vector3.Lerp(z.A,z.B,z.Shape==FactoryShape.Saw?4*u*(1-u):u),z.B-z.A);
                    moving++;
                }
            }
        }
    }
}
