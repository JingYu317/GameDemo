using UnityEngine;

namespace NightShift
{
    internal sealed class CombatCamera
    {
        bool axial, previousProjection;
        float previousFov,previousNear;
        internal bool Axial {
            get=>axial;
            set{
                if(value==axial)return;
                if(value){previousProjection=camera.orthographic;previousFov=camera.fieldOfView;previousNear=camera.nearClipPlane;}
                else{camera.orthographic=previousProjection;camera.fieldOfView=previousFov;camera.nearClipPlane=previousNear;}
                axial=value;
            }
        }
        static readonly Quaternion ShearPitch=Quaternion.Euler(44,0,0);
        private void SquareView(Vector3 center){
            camera.orthographic=false;
            camera.fieldOfView=30;
            camera.nearClipPlane=4f; // Stabilize ground ray inversion at the far end of the line.
            // Keep the existing dynamic half-height as the framing reference.
            float distance=camera.orthographicSize/Mathf.Tan(15*Mathf.Deg2Rad);
            camera.transform.SetPositionAndRotation(center+Vector3.up*.72f-ShearPitch*Vector3.forward*distance,ShearPitch);
        }
        internal bool Sorting {get;set;}
        private Vector3 SurveyOffset => Sorting?new Vector3(5.6f,16.7f,-15.7f):new Vector3(9f,18f,-13f);
        private Vector3 ContactOffset => Sorting?new Vector3(5.6f,13.8f,-15.7f):new Vector3(9f,13.1f,-13f);
        private const float ShotLength = 0.55f;
        private readonly Camera camera;
        internal bool OpenFloor { get; set; }
        private Vector3 anchor;
        private Vector3 focus;
        private Vector3 focusVelocity;
        private Vector3 lookAhead;
        private Vector3 previousActor;
        private Vector3 movement;
        private Vector3 contact;
        private Vector3 strikeImpulse;
        private float impulseStart = float.NegativeInfinity;
        private float framingStrength;
        private float threatWidth;
        private Vector3 threatLead;
        private float ramStart = float.NegativeInfinity;
        private float ramWeight;
        private float bossStart = float.NegativeInfinity;
        private float bossWindup, bossWeight;
        private Vector3 bossDirection;
        private float lensVelocity;
        private float surveySize = 11.5f, driverSize = 9.4f;
        private bool foundry, railYard;
        private float shotStart = float.NegativeInfinity;

        internal CombatCamera(Camera camera)
        {
            this.camera = camera;
        }

        internal void Snap(Vector3 actor, bool driving, bool compact, float lens = 1f, bool foundry = false, bool railYard = false)
        {
            this.foundry = foundry;
            this.railYard = railYard;
            previousActor = actor;
            anchor = actor;
            focus = SurveyFocus(actor);
            focusVelocity = lookAhead = movement = Vector3.zero;
            lensVelocity = threatWidth = 0f;
            threatLead = Vector3.zero;
            CancelContact();
            surveySize = (compact ? 12.2f : 13.8f) * lens * (OpenFloor && camera.aspect >= 1.45f ? .87f : 1f);
            driverSize = (compact ? 10.6f : 11.4f) * lens;
            camera.orthographicSize = (driving ? driverSize : surveySize) * (OpenFloor ? (driving ? 1.22f : 1.00f) : 1f);
            if(Axial){SquareView(focus);return;}
            camera.transform.SetPositionAndRotation(focus + SurveyOffset,
                Quaternion.LookRotation(-SurveyOffset + Vector3.up * 0.5f));
        }

        private Vector3 SurveyFocus(Vector3 actor)
        {
            if (OpenFloor) return actor;
            if (railYard)
            {
                float lead = Mathf.Lerp(1.1f, 3.3f, Mathf.InverseLerp(-1f, -8.4f, actor.z));
                return actor + new Vector3(.45f, 0f, lead);
            }
            if (!foundry) return actor;
            return new Vector3(Mathf.Clamp(actor.x, -5.9f, 6.4f), actor.y, Mathf.Clamp(actor.z, -.9f, 3.6f));
        }

        internal void FrameContact(Vector3 point, float now) => BeginShot(point, now, .62f);

