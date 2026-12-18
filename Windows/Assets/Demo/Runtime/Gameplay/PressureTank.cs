using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal sealed class PressureTank : MonoBehaviour
    {
        internal const float BlastRadius = 3.65f;
        private const float Fuse = .74f;
        private const float Travel = .145f;
        private const float ShellRadius = .44f;
        private static readonly Color Caution = new Color(1f, .62f, .23f);
        private static readonly Color Trip = new Color(1f, .20f, .057f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private enum Phase { Ready, Venting, Bursting, Spent }
        private readonly HashSet<DemoEnemy> reached = new HashSet<DemoEnemy>();
        private readonly MaterialPropertyBlock signal = new MaterialPropertyBlock();
        private DemoGame game;
        private CapsuleCollider shell;
        private Transform vessel, needle;
        private MeshRenderer lamp;
        private GroundPressure warning;
        private Phase phase;
        private float age, nextSample;
        private bool playerReached;

        internal Vector3 Center => transform.position + Vector3.up * .76f;

        internal static PressureTank Place(DemoGame game, Vector3 at, float yaw)
        {
            var root = ShiftWorld.Node(game.RunWorld, "Pressure tank", game.FindFreePosition(at, .49f));
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var tank = root.gameObject.AddComponent<PressureTank>();
            tank.game = game;
            tank.shell = root.gameObject.AddComponent<CapsuleCollider>();
            tank.shell.radius = ShellRadius;
            tank.shell.height = 1.22f;
            tank.shell.center = Vector3.up * .61f;
            MachineModels.Build("PressureStand", root, Vector3.zero);
            tank.vessel = MachineModels.Build("PressureVessel", root, Vector3.zero);
            tank.needle = MachineModels.Build("PressureNeedle", tank.vessel, new Vector3(0f, 1.124f, -.058f));
            tank.lamp = MachineModels.Build("PressureLamp", tank.vessel, new Vector3(-.123f, 1.022f, .249f))
                .GetComponentInChildren<MeshRenderer>();
            tank.SetGauge(0f);
            return tank;
        }

        internal bool TryArmFrom(Vector3 source)
        {
            if (phase != Phase.Ready) return false;
            if (Physics.Linecast(source, Center, out RaycastHit obstruction, -1, QueryTriggerInteraction.Ignore) &&
                obstruction.collider != shell) return false;
            return Arm();
        }

        internal bool TryArmNear(Vector3 source, float radius)
        {
            Vector3 offset = Center - source;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius && TryArmFrom(source);
        }

        internal bool Arm()
        {
            if (phase != Phase.Ready || !game.Playing) return false;
            phase = Phase.Venting;
            warning = GroundPressure.Create(game.RunWorld, DemoEffects.GroundPressureMaterial);
            warning.ChargeWarning(Center, Caution, BlastRadius);
            nextSample = .10f;
            SetGauge(.10f);
            Vent();
            game.Sound.PlayContact("yard_servo", Center, .62f, 1.23f);
            return true;
        }

        internal void Tick(float dt)
        {
            if (phase == Phase.Ready || phase == Phase.Spent) return;
            float lastAge = age;
            age += dt;
            if (phase == Phase.Venting)
            {
                if (age >= Fuse)
                {
                    Rupture();
                    return;
                }
                if (age >= nextSample)
                {
                    warning.SampleCover(Center);
                    nextSample = age + .10f;
                }
                if (lastAge < .43f && age >= .43f) Vent();
                float charge = age / Fuse;
                SetGauge(charge);
                warning.RaiseWarning(charge);
                return;
            }

            float reach = BlastRadius * GroundPressure.ReachAt(age / Travel);
            foreach (DemoEnemy enemy in game.Enemies)
            {
                if (enemy == null || enemy.Body.IsDead || enemy.ForkControlled || reached.Contains(enemy) ||
                    !InWave(enemy.Center, reach)) continue;
                reached.Add(enemy);
                Vector3 away = enemy.Center - Center;
                away.y = 0f;
                if (enemy.Body.Role != EnemyRole.Boss) enemy.ShockCouplings(Center);
                game.RailDamage(enemy, Mathf.Lerp(45f, 26f, away.magnitude / BlastRadius), Center);
                if (!enemy.Body.IsDead) enemy.PushFromMelee(away.normalized, 7.4f);
            }
            if (!playerReached && InWave(game.PlayerCenter, reach))
            {
                playerReached = true;
                game.DamagePlayer(22f, Center, "储压罐爆裂");
            }
            game.ArmYardPressure(Center, reach);
            if (age >= Travel) phase = Phase.Spent;
        }

        private void SetGauge(float charge)
        {
            needle.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-56f, 119f, charge), 0f);
            Color color = Color.Lerp(Caution, Trip, charge);
            signal.SetColor(BaseColor, color);
            signal.SetColor(EmissionColor, color.linear * (1.2f + charge * 2.8f));
            lamp.SetPropertyBlock(signal);
        }

        private void Vent()
        {
            DemoEffects.TankVent(transform.TransformPoint(new Vector3(.21f, .99f, .26f)),
                transform.TransformDirection(new Vector3(.6f, .36f, .65f)).normalized);
        }

        private void Rupture()
        {
            phase = Phase.Bursting;
            age = 0f;
            shell.enabled = false;
            vessel.gameObject.SetActive(false);
            warning.Hide();
            game.RefreshYardNavigation();
            DemoEffects.TankRupture(transform.position, BlastRadius);
            game.PressureContact(Center);
        }

        private bool InWave(Vector3 point, float radius)
        {
            Vector3 offset = point - Center;
            return offset.x * offset.x + offset.z * offset.z <= radius * radius &&
                !Physics.Linecast(Center, point, -1, QueryTriggerInteraction.Ignore);
        }

        internal void StrikeAlong(Vector3 from, Vector3 to)
        {
            if (phase != Phase.Ready || DemoGame.SegmentDistance(transform.position, from, to) > ShellRadius + .60f)
                return;
            Vector3 line = to - from;
            float progress = line.sqrMagnitude > .000001f
                ? Mathf.Clamp01(Vector3.Dot(transform.position - from, line) / line.sqrMagnitude) : 0f;
            TryArmFrom(from + line * progress + Vector3.up * .76f);
        }
    }
}
