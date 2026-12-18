using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal sealed class SkillWinch
    {
        readonly Transform root, reel;
        readonly FoundrySpan wire;
        readonly FoundrySpan[] branches = new FoundrySpan[3];
        Vector3[] cablePoints = new Vector3[64];
        Vector3 lastPayout;

        internal SkillWinch(Transform parent)
        {
            root = ShiftWorld.Node(parent, "Return winch", Vector3.zero);
            MachineModels.Build("RiggingWinch", root, Vector3.zero);
            reel = MachineModels.Build("RiggingReel", root, Vector3.up * .39f);
            wire = new FoundrySpan(root, "Stranded cable", true);
            for (int i = 0; i < branches.Length; i++)
                branches[i] = new FoundrySpan(root, "Magnetic tow lead", true);
        }

        internal void Plant(Vector3 at, Vector3 forward)
        {
            lastPayout = at;
            root.SetPositionAndRotation(at, Quaternion.LookRotation(forward));
            root.gameObject.SetActive(true);
        }

        internal void ShowCable(List<Vector3> path, int count, Vector3 player, bool retracting)
        {
            if (count + 1 > cablePoints.Length)
                Array.Resize(ref cablePoints, Mathf.NextPowerOfTwo(count + 1));

            cablePoints[0] = root.TransformPoint(new Vector3(0, .387f, .398f));
            for (int i = 1; i < count; i++)
                cablePoints[i] = path[i] + Vector3.up * (retracting ? .36f : .16f);
            cablePoints[count] = player + Vector3.up * .56f;
            wire.Show(cablePoints, count + 1, retracting ? .146f : .105f,
                retracting ? ShiftWorld.Ivory : DemoGame.Yellow);

            float rotation = Vector3.Distance(player, lastPayout) * Mathf.Rad2Deg / .253f;
            reel.Rotate(Vector3.right, retracting ? -rotation : rotation, Space.Self);
            lastPayout = player;
        }

        internal void Branch(int index, Vector3 from, Vector3 to) =>
            branches[index].Show(from, to, .12f, DemoGame.Energy, .10f);

        internal void Release(int index) => branches[index].Hide();

        internal void Hide()
        {
            wire.Hide();
            foreach (FoundrySpan lead in branches) lead.Hide();
            root.gameObject.SetActive(false);
        }
    }
}