        private bool BeginShot(Vector3 point, float now, float strength)
        {
            if (now - shotStart < .2f && strength <= framingStrength) return false;
            contact = point;
            shotStart = now;
            framingStrength = strength;
            return true;
        }

        internal void RamImpact(Vector3 point, float now, bool second)
        {
            if (!BeginShot(point, now, second ? 1.4f : 1.2f)) return;
            ramStart = now;
            ramWeight = second ? 1.19f : 1f;
        }

        internal void TitanfallImpact(Vector3 point, float now)
        {
            if (!BeginShot(point, now, 1.1f)) return;
            ramStart = now;
            ramWeight = 1.38f;
        }

        internal void CancelContact()
        {
            shotStart = ramStart = bossStart = float.NegativeInfinity;
            ramWeight = framingStrength = bossWindup = bossWeight = 0;
            impulseStart = float.NegativeInfinity;
            strikeImpulse = Vector3.zero;
        }

        internal void BossAnticipation(float strength) => bossWindup = Mathf.Clamp01(strength);

        internal void BossRecoil(Vector3 direction, float strength, float now)
        {
            bossWindup = 0f;
            if (now - bossStart < .40f && strength <= bossWeight) return;
            direction.y = 0f;
            bossDirection = direction.normalized;
            bossWeight = Mathf.Clamp(strength, 0f, 1.24f);
            bossStart = now;
        }

        internal void ContactImpulse(Vector3 direction, float now, float strength)
        {
            direction.y = 0f;
            float weight = Mathf.Min(.21f, strength * .15f);
            if (now - impulseStart < .20f && weight * weight <= strikeImpulse.sqrMagnitude) return;
            strikeImpulse = -direction.normalized * weight;
            impulseStart = now;
        }

