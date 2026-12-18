using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal sealed class YardProps
    {
        private sealed class Prop
        {
            internal Transform Root;
            internal Vector3 Velocity;
            internal float Radius;
            internal float Weight;
            internal float Yaw;
            internal float Spin;
            internal float Tilt;
            internal float ContactCooldown;
            internal int Integrity;
        }

        private sealed class Scrap
        {
            internal Transform Root;
            internal Vector3 Velocity;
            internal Vector3 Spin;
            internal bool Settled;
        }

        private static readonly Dictionary<string, Material> ToonMaterials = new Dictionary<string, Material>();
        private readonly List<Prop> props = new List<Prop>(6);
        private readonly List<Scrap> debris = new List<Scrap>(18);
        private readonly List<PressureTank> tanks = new List<PressureTank>(2);
        private readonly DemoGame game;
        private readonly GameObject shearedPlate;

        internal YardProps(DemoGame game, bool recovery = false, bool pressureTanks = false)
        {
            this.game = game;
            shearedPlate = Resources.Load<GameObject>("NightShift/Props/ShearedPlate");
            if (recovery)
            {
                Add("ScrapDrum", new Vector3(-7.9f, 0f, -1.6f), -22f, .48f, .72f);
                Add("SalvageCrate", new Vector3(1.18f, 0f, -2.8f), 14f, .72f, 1f);
                Add("ScrapPallet", new Vector3(8.8f, 0f, -4.25f), -18f, .79f, 1.16f);
                Add("ScrapDrum", new Vector3(8.8f, 0f, 4.6f), 19f, .48f, .72f);
                return;
            }
            Add("SalvageCrate", new Vector3(2.45f, 0f, -2.70f), 14f, .72f, 1f);
            Add("ScrapDrum", new Vector3(-2.3f, 0f, -3.52f), -22f, .48f, .72f);
            Add("ScrapDrum", new Vector3(5.15f, 0f, -6.2f), 19f, .48f, .72f);
            Add("SalvageCrate", new Vector3(7.25f, 0f, 2.15f), -38f, .72f, 1f);
            Add("ScrapDrum", new Vector3(-10.2f, 0f, 4.1f), 62f, .48f, .72f);
            Add("ScrapPallet", new Vector3(3.85f, 0f, -4.8f), -18f, .79f, 1.16f);
            if (pressureTanks)
            {
                tanks.Add(PressureTank.Place(game, new Vector3(5.78f, 0f, 1.83f), -22f));
                Vector3 secondTank = game.YardOrder == null ? new Vector3(-4.65f, 0f, -5.9f) : new Vector3(6.2f, 0f, 8.4f);
                tanks.Add(PressureTank.Place(game, secondTank, 38f));
            }
        }

        private void Add(string model, Vector3 wanted, float yaw, float radius, float weight)
        {
            Vector3 at = game.FindFreePosition(wanted, radius);
            GameObject instance;
            if (model == "SalvageCrate")
            {
                instance = MachineModels.Build("ReinforcedCrate", game.RunWorld, at).gameObject;
                instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            else
            {
                var prefab = Resources.Load<GameObject>("NightShift/Props/" + model);
                if (prefab == null)
                {
                    Debug.LogWarning($"Missing yard model {model}.");
                    return;
                }
                instance = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), game.RunWorld);
                ApplyPaint(instance);
            }
            instance.name = model;
            props.Add(new Prop { Root = instance.transform, Yaw = yaw, Radius = radius, Weight = weight, Integrity = 2 });
        }

        private static void ApplyPaint(GameObject instance)
        {
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = ToonMaterial(materials[i]);
                renderer.sharedMaterials = materials;
            }
        }

        private static Material ToonMaterial(Material source)
        {
            if (source == null) return null;
            if (ToonMaterials.TryGetValue(source.name, out Material material) && material != null) return material;
            Shader shader = Resources.Load<Shader>("WorkshopToon");
            if (shader == null) return source;
            Color paint = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.color;
            material = new Material(shader) { name = source.name + " · 分色" };
            material.SetColor("_BaseColor", paint);
            ToonMaterials[source.name] = material;
            return material;
        }

        internal void Tick(float dt)
        {
            if (dt <= 0f || Time.timeScale <= 0f) return;
            foreach (Prop prop in props)
            {
                if (prop.Integrity == 0) continue;
                prop.ContactCooldown = Mathf.Max(0f, prop.ContactCooldown - dt);
                if (prop.Velocity.sqrMagnitude < .0001f && Mathf.Abs(prop.Tilt) < .02f) continue;
                prop.Root.position = game.MoveBody(prop.Root.position, prop.Velocity * dt, prop.Radius * .72f);
                prop.Velocity = Vector3.MoveTowards(prop.Velocity, Vector3.zero, 11.6f * dt);
                prop.Yaw += prop.Spin * dt;
                prop.Spin = Mathf.MoveTowards(prop.Spin, 0f, 280f * dt);
                prop.Tilt = Mathf.MoveTowards(prop.Tilt, 0f, 33f * dt);
                prop.Root.rotation = Quaternion.Euler(prop.Tilt * -.42f, prop.Yaw, prop.Tilt);
            }

            foreach (Scrap piece in debris) TickScrap(piece, dt);
            foreach (PressureTank tank in tanks) tank.Tick(dt);
        }

        internal void Touch(Vector3 from, Vector3 to, bool driving)
        {
            Vector3 travel = to - from;
            if (travel.sqrMagnitude < .00001f) return;
            foreach (Prop prop in props)
            {
                if (prop.Integrity == 0 || prop.ContactCooldown > 0f) continue;
                if (DemoGame.SegmentDistance(prop.Root.position, from, to) > prop.Radius + (driving ? .82f : .40f)) continue;
                Vector3 offCenter = prop.Root.position - to;
                Vector3 direction = Vector3.Lerp(travel.normalized, offCenter.normalized, .38f).normalized;
                Nudge(prop, direction, driving ? 3.5f : 2f, .26f, hit: false);
            }
        }

        internal bool Strike(Vector3 origin, Vector3 facing, float reach, float facingLimit, float strength)
        {
            bool hit = false;
            foreach (Prop prop in props)
            {
                if (prop.Integrity == 0) continue;
                Vector3 point = prop.Root.position + Vector3.up * .52f;
                Vector3 direction = prop.Root.position - origin;
                direction.y = 0f;
                float propReach = reach + prop.Radius * .35f;
                if (direction.sqrMagnitude > propReach * propReach ||
                    Vector3.Dot(facing, direction.normalized) < facingLimit ||
                    Physics.Linecast(origin, point, -1, QueryTriggerInteraction.Ignore)) continue;
                Nudge(prop, facing, strength, .38f, hit: true);
                hit = true;
            }
            foreach (PressureTank tank in tanks)
            {
                Vector3 direction = tank.Center - origin;
                direction.y = 0f;
                if (Vector3.Dot(facing, direction.normalized) >= facingLimit)
                    hit |= tank.TryArmNear(origin, reach + .16f);
            }
            return hit;
        }

        internal void Ram(Vector3 start, Vector3 nose, Vector3 direction)
        {
            foreach (Prop prop in props)
            {
                if (prop.Integrity == 0 || prop.ContactCooldown > 0f) continue;
                if (DemoGame.SegmentDistance(prop.Root.position, start, nose) > prop.Radius + .65f ||
                    Physics.Linecast(start + Vector3.up * .76f, prop.Root.position + Vector3.up * .54f,
                        -1, QueryTriggerInteraction.Ignore)) continue;
                Nudge(prop, direction, 7f, .40f, hit: true);
            }
            StrikeTankAlong(start, nose);
        }

        internal void StrikeTankAlong(Vector3 from, Vector3 to)
        {
            foreach (PressureTank tank in tanks) tank.StrikeAlong(from, to);
        }

        internal void ArmInRadius(Vector3 origin, float radius)
        {
            foreach (PressureTank tank in tanks) tank.TryArmNear(origin, radius);
        }

        private void Nudge(Prop prop, Vector3 direction, float speed, float cooldown, bool hit)
        {
            prop.ContactCooldown = cooldown;
            prop.Velocity = direction * (speed / prop.Weight);
            prop.Spin = speed * (prop.Spin > 0 ? -19f : 19f);
            prop.Tilt = Mathf.Min(15f, 2.6f * speed);
            Vector3 point = prop.Root.position + Vector3.up * .38f;
            if (hit) prop.Integrity--;
            if (prop.Integrity == 0)
            {
                prop.Root.gameObject.SetActive(false);
                DemoEffects.MetalContact(point, direction, heavy: true);
                ScatterPlate(point, direction);
                game.Sound.PlayContact("yard_break", point, .86f);
                game.Sound.PlayContact("yard_grit", point, .36f, .92f);
                return;
            }
            if (hit) DemoEffects.MetalContact(point, direction, heavy: false);
            else DemoEffects.SurfaceScuff(prop.Root.position, direction);
            game.Sound.PlayContact(hit ? "yard_clank" : "yard_rattle", point, hit ? .78f : .47f, prop.Weight < .85f ? 1.1f : .96f);
        }

        private void ScatterPlate(Vector3 at, Vector3 bearing)
        {
            if (shearedPlate == null) return;
            for (int i = 0; i < 3 && debris.Count < 18; i++)
            {
                Vector3 direction = Quaternion.AngleAxis((i - 1) * 32f, Vector3.up) * bearing;
                var plate = Object.Instantiate(shearedPlate, at + direction * .29f,
                    Quaternion.Euler(25f, 36f * i, 14f), game.RunWorld);
                plate.name = "YardScrap";
                plate.transform.localScale *= .72f + i * .25f;
                ApplyPaint(plate);
                debris.Add(new Scrap
                {
                    Root = plate.transform,
                    Velocity = direction * (2.2f + .57f * i) + Vector3.up * (1.92f + .47f * i),
                    Spin = new Vector3(182f, 217f * (i - 1), 87f)
                });
            }
        }

        private void TickScrap(Scrap piece, float dt)
        {
            if (piece.Settled) return;
            Vector3 position = piece.Root.position;
            Vector3 slide = new Vector3(piece.Velocity.x, 0f, piece.Velocity.z);
            Vector3 next = game.MoveBody(position, slide * dt, .075f);
            next.y = position.y + piece.Velocity.y * dt;
            piece.Velocity.y -= 12.5f * dt;
            piece.Root.Rotate(piece.Spin * dt, Space.Self);
            if (next.y <= .024f)
            {
                next.y = .024f;
                float rebound = Mathf.Min(1.02f, -piece.Velocity.y * .29f);
                piece.Velocity = slide * .52f + Vector3.up * (rebound > .39f ? rebound : 0f);
                piece.Spin *= .54f;
                if (rebound <= .39f)
                {
                    piece.Settled = true;
                    piece.Root.rotation = Quaternion.Euler(0f, piece.Root.eulerAngles.y, 0f);
                }
            }
            piece.Root.position = next;
        }
    }
}
