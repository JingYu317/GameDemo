using UnityEngine;

namespace NightShift
{
    internal sealed partial class NightBay
    {
        private readonly Vector3 emitter=At(-8,0), receiver=At(5,5);
        private readonly FoundrySpan[] lightPath=new FoundrySpan[3];
        private Transform receiverLens;

        private void PrepareOptics()
        {
            Fixtures[0]=At(-3,0); Fixtures[1]=At(-3,5);
            for(int i=0;i<2;i++)
            {
                parts[i]=DemoVisualFactory.MirrorStand(world,Fixtures[i]);
                parts[i].localRotation=Quaternion.Euler(0,45,0);
            }
            var projector=DemoVisualFactory.BayMarker(world,emitter,"Arc lamp",1.35f);
            var coil=MachineModels.Build("ArcModule",projector,Vector3.up*.38f);
            coil.localRotation=Quaternion.Euler(0,90,0);
            receiverLens=DemoVisualFactory.BayMarker(world,receiver,"Photocell",1.5f);
            var eye=MachineModels.Build("CopperEar",receiverLens,Vector3.up*.83f);
            eye.localRotation=Quaternion.Euler(0,-90,0);
            for(int i=0;i<lightPath.Length;i++)
                lightPath[i] = new FoundrySpan(world, "Ionized projector path");
            TraceOptics();
        }

        private static float Limit(float position,float direction,float low,float high)
        {
            if(Mathf.Abs(direction)<.001f) return 100f;
            return ((direction>0?high:low)-position)/direction;
        }
        private void TraceOptics()
        {
            Vector3 p=emitter,d=Vector3.right; bool connected=false;
            for(int k=0;k<lightPath.Length;k++) lightPath[k].Hide();
            for(int k=0;k<lightPath.Length;k++)
            {
                float length=Mathf.Min(Limit(p.x,d.x,-12,12),Limit(p.z,d.z,-9,11));
                int index=-1;
                for(int i=0;i<parts.Length;i++)
                {
                    Vector3 n=parts[i].forward;
                    float incidence=Vector3.Dot(n,d);
                    if(Mathf.Abs(incidence)<.001f) continue;
                    float distance=Vector3.Dot(Fixtures[i]-p,n)/incidence;
                    if(distance>.04f && distance<length && Range(p+d*distance,Fixtures[i])<.77f)
                    { index=i; length=distance; }
                }
                float along=Vector3.Dot(receiver-p,d);
                if(along>.04f && along<length && Range(p+d*along,receiver)<.48f)
                { connected=true; index=-1; length=along; }
                Vector3 end=p+d*length;
                var line=lightPath[k];
                line.Show(p + Vector3.up * .84f, end + Vector3.up * .84f, .38f, new Color(.43f, 1.35f, 1.27f, .91f));
                if(index<0) break;
                d=Vector3.Reflect(d,parts[index].forward).normalized;
                p=end+d*.045f;
            }
            if(connected && !aligned)
            {
                NightFracture.Play(Fracture.Prism,receiver+Vector3.up*.58f,-d,1.55f);
                game.Sound.Play("prism_latch",.71f);
            }
            aligned=connected;
            if(!aligned) charged=0;
        }

        private void TickOptics(float dt)
        {
            if(aligned)
            {
                charged+=dt;
                if(charged>=2.2f)
                {
                    NightFracture.Play(Fracture.Prism,receiver,Vector3.right,2.6f);
                    Release(); return;
                }
            }
            if(!Alive || Machine.ForkControlled) { tell.Hide(); wind=0; return; }
            if(wind<=0)
            {
                Vector3 loop=At(2+Mathf.Cos(clock*.63f)*3.2f,2.9f+Mathf.Sin(clock*.63f)*2.2f);
                Machine.transform.position=Vector3.MoveTowards(Machine.transform.position,loop,dt*3.0f);
                Face(Player,dt);
                if(delay>0) return;
                origin=Machine.transform.position; heading=Player-origin; heading.y=0; heading=heading.normalized;
                if(heading.sqrMagnitude<.01f) heading=Vector3.right;
                wind=.89f;
            }
            wind-=dt; tell.Lane(origin,heading,11.3f,.42f);
            if(wind>0) return;
            tell.Hide(); delay=2.45f; impact=1;
            Vector3 end=origin+heading*11.3f;
            DemoEffects.Beam(origin+Vector3.up*1.32f,end+Vector3.up*.22f,DemoGame.Energy,.22f);
            NightFracture.Play(Fracture.Prism,end,heading,1.35f);
            game.Sound.Play("arc",.57f);
            if(LineDistance(Player,origin,heading,11.3f)<.76f) { markLost=true; game.DamagePlayer(13,origin,"棱镜鳐 · 折光"); }
        }
    }
}
