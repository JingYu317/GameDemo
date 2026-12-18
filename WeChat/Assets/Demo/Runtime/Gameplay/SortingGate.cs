using UnityEngine;

namespace NightShift
{
    internal sealed class SortingGate
    {
        private const float BladeWidth = 3.72f;
        private const float BladeHeight = 1.98f;
        private const float BladeDepth = .35f;
        private const float Lift = 2.91f;
        internal const float FootClearance = 1.88f;
        internal const float CabClearance = 2.80f;
        private const float ControlsRadius = 2.35f;
        private const float NavigationClearance = 1.24f;
        private static readonly Vector3 ConsoleOffset = new Vector3(-2.12f, 1.13f, -.56f);
        private static readonly Color ClosedSignal = new Color32(241, 122, 52, 255);
        private static readonly Color OpenSignal = new Color32(105, 218, 185, 255);
        private static readonly int LensColor = Shader.PropertyToID("_BaseColor");
        private static readonly int LensEmission = Shader.PropertyToID("_EmissionColor");

        private readonly DemoGame game;
        private readonly Transform root;
        private readonly Transform blade;
        private readonly Transform handle;
        private readonly Transform[] shafts = new Transform[2];
        private readonly Renderer signal;
        private readonly Light workLamp;
        private readonly MaterialPropertyBlock signalFinish = new MaterialPropertyBlock();
        private float height;
        private float speed;
        private float obstructionTime;
        private float signalTime;
        private bool liftCommand;

        internal SortingGate(DemoGame game, Vector3 location)
        {
            this.game = game;
            root = ShiftWorld.Node(game.RunWorld, "YardSortingGate", location);
            MachineModels.Build("SortingGateFrame", root, Vector3.zero);
            blade = MachineModels.Build("SortingGateBlade", root, Vector3.zero);
            handle = MachineModels.Build("SortingGateLever", root, ConsoleOffset);
            signal = MachineModels.Build("SortingGateSignal", root, Vector3.zero).GetComponentInChildren<MeshRenderer>();
            Transform lampMount = ShiftWorld.Node(root, "Threshold work light", new Vector3(0, 4.99f, -.37f));
            lampMount.localRotation = Quaternion.LookRotation(new Vector3(0, -1, -.17f));
            workLamp = lampMount.gameObject.AddComponent<Light>();
            workLamp.type = LightType.Spot;
            workLamp.range = 7.1f;
            workLamp.spotAngle = 59f;
            workLamp.innerSpotAngle = 32f;
            workLamp.shadows = LightShadows.None;
            AddCollider(blade, "GatePlateCollider", Vector3.up * (BladeHeight * .5f),
                new Vector3(BladeWidth, BladeHeight, BladeDepth), moving: true);
            for (int side = 0; side < 2; side++)
            {
                float x = (side * 2 - 1) * 2.08f;
                AddCollider(root, "GuideColumnCollider", new Vector3(x, 2.47f, 0), new Vector3(.44f, 4.94f, .63f));
                shafts[side] = MachineModels.Build("SortingGateRod", root, new Vector3(x, 0, 0));
            }
            AddCollider(root, "ControlPedestalCollider", new Vector3(-2.12f, .61f, -.59f), new Vector3(.48f, 1.22f, .52f));
            UpdateHardware(1f);
            Physics.SyncTransforms();
        }

        private static void AddCollider(Transform parent, string name, Vector3 at, Vector3 size, bool moving = false)
        {
            Transform mount = ShiftWorld.Node(parent, name, at);
            if (moving)
            {
                Rigidbody body = mount.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
            }
            mount.gameObject.AddComponent<BoxCollider>().size = size;
        }

        internal Vector3 Controls => root.TransformPoint(ConsoleOffset);

        internal bool IsNearControls(Vector3 position, bool driving)
        {
            Vector3 v = root.InverseTransformPoint(position) - ConsoleOffset;
            v.y = 0;
            if (v.sqrMagnitude > ControlsRadius * ControlsRadius) return false;
            Vector3 eye = position + Vector3.up * (driving ? 1.42f : 1.18f);
            return !Physics.Linecast(eye, Controls + (eye - Controls).normalized * .39f,
                ~0, QueryTriggerInteraction.Ignore);
        }

        internal string Caption => obstructionTime > 0f ? "闸下有障碍" : liftCommand ? "落下分料闸" : "抬起分料闸";
        internal bool Interlocked => obstructionTime > 0f;

        internal bool TryUse(Vector3 position, bool driving)
        {
            if (!IsNearControls(position, driving)) return false;
            if (Interlocked) return true;
            liftCommand = !liftCommand;
            game.Sound.PlayContact("dispatch_latch", Controls, .83f, liftCommand ? .97f : .88f);
            game.Sound.PlayContact("yard_servo", root.position + Vector3.up * 2f, .76f, liftCommand ? .69f : .87f);
            return true;
        }

