using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        internal const float MegaHalfX = 76.0f;
        internal const float MegaHalfZ = 56.0f;

        private sealed class CircuitPylon
        {
            public int Index; // 1, 2, 3
            public Vector3 Position;
            public Transform Root;
            public Renderer BeaconRenderer;
            public bool Activated;
        }

        private GameObject megaHallRoot;
        private bool megaHallActive;
        private readonly List<CircuitPylon> circuitPylons = new List<CircuitPylon>(3);
        private int circuitNextIndex = 1; // 1 -> 2 -> 3
        private float circuitShortedTimer; // > 0 means enemy shields are shattered!


        internal bool MegaHallActive => megaHallActive;
        internal float WorldHalfX => roguelikeStageActive && roguelikeStageNumber==2 ? 222 : MegaHalfX;
        internal float WorldMinZ => -MegaHalfZ;
        internal float WorldMaxZ => MegaHalfZ;

        internal bool CircuitShieldActive => circuitPylons.Count == 3 && circuitShortedTimer <= 0f;
        internal bool CircuitShorted => circuitShortedTimer > 0f;
        internal int CircuitProgress => Mathf.Clamp(circuitNextIndex - 1, 0, 3);
        internal Vector3? ActiveCircuitNodePos
        {
            get
            {
                if (!CircuitShieldActive) return null;
                int idx = circuitNextIndex - 1;
                if (idx >= 0 && idx < circuitPylons.Count) return circuitPylons[idx].Position;
                return null;
            }
        }

        private void ResetMegaHallAndPuzzle()
        {
            if (megaHallRoot != null)
            {
                Object.Destroy(megaHallRoot);
                megaHallRoot = null;
            }
            megaHallActive = false;
            ClearCircuitPuzzle();
        }

        private void ClearCircuitPuzzle()
        {
            for (int i = 0; i < circuitPylons.Count; i++)
                if (circuitPylons[i].Root != null) Object.Destroy(circuitPylons[i].Root.gameObject);
            circuitPylons.Clear();
            circuitNextIndex = 1;
            circuitShortedTimer = 0f;

        }

        /// <summary>
        /// Builds the 152 m by 112 m playable factory floor using authored FBX models
        /// (ForgePressFrame, HeavySteamBoiler, HeavySlagCar, corrugated Containers, Gantries, ImpactBaffles,
        /// PressureVessels, WorkshopBenches) and the real textured FoundryFloor concrete deck.
        /// </summary>
        private void EnsureMegaHall(int stageNumber = 1, bool preserveCenter = false)
        {
            CampaignMachineModel.ActiveStageNumber = Mathf.Clamp(stageNumber, 1, 30);
            if (megaHallRoot != null) return;
            megaHallActive = true;
            megaHallRoot = DemoVisualFactory.CreateMegaHall(RunWorld, stageNumber, preserveCenter);
        }

        // ==================== 1 -> 2 -> 3 SEQUENTIAL CIRCUIT LOCK PUZZLE ====================

        private void RefreshCircuitVisuals()
        {
            for (int i = 0; i < circuitPylons.Count; i++)
            {
                CircuitPylon p = circuitPylons[i];
                if (p.BeaconRenderer == null) continue;
                Color col = p.Activated ? Energy : (p.Index == circuitNextIndex ? DropHammerRig.Orange : new Color(0.28f, 0.30f, 0.32f, 1f));
                Material m = p.BeaconRenderer.material;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * (p.Index == circuitNextIndex ? 2.4f : p.Activated ? 1.6f : 0.1f));
            }
        }

        private void TickCircuitPuzzle(float dt)
        {
            if (!Playing || Player == null) return;

            if (circuitPylons.Count == 0) return;

            if (circuitShortedTimer > 0f)
            {
                circuitShortedTimer = Mathf.Max(0f, circuitShortedTimer - dt);
                if (circuitShortedTimer <= 0f)
                {
                    ClearCircuitPuzzle();

                }
                return;
            }

            // Check if player (on foot or in forklift) steps near the current target pylon!
            Vector3 carrier = DrivingLoader && loader != null ? loader.Position : Player.position;
            int activeIdx = circuitNextIndex - 1;
            if (activeIdx >= 0 && activeIdx < circuitPylons.Count)
            {
                CircuitPylon target = circuitPylons[activeIdx];
                if ((carrier - target.Position).sqrMagnitude <= 2.6f * 2.6f)
                {
                    ActivateCircuitPylon(target);
                }
            }
        }

        internal void CheckShotHitCircuitPylons(Vector3 from, Vector3 to)
        {
            if (!CircuitShieldActive) return;
            int activeIdx = circuitNextIndex - 1;
            if (activeIdx < 0 || activeIdx >= circuitPylons.Count) return;
            CircuitPylon target = circuitPylons[activeIdx];
            if (SegmentDistance(target.Position, from, to) <= 1.15f)
            {
                ActivateCircuitPylon(target);
            }
        }

        private void ActivateCircuitPylon(CircuitPylon pylon)
        {
            if (pylon.Activated || pylon.Index != circuitNextIndex) return;
            pylon.Activated = true;
            circuitNextIndex++;

            // Visual electric arc from previous node to this node
            if (pylon.Index > 1 && pylon.Index - 2 < circuitPylons.Count)
            {
                DemoEffects.Beam(circuitPylons[pylon.Index - 2].Position + Vector3.up * 1.5f,
                    pylon.Position + Vector3.up * 1.5f, Energy, 0.45f);
            }
            WorkshopVfx.PlayEmpSeismicWave(pylon.Position, 2.4f);
            Sound?.Play("install_rivet", 0.9f);
            AddStylePoints(10f);

            if (circuitNextIndex > 3)
            {
                TriggerCircuitShortCircuit();
            }
            else
            {
                ShowHint($"配电节点 {pylon.Index} 已接通！前往激活节点 {circuitNextIndex}！", 2.2f);
            }
            RefreshCircuitVisuals();
        }

        private void TriggerCircuitShortCircuit()
        {
            circuitShortedTimer = 10.0f;
            Vector3 center = Player != null ? Player.position : Vector3.zero;
            WorkshopVfx.PlayEmpSeismicWave(center, 14f);
            Sound?.Play("armor_pulse", 1f);
            cameraShake = Mathf.Max(cameraShake, 0.95f);
            AddStylePoints(26f);
            AddForkliftCharge(0.35f);

            // Heavy Synergy 2-piece bonus: Heal +20 HP on every Circuit Short-Circuit!
            if (SynergyCount(IndustrialSynergy.Heavy) >= 2)
            {
                health = Mathf.Min(100f, health + 20f);
            }

            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                DemoEnemy e = Enemies[i];
                if (e == null || e.Body.IsDead) continue;
                HitWithLoader(e, 95f, center, false);
                if (!e.Body.IsDead && e.Body.Role != EnemyRole.Boss)
                {
                    e.Interrupt(4.0f);
                }
            }

            ShowHint("高压回路短路成功！全场敌军护盾崩碎并瘫痪 4 秒，叉车充能 +35%！", 3.6f);
        }
    }
}
