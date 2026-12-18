using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // Use the actual damage clock. A stagger, pause or brief hit stop must never let
        // a delayed sound play a strike that the encounter has already cancelled.
        private float cueStart, cueLast, cuePan;
        private int cueBlows;
        private Vector3 lockedFacing;
        private float lastClap;
        private bool cueLatched;

        private Vector3 CueListener => DrivingLoader && loader != null ? loader.Position : Player.position;

        private float CueBearing(Vector3 at)
        {
            var delta = at - CueListener;
            delta.y = 0f;
            return GameCamera == null ? 0f : Mathf.Clamp(Vector3.Dot(GameCamera.transform.right, delta) / 21f, -.59f, .59f);
        }

        private void BeginBossCue()
        {
            if (factoryZones.Count == 0) return;
            cueLatched = false;
            cueBlows = 0;
            lastClap = -10f;
            lockedFacing = roguelikeStageBoss == null ? Vector3.zero : CueListener-roguelikeStageBoss.Center;
            var first = factoryZones[0];
            cueLast = first.Fire;
            for (int i = 1; i < factoryZones.Count; ++i)
            {
                var z = factoryZones[i];
                if (z.Fire < first.Fire) first = z;
                cueLast = Mathf.Max(cueLast, z.Fire);
            }
            cueStart = Mathf.Max(first.Fire, .01f);
            cuePan = CueBearing(roguelikeStageBoss != null ? roguelikeStageBoss.Center : first.A);
            if(mantisMove!=0)Sound?.ForgeRise(cueStart);
            else if(plantFx){
                roguelikeStageBoss.Performer?.PlantAction(factoryKind);
                Sound?.ForgeRise(cueStart);
            }
            else Sound?.BossWindup(factoryKind, cuePan, cueStart, factoryLastSlot == 2);
        }

        private void TickBossCue()
        {
            if (cueBlows > 0) return;
            float remaining = cueStart - factoryClock;
            bool ultimate = factoryLastSlot == 2;
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(factoryClock / cueStart) * 1.42f);
            combatCamera?.BossAnticipation(rise * (ultimate ? 1f : .58f));
            if (!cueLatched && remaining <= (ultimate ? .31f : .21f))
            {
                cueLatched = true;
                if (mantisMove==0 && remaining > .06f) Sound?.BossLatch(cuePan, ultimate);
            }
        }

        private void StrikeBossCue(FactoryZone z)
        {
            // Simultaneous volumes have already been coalesced by factoryImpactLock.
            lastClap = factoryClock;
            bool first = ++cueBlows == 1;
            if(roguelikeStageBoss!=null && roguelikeStageBoss.Performer!=null) roguelikeStageBoss.Performer.Fire(cueBlows);
            bool last = !first && factoryClock >= cueLast - .05f && cueLast - cueStart > .6f;
            bool ultimate = factoryLastSlot == 2;
            bool heavy = z.Shape == FactoryShape.Blast || z.Shape == FactoryShape.Gravity ||
                         z.Shape == FactoryShape.Rush || z.Shape == FactoryShape.Echo;
            Vector3 at = z.A;
            Vector3 actor = CueListener;
            if (z.Shape == FactoryShape.Lane)
            {
                var path = z.B - z.A;
                at += path * Mathf.Clamp01(Vector3.Dot(actor - z.A, path) / Mathf.Max(.001f, path.sqrMagnitude));
            }
            Vector3 away = actor - at;
            away.y = 0f;
            float distance = Mathf.Max(0f, away.magnitude - z.Radius);
            // A distant attack should not shake as hard as one landing at the player's feet.
            float proximity = 1f - .68f * Mathf.InverseLerp(4f, 23f, distance);
            if(mantisMove!=0){
                string hit=mantisMove switch {1 or 4 or 6 or 11=>"Razor",3 or 7=>"Jet",12 or 13=>"Arc",_=>"Anvil"};
                Sound?.ForgeHit(hit,first?.96f:.65f);
            }else if(plantFx)PlantStrike(z,at,first,last,heavy,ultimate,proximity);
            else Sound?.BossReport(factoryKind, CueBearing(at), cueBlows, last, ultimate, proximity);
            if (!first && !last) return;
            float weight = (heavy ? .90f : .48f) * (ultimate ? 1.31f : 1f) * (first ? 1f : .72f);
            if (away.sqrMagnitude < .1f && roguelikeStageBoss != null)
                away = actor - roguelikeStageBoss.Center;
            combatCamera?.BossRecoil(away, weight * proximity, Time.unscaledTime);
        }

        private void EndBossCue()
        {
            combatCamera?.BossAnticipation(0f);
            if(plantFx)Sound?.ForgeCancel();
            Sound?.EndBossWindup();
        }
    }
}
