using UnityEngine;

namespace NightShift
{
    internal sealed partial class NightBay
    {
        private readonly Vector3[] Decoys={At(-.8f,-3.6f),At(4.8f,1.3f)};
        private int NearDecoy => Range(Player,Decoys[0])<Range(Player,Decoys[1])?0:1;
        private Transform core;
        private Vector3 previousStep, heard, lastBank;
        private float noise, diversion, footCadence;
        private bool midBank;
        private readonly Transform[] ferries=new Transform[2];
        private bool OnMat(Vector3 p) => Mathf.Abs(p.z+4)<=1.17f && p.x>=-9 && p.x<=7.1f
            || Mathf.Abs(p.x-6)<=1.17f && p.z>=-4.9f && p.z<=5.7f;

        private void PrepareEcho()
        {
            foreach(Vector3 at in Decoys)
            {
                var stand=DemoVisualFactory.BayMarker(world,at,"Sounding tin",.97f);
                var tin=MachineModels.Build("KilnRosette",stand,Vector3.up*.59f);
                tin.localScale=Vector3.one*1.9f;
            }
            core=MachineModels.Build("CoolingCore",world,At(6,4.7f)+Vector3.up*.37f);
            core.localScale=Vector3.one*.58f;
        }
        private void Hear(Vector3 p,bool decoy)
        {
            if(!Alive) return;
            if(!decoy && diversion>0) return;
            heard=p; noise=2.3f;
            if(decoy)
            {
                diversion=3.6f;
                NightFracture.Play(Fracture.Echo,p,Vector3.forward,1.49f);
                // A strike that has already locked stays put. The next one follows the tin.
                if(wind<=0) delay=Mathf.Min(delay,.19f);
            }
        }
        private void TickEcho(float dt)
        {
            float travel=Range(Player,previousStep);
            previousStep=Player; footCadence+=travel; diversion-=dt; noise-=dt;
            if(!carrying) core.Rotate(0,dt*38,0,Space.World);
            if(travel>.001f && footCadence>.53f)
            {
                footCadence=0;
                if(!OnMat(Player))
                {
                    Hear(Player,false);
                    if(noise>0 && clock-age>.52f && diversion<=0)
                    { age=clock; NightFracture.Play(Fracture.Echo,Player,Vector3.forward,.94f); }
                }
            }
            if(!Alive || Machine.ForkControlled){ tell.Hide(); target.Hide(); wind=0; return; }
            if(wind<=0)
            {
                Face(noise>0?heard:Player,dt);
                if(noise<=0 || delay>0) return;
                aimPoint=heard; aimPoint.y=0; wind=.95f;
                game.Sound.Play("crane_lock",.47f);
            }
            wind-=dt;
            tell.Circle(aimPoint,2.18f); target.Circle(aimPoint,Mathf.Clamp01(wind)*1.98f+.13f);
            if(wind>0) return;
            tell.Hide(); target.Hide(); impact=1; delay=1.45f;
            DemoEffects.Impact(aimPoint+Vector3.up*.19f,Vector3.up,DemoGame.Energy,1.25f);
            NightFracture.Play(Fracture.Echo,aimPoint,Vector3.forward,2.18f);
            game.Sound.Play("echo_return",.79f);
            if(Range(Player,aimPoint)>2.35f) return;
            game.DamagePlayer(12,aimPoint,"听瓮 · 回响");
            if(carrying && game.Playing)
            {
                markLost=true; carrying=false;
                core.SetParent(world,true); core.position=Player+Vector3.up*.32f; core.localScale=Vector3.one*.58f;
                game.ShowHint("核心掉了。躲开震波，再把它捡起来。",2.5f);
            }
        }

        private void PrepareCrossing()
        {
            lastBank = Start;
            for (int i = 0; i < ferries.Length; i++)
                ferries[i] = DemoVisualFactory.FerryDeck(world, BridgeLayout.DeckPosition(i, 0), i == 0 ? "South traverse" : "North traverse");
        }

