using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private void AddZone(FactoryShape shape, Vector3 from, Vector3 to, float radius,
            float fire, float life, float warning = 1.1f)
        {
            factoryZones.Add(new FactoryZone {
                Shape = shape, A = from, B = to, Radius = radius, Fire = fire, Life = life,
                Warmup = Mathf.Min(warning, fire)
            });
        }

        private void BlastAt(Vector3 p, float radius, float fire, float life = .13f) =>
            AddZone(FactoryShape.Blast, p, p, radius, fire, life, 1.2f);

        private void CutLane(Vector3 center, Vector3 along, float length, float radius, float fire, float life) =>
            AddZone(FactoryShape.Lane, center - along * (length * .5f),
                center + along * (length * .5f), radius, fire, life);

        private static Vector3 Rotated(Vector3 dir, float angle) => Quaternion.Euler(0f, angle, 0f) * dir;

        private static Vector3 Unobstructed(Vector3 a, Vector3 dir, float distance)
        {
            return Physics.Raycast(a + Vector3.up * .8f, dir, out var hit, distance, -1, QueryTriggerInteraction.Ignore)
                ? a + dir * Mathf.Max(.01f, hit.distance - .03f) : a + dir * distance;
        }

        // The relief lane cuts through both sides of the well. Pick a reachable direction
        // at lock-on; if geometry closes both options, the player's current bearing is open.
        private Vector3 ReliefAxis(Vector3 origin, Vector3 player, Vector3 forward)
        {
            float distance = Vector3.Distance(origin, player);
            float angle = Mathf.Asin(Mathf.Min(.83f, 3.9f / Mathf.Max(1f, distance))) * Mathf.Rad2Deg;
            for (int i = 0; i < 2; i++)
            {
                Vector3 axis = Rotated(forward, (i == factorySerial % 2 ? -1f : 1f) * angle);
                var normal = Vector3.Cross(Vector3.up, axis);
                var slide = -normal * Vector3.Dot(player - origin, normal);
                var test = MoveBody(player, slide, DrivingLoader ? 1.18f : .45f);
                if (Mathf.Abs(Vector3.Dot(test - origin, normal)) < FactorySafeWidth - .4f) return axis;
            }
            return forward;
        }

        private Vector3 ChargeStop(Vector3 a, Vector3 direction, float range)
        {
            float dist = range;
            if (Physics.SphereCast(a + Vector3.up * .7f, 1.28f, direction,
                out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0f, hit.distance - .04f);
            // Preserve a straight lane if the play bounds are reached before a collider.
            if (Mathf.Abs(direction.x) > .001f)
                dist = Mathf.Min(dist, (Mathf.Sign(direction.x) * WorldHalfX - a.x) / direction.x);
            if (Mathf.Abs(direction.z) > .001f)
                dist = Mathf.Min(dist, ((direction.z > 0f ? WorldMaxZ : WorldMinZ) - a.z) / direction.z);
            return a + direction * Mathf.Max(0f, dist);
        }

        private void ExecuteBossKitSkill(DemoEnemy boss, BossSkillKind kind, BossKit30 kit, Vector3 target, bool ultimate)
        {
            Vector3 a = boss.transform.position;
            a.y = target.y = 0;
            Vector3 aim = target - a;
            float dist = aim.magnitude;
            Vector3 dir = dist > .01f ? aim / dist : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            float sign = factorySerial % 2 == 0 ? 1 : -1;
            int stage = kit.Stage;

            switch (kind)
            {
                case BossSkillKind.HydraulicShockSlam:
                {
                    if (stage == 14 && !ultimate)
                    {
                        signature = Signature.Boxing;
                        // Committed shoulders. The final die falls beyond the first two.
                        BlastAt(target + right*1.55f, 2.18f, .94f);
                        BlastAt(target - right*1.55f, 2.18f, 1.31f);
                        BlastAt(target + dir*.85f, 3.35f, 1.96f,.19f);
                    }
                    else if(stage == 20)
                    {
                        signature = Signature.Sting;
                        Vector3 left = target-right*2.35f;
                        CutLane(left,dir,10f,1.48f,.95f,.84f);
                        BlastAt(target,2.85f,1.70f,.18f);
                    }
                    else if (stage == 14)
                    {
                        // Paired dies close on opposite diagonals, leaving two service corridors.
                        BlastAt(target, ultimate ? 4.2f : 3.4f, 1.32f);
                        for (int i = 0; i < 4; i++)
                            BlastAt(target + Rotated(dir, i * 90f + (ultimate ? 45f : 0f)) * 6.2f,
                                2.35f, 1.86f + .35f * (i % 2));
                    }
                    else if (stage == 21)
                    {
                        for (int i = -1; i <= 1; i++)
                            BlastAt(target + right * (5.3f * i * sign), 3.2f, 1.18f + (i + 1) * .48f);
                    }
                    else if (stage == 1)
                    {
                        // A fixed three-ram line. The player can learn and leave it on foot.
                        for (int i = 0; i < 3; i++)
                            BlastAt(target + dir * ((i - 1) * 4.3f), 2.65f, 1.16f + i * .39f);
                    }
                    else
                    {
                        BlastAt(target, 3.5f, 1.28f);
                        BlastAt(target - dir * 5.5f, 3.25f, 1.94f);
                        if (ultimate) BlastAt(target + dir * 5.5f, 3.25f, 1.94f);
                    }
                    break;
                }
                case BossSkillKind.ScissorCrossSlash:
                {
                    int count = stage == 2 ? (factoryBroken ? 1 : 2) : stage == 28 ? 5 : 3;
                    float reach = Mathf.Clamp(dist + 4.5f, 12, 24);
                    for (int i = 0; i < count; i++)
                    {
                        float offset = i - .5f * (count - 1);
                        Vector3 from = a + right * (stage == 2 ? offset * 5f : offset * .65f);
                        Vector3 blade = stage == 2 ? (target - from).normalized : Rotated(dir, offset * 17f);
                        if (blade.sqrMagnitude < .01f) blade = dir;
                        AddZone(FactoryShape.Saw, from, Unobstructed(from, blade, reach), 1.12f,
                            1.08f + i * (stage == 2 ? .57f : .18f), stage == 2 ? 2.38f : 1.8f);
                    }
                    break;
                }
                case BossSkillKind.MoltenVolcanoRain:
                {
                    if (stage == 30)
                    {
                        // Chase the departing train along X. Anyone who left the platform
                        // still gets the moving barrage, but never stacked on a gravity cast.
                        float railZ = Mathf.Abs(target.z) < 8f ? (target.z > 0 ? 4f : -4f) : target.z;
                        for (int i = -2; i <= 3; i++)
                            BlastAt(new Vector3(target.x + i * sign * 4.8f, 0, railZ), 3f, 1.25f + (i + 2) * .3f);
                        BlastAt(target, 2.85f, 1.3f);
                    }
                    else if (stage == 3 && !ultimate)
                    {
                        BlastAt(target, 3.05f, 1.12f);
                        BlastAt(target - right * 5, 2.7f, 1.69f);
                        BlastAt(target + right * 5, 2.7f, 1.69f);
                    }
                    else
                    {
                        BlastAt(target, 3.15f, 1.26f);
                        int drops = ultimate ? 6 : 4;
                        for (int i = 0; i < drops; i++)
                            BlastAt(target + Rotated(dir, (i * 360f / drops + 15) * sign) * 6.65f,
                                2.7f, 1.48f + .26f * i);
                    }
                    break;
                }
                case BossSkillKind.TeslaArcFence:
                {
                    int count = stage == 20 ? 6 : stage == 13 ? 3 : 4;
                    // Leave one face unwired. A delayed discharge makes hugging the centre unsafe.
                    Vector3 center = target - dir * 2.6f;
                    for (int i = 0; i < count - 1; i++)
                    {
                        float start = sign * 180f / count;
                        Vector3 p = center + Rotated(dir, start + sign * i * 360f / count) * 7.2f;
                        Vector3 q = center + Rotated(dir, start + sign * (i + 1) * 360f / count) * 7.2f;
                        AddZone(FactoryShape.Lane, p, q, .84f, 1.05f + .12f * i, 2.04f - .12f * i);
                    }
                    BlastAt(target, 2.75f, ultimate ? 1.58f : 1.85f);
                    break;
                }
                case BossSkillKind.CryoFrostBreath:
                {
                    if (stage == 24)
                    {
                        // A staggered glacial wall opens in the centre after the first shard.
                        for (int i = -3; i <= 3; i++)
                            BlastAt(target + right * i * 3.6f, 2.1f, 1.08f + .32f * Mathf.Abs(i), .6f);
                    }
                    else
                    {
                        for (int i = -2; i <= 2; i++)
                        {
                            Vector3 spray = Rotated(dir, i * sign * 19f);
                            AddZone(FactoryShape.Lane, a, Unobstructed(a, spray, 22f), 1.32f,
                                1.08f + (i + 2) * .33f, .39f);
                        }
                    }
                    break;
                }
                case BossSkillKind.JuggernautBullRush:
                {
                    Vector3 stop = ChargeStop(a, dir, stage == 22 ? 26f : 20f);
                    if(stage==1)signature=Signature.Ram;
                    float duration = Mathf.Max(.2f, (stop - a).magnitude / (stage == 1 ? 17f : 23f));
                    AddZone(FactoryShape.Rush, a, stop, 2.1f, 1.28f, duration, 1.28f);
                    if (stage == 22 || stage == 6)
                    {
                        Vector3 end = stage == 22 ? a : ChargeStop(stop, Rotated(-dir, sign * 22f), 15);
                        AddZone(FactoryShape.Rush, stop, end, 1.95f, 2.48f + duration, .84f);
                    }
                    break;
                }
                case BossSkillKind.SonicResonanceRing:
                {
                    var gap = ReliefAxis(a, target, dir);
                    int count = stage == 26 ? 3 : stage == 11 ? 2 : 1;
                    for (int i = 0; i < count; i++)
                        AddZone(FactoryShape.Echo, a, gap, 23f, .97f + i * .78f, 2.12f, .95f);
                    break;
                }
                case BossSkillKind.RailgunSnipeLance:
                {
                    if (stage == 17 || stage == 22)
                    {
                        CutLane(target, dir, 28f, 1.15f, 1.05f, .26f);
                        if (stage == 17) CutLane(target, right, 26f, 1.15f, 1.96f, .35f);
                        else for (int i = -1; i <= 1; i += 2)
                            CutLane(target + right * i * 4.2f, dir, 28f, 1.1f, 1.91f, .22f);
                    }
                    else for (int i = -1; i <= 1; i++)
                    {
                        Vector3 ray = Rotated(dir, sign * i * 17f);
                        AddZone(FactoryShape.Lane, a, Unobstructed(a, ray, 32f), 1.08f, 1.12f + (i + 1) * .31f, .18f);
                    }
                    break;
                }
                case BossSkillKind.EarthquakeFissure:
                {
                    for (int i = 0; i < 6; i++)
                    {
                        Vector3 p = a + dir * ((i + 1) * Mathf.Max(3.55f, dist / 5f));
                        if (stage == 29) p += right * (i % 2 == 0 ? -2f : 2f);
                        BlastAt(p, stage == 29 ? 3.2f : 2.62f, .97f + i * .23f);
                    }
                    if (stage == 19 || ultimate)
                        for (int i = -1; i <= 1; i += 2) BlastAt(target + right * i * 4.35f, 2.7f, 2.35f);
                    break;
                }
                case BossSkillKind.AcidGeyserDeluge:
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 p = target + (stage == 16 ? right : dir) * i * 5.4f;
                        BlastAt(p, 2.7f, 1.18f + (i + 1) * .35f, ultimate ? 2.25f : 1.6f);
                    }
                    break;
                }
                case BossSkillKind.SteamCycloneVortex:
                {
                    if (stage == 12)
                    {
                        CutLane(target, right, 25f, factoryBroken ? 1.05f : 1.75f, 1.23f, .74f);
                        if (!factoryBroken) CutLane(target + dir * sign * 5f, right, 25f, 1.75f, 2.33f, .74f);
                    }
                    else for (int i = 0; i < 5; i++)
                        BlastAt(target + Rotated(dir, sign * i * 80f) * i * 1.48f, 2.84f, 1.05f + i * .31f, .57f);
                    break;
                }
                case BossSkillKind.GravitySingularity:
                    AddZone(FactoryShape.Gravity, a, ReliefAxis(a, target, dir), 14.5f, 2.35f, .13f, 2.35f);
                    break;
                case BossSkillKind.VolumetricLaserGrid:
                {
                    if (stage == 30)
                    {
                        // Snap to a 4 m pitch over the platform; keep all six pulses distinct.
                        float rail = Mathf.Abs(target.z) < 8 && Mathf.Abs(target.x) < 21
                            ? Mathf.Round(target.z / 4f) * 4f : target.z;
                        for (int i = 0; i < 6; i++)
                        {
                            float z = rail + ((i + 1) / 2) * (i % 2 == 0 ? 1 : -1) * sign * 4f;
                            CutLane(new Vector3(target.x, 0, z), Vector3.right, 36, 1.12f, 1.16f + i * .36f, .26f);
                        }
                    }
                    else
                    {
                        int arms = kit.BeamCount;
                        float step = 360f / arms;
                        for (int i = 0; i < arms; i++)
                        {
                            Vector3 ray = Rotated(dir, i * step);
                            AddZone(FactoryShape.Lane, a, Unobstructed(a, ray, 25), 1f,
                                1.1f + i * (stage == 27 ? .28f : .12f), .58f);
                        }
                        if (stage == 10 || stage == 2)
                            for (int i = 0; i < arms; i++)
                            {
                                Vector3 ray = Rotated(dir, (i + .5f) * step);
                                AddZone(FactoryShape.Lane, a, Unobstructed(a, ray, 25), 1f, 2.56f, .44f);
                            }
                    }
                    break;
                }
                case BossSkillKind.PlasmaGatlingFan:
                {
                    int count = stage == 18 ? 7 : 5;
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 shot = Rotated(dir, (i - count / 2) * sign * 12f);
                        Vector3 muzzle = a + right * (stage == 18 ? (i % 2 == 0 ? 1.6f : -1.6f) : 0);
                        AddZone(FactoryShape.Volley, muzzle, Unobstructed(muzzle, shot, 26f), .8f,
                            1f + i * .16f, 1.16f, .95f);
                    }
                    break;
                }
            }
        }
    }
}
