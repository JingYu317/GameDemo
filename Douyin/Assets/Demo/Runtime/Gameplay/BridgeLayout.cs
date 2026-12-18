using UnityEngine;

namespace NightShift
{
    internal static class BridgeLayout
    {
        internal const float BankEdge = 5.22f;
        internal const float IslandHalfDepth = 1.30f;
        internal const float IslandHalfWidth = 2.60f;
        internal const float DeckHalfWidth = 1.50f;
        internal const float DeckHalfDepth = (BankEdge - IslandHalfDepth) * .5f;
        internal const float DeckCenterZ = (BankEdge + IslandHalfDepth) * .5f;
        internal const float PatrolZ = 6.88f;
        internal const float PatrolRailHeight = .066f;
        internal const float PatrolHalfGauge = .50f;
        internal const float PatrolAxleY = .215f;
        internal const float PatrolAxleZ = .67f;
        internal const float PatrolHalfLength = 1.38f;
        internal const float PatrolHalfWidth = .69f;

        private const float OuterBerth = 4.15f;
        private const float InnerBerth = .86f;
        private const float Dwell = 2.55f;
        private const float Travel = 2.32f;
        private const float HalfCycle = Dwell + Travel;

        internal static Vector3 Start => new Vector3(-OuterBerth, 0, -7.05f);
        internal static Vector3 Exit => new Vector3(.0f, 0, 8.46f);
        internal static Vector3 BoardingMark => new Vector3(-OuterBerth, 0, -BankEdge - .32f);
        internal static Vector3 TransferMark => new Vector3(InnerBerth, 0, IslandHalfDepth - .27f);
        internal static Vector3 FirstLanding => new Vector3(-InnerBerth, 0, 0);

        internal static Vector3 DeckPosition(int index, float time)
        {
            float phase = Mathf.Repeat(time + (index == 0 ? 0 : .85f), 2 * HalfCycle);
            bool inbound = phase < HalfCycle;
            float fraction = Mathf.Clamp01((phase % HalfCycle - Dwell) / Travel);
            float x = Mathf.SmoothStep(inbound ? OuterBerth : InnerBerth, inbound ? InnerBerth : OuterBerth, fraction);
            float side = index == 0 ? -1 : 1;
            return new Vector3(side * x, 0, side * DeckCenterZ);
        }

        internal static bool OnBank(Vector3 p) => Mathf.Abs(p.z) >= BankEdge;
        internal static bool OnIsland(Vector3 p) => Mathf.Abs(p.z) <= IslandHalfDepth && Mathf.Abs(p.x) <= IslandHalfWidth;

        internal static bool OnDeck(Vector3 p, Vector3 center) => Mathf.Abs(p.x - center.x) <= DeckHalfWidth
            && Mathf.Abs(p.z - center.z) <= DeckHalfDepth + .001f;

        internal static bool AtShoreBerth(Vector3 center) => Mathf.Abs(center.x + OuterBerth) < .32f;
        internal static bool AtIslandBerth(Vector3 center) => Mathf.Abs(Mathf.Abs(center.x) - InnerBerth) < .32f;
    }
}
