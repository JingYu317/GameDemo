using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    // The sight and the shot trace the same swept path, including the first solid wall.
    internal sealed class LoaderFlight
    {
        internal const float BlastRadius = 3.8f;
        private const float FlightSpeed = 30f;
        private const float BankBonus = 4.8f, Skin = .05f;
        private readonly DemoGame game;
        private readonly PlayerLoader loader;
        private readonly DemoEnemy cargo;
        private readonly HashSet<DemoEnemy> contacts = new HashSet<DemoEnemy>();
        private Vector3 ground, direction;
        private float remaining, travelled, contactHold;
        private bool canBank, banked, feeding, furnace;
        private float feedTime;
        private int bankHits;
        private Vector3 feedStart;
        private readonly Quaternion releaseRotation;
        private float takeoffHeight, legLength, legDistance;

        internal LoaderFlight(DemoGame game, PlayerLoader owner, DemoEnemy cargo, Vector3 from, Vector3 direction, float range)
        {
            this.game=game; loader=owner; this.cargo=cargo;
            ground=from; this.direction=direction; remaining=range;
            takeoffHeight=cargo.transform.position.y; releaseRotation=cargo.transform.rotation;
            legLength=range;
            canBank=owner.Attachment==LoaderFit.Rebound;
        }

        internal static float Wall(Vector3 point,Vector3 direction,float budget,out Vector3 normal)
        {
            float distance=budget; normal=Vector3.zero;
            if (Physics.SphereCast(point+Vector3.up*.85f,.44f,direction,out RaycastHit hit,budget,~0,QueryTriggerInteraction.Ignore))
            {
                Vector3 n=hit.normal; n.y=0;
                if(n.sqrMagnitude>.04f) { distance=hit.distance; normal=n.normalized; }
            }
            if (Mathf.Abs(direction.x)>.0001f)
            {
                float t=((direction.x>0 ? 17.55f : -17.55f)-point.x)/direction.x;
                if(t<=distance) { distance=Mathf.Max(0,t); normal=direction.x>0 ? Vector3.left : Vector3.right; }
            }
            if (Mathf.Abs(direction.z)>.0001f)
            {
                float t=((direction.z>0 ? 13.35f : -11.35f)-point.z)/direction.z;
                if(t<=distance) { distance=Mathf.Max(0,t); normal=direction.z>0 ? Vector3.back : Vector3.forward; }
            }
            return distance;
        }

        private static bool PressEntry(Vector3 from,Vector3 forward,float length,out float entry)
        {
            Vector3 offset=from-PlayerLoader.PressPoint;
            float along=Vector3.Dot(offset,forward);
            float c=offset.sqrMagnitude-1.32f*1.32f;
            if (c<=0) { entry=0; return true; }
            float disc=along*along-c;
            entry=disc<0 ? -1 : -along-Mathf.Sqrt(disc);
            return entry>=0 && entry<=length;
        }

        private static float Leg(Vector3 from,Vector3 forward,float budget,bool press,out Vector3 normal,out bool crushed,
            out bool fed, ReflowYard reflow)
        {
            float length=Wall(from,forward,budget,out normal);
            fed=false;
            crushed=false;
            if (press && PressEntry(from,forward,length,out float entry))
            { normal=Vector3.zero; crushed=true; return entry; }
            if (reflow != null && reflow.IntakeAlong(from, forward, length, out float opening))
            { normal=Vector3.zero; fed=true; return opening; }
            return length;
        }

        internal readonly struct AimPath
        {
            internal readonly Vector3 Start, Turn, ReturnStart, End;
            internal readonly bool Bank, Crushed, Burst, Fed;
            internal Vector3 Landing => Crushed ? PlayerLoader.PressPoint : End;

            internal AimPath(Vector3 start, Vector3 turn, Vector3 returnStart, Vector3 end, bool bank, bool crushed, bool burst, bool fed = false)
            {
                Start = start;
                Turn = turn;
                ReturnStart = returnStart;
                End = end;
                Bank = bank;
                Crushed = crushed;
                Burst = burst;
                Fed = fed;
            }

            internal RecoveryHit? Predict(DemoEnemy target)
            {
                RecoveryHit? hit = PredictAt(target, 0f);
                if (!hit.HasValue || !target.OnFactoryTrack) return hit;

                // A rail target moves between the last rendered aim and the next flight sweep.
                // Only show a confirmed hit when it survives a short change in release timing.
                const float releaseMargin = .14f;
                return PredictAt(target, -releaseMargin) == hit && PredictAt(target, releaseMargin) == hit
                    ? hit : null;
            }

            private RecoveryHit? PredictAt(DemoEnemy target, float releaseOffset)
            {
                bool moving = target.OnFactoryTrack;
                Vector3? point = moving ? AtPassage(target, Start, Turn, releaseOffset) : (Vector3?)null;
                if (InLane(target, Start, Turn, out _, point)) return RecoveryHit.Throw;
                float turnTime = (Turn - Start).magnitude / FlightSpeed;
                if (Bank)
                {
                    point = moving ? AtPassage(target, ReturnStart, End, turnTime + releaseOffset) : (Vector3?)null;
                    if (InLane(target, ReturnStart, End, out _, point)) return RecoveryHit.Rebound;
                }
                if (BlastReachesAt(target, releaseOffset)) return RecoveryHit.Burst;
                return null;
            }

            internal bool BlastReaches(DemoEnemy target) => BlastReachesAt(target, 0f);

            private bool BlastReachesAt(DemoEnemy target, float releaseOffset) => Burst && WithinBlast(target, Landing, BlastRadius,
                target.OnFactoryTrack ? target.ForecastImpact((Landing - Start).magnitude / FlightSpeed + releaseOffset) : (Vector3?)null);

            private static Vector3 AtPassage(DemoEnemy target, Vector3 start, Vector3 end, float delay)
            {
                var point = target.transform.position;
                Vector3 delta = end - start;
                float length = delta.magnitude;
                Vector3 axis = length > .001f ? delta / length : Vector3.zero;
                for (int i = 0; i < 3; i++)
                {
                    float along = Mathf.Clamp(Vector3.Dot(point - start, axis), 0, length);
                    point = target.ForecastImpact(delay + along / FlightSpeed);
                }
                return point;
            }
        }

        internal static AimPath Trace(Vector3 start, Vector3 direction, float range, LoaderFit fit, bool press, ReflowYard reflow = null)
        {
            float distance = Leg(start, direction, range, press, out Vector3 normal, out bool crushed, out bool fed, reflow);
            Vector3 turn = start + direction * distance;
            bool bank = normal != Vector3.zero && fit == LoaderFit.Rebound;
            Vector3 returnStart = turn, end = turn;
            if (bank)
            {
                Vector3 bounce = Vector3.Reflect(direction, normal).normalized;
                returnStart = turn + normal * Skin;
                end = returnStart + bounce * Leg(returnStart, bounce, range - distance + BankBonus, press, out _, out crushed, out fed, reflow);
            }
            return new AimPath(start, turn, returnStart, end, bank, crushed, fit == LoaderFit.Burst && !fed, fed);
        }

        internal bool Tick(float dt)
        {
            if (cargo==null || cargo.Body.IsDead)
            {
                if(cargo!=null) cargo.SetForkControlled(false);
                loader.Landed(contacts.Count, false, bankHits, 0); return true;
            }
            if (feeding)
            {
                feedTime+=dt;
                float t=Mathf.Clamp01(feedTime/(furnace ? .23f : .16f));
                Vector3 bed = furnace ? ReflowYard.Intake + new Vector3(0, .40f, .57f) : PlayerLoader.PressPoint+Vector3.up*.38f;
                cargo.transform.position=Vector3.Lerp(feedStart,bed,Mathf.SmoothStep(0,1,t));
                if (t>=1f)
                {
                    if (furnace)
                    {
                        game.Reflow.LoadFurnace();
                        game.HitWithLoader(cargo, 1000, bed, false);
                        cargo.SetForkControlled(false);
                        loader.Landed(contacts.Count, false, bankHits, 0);
                    }
                    else { ground=PlayerLoader.PressPoint; Finish(true); }
                }
                return t>=1f;
            }
            if (contactHold>0) { contactHold-=dt; return false; }
            float step=Mathf.Min(remaining,FlightSpeed*dt);
            // A bank can consume the rest of the same frame, even at a low frame rate.
            for(int leg=0;leg<2 && step>.0001f;leg++)
            {
                float distance=Leg(ground,direction,step,loader.HasPress,out Vector3 wall,out bool crushed,out bool fed,game.Reflow);
                Vector3 next=ground+direction*distance;
                HitLane(ground,next);
                game.StrikeTankAlong(ground,next);
                game.LoaderMeetsTrack(ground,next,false);
                ground=next; travelled+=distance; legDistance+=distance; remaining-=distance; step-=distance;
                if (crushed || fed)
                {
                    feeding=true; furnace=fed; feedStart=ground+Vector3.up*Altitude();
                    cargo.transform.position=feedStart; loader.TrackCargo(ground,feedStart.y);
                    return false;
                }
                if(wall!=Vector3.zero)
                {
                    Vector3 contact = ground - wall * .40f + Vector3.up * .75f;
                    if (canBank)
                    {
                        Vector3 exitDir = Vector3.Reflect(direction,wall).normalized;
                        float exit = Leg(ground+wall*Skin, exitDir, Mathf.Min(3.1f,remaining+BankBonus), loader.HasPress, out _, out _, out _, game.Reflow);
                        DemoEffects.ForkWallContact(contact, wall, direction, ground, Mathf.Min(1.9f,legDistance), exit);
                        game.LoaderKick(.31f);
                    }
                    else if (loader.Attachment != LoaderFit.Burst)
                        DemoEffects.MetalContact(contact, -wall, false);
                    game.Sound.Play(canBank ? "unlatch_saw" : "impact",canBank ? .72f : .60f);
                    if(!canBank) { Finish(false); return true; }
                    canBank=false; banked=true; loader.ScoreBank(); remaining+=BankBonus;
                    takeoffHeight=Altitude(); legDistance=0; legLength=remaining;
                    ground+=wall*Skin;
                    direction=Vector3.Reflect(direction,wall).normalized;
                    continue;
                }
                if(remaining<=.002f) { Finish(false); return true; }
                break;
            }
            float up=Altitude();
            cargo.transform.SetPositionAndRotation(ground+Vector3.up*up,
                Quaternion.AngleAxis(travelled*23f,Vector3.Cross(Vector3.up,direction))*
                Quaternion.AngleAxis(travelled*17f,Vector3.up)*releaseRotation);
            loader.TrackCargo(ground,up);
            return false;
        }

        private float Altitude()
        {
            float t=Mathf.Clamp01(legDistance/Mathf.Max(.01f,legLength));
            return Mathf.Lerp(takeoffHeight,.08f,t)+4f*t*(1f-t)*Mathf.Min(.91f,legLength*.085f);
        }

        private void HitLane(Vector3 from,Vector3 end)
        {
            foreach (var unit in game.Enemies)
            {
                if (unit==null || unit==cargo || unit.Body.IsDead || unit.ForkControlled || contacts.Contains(unit)) continue;
                if (!InLane(unit, from, end, out Vector3 closest)) continue;
                Vector3 pos=unit.transform.position; pos.y=0;
                contacts.Add(unit); loader.ScoreContact();
                game.RecoveryContact(unit, banked ? RecoveryHit.Rebound : RecoveryHit.Throw);
                game.YardOrder?.LaneHit(unit, banked);
                if (banked)
                {
                    bankHits++;
                    if (!game.Recovering && unit.Body.Role != EnemyRole.Boss && unit.Body.Armor > 0)
                        unit.ShockCouplings(closest - direction * .6f);
                }
                game.HitWithLoader(unit,unit.IsForklift ? 132 : 100,closest-direction*.6f,true);
                if (!unit.IsForklift) unit.transform.position=game.MoveBody(pos,direction*.88f,.49f);
                DemoEffects.Impact(unit.Center,direction,DemoGame.Yellow,1.32f);
                DemoEffects.Vent(closest+Vector3.up*.16f,-direction);
                game.Sound.Play("impact",.72f); contactHold=.052f;
            }
        }

        private static bool InLane(DemoEnemy unit, Vector3 from, Vector3 end, out Vector3 closest, Vector3? predicted = null)
        {
            Vector3 position = predicted ?? unit.transform.position;
            Vector3 point = position;
            point.y = 0;
            Vector3 segment = end - from;
            float lengthSquared = segment.sqrMagnitude;
            closest = lengthSquared > .000001f
                ? from + segment * Mathf.Clamp01(Vector3.Dot(point - from, segment) / lengthSquared)
                : from;
            float reach = .60f + unit.HitRadius;
            return (point - closest).sqrMagnitude <= reach * reach &&
                !Physics.Linecast(closest + Vector3.up * .79f, unit.Center + position - unit.transform.position, ~0, QueryTriggerInteraction.Ignore);
        }

        private static bool WithinBlast(DemoEnemy unit, Vector3 origin, float radius, Vector3? predicted = null)
        {
            Vector3 position = predicted ?? unit.transform.position;
            return (position - origin).sqrMagnitude <= radius * radius &&
                !Physics.Linecast(origin + Vector3.up * .76f, unit.Center + position - unit.transform.position, ~0, QueryTriggerInteraction.Ignore);
        }

        private void Finish(bool crushed)
        {
            int directHits=contacts.Count;
            int burstHits = 0;
            int marked = 0;
            cargo.transform.position=ground;
            if (crushed) loader.Crush();
            bool burst=loader.Attachment==LoaderFit.Burst;
            if (burst) loader.ScoreBurst();
            if (crushed || burst)
            {
                float radius=burst ? BlastRadius : 2.6f;
                if (burst) DemoEffects.ForkBurst(ground, radius);
                game.ArmYardPressure(ground + Vector3.up * .76f, radius);
                foreach(var unit in game.Enemies)
                {
                    if(unit==null || unit==cargo || unit.Body.IsDead || unit.ForkControlled ||
                        !WithinBlast(unit, ground, radius)) continue;
                    // A direct strike already drove the mass into the boss. Only nearby splash gets a separate hit.
                    if (unit.IsForklift && contacts.Contains(unit)) continue;
                    if (burst)
                    {
                        burstHits++;
                        if (game.YardOrder?.IsTarget(unit) == true) marked++;
                    }
                    if (contacts.Add(unit))
                    {
                        loader.ScoreContact();
                        if (burst) game.RecoveryContact(unit, RecoveryHit.Burst);
                    }
                    game.HitWithLoader(unit,burst ? 96 : 78,ground,false);
                }
                if (burst)
                {
                    game.Sound.Play("explode",.82f);
                    game.YardOrder?.BlastHit(marked);
                    game.LoaderBurstBeat(ground, burstHits);
                }
            }
            game.HitWithLoader(cargo,crushed ? 1000 : 28+contacts.Count*19,ground-direction,false);
            cargo.SetForkControlled(false);
            if (!burst) DemoEffects.Impact(ground+Vector3.up*.22f,Vector3.up,DemoGame.Yellow,crushed ? 1.45f : .82f);
            loader.Landed(directHits, crushed, bankHits, burstHits);
        }
    }
}