        private string CrossingObjective
        {
            get
            {
                if (BridgeLayout.OnBank(Player))
                    return BridgeLayout.AtShoreBerth(ferries[0].position) ? "走上第一段桥" : "等第一段桥靠过来";
                if (BridgeLayout.OnDeck(Player, ferries[0].position))
                    return BridgeLayout.AtIslandBerth(ferries[0].position) ? "走到中间平台" : "等桥靠到中间平台";
                if (BridgeLayout.OnDeck(Player, ferries[1].position)) return "走到对岸";
                return BridgeLayout.AtIslandBerth(ferries[1].position) ? "走上第二段桥" : "等第二段桥靠过来";
            }
        }

        private Vector3 CrossingGuide
        {
            get
            {
                if (BridgeLayout.OnBank(Player))
                    return BridgeLayout.AtShoreBerth(ferries[0].position) ? ferries[0].position : BridgeLayout.BoardingMark;
                if (BridgeLayout.OnDeck(Player, ferries[0].position)) return BridgeLayout.FirstLanding;
                if (BridgeLayout.OnDeck(Player, ferries[1].position)) return At(ferries[1].position.x, BridgeLayout.BankEdge + .4f);
                return BridgeLayout.AtIslandBerth(ferries[1].position) ? ferries[1].position : BridgeLayout.TransferMark;
            }
        }

        private void TickCrossing()
        {
            Vector3 pos = Player;
            bool island = BridgeLayout.OnIsland(pos);
            bool bank = BridgeLayout.OnBank(pos);
            bool supported = island || bank;

            for (int i = 0; i < ferries.Length; i++)
            {
                Vector3 old = ferries[i].position;
                Vector3 next = BridgeLayout.DeckPosition(i, clock);
                ferries[i].position = next;
                if (supported) continue;
                if (BridgeLayout.OnDeck(pos, old))
                {
                    game.Player.position = pos + next - old;
                    supported = true;
                }
                else supported = BridgeLayout.OnDeck(pos, next);
            }

            if (island && !midBank)
            {
                midBank = true;
                lastBank = Vector3.zero;
                game.Sound.Play("dispatch_latch", .65f);
            }
            if (!supported)
            {
                DemoEffects.Impact(pos, Vector3.up, DemoGame.Energy, .94f);
                markLost = true;
                game.DamagePlayer(5, pos, "掉下桥");
                if (game.Playing) game.ResetBridgeWalker(lastBank);
                game.ShowHint(midBank ? "等桥靠到平台，再上桥。" : "等桥靠过来，再走上去。", 2.2f);
            }
            if (midBank && !ready && pos.z >= BridgeLayout.BankEdge)
            {
                lastBank = At(pos.x, BridgeLayout.BankEdge + .45f);
                Release();
            }
            TickBridgePatrol();
        }

        private void TickBridgePatrol()
        {
            if (!Alive) return;
            float x = 5.55f * Mathf.Sin(clock * .98f);
            var cart = new Vector3(x, BridgeLayout.PatrolRailHeight, BridgeLayout.PatrolZ);
            Machine.transform.SetPositionAndRotation(cart, Quaternion.Euler(0, 90, 0));
            const float footRadius = .36f;
            Vector3 pos = Player;
            float clearance = BridgeLayout.PatrolHalfWidth + footRadius;
            if (Mathf.Abs(pos.z - cart.z) >= clearance || Mathf.Abs(pos.x - x) >= BridgeLayout.PatrolHalfLength + footRadius) return;

            // Push toward the nearer side of the cart, both on solid ground.
            pos.z = cart.z + (pos.z < cart.z ? -clearance : clearance);
            game.ResetBridgeWalker(pos);
            if (!ready || delay > 0) return;
            delay = 1.3f;
            game.Sound.Play("skate_flange", .76f);
            NightFracture.Play(Fracture.Shear, cart, Vector3.right, 1.3f);
            game.DamagePlayer(9, cart, "被巡逻车撞到");
        }
    }
}