        internal void Tick(Vector3 actor, Vector3 aim, Vector3 facing, bool driving, bool loaded,
            float trauma, float shakeGain, float now, float dt, Vector3? threat = null, bool aiming = false)
        {
            if (dt <= 0f) return;

            Vector3 stepVelocity = Vector3.ClampMagnitude((actor - previousActor) / dt, 18f);
            previousActor = actor;
            movement = Vector3.Lerp(movement, stepVelocity, 1f - Mathf.Exp(-8f * dt));

            Vector3 delta = actor - anchor;
            float deadZone = driving ? .54f : .71f;
            anchor += delta - Vector3.ClampMagnitude(delta, deadZone);

            Vector3 sight = aim - actor;
            sight.y = 0f;
            Vector3 lead = Vector3.ClampMagnitude(movement * (driving ? .27f : .23f), driving ? 1.74f : 1.34f);
            lead += Vector3.ClampMagnitude(sight * .078f, driving ? .78f : .52f);
            if (loaded) lead += facing * 0.45f;
            lookAhead = Vector3.Lerp(lookAhead, Vector3.ClampMagnitude(lead, driving ? 2.2f : 1.5f), 1f - Mathf.Exp(-5f * dt));

            // Frame in the fixed survey axes. Feeding a shaking camera back here causes zoom oscillation.
            float wide = (driving ? driverSize : surveySize) * (OpenFloor ? (driving ? 1.22f : 1.00f) : 1f);
            float targetWidth = 0f;
            Vector3 bias = Vector3.zero;
            if (OpenFloor && threat.HasValue)
            {
                Vector3 to = threat.Value - actor;
                to.y = 0f;
                Vector3 local = Quaternion.Inverse(Axial?ShearPitch:Quaternion.LookRotation(-SurveyOffset + Vector3.up * .5f)) * (to - lookAhead);
                float coverage = Mathf.Max(Mathf.Abs(local.y), Mathf.Abs(local.x) / Mathf.Max(.5f, camera.aspect)) / wide;
                // Reserve headroom above the hull and beneath the HUD. Close in only
                // when both the pilot and the telegraph source are comfortably inside.
                float edge = Mathf.InverseLerp(.43f, .95f, coverage);
                float close = 1f - Mathf.InverseLerp(.31f, .68f, coverage);
                targetWidth = (driving ? .13f : .26f) * edge - (driving ? .095f : .18f) * close;
                bias = Axial ? Vector3.ClampMagnitude(to*.38f,wide*.33f) : Vector3.ClampMagnitude(to * (.14f + .13f * edge), 3.85f);
            }
            if (!aiming)
            {
                threatWidth = Mathf.MoveTowards(threatWidth, targetWidth, dt * (targetWidth > threatWidth ? .72f : .30f));
                threatLead = Vector3.Lerp(threatLead, bias, 1f - Mathf.Exp(-7f * dt));
            }

            float age = now - shotStart;
            float framing = Mathf.SmoothStep(0f, 1f, age / .095f) *
                (1f - Mathf.SmoothStep(0f, 1f, (age - .22f) / (ShotLength - .22f)));
            float response = aiming ? 0f : Mathf.Clamp01(shakeGain * 1.5f);
            framing *= response;
            Vector3 contactBias = contact - actor;
            contactBias.y = 0f;
            contactBias = Vector3.ClampMagnitude(contactBias * 0.52f, 3.35f);
            Vector3 survey = SurveyFocus(anchor + lookAhead + threatLead);
            Vector3 destination = Vector3.Lerp(survey, SurveyFocus(actor + contactBias * (foundry ? 1.22f : 1f)), framing);
            focus = Vector3.SmoothDamp(focus, destination, ref focusVelocity, Mathf.Lerp(.19f, .116f, framing), 32f, dt);

            if (OpenFloor)
                focus = actor + Vector3.ClampMagnitude(focus - actor, wide * .33f * Mathf.Min(1f, camera.aspect));

            float ramAge = now - ramStart;
            float punch = Mathf.SmoothStep(0, 1, ramAge / .050f) *
                (1f - Mathf.SmoothStep(0, 1, (ramAge - .09f) / .37f)) * ramWeight * response;
            // Open a little space on the tell. Release the lens and kick along the
            // impact bearing without changing the movement axes or looking away.
            float bossAge = Mathf.Clamp(now - bossStart, 0f, .46f);
            float bossGain = aiming ? 0f : Mathf.Clamp01(shakeGain);
            float kickWeight = bossWeight * bossGain * (1f - Mathf.Clamp01(punch));
            float recoil = kickWeight * Mathf.SmoothStep(0f, 1f, bossAge / .044f) *
                (1f - Mathf.SmoothStep(0f, 1f, (bossAge - .082f) / .30f));
            Vector3 offset = Vector3.Lerp(SurveyOffset, ContactOffset, .32f * framing) + Vector3.down * (.78f * punch);
            Quaternion angle = Quaternion.LookRotation(-offset + Vector3.up * .50f);
            float compression = Mathf.Min(.088f, .045f * framing + .072f * punch + .038f * recoil);
            float reserve = bossWindup * .042f * bossGain;
            if (!aiming)
                camera.orthographicSize = Mathf.SmoothDamp(camera.orthographicSize, wide * (1f + threatWidth + reserve - compression),
                    ref lensVelocity, Mathf.Lerp(.126f, .068f, Mathf.Min(1f, Mathf.Max(punch, recoil))), 24f, dt);
            else lensVelocity = 0f;

            if (aiming) shakeGain *= .18f;
            float amplitude = .32f * Mathf.Min(2.45f, trauma) * shakeGain;
            float phase = now * 31f;
            float x = Mathf.PerlinNoise(phase, 3.6f) * 2f - 1f;
            float y = Mathf.PerlinNoise(9.3f, phase) * 2f - 1f;
            float kick = (1f - Mathf.SmoothStep(0f, 1f, (now - impulseStart) / .19f)) * shakeGain;
            float piston = Mathf.Exp(-8.9f * Mathf.Max(0, ramAge)) * Mathf.Sin(27 * Mathf.Clamp(ramAge, 0, .7f));
            Vector3 shake = angle * new Vector3(x, y, 0f) * amplitude + strikeImpulse * kick -
                angle * Vector3.up * (piston * ramWeight * .58f * shakeGain);
            if (bossAge < .46f && kickWeight > 0f)
            {
                float falloff = Mathf.Exp(-10.8f * bossAge) * kickWeight;
                shake += (bossDirection * (.32f * Mathf.Sin(25f * bossAge)) -
                    angle * Vector3.up * (.30f * Mathf.Sin(36f * bossAge))) * falloff;
            }
            if(Axial)SquareView(focus+shake);
            else camera.transform.SetPositionAndRotation(focus + offset + shake, angle);
        }
    }
}
