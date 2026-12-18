using UnityEngine;

namespace NightShift
{
    public enum ForkliftMove { None, Arriving, Stalk, LineUp, Charge, WindSweep, Sweep, Exposed }

    internal sealed class ForkliftDuel
    {
        private const float Nose = 3.55f, LaneHalfWidth = 1.39f, SweepReach = 4.05f, HalfAngle = 73f;
        private readonly DemoGame game;
        private readonly DemoEnemy unit;
        private readonly ForkliftRig rig;
        private readonly ForkliftTelegraph tell;
        private float age, duration, travel, speed, scrape, swingYaw;
        private Vector3 heading, laneStart;
        private bool hitPlayer, wallAhead, woundUpSweep;
        internal int Phase { get; private set; } = 1;
        internal ForkliftMove Move { get; private set; }
        internal bool Open => Move == ForkliftMove.Exposed;
        internal bool CanParry => Move == ForkliftMove.Charge || Move == ForkliftMove.Sweep ||
            (Move == ForkliftMove.LineUp || Move == ForkliftMove.WindSweep) && duration - age <= .65f;
        internal string Caption
        {
            get
            {
                switch (Move)
                {
                    case ForkliftMove.Arriving: return "倒车灯亮了";
                    case ForkliftMove.LineUp: return CanParry ? "挂挡  ·  可以震停" : "压低货叉";
                    case ForkliftMove.Charge: return "铲冲";
                    case ForkliftMove.WindSweep: return "抬叉";
                    case ForkliftMove.Sweep: return "横扫";
                    case ForkliftMove.Exposed: return unit.Body.Disarmed ? "散热口敞开" : "飞轮外露";
                    default: return Phase == 2 ? "双速挡" : "找车道";
                }
            }
        }

        internal ForkliftDuel(DemoGame game, DemoEnemy unit, ForkliftRig rig)
        {
            this.game = game; this.unit = unit; this.rig = rig;
            tell = new ForkliftTelegraph(game.RunWorld);
            SetMove(ForkliftMove.Arriving, 1.05f);
        }

        private void SetMove(ForkliftMove move, float seconds)
        {
            Move = move; age = 0; duration = seconds;
            speed = 0;
        }

        internal void Tick(float dt)
        {
            age += dt;
            Vector3 toPlayer = game.Player.position - rig.Root.position;
            toPlayer.y = 0;
            switch (Move)
            {
                case ForkliftMove.Arriving:
                    Face(toPlayer, dt * 6);
                    if (age >= duration) SetMove(ForkliftMove.Stalk, .20f);
                    break;
                case ForkliftMove.Stalk:
                    if (age >= duration && toPlayer.magnitude <= 10.6f && Visible(game.PlayerCenter))
                    {
                        heading = toPlayer.sqrMagnitude > .01f ? toPlayer.normalized : rig.Root.forward;
                        rig.Root.rotation = Quaternion.LookRotation(heading);
                        if (Phase == 2 && !woundUpSweep && toPlayer.magnitude <= 5.9f) StartSweep();
                        else StartCharge();
                    }
                    else Approach(dt, toPlayer);
                    break;
                case ForkliftMove.LineUp:
                    tell.Animate(age / duration);
                    if (age >= duration)
                    {
                        SetMove(ForkliftMove.Charge, .85f);
                        hitPlayer = false; scrape = 0;
                        game.Sound.Play("forklift_drive", .9f);
                    }
                    break;
                case ForkliftMove.Charge:
                    Charge(dt);
                    break;
                case ForkliftMove.WindSweep:
                    swingYaw = Mathf.Lerp(0, -HalfAngle, Mathf.SmoothStep(0, 1, age / duration));
                    tell.Animate(age / duration);
                    if (age >= duration)
                    {
                        SetMove(ForkliftMove.Sweep, .46f);
                        hitPlayer = false; scrape = 0;
                        game.Sound.Play("forklift_drive", .76f);
                    }
                    break;
                case ForkliftMove.Sweep:
                    Sweep();
                    break;
                case ForkliftMove.Exposed:
                    swingYaw = Mathf.MoveTowards(swingYaw, 0, 110 * dt);
                    if (age >= duration) SetMove(ForkliftMove.Stalk, Phase == 2 ? .38f : .64f);
                    break;
            }
            bool signal=game.DrivingLoader && CanParry;
            if (rig.ShiftLights.gameObject.activeSelf!=signal)
            {
                rig.ShiftLights.gameObject.SetActive(signal);
                if (signal) game.Sound.Play("unlatch_rivet",.62f);
            }
            rig.Pose(Move, dt, speed, Mathf.Clamp01(age / duration), swingYaw, Phase == 2);
        }

        private void Approach(float dt, Vector3 toPlayer)
        {
            Vector3 waypoint = game.NavigationPoint(rig.Root.position, game.Player.position);
            Vector3 dir = waypoint - rig.Root.position;
            Face(dir, dt * 4);
            if (toPlayer.sqrMagnitude < 9 || dir.sqrMagnitude < .001f) return;
            Vector3 at = rig.Root.position;
            rig.Root.position = game.MoveBody(at, dir.normalized * dt * (Phase == 2 ? 3.6f : 2.7f), 1.04f);
            speed = Vector3.Distance(at, rig.Root.position) / Mathf.Max(.001f, dt);
        }

