using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    public enum WorkshopPiece
    {
        Housing, JobStock, ActionKey, AuxKey, GaugeRail, FaderKnob, MeterFill,
        ClawPrint, RoutePrint, Saw, Arc, Grenade, Drone, Shield, Cooler,
        SawReturn, SawBounce, SawSplit, SawOrbit,
        ArcChain, ArcOverload, ArcPierce, ArcField,
        PodMagnet, PodEcho, PodScatter, PodRelay, WorkshopCover, RouteService, RouteLive, PulseTool, ReelAnchor, DropHammer, IronOx,
        ReboundSpindle, BurstPin
    }

    internal static class WorkshopArt
    {
        private static readonly Dictionary<WorkshopPiece, Sprite> sprites = new Dictionary<WorkshopPiece, Sprite>();

        public static Sprite Get(WorkshopPiece piece)
        {
            Sprite sprite;
            if (sprites.TryGetValue(piece, out sprite) && sprite != null) return sprite;
            bool forkPart = piece == WorkshopPiece.ReboundSpindle || piece == WorkshopPiece.BurstPin;
            sprite = Resources.Load<Sprite>((forkPart ? "NightShift/Dispatch/Parts/" : "NightShift/UI/") + piece);
            if (sprite == null) throw new MissingReferenceException("Missing workshop sprite: " + piece);
            sprites[piece] = sprite;
            return sprite;
        }

    }
}
