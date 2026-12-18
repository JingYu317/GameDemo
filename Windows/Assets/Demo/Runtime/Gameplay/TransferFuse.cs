using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    // Two cartridges share a socket. The charged shortcut crosses a pulsing busbar.
    internal sealed class TransferFuse
    {
        private readonly DemoGame game;
        private readonly Vector3 hotRack, spareRack, busStart, busEnd, socket;
        private readonly Transform charged, spare;
        private readonly GroundOutline liveLane, hotMark, coldMark;
        private Transform carried;
        private bool energized, fired;
        private float cycle, untilRelay;
        internal Vector3 Target { get; private set; }
        internal string Task { get; private set; }
        internal bool CanUse { get; private set; }
        internal bool Carrying => carried != null;
        internal bool Energized => energized;

        internal TransferFuse(DemoGame game, bool east, Vector3 socket)
        {
            this.game = game;
            this.socket = socket;
            float side = east ? 1 : -1;
            hotRack = game.FindFreePosition(At(side * 5.3f, 26.9f), .58f);
            spareRack = game.FindFreePosition(At(side * 13.2f, 35.6f), .58f);
            busStart = At(side * 2.2f, 30.3f);
            busEnd = At(side * 9.4f, 30.3f);
            charged = Cartridge(hotRack, DemoGame.Yellow);
            spare = Cartridge(spareRack, DemoGame.Energy);
            hotMark = new GroundOutline(game.RunWorld, "Live cartridge rack", DemoGame.Yellow, .095f);
            coldMark = new GroundOutline(game.RunWorld, "Spare cartridge rack", DemoGame.Energy, .095f);
            hotMark.Circle(hotRack, 1.05f);
            coldMark.Circle(spareRack, 1.05f);
            liveLane = new GroundOutline(game.RunWorld, "Busbar danger", DemoGame.Danger, .095f);
            foreach (Vector3 end in new[] { busStart, busEnd })
            {
                Transform post = Node(game.RunWorld, "Ceramic terminal", end);
                Block(post, "Mount", Vector3.up*.13f, new Vector3(.64f,.26f,.62f), Steel);
                for (int i = 0; i < 3; i++)
                    Part(post, "Insulator", PrimitiveType.Cylinder, Vector3.up*(.35f+i*.19f), new Vector3(.43f,.06f,.43f), Ivory);
                Part(post, "Arc horn", PrimitiveType.Sphere, Vector3.up*.89f, Vector3.one*.29f, DemoGame.Yellow, true);
            }
            cycle = 1.1f;
            Task = "选熔芯：黄芯增压，青芯回血";
        }

        private Transform Cartridge(Vector3 location, Color color)
        {
            Transform rack = Node(game.RunWorld, "Fuse cradle", location);
            Block(rack, "Skid", Vector3.up*.1f, new Vector3(1.2f,.2f,.79f), Steel);
            Transform cell = Node(rack, "Furnace fuse", Vector3.up*.75f);
            cell.localRotation = Quaternion.Euler(0,0,72);
            Part(cell, "Ceramic jacket", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.43f,.41f,.43f), Ivory);
            for (int i=-2; i<=2; i++)
                Part(cell, "Copper fin", PrimitiveType.Cylinder, Vector3.up*(i*.15f), new Vector3(.56f,.035f,.56f), i%2==0 ? color : Steel);
            for (int i=-1;i<=1;i+=2)
                Part(cell, "Contact", PrimitiveType.Cylinder, Vector3.up*(i*.46f), new Vector3(.26f,.09f,.26f), color, true);
            return cell;
        }

        internal bool Tick(float dt, bool use)
        {
            TickBus(dt);
            if (!game.Playing) return false;
            Vector3 player = game.Player.position;
            bool nearHot = (player-hotRack).sqrMagnitude < (player-spareRack).sqrMagnitude;
            Target = Carrying ? socket : nearHot ? hotRack : spareRack;
            CanUse = (player-Target).sqrMagnitude < 4.84f;
            if (!Carrying)
            {
                Task = CanUse ? (nearHot ? "{Interact} 取带电熔芯 · 辅助增压" : "{Interact} 取备用熔芯 · 回血") :
                    "选熔芯：内侧黄芯增压，外侧青芯回血";
                if (!CanUse || !use) return false;
                energized = nearHot;
                carried = nearHot ? charged : spare;
                carried.SetParent(game.Player, false);
                carried.localPosition = new Vector3(-.48f,1.0f,-.32f);
                carried.localRotation = Quaternion.Euler(0,0,65);
                hotMark.Hide(); coldMark.Hide();
                game.Sound.Play("reel_in", .76f);
                game.ShowHint(energized ? "看铜排的红线。趁断电穿过，或绕过端子。" : "备用芯已取，送到泵座能恢复生命。", 3.5f);
                return false;
            }
            Task = CanUse ? "{Interact} 把熔芯压进泵座" : energized ? "将带电熔芯送回泵座" : "将熔芯送回泵座";
            if (!CanUse || !use) return false;
            carried.SetParent(game.RunWorld, true);
            carried.SetPositionAndRotation(socket+Vector3.up*1.12f, Quaternion.identity);
            liveLane.Hide();
            if (energized) game.BoostSupport();
            else game.Recharge(32f,100f);
            DemoEffects.FuseBridge(socket + Vector3.up*1.15f, socket + Vector3.up*.35f + Vector3.right*.63f);
            game.Sound.Play("objective", .85f);
            return true;
        }

        private void TickBus(float dt)
        {
            cycle += dt;
            if (cycle >= 3.7f) { cycle %= 3.7f; fired = false; }
            if (cycle < 1.9f) { if (liveLane.Root.gameObject.activeSelf) liveLane.Hide(); return; }
            if (!liveLane.Root.gameObject.activeSelf)
            {
                liveLane.Lane(busStart,(busEnd-busStart).normalized,Vector3.Distance(busStart,busEnd),.58f);
                game.Sound.Play("warn", .33f);
            }
            if (cycle < 2.85f) return;
            untilRelay -= dt;
            if (untilRelay <= 0f)
            {
                untilRelay = .15f;
                DemoEffects.FuseBridge(busStart+Vector3.up*.85f,busEnd+Vector3.up*.85f);
            }
            Vector3 p = game.Player.position;
            if (fired || p.x < Mathf.Min(busStart.x,busEnd.x) || p.x > Mathf.Max(busStart.x,busEnd.x) || Mathf.Abs(p.z-busStart.z)>.58f) return;
            fired = true;
            float before = game.Health;
            game.DamagePlayer(12f, new Vector3(p.x,0,busStart.z), "越过带电铜排");
            if (Carrying && energized && game.Health < before)
            {
                energized = false;
                game.ShowHint("熔芯已放电，仍能装机回血。", 3f);
            }
        }
    }
}