        private void Face(Vector3 direction, float blend)
        {
            if (direction.sqrMagnitude > .001f)
                rig.Root.rotation = Quaternion.Slerp(rig.Root.rotation, Quaternion.LookRotation(direction.normalized), blend);
        }

        private bool Visible(Vector3 point) => !Physics.Linecast(unit.Center, point, ~0, QueryTriggerInteraction.Ignore);

        private void StartCharge()
        {
            woundUpSweep = false; swingYaw = 0;
            laneStart = rig.Root.position;
            float length = Mathf.Clamp(Vector3.Distance(laneStart, game.Player.position) + 2.7f, 7.2f, 13.5f);
            wallAhead = Physics.SphereCast(laneStart + Vector3.up * 1.24f, 1.03f, heading, out RaycastHit wall,
                length, ~0, QueryTriggerInteraction.Ignore);
            if (wallAhead) length = Mathf.Max(.60f, wall.distance - .04f);
            travel = Mathf.Max(0, length - Nose);
            tell.Lane(laneStart, heading, length, LaneHalfWidth);
            SetMove(ForkliftMove.LineUp, Phase == 2 ? .98f : 1.28f);
            game.Sound.Play("forklift_gear", .79f);
        }

        private void Charge(float dt)
        {
            Vector3 start = rig.Root.position;
            speed = Mathf.Lerp(9, Phase == 2 ? 23 : 19, Mathf.Clamp01(age / .13f));
            float step = Mathf.Min(speed * dt, travel);
            rig.Root.position = game.MoveBody(start, heading * step, 1.04f);
            float moved = Vector3.Distance(start, rig.Root.position);
            travel -= moved;
            Vector3 nose = rig.Root.position + heading * Nose;
            if (game.CatchForkliftOnWire(start + heading * (Nose - 1), nose, out Vector3 caught))
            {
                Counter("钢索绊停", caught + Vector3.up * .25f);
                return;
            }
            if (!hitPlayer && DemoGame.SegmentDistance(game.Player.position, start, nose) <= LaneHalfWidth && Visible(game.PlayerCenter))
            {
                hitPlayer = true;
                game.DamagePlayer(Phase == 2 ? 20 : 16, unit.Center, "铁牛 · 铲冲");
            }
            if (age >= scrape)
            {
                scrape = age + .095f;
                for (int side = -1; side <= 1; side += 2)
                    DemoEffects.Impact(nose + rig.Root.right * side * .90f + Vector3.up * .23f, -heading, DemoGame.Yellow, .82f);
            }
            if (moved + .025f < step || wallAhead && travel < .05f) Counter("撞停", nose + Vector3.up * .45f);
            else if (travel <= .05f || age >= duration) Recover();
        }

        private void StartSweep()
        {
            woundUpSweep = true; swingYaw = 0;
            tell.Fan(rig.Root.position, heading, SweepReach, HalfAngle);
            SetMove(ForkliftMove.WindSweep, 1.03f);
            game.Sound.Play("forklift_gear", .93f);
        }

        private void Sweep()
        {
            float last = swingYaw;
            swingYaw = Mathf.Lerp(-HalfAngle, HalfAngle, Mathf.SmoothStep(0, 1, age / duration));
            Vector3 delta = game.Player.position - rig.Root.position;
            float angle = Vector3.SignedAngle(heading, delta, Vector3.up);
            if (!hitPlayer && delta.magnitude <= SweepReach && angle >= last - 9 && angle <= swingYaw + 9 && Visible(game.PlayerCenter))
            {
                hitPlayer = true;
                game.DamagePlayer(20, unit.Center, "铁牛 · 横扫");
            }
            if (age >= scrape)
            {
                scrape = age + .055f;
                Vector3 ray = Quaternion.AngleAxis(swingYaw, Vector3.up) * heading;
                Vector3 tip = rig.Root.position + ray * (SweepReach - .25f) + Vector3.up * .48f;
                if (Visible(tip)) DemoEffects.Impact(tip, Vector3.Cross(ray, Vector3.up), DemoGame.Yellow, .90f);
            }
            if (age >= duration) Recover();
        }

        private void Recover()
        {
            tell.Hide();
            SetMove(ForkliftMove.Exposed, 1.45f);
            DemoEffects.Vent(unit.Center + Vector3.up * .48f, -rig.Root.forward);
        }

        internal bool Counter(string cause, Vector3 contact)
        {
            if (Open || unit.Body.IsDead) return false;
            rig.ShiftLights.gameObject.SetActive(false);
            tell.Hide();
            SetMove(ForkliftMove.Exposed, 2.65f);
            unit.ShedForkliftArmor();
            game.ForkliftStopped(cause, contact, rig.Root.forward);
            return true;
        }

        internal void OnHit(DamageResult hit)
        {
            if (hit.Killed)
            {
                rig.ShiftLights.gameObject.SetActive(false);
                tell.Hide(); rig.BreakAxle(game); return;
            }
            if (Phase == 1 && unit.Body.HealthNormalized <= .54f)
            {
                Phase = 2; woundUpSweep = false;
                game.Sound.Play("forklift_horn", .82f);
                game.ShowHint("铁牛挂双速挡了，横扫时绕到车尾。", 2.4f);
                DemoEffects.Vent(unit.Center + Vector3.up, -rig.Root.forward);
            }
        }

        internal void DestroyMarker() => tell.Dispose();
    }
}
