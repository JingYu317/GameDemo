using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        internal bool StrongPulse => settings.SkillChoice(0) == 1;
        internal bool MagneticPulse => settings.SkillChoice(0) == 2;
        internal bool LongCable => settings.SkillChoice(1) == 1;
        internal bool CoolingReel => settings.SkillChoice(1) == 2;
        private bool HeavyHammer => settings.SkillChoice(2) == 1;
        private bool DoubleHammer => settings.SkillChoice(2) == 2;
        private bool DoubleDrop => hotCast || DoubleHammer;
        private float PulseCharge => reflow != null ? (StrongPulse ? 5.7f : MagneticPulse ? 5.2f : 4.6f)
            : StrongPulse ? 10.5f : MagneticPulse ? 9.5f : PulseRecharge;
        private float ReelCharge => reflow != null ? (LongCable ? 7.4f : 6.1f) : LongCable ? 13f : ReelRecharge;
        private float CraneCharge => reflow != null ? (DoubleHammer ? 10.7f : HeavyHammer ? 10.2f : 8.7f)
            : DoubleHammer ? 21f : HeavyHammer ? 19f : CraneRecharge;
        private bool ConcentratedHammer => HeavyHammer && rail == null;
        private float HammerRadius(bool hot) => ConcentratedHammer ? (hot ? 3.8f : 2.85f)
            : (hot ? HotCraneRadius : CraneRadius);

        private void EquipReadyGear()
        {
            if (settings.WeaponRevision > 0)
            {
                Loadout.Equip(settings.ReadyWeapon);
                EquipVisual(settings.ReadyWeapon);
            }
            if (settings.SupportRevision > 0) FitSupport(settings.ReadySupport);
        }

        internal void PullWithPulse(DemoEnemy enemy, Vector3 toward)
        {
            if (!enemy.CanBeTowed || expansion?.IsFixture(enemy) == true) return;
            Vector3 pull = toward - enemy.transform.position;
            pull.y = 0f;
            if (pull.sqrMagnitude < .5f) return;

            enemy.PushFromMelee(pull.normalized, Mathf.Min(11.5f, Mathf.Sqrt(42f * pull.magnitude)));
            DemoEffects.MagnetSnap(enemy.Socket, pull.normalized);
        }

        internal void CoolFromReel(Vector3 contact)
        {
            if (!CoolingReel) return;
            Heat.Recover(Heat.Capacity * .45f);
            PulseCooldown = Mathf.Max(0f, PulseCooldown - 3f);
            DemoEffects.CoolingDischarge(contact, Player.right);
            Sound.Play("vent_rivet", .76f);
        }

        private void SetReadyGear(string action)
        {
            if (!hud.EquipmentOpen || settings.PracticeOnly) return;
            string[] args = action.Split(':');
            if (args.Length < 3 || !int.TryParse(args[2], out int slot) || slot < 0 || slot > 3) return;
            switch (args[1])
            {
                case "weapon" when args.Length == 3:
                    settings.ReadyWeapon = (ModuleKind)slot;
                    settings.WeaponRevision++;
                    break;
                case "support" when args.Length == 3:
                    settings.ReadySupport = (SupportKind)slot;
                    settings.SupportRevision++;
                    break;
                case "skill" when args.Length == 4 && slot < 3 && int.TryParse(args[3], out int variant) && variant >= 0 && variant < 3:
                    if (settings.SkillChoice(slot) == variant) return;
                    settings.ChooseSkill(slot, variant);
                    break;
                case "upgrade" when args.Length == 4 && int.TryParse(args[3], out int rank):
                    InstallWeaponUpgrade((ModuleKind)slot, rank);
                    return;
                default: return;
            }
            settings.Save();
            Sound.Play("install_rivet", .62f);
            UpdateHud();
        }

        private void InstallWeaponUpgrade(ModuleKind weapon, int rank)
        {
            if (!hud.CanInstallUpgrade(weapon, rank)) return;
            WorkshopProgress progress = settings.Workshop;
            int balance = progress.Parts;
            if (!progress.Upgrade(weapon, rank)) return;
            if (!settings.TrySave())
            {
                progress.WeaponRanks[(int)weapon] = rank;
                progress.Parts = balance;
                UpdateHud();
                hud.WorkshopSaveFailed();
                return;
            }

            Sound.Play("install_rivet", .78f);
            UpdateHud();
            hud.UpgradeInstalled();
        }
    }
}
