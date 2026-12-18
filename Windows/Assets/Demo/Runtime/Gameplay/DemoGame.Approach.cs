using System.Collections.Generic;
using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        internal static bool HasApproach(int stage) => stage == 1 || stage == 2 || stage == 12;

        internal bool TickApproachUnit(DemoEnemy unit, float dt) =>
            roguelikeStageActive && roguelikeWave < 3 && approach?.Drive(unit, dt) == true;

        // Owns only the approach. Boss, drops, character, progression and retry belong to the director.
        private sealed partial class Approach
        {
            private enum Beat { Intro, Work }
            private readonly DemoGame game;
            private readonly int stage;
            private readonly Transform root;
            private readonly Dictionary<DemoEnemy, Patrol> patrols = new Dictionary<DemoEnemy, Patrol>();
            private Beat beat;
            private EnemyArmor scout;
            private float age, delay;
            private float pressTime = -1;
            private bool jammed;
            private readonly bool[] closed = new bool[2], steam = new bool[2], warning = new bool[2];
            private readonly float[] nextVent = new float[2], nextBurn = new float[2];
            private const float ExitZ = 8f;
            private static float JetZ(int index) => index == 0 ? -3.6f : 6.4f;
            private static Vector3 ValvePos(int index) => At(index == 0 ? 5.2f : -5.2f,JetZ(index)+2.7f);
            private Vector3 Control => stage == 1 ? At(4.7f, 4.1f) : stage == 2 ? At(-4.7f, 1.8f) : ValvePos(NearbyValve);
            private Vector3 Here => game.Player.position;

            internal static Approach Create(DemoGame game, int stage) =>
                HasApproach(stage) ? new Approach(game, stage) : null;

            private Approach(DemoGame game, int stage)
            {
                this.game = game;
                this.stage = stage;
                root = Node(game.RunWorld, "Approach_" + stage, Vector3.zero);
                if(game.lineA==null)game.Player.position = At(0, -7.8f);
                else beat=Beat.Work;
                Build();
            }

            internal void Begin()
            {
                if (stage == 1)
                    scout = SpawnAt(EnemyRole.Chaser, 0, -.5f)?.Body;
                else if (stage == 2)
                    StartPress();
                else
                {
                    beat = Beat.Work;
                    SpawnGuard(1);
                    SpawnGuard(-1);
                    SpawnAt(EnemyRole.Carrier, 8, 3.6f);
                    SpawnAt(EnemyRole.Dasher, -7, 8);
                    SpawnAt(EnemyRole.Gunner, -5.5f, -1.8f);
                    SpawnAt(EnemyRole.Chaser, -3f, -5);
                }
            }

            private DemoEnemy SpawnAt(EnemyRole role, float x, float z)
            {
                var point = At(x,z);
                // A player may already be on the old arrival spot when the group is called.
                if ((Here-point).sqrMagnitude >= 3.5f*3.5f)
                {
                    var unit = game.Spawn(role,point);
                    if (unit != null) return unit;
                }
                return game.SpawnOnRing(role,Mathf.Atan2(x,z),10f);
            }

            private void SendCart(float x, float z, bool remote = false)
            {
                DemoEnemy unit = remote ? game.SpawnOnRing(EnemyRole.Dasher,x*.29f,11f) :
                    SpawnAt(stage == 1 ? EnemyRole.Dasher : EnemyRole.Chaser, x, z);
                if (unit != null) patrols.Add(unit, new Patrol(unit, 0, stage));
            }

            private void SpawnGuard(int side)
            {
                var unit = SpawnAt(EnemyRole.Shield, side * 2.3f, JetZ(side > 0 ? 0 : 1) + 1.4f);
                if (unit != null) patrols.Add(unit, new Patrol(unit, side, stage));
            }

            private void StartPress()
            {
                pressTime = 0;
                game.Sound.Play("crane_lock", .72f);
                warningLights.gameObject.SetActive(true);
            }

            private static bool OnBed(Vector3 p) => Mathf.Abs(p.x) < 2.8f && Mathf.Abs(p.z) < 2f;

            private void TickPress(float dt)
            {
                if (pressTime < 0) return;
                float before = pressTime;
                pressTime += dt;
                const float strike = .95f;
                // Slide down over the final 160 ms. Keep the bed readable from above.
                float drop = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.79f, strike, pressTime)) *
                             (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.08f, 1.58f, pressTime)));
                ram.localPosition = new Vector3(0, Mathf.Lerp(3.55f, .16f, drop), Mathf.Lerp(1.98f, 0, drop));
                warningLights.localScale = new Vector3(1, 1 + .4f * Mathf.Sin(pressTime * 25), 1);
                if (before < strike && pressTime >= strike)
                {
                    if(stage==2 && game.lineA!=null && game.RunWorld.TryGetComponent<ShearFX>(out var shear))shear.PressDust(Vector3.zero);
                    else DemoEffects.PressStrike(Vector3.up * .1f, 2.8f, true);
                    game.Sound.Play("ram_contact", .9f);
                    game.cameraShake = Mathf.Max(game.cameraShake, .6f);
                    if (beat != Beat.Intro)
                    {
                        int caught = 0;
                        for (int i = game.Enemies.Count - 1; i >= 0; i--)
                        {
                            var e = game.Enemies[i];
                            if (e == null || e.Body.IsDead || !OnBed(e.transform.position)) continue;
                            bool boss = e.Body.Role == EnemyRole.Boss;
                            if (boss) game.OpenFactoryWeakness(2.2f);
                            if (e.ReceiveHit(boss ? 125 : 450, Vector3.up * 3).Killed) game.RegisterDeath(e, null);
                            game.PrimeLine();
                            caught++;
                        }
                        if (OnBed(Here)) game.DamagePlayer(18, Vector3.zero, "压力机");
                        if (caught > 0) game.BattleNote($"压中 {caught} 台");
                    }
                }
                if (pressTime < 1.6f) return;
                warningLights.gameObject.SetActive(false);
                pressTime = -1;
                if (beat == Beat.Intro)
                {
                    beat = Beat.Work;
                    for (int i = -1; i <= 1; i++) SendCart(i * 2.2f, 4.2f);
                    SpawnAt(EnemyRole.Dasher, 6.7f, 2.9f);
                    SpawnAt(EnemyRole.Gunner, 5.8f, 4.8f);
                }
            }

            // Each valve controls a local hazard. Neither is required to advance the wave.
            private void TickSteam()
            {
                for (int i = 0; i < 2; i++)
                {
                    if (closed[i]) continue;
                    float phase = (age + i * 2.3f) % 4.6f;
                    bool was = steam[i];
                    steam[i] = phase >= .85f && phase < 2.65f;
                    warning[i] = phase < .85f;
                    bool lit = steam[i] || warning[i];
                    if (hazard[i].gameObject.activeSelf != lit) hazard[i].gameObject.SetActive(lit);
                    pointers[i].localRotation = Quaternion.Euler(0, steam[i] ? 58 : warning[i] ? Mathf.Lerp(-55,58,phase/.85f) : -55,0);
                    if (!steam[i]) continue;
                    float z = JetZ(i);
                    if (!was && (Here-At(0,z)).sqrMagnitude < 625) game.Sound.Play("vent", .56f);
                    if (age >= nextVent[i])
                    {
                        nextVent[i] = age + .16f;
                        DemoEffects.SteamStrip(z);
                    }
                    if (age >= nextBurn[i])
                    {
                        nextBurn[i] = age + .55f;
                        if (InSteam(Here,z)) game.DamagePlayer(10, At(Here.x, z), "高温蒸汽");
                        for (int n = game.Enemies.Count - 1; n >= 0; n--)
                        {
                            var e = game.Enemies[n];
                            if (e == null || e.Body.IsDead || !InSteam(e.transform.position,z)) continue;
                            if (e.ReceiveHit(36,Vector3.up).Killed) game.RegisterDeath(e,null);
                        }
                    }
                }
            }

            private static bool InSteam(Vector3 p, float z) => Mathf.Abs(p.z - z) < .85f && Mathf.Abs(p.x) < 8.95f;
            private int NearbyValve => closed[0] ? 1 : closed[1] ? 0 :
                (Here - ValvePos(0)).sqrMagnitude < (Here - ValvePos(1)).sqrMagnitude ? 0 : 1;
            private bool Powered => stage == 1 ? lift[0] < 0 : stage == 2 ? pressTime < 0 : !closed[0] || !closed[1];
            private bool InReach => (Here - Control).sqrMagnitude <= 2.5f * 2.5f;
            private bool CanUse => game.roguelikeWave <= 3 && !Intro && Powered && InReach;

            internal bool Use()
            {
                if (!CanUse) return false;
                if (stage == 2) StartPress();
                else if (stage == 1)
                {
                    // Lifting the freight clears a shortcut and primes a burst of rapid fire.
                    var gate = gates[0];
                    foreach (var collider in gate.GetComponentsInChildren<Collider>()) collider.enabled = false;
                    lift[0] = 0;
                    Physics.SyncTransforms();
                    game.RefreshYardNavigation();
                    game.Sound.Play("dispatch_launch", .72f);
                    DemoEffects.MetalContact(gate.position, Vector3.up, false);
                    game.frenzyBoostTime = Mathf.Max(8,game.frenzyBoostTime);
                    game.Heat.Recover(game.Heat.Capacity);
                    game.BattleNote("速射  8 秒");
                    game.PrimeLine();
                }
                else
                {
                    int i = NearbyValve;
                    closed[i] = true;
                    hazard[i].gameObject.SetActive(false);
                    pointers[i].localRotation = Quaternion.Euler(0,-80,0);
                    wheels[i].localRotation = Quaternion.Euler(0,135,0);
                    game.Sound.Play("install_rivet", .7f);
                    game.AddForkliftCharge(.18f);
                    if (closed[0] && closed[1] && game.roguelikeWave == 3)
                        game.OpenFactoryWeakness(2.5f);
                    else if (closed[0] && closed[1]) game.PrimeLine();
                    else game.BattleNote("蒸汽已关 · 叉车充能");
                }
                return true;
            }

            internal bool Intro => beat == Beat.Intro;
            internal Vector3? Radar => Intro || !Powered || game.roguelikeWave > 3 ? (Vector3?)null : Control;
            internal void Step(float dt)
            {
                age += dt;
                Animate(dt);
                if (stage == 1 && !jammed && game.FactoryCharging && game.roguelikeStageBoss != null)
                {
                    Vector3 p = game.roguelikeStageBoss.transform.position;
                    bool side = Mathf.Abs(Mathf.Abs(p.x)-13.7f)<2.65f && Mathf.Abs(p.z-Mathf.Sign(p.x)*3f)<7.9f;
                    if (side || (lift[0] < 0 && Mathf.Abs(p.x) < 4.7f && Mathf.Abs(p.z-ExitZ)<2.6f))
                    {
                        jammed = true;
                        game.OpenFactoryWeakness(2.2f);
                        DemoEffects.PressStrike(p,2.45f,true);
                        game.Sound.Play("ram_contact",.9f);
                    }
                }
                if (stage == 1)
                {
                    if (Intro && (scout == null || scout.IsDead) && (delay += dt) >= .65f)
                    {
                        beat = Beat.Work;
                        // Rejoin players who took a detour during the first encounter.
                        bool remote = Here.sqrMagnitude > 18*18;
                        for (int i = -1; i <= 1; i++) SendCart(i * 1.95f, 2.5f,remote);
                        if (remote)
                        {
                            game.SpawnOnRing(EnemyRole.Shield,-1.1f,15f);
                            game.SpawnOnRing(EnemyRole.Gunner,1.1f,15f);
                        }
                        else
                        {
                            SpawnAt(EnemyRole.Shield,-6.8f,5.8f);
                            SpawnAt(EnemyRole.Gunner,7.4f,4.8f);
                        }
                    }
                }
                else if (stage == 2) TickPress(dt);
                else TickSteam();
            }

            internal void BossArrived()
            {
                patrols.Clear();
                if (stage == 12 && closed[0] && closed[1]) game.OpenFactoryWeakness(2.5f);
            }

            internal void EndWaves()
            {
                if (stage == 2)
                {
                    warningLights.gameObject.SetActive(false);
                    ram.localPosition = new Vector3(0,3.55f,1.98f);
                }
                if (stage == 12)
                    foreach (var lamp in hazard) lamp.gameObject.SetActive(false);
                patrols.Clear();
            }

            internal string Objective(int alive)
            {
                if (Intro) return stage == 1 ? "击败小机" : "留意压床";
                if (stage == 2 && pressTime >= 0) return "离开黄黑压床";
                if (stage == 12 && (InSteam(Here,JetZ(0)) && warning[0] && !closed[0] ||
                                    InSteam(Here,JetZ(1)) && warning[1] && !closed[1])) return "小心蒸汽";
                return $"第 {game.roguelikeStageNumber:00} 关 · 第 {game.roguelikeWave}/2 波   剩 {alive} 台";
            }

            internal bool TeachingWindow => !Intro;
            internal bool Marker(bool mobile, out Vector3 point, out string label)
            {
                point = Control;
                label = stage == 1 ? "速射" : stage == 2 ? "压机" : "蒸汽阀";
                if (Intro || !Powered || (Here - point).sqrMagnitude > 12*12) return false;
                if (InReach)
                    label = (mobile ? "点交互" : game.settings.Bindings.Format("按 {Interact}")) +
                        (stage == 12 ? " 关阀" : stage == 1 ? " 开启速射" : " 启动压机");
                return true;
            }

            internal bool Drive(DemoEnemy unit, float dt)
            {
                if (!patrols.TryGetValue(unit, out var p)) return false;
                var at = unit.transform.position;
                var to = Here - at;
                to.y = 0;
                float distance = to.magnitude;
                if (p.Side != 0)
                {
                    int index = p.Side == 1 ? 0 : 1;
                    bool hot = !closed[index] && (steam[index] || warning[index]);
                    p.Lamp.SetActive(hot);
                    // Guard the hot zone only while the player is in it. Pursue normally when flanked.
                    if (!hot || distance > 7 || distance < 1.7f) return false;
                    Vector3 post = At(p.Side * 1.55f, JetZ(index) + 1.25f);
                    unit.transform.position = game.MoveBody(at, Vector3.ClampMagnitude(post-at, 3.3f*dt), .49f);
                    unit.transform.rotation = Quaternion.RotateTowards(unit.transform.rotation,
                        Quaternion.LookRotation(to), 260*dt);
                    return true;
                }

                p.Clock -= dt;
                bool onBed = stage == 2 && OnBed(at);
                if (p.Rushing)
                {
                    // Stop at the first contact along the rush, even on a long frame.
                    float limit = game.DrivingLoader ? 1.95f : 1.32f;
                    float step = 10 * dt;
                    float forward = Vector3.Dot(to, p.Aim);
                    float sideSq = Mathf.Max(0, to.sqrMagnitude - forward * forward);
                    if (forward >= 0 && sideSq < limit * limit)
                        step = Mathf.Clamp(forward - Mathf.Sqrt(limit * limit - sideSq), 0, step);
                    Vector3 next = game.MoveBody(at, p.Aim * step, .48f);
                    unit.transform.position = next;
                    bool contact = (Here - next).sqrMagnitude <= limit*limit + .001f &&
                        !Physics.Linecast(unit.Center, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore);
                    if (contact) game.DamagePlayer(stage == 1 ? 6 : 10, at, "推货机");
                    if (contact || p.Clock <= 0 || (next - at).sqrMagnitude < .00001f)
                    {
                        p.Rushing = false;
                        p.Clock = 1.12f;
                        p.Lamp.SetActive(false);
                        DemoEffects.SurfaceScuff(next,-p.Aim);
                    }
                }
                else if (p.Winding)
                {
                    p.Rotor.Rotate(0,0,dt*820);
                    if (p.Clock <= 0)
                    {
                        p.Rushing = true;
                        p.Winding = false;
                        p.Clock = .48f;
                    }
                }
                else
                {
                    if (distance > .01f) unit.transform.rotation = Quaternion.LookRotation(to);
                    p.Lamp.SetActive(stage == 2 && (onBed || Mathf.Abs(at.z) < 2.8f));
                    if (p.Clock <= 0 && distance < 4.3f && !Physics.Linecast(unit.Center,game.PlayerCenter,-1,QueryTriggerInteraction.Ignore))
                    {
                        p.Winding = true;
                        p.Aim = unit.transform.forward;
                        p.Clock = stage == 1 ? 1.45f : .92f;
                        p.Lamp.SetActive(true);
                        game.Sound.Play("crane_lock",.28f);
                    }
                    else if (distance > 1.3f && p.Clock <= 0)
                    {
                        var pursuit = to.normalized;
                        // Hold the three lanes until the rush. Don't pile three trucks on the same target.
                        foreach (var pair in patrols)
                        {
                            if (pair.Key == null || pair.Key == unit || pair.Key.Body.IsDead) continue;
                            var away = at - pair.Key.transform.position;
                            if (away.sqrMagnitude < 5f)
                                pursuit += away.normalized * (2.24f-away.magnitude) * 1.25f;
                        }
                        pursuit = Vector3.ClampMagnitude(pursuit,1f);
                        if (Physics.Linecast(unit.Center, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore))
                            pursuit = (game.yardNavigation.Next(at, Here) - at).normalized;
                        unit.transform.position = game.MoveBody(at, pursuit * ((onBed ? 1.9f : 3.35f) * dt), .48f);
                    }
                }
                return true;
            }

            private sealed class Patrol
            {
                internal readonly int Side;
                internal readonly GameObject Lamp;
                internal readonly Transform Rotor;
                internal float Clock;
                internal bool Winding, Rushing;
                internal Vector3 Aim;
                internal Patrol(DemoEnemy unit, int side, int stage)
                {
                    Side = side;
                    var roof = Node(unit.transform,"Route kit",Vector3.up * (side == 0 ? .96f : 1.34f));
                    Rotor = Part(roof,"Motor",PrimitiveType.Cylinder, Vector3.zero,new Vector3(.42f,.25f,.42f),Steel);
                    Rotor.localRotation = Quaternion.Euler(0,0,90);
                    Block(Rotor,"Belt",new Vector3(0,0,.48f),new Vector3(.24f,1.94f,.07f),Yellow);
                    Lamp = Block(roof,"Windup lamp",new Vector3(0,.09f,.22f),new Vector3(.74f,.17f,.13f),
                        stage == 2 ? Ivory : Yellow,true).gameObject;
                    Lamp.SetActive(false);
                    if (side == 0)
                        Block(roof,"Bumper",new Vector3(0,-.54f,.77f),new Vector3(1.23f,.26f,.18f),stage==1 ? Yellow : Danger);
                }
            }
        }
    }
}