        internal bool NeedsHeadClearance(Vector3 position, float travel, float headroom)
        {
            if (height <= .6f || height >= headroom) return false;
            Vector3 local = root.InverseTransformPoint(position);
            return Mathf.Abs(local.x) < 3.2f + travel && Mathf.Abs(local.z) < 1.35f + travel;
        }

        internal void Tick(float dt)
        {
            if (dt <= 0f) return;
            float target = liftCommand ? Lift : 0f;
            bool wasInterlocked = Interlocked;
            obstructionTime = Mathf.Max(0f, obstructionTime - dt);
            if (Mathf.Approximately(height, target))
            {
                if (wasInterlocked || Interlocked) UpdateHardware(dt);
                return;
            }

            float remaining = Mathf.Abs(target - height);
            float pace = Mathf.Min(liftCommand ? 2.9f : 2.35f, Mathf.Sqrt(2f * 6.2f * remaining) + .12f);
            speed = Mathf.MoveTowards(speed, liftCommand ? pace : -pace, dt * 6.2f);
            float next = Mathf.Clamp(height + speed * dt, 0f, Lift);
            if (!liftCommand && next < height && PassageOccupied(next))
            {
                liftCommand = true;
                speed = 0;
                obstructionTime = 1.2f;
                game.Sound.PlayContact("yard_clank", root.position + Vector3.up * height, .85f, 1.42f);
                game.Sound.PlayContact("yard_servo", root.position, .7f, .67f);
                UpdateHardware(dt);
                return;
            }

            bool seated = liftCommand ? next >= Lift : next <= 0f;
            bool refreshPaths = (height >= NavigationClearance) != (next >= NavigationClearance);
            height = next;
            UpdateHardware(dt);
            if (refreshPaths) game.RefreshYardNavigation();
            else Physics.SyncTransforms();
            if (!seated) return;

            speed = 0;
            Vector3 impact = root.position + Vector3.up * (liftCommand ? Lift + BladeHeight : .05f);
            game.Sound.PlayContact("yard_clank", impact, liftCommand ? .64f : .94f, liftCommand ? 1.04f : .67f);
            if (!liftCommand)
            {
                DemoEffects.SurfaceScuff(root.TransformPoint(new Vector3(-1.1f, .04f, -.19f)), -root.forward);
                DemoEffects.SurfaceScuff(root.TransformPoint(new Vector3(1.08f, .04f, .19f)), root.forward);
            }
        }

        private bool PassageOccupied(float bottom)
        {
            Vector3 at = game.Player.position;
            Vector3 facing = game.Player.forward;
            if (game.DrivingLoader)
            {
                if (Occupies(at + facing * .60f, .87f, CabClearance, bottom) ||
                    Occupies(at - facing * .62f, .87f, CabClearance, bottom) ||
                    Occupies(at + facing * 1.73f, .67f, 1.04f, bottom))
                    return true;
            }
            else if (Occupies(at, .39f, FootClearance, bottom))
            {
                return true;
            }
            foreach (DemoEnemy enemy in game.Enemies)
            {
                if (enemy == null || enemy.Body.IsDead) continue;
                if (Occupies(enemy.transform.position, enemy.HitRadius, enemy.IsForklift ? 2.46f : 1.26f, bottom))
                    return true;
            }
            return false;
        }

        private bool Occupies(Vector3 position, float radius, float bodyHeight, float bottom)
        {
            Vector3 p = root.InverseTransformPoint(position);
            return p.y + bodyHeight + .13f >= bottom && p.y < bottom + BladeHeight &&
                Mathf.Abs(p.x) <= BladeWidth * .5f + radius &&
                Mathf.Abs(p.z) <= BladeDepth * .5f + radius + .13f;
        }

        private void UpdateHardware(float dt)
        {
            blade.localPosition = Vector3.up * height;
            const float rodTop = 4.94f;
            foreach (Transform shaft in shafts)
            {
                Vector3 p = shaft.localPosition;
                p.y = 1.79f + height;
                shaft.localPosition = p;
                shaft.localScale = new Vector3(1, rodTop - p.y, 1);
            }
            handle.localRotation = Quaternion.RotateTowards(handle.localRotation,
                Quaternion.Euler(liftCommand ? -29 : 26, 0, 0), dt * 275f);
            signalTime += dt;
            bool moving = height > .001f && height < Lift - .001f;
            Color color = height >= Lift && !Interlocked ? OpenSignal : ClosedSignal;
            float brightness = Interlocked ? .43f + Mathf.PingPong(signalTime * 5.5f, 1f) :
                moving ? .62f + Mathf.PingPong(signalTime * 2f, .50f) : .90f;
            signalFinish.SetColor(LensColor, color);
            signalFinish.SetColor(LensEmission, color.linear * brightness);
            signal.SetPropertyBlock(signalFinish);
            workLamp.color = Color.Lerp(new Color32(250, 196, 140, 255), new Color32(158, 219, 205, 255), height / Lift);
            workLamp.intensity = Interlocked ? 4.65f * brightness : 4.1f;
        }
    }
}
