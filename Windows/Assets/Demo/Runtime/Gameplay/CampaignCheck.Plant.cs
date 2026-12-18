#if NIGHTSHIFT_CAMPAIGN_CHECK
using System.Collections;
using UnityEngine;
namespace NightShift {
 public sealed partial class DemoGame {
    private sealed partial class SortLine {
        internal void ReviewBoss(){
            if(route!=null){index=route.nodes.Length-1;kind=6;BuildRoom();}
            else g.roguelikeWave=3;
            g.Player.position=plan.ox.Point+new Vector3(-5,0,-3);
            if(g.roguelikeStageNumber==28)g.Player.position=plan.ox.Point+new Vector3(-6,0,5);
            g.PlaceCombatCamera();
            g.SpawnRoguelikeBoss();
        }
    }
    private sealed partial class CampaignCheck {
        IEnumerator ForgePortrait(Transform rig, string label="Front",float heading=0){
            yield return new WaitForEndOfFrame();
            const int w=2560,h=1440;
            bool zenith=FromEnv("ZENITH_CHECK",0)>0;
                bool prism=FromEnv("PRISM_CHECK",0)>0;
                bool aero=FromEnv("AERO_CHECK",0)>0;
            bool arthro=FromEnv("ARTHRO_CHECK",0)>0;
            var pivot=rig.position+Vector3.up*(zenith?(level==30?3.88f:level==25?2.8f:1.96f):prism?(level==24?2.48f:level==11?2.44f:level==16?1.12f:1.48f):aero?(level==5?2.2f:level==18?1.81f:1.97f):arthro?(level==20?1.55f:level==10?1.29f:1.1f):level==9?2.14f:level==22?1.31f:1.79f);
            var go=new GameObject("Forge QA camera");var cam=go.AddComponent<Camera>();
            cam.CopyFrom(game.GameCamera);cam.enabled=false;
            var data=go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.SetRenderer(1);data.requiresColorTexture=true;data.renderPostProcessing=true;
            var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
            var hidden=new System.Collections.Generic.List<Renderer>();
            try{
                if(label=="Isolated"){
                    foreach(var other in UnityEngine.Object.FindObjectsByType<DemoEnemy>(FindObjectsSortMode.None)){
                        if(other==game.roguelikeStageBoss)continue;
                        foreach(var mesh in other.GetComponentsInChildren<Renderer>()){
                            if(mesh.forceRenderingOff)continue;
                            mesh.forceRenderingOff=true;hidden.Add(mesh);
                        }
                    }
                }
                cam.targetTexture=rt;cam.aspect=(float)w/h;cam.orthographic=true;
                cam.orthographicSize=zenith?(level==30?4.08f:level==25?2.98f:level==27?1.96f:2.48f):prism?(level==24?2.86f:level==11?2.34f:2.16f):aero?(level==21?2.55f:level==15?2.27f:1.94f):arthro?(level==20?2.49f:level==13?1.95f:2.16f):level==9?3.08f:level==22?2.22f:2.56f;
                cam.transform.rotation=Quaternion.Euler(heading!=0?34:24,rig.eulerAngles.y+180+(heading!=0?heading:level==9||level==17||level==12||level==20?53:30),0);
                cam.transform.position=pivot-cam.transform.forward*14;cam.nearClipPlane=10.35f;cam.farClipPlane=90;
                cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,$"L{level:00}-{label}.png"),tex.EncodeToPNG());
            }finally{foreach(var mesh in hidden)if(mesh)mesh.forceRenderingOff=false;
                cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Destroy(tex);Destroy(go);}
        }
        IEnumerator PlantCheck(){
            Application.targetFrameRate=FromEnv("PLANT_FPS",180);
            if(FromEnv("ZENITH_CHECK",0)>0)for(int id=1;id<=30;id++){
                var host=new GameObject("Rig inventory");
                host.SetActive(false);
                var body=new GameObject("Body").transform;body.SetParent(host.transform,false);
                Need(FactorySculpt.Build(body,host.transform,id,"Boss"),"factory_"+id);
                var actor=body.GetComponentInChildren<BeastMotion>(true);
                Need(actor && (id==2?actor.name=="Boss_S02":actor.Imported),"source_"+id);
                int tris=0;
                foreach(var mr in body.GetComponentsInChildren<MeshRenderer>(true)){
                    Need(mr.sharedMaterial&&mr.sharedMaterial.shader.isSupported,"shader_"+id);
                    var mesh=mr.GetComponent<MeshFilter>().sharedMesh;
                    for(int m=0;m<mesh.subMeshCount;m++)tris+=(int)mesh.GetIndexCount(m)/3;
                }
                Report($"ASSET {id:00} {actor.name} {tris}");Destroy(host);yield return null;
            }
            for(level=FromEnv("PLANT_CHECK",1);level<=FromEnv("PLANT_LAST",30);level++){
                if(level==2)continue;
                bool zenith=FromEnv("ZENITH_CHECK",0)>0;
                bool prism=FromEnv("PRISM_CHECK",0)>0;
                bool aero=FromEnv("AERO_CHECK",0)>0;
            bool arthro=FromEnv("ARTHRO_CHECK",0)>0;
                if(zenith && !(level is 25 or 27 or 28 or 30))continue;
                if(prism && !(level is 4 or 11 or 16 or 23 or 24))continue;
                if(aero && !(level is 5 or 7 or 15 or 18 or 21))continue;
                if(arthro && !(level is 8 or 10 or 12 or 13 or 20))continue;
                bool forge=FromEnv("FORGE_CHECK",0)>0;
                if(forge && !(level is 3 or 9 or 14 or 17 or 22))continue;
                bool review=FromEnv("BEAST_CHECK",0)>0;
                if(review && !(level is 1 or 6 or 19 or 26 or 29))continue;
                game.StartPractice(ShiftRoute.Stops[level-1]);
                yield return Wait(5);
                game.lineA.ReviewBoss();
                yield return Wait(5);
                var boss=game.roguelikeStageBoss;
                Need(boss && boss.Performer && game.PlantActive,"spawn rig");
                var rig=boss.Performer;
                Report($"L{level:00} {game.CurrentBossKit30.BossTitle} joints={rig.JointCount} sockets={rig.Sampled}");
                Need(rig.Sampled && rig.JointCount>0,"ports");
                if(review||forge||arthro||aero||prism||zenith){
                    Need(rig.Imported && Mathf.Abs(boss.HitRadius-1.42f)<.001f,"rig/hit radius");
                    yield return Wait(16);
                    Report($"BEAST L{level:00} radius={boss.HitRadius:F2} scale={boss.transform.lossyScale} pivot={rig.transform.position}");
                    yield return SaveFrame($"L{level:00}-Start");
                    if(zenith||prism||aero||arthro||forge)yield return ForgePortrait(rig.transform);
                    if(arthro||aero||prism||zenith){
                        yield return ForgePortrait(rig.transform,"Opposite",-46);
                        yield return ForgePortrait(rig.transform,"Profile",-73);
                        yield return ForgePortrait(rig.transform,"Quarter",63);
                        yield return ForgePortrait(rig.transform,"Isolated",zenith?-23:prism?(level==4?-58:level==24?-19:-32):aero?(level==21?-54:level==15?-35:-24):level==20?-52:level==10?-35:level==12?59:-39);
                    }
                    yield return View02($"L{level:00}-Detail",boss.transform.position+Vector3.up*(zenith?(level==30?3.88f:level==25?2.8f:1.96f):prism?(level==24||level==11?2.45f:1.37f):aero?1.94f:arthro?(level==20?1.51f:1.12f):forge?(level==22?1.3f:level==9?2.1f:1.75f):level==29?2:1.18f),zenith?4.57f:aero?3.45f:arthro?(level==20?3.5f:3.04f):forge?(level==9?3.74f:3.15f):level==29?4.35f:2.9f);
                }
                for(int rank=1;rank<=3;rank++){
                    phase="P"+rank;
                    int start=game.plantHits, serial=game.factorySerial;
                    if(rank>1)boss.Body.SetTrialHealth(rank==2?.54f:.28f);
                    for(int j=0;j<1600;j++){
                        if(j%150==149)Report($"waiting {level} {rank} {game.factoryAction} weak={game.FactoryWeak} hp={boss.Body.HealthNormalized} serial={game.factorySerial} slot={game.factoryLastSlot}");
                        game.health=100;
                        if(game.hasActiveDraft)game.PickRunMod(0);
                        yield return null;
                        if(game.plantPhase==rank && game.plantHits>start && game.factorySerial>serial && game.cueBlows>0 && game.factoryCastLive && game.factoryLastSlot==rank-1)break;
                    }
                    Need(game.plantPhase==rank && game.plantHits>start && game.factorySerial>serial && game.cueBlows>0 && game.factoryCastLive && game.factoryLastSlot==rank-1,"phase hit");
                    Report($"PASS L{level:00} {phase} {game.factoryAction} {game.factoryKind} hits={game.plantHits}");
                    yield return Wait(8);
                    yield return SaveFrame($"L{level:00}-P{rank}");
                }
                if(arthro){
                    Report(rig.ArthroCheck());
                    Need(rig.ArthroRan,"joint motion");
                }
                if(zenith){Report(rig.ZenithCheck());Need(rig.ZenithRan,"zenith pivot");}
                if(prism){Report(rig.PrismCheck());Need(rig.PrismRan,"prism pivot");}
                if(aero){
                    Report(rig.AeroCheck());
                    Need(rig.AeroRan,"aero animation/pivot");
                }
                game.OpenFactoryWeakness(1);
                yield return Wait(12);
                Need(game.FactoryWeak,"weak");
                boss.Body.TakeDamage(10000000);
                game.RegisterDeath(boss,null);
                yield return Wait(5);
                Need(!game.PlantActive,"release");
                Report($"DONE L{level:00}");
            }
            Report("ALL DONE");
            Application.Quit(0);
        }
    }
 }
}
#endif
