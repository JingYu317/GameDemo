using System;
using UnityEngine;

namespace NightShift
{
	public sealed class DemoModelMotion : MonoBehaviour
	{
		private Transform body;

		private Transform leftLeg;

		private Transform rightLeg;

		private Transform leftKnee;

		private Transform rightKnee;

		private Transform leftArm;

		private Transform rightArm;

		private Transform weapon;

		private Transform armor;

		private Transform magnet;

		private Transform couplingSeat;

		private Transform exposed;

		private Transform contact;
		private Transform[] treadHubs;
		private float leftHubAngle;
		private float rightHubAngle;
		private float previousYaw;

		internal float EjectLift;
        private Vector3 bodyRest;

		private Vector3 weaponRest;

		private Vector3 weaponInForearm;

		private Vector3 magnetInForearm;

		private Vector3 seatFromMount;

		private Vector3 lugsFromMount;

		private Quaternion bodyRotation;

		private Quaternion leftLegRotation;

		private Quaternion rightLegRotation;

		private Quaternion leftKneeRotation;

		private Quaternion rightKneeRotation;

		private Quaternion leftArmRotation;

		private Quaternion rightArmRotation;

		private Quaternion weaponInForearmRotation;

		private Renderer[] renderers;

		private MaterialPropertyBlock flashBlock;

		private Color[] baseColors;

		private Vector3 velocity;

		private Vector3 localTravel;

		private float phase;

		private float stride;

		private float recoil;

		private float damageTime;

		private float telegraph;
        internal bool VisualStrike => recoil>.01f || (meleeAge>=0 && meleeAge<.26f);
        internal float VisualWindup => telegraph;

		private float meleeAge = -1f;
		private const float MeleePoseDuration = .30f;

		private float pulling;

		private bool hover;

		private bool initialized;

		private bool flashing;

		private bool socketAvailable;

		private bool factoryMachine;
		private bool bossRig;
		private BeastMotion beast;
		private Color[][] panelPaint;

		internal void InitializeFactory(bool hovering, bool boss)
		{
			factoryMachine = true;
			bossRig = boss;
			beast = GetComponentInChildren<BeastMotion>();
			Initialize(hovering);
			// Preserve the colour of every submesh on a hit. A single renderer-wide
			// override paints the entire chassis (even the tyres) the main body colour.
			panelPaint = new Color[renderers.Length][];
			for (int i = 0; i < renderers.Length; i++)
			{
				if (!renderers[i].transform.IsChildOf(body)) continue;
				Material[] panels = renderers[i].sharedMaterials;
				panelPaint[i] = new Color[panels.Length];
				for (int j = 0; j < panels.Length; j++)
					panelPaint[i][j] = panels[j].GetColor("_BaseColor");
			}
		}

		public void Initialize(bool hovering)
		{
			hover = hovering;
			body = base.transform.Find("Body");
			leftLeg = base.transform.Find("LeftLeg");
			rightLeg = base.transform.Find("RightLeg");
			leftKnee = ((leftLeg == null) ? null : leftLeg.Find("KneeJoint"));
			rightKnee = ((rightLeg == null) ? null : rightLeg.Find("KneeJoint"));
			weapon = base.transform.Find("WeaponMount");
			armor = base.transform.Find("Armor");
			magnet = base.transform.Find("MagnetSocket");
			couplingSeat = base.transform.Find("CouplingSeat");
			exposed = base.transform.Find("ExposedConnector");
			contact = base.transform.Find("ContactShadow");
			Transform wheels = body == null ? null : body.Find("PatrolCrawler/TreadHubs");
			if (wheels != null)
			{
				treadHubs = new Transform[wheels.childCount];
				for (int i = 0; i < treadHubs.Length; i++) treadHubs[i] = wheels.GetChild(i);
				previousYaw = transform.eulerAngles.y;
			}
			leftArm = ((body == null) ? null : body.Find("LeftArm"));
			rightArm = ((body == null) ? null : body.Find("RightArm"));
			bodyRest = ((body == null) ? Vector3.zero : body.localPosition);
			bodyRotation = ((body == null) ? Quaternion.identity : body.localRotation);
			weaponRest = ((weapon == null) ? Vector3.zero : weapon.localPosition);
			if (couplingSeat != null)
			{
				seatFromMount = couplingSeat.localPosition - weaponRest;
			}
			if (exposed != null)
			{
				lugsFromMount = exposed.localPosition - weaponRest;
			}
			leftLegRotation = ((leftLeg == null) ? Quaternion.identity : leftLeg.localRotation);
			rightLegRotation = ((rightLeg == null) ? Quaternion.identity : rightLeg.localRotation);
			leftKneeRotation = ((leftKnee == null) ? Quaternion.identity : leftKnee.localRotation);
			rightKneeRotation = ((rightKnee == null) ? Quaternion.identity : rightKnee.localRotation);
			leftArmRotation = ((leftArm == null) ? Quaternion.identity : leftArm.localRotation);
			rightArmRotation = ((rightArm == null) ? Quaternion.identity : rightArm.localRotation);
			if (magnet != null && rightArm != null && weapon != null)
			{
				weaponInForearm = rightArm.InverseTransformPoint(weapon.position);
				magnetInForearm = rightArm.InverseTransformPoint(magnet.position);
				weaponInForearmRotation = Quaternion.Inverse(rightArm.rotation) * weapon.rotation;
			}
			renderers = GetComponentsInChildren<Renderer>(includeInactive: true);
			baseColors = new Color[renderers.Length];
			for (int i = 0; i < renderers.Length; i++)
			{
				Material m = renderers[i].sharedMaterial;
				baseColors[i] = ((m != null && m.HasProperty("_BaseColor")) ? m.GetColor("_BaseColor") : Color.gray);
			}
			flashBlock = new MaterialPropertyBlock();
			initialized = true;
		}

		public void SetMotion(Vector3 worldVelocity)
		{
			velocity = worldVelocity;
		}

		public void Kick(float strength)
		{
			recoil = Mathf.Clamp(recoil + Mathf.Max(0f, strength), 0f, 1.5f);
		}

		public void SetDamaged(float strength)
		{
			damageTime = 0.115f;
			Kick(0.32f + Mathf.Clamp01(strength) * 0.24f);
		}

		public void SetPullPose(float progress)
		{
			pulling = Mathf.Clamp01(progress);
		}

		internal void BeginMelee()
		{
			meleeAge = 0f;
		}

		internal void MeleeContact()
		{
			meleeAge = .115f;
			Kick(.48f);
		}

		internal void EndMelee()
		{
			meleeAge = -1f;
		}

		public void SetConnectorOpen(bool available)
		{
			socketAvailable = available;
		}

		public void Telegraph(float amount)
		{
			telegraph = Mathf.Clamp01(amount);
		}

		private void LateUpdate()
		{
			if (!initialized)
			{
				return;
			}
			float dt = Time.deltaTime;
			localTravel = Vector3.Lerp(localTravel, base.transform.InverseTransformDirection(velocity), 1f - Mathf.Exp(-13f * dt));
			float speed = localTravel.magnitude;
			if (beast != null)
            {
                beast.Locomotion(localTravel);
                beast.Pose(dt, speed, telegraph, recoil);
            }
			UpdateTreadHubs(dt);
			stride = Mathf.MoveTowards(stride, Mathf.Clamp01(speed / 3.7f), dt * 8f);
			phase += dt * Mathf.Min(magnet != null ? velocity.magnitude : speed, 7f) * 3.1f;
			float gait = Mathf.Sin(phase);
			float footfall = Mathf.Abs(gait) * stride;
			float bounce = (hover ? (Mathf.Sin(Time.time * 2.5f) * 0.065f) : (footfall * ((leftLeg != null) ? 0.047f : 0.014f)));
			float reach = Mathf.SmoothStep(0f, 1f, pulling / 0.18f) * (1f - Mathf.SmoothStep(0f, 1f, (pulling - 0.5f) / 0.38f));
			float seat = Mathf.Sin(Mathf.Clamp01((pulling - 0.75f) / 0.25f) * MathF.PI);
			float recoilAngle = recoil * recoil;
			float swing = 0f;
			float thrust = 0f;
			if (meleeAge >= 0f)
			{
				float wind = Mathf.SmoothStep(0f, 1f, meleeAge / .065f);
				float turn = Mathf.SmoothStep(0f, 1f, (meleeAge - .054f) / .086f);
				float settle = 1f - Mathf.SmoothStep(0f, 1f, (meleeAge - .145f) / .155f);
				swing = Mathf.Lerp(-1f, 1f, turn) * wind * settle;
				thrust = turn * settle;
				meleeAge += dt;
				if (meleeAge >= MeleePoseDuration) EndMelee();
			}
			Quaternion bodyTurn = Quaternion.identity;
			if (body != null)
			{
				body.localPosition = bodyRest + Vector3.up*EjectLift + new Vector3(gait * stride * 0.027f, bounce - telegraph * 0.1f - reach * 0.065f - seat * 0.045f, (0f - recoil) * 0.062f - reach * 0.085f);
				bodyTurn = Quaternion.Euler(telegraph * -12f - recoilAngle * 7f + Mathf.Clamp(localTravel.z, -6f, 6f) * 1.5f - reach * 5f, (0f - reach) * 11f + seat * 7f, (0f - Mathf.Clamp(localTravel.x, -5f, 5f)) * 2.1f + reach * 6f);
				bodyTurn *= Quaternion.Euler(-9f * thrust, swing * 24f, -swing * 5f);
				body.localPosition += Vector3.forward * (.16f * thrust);
				if (factoryMachine && !hover)
				{
					// Raise the contact plane under the leaning hull.
					bodyTurn = Quaternion.RotateTowards(Quaternion.identity, bodyTurn, bossRig ? 1.55f : 3f);
					Vector3 up = Quaternion.Inverse(bodyTurn) * Vector3.up;
					float lift = (bossRig ? 1.95f : .8f) * (Mathf.Abs(up.x) + Mathf.Abs(up.z));
					Vector3 p = body.localPosition;
					p.y = bodyRest.y + bounce + lift;
					body.localPosition = p;
				}
				if (magnet != null)
				{
					Vector3 lag = localTravel - transform.InverseTransformDirection(velocity);
					body.localPosition += Vector3.ClampMagnitude(lag * .012f, .052f);
				}
				if(beast && beast.Imported){ bodyTurn=Quaternion.identity;body.localPosition=bodyRest; }
                body.localRotation = bodyTurn * bodyRotation;
			}
			Vector3 stepDirection = ((speed > 0.01f) ? (localTravel / speed) : Vector3.forward);
			float step = gait * 31f * stride;
			if (leftLeg != null)
			{
				leftLeg.localRotation = Quaternion.Euler((0f - step) * stepDirection.z - reach * 5f, 0f, step * stepDirection.x - reach * 3f) * leftLegRotation;
			}
			if (rightLeg != null)
			{
				rightLeg.localRotation = Quaternion.Euler(step * stepDirection.z + reach * 6f, 0f, (0f - step) * stepDirection.x + reach * 4f) * rightLegRotation;
			}
			if (leftKnee != null)
			{
				leftKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, 0f - gait) * 28f * stride + reach * 8f, 0f, 0f) * leftKneeRotation;
			}
			if (rightKnee != null)
			{
				rightKnee.localRotation = Quaternion.Euler(Mathf.Max(0f, gait) * 28f * stride + reach * 5f, 0f, 0f) * rightKneeRotation;
			}
			if (leftArm != null)
			{
				leftArm.localRotation = Quaternion.Euler(gait * 16f * stride - telegraph * 15f - reach * 38f - seat * 9f, reach * 18f, reach * -9f) * leftArmRotation;
			}
			if (rightArm != null)
			{
				Quaternion rightSwing = Quaternion.Euler((0f - recoilAngle) * 15f - telegraph * 20f - reach * 13f + seat * 10f, (0f - reach) * 10f, (0f - reach) * 7f)
					* Quaternion.Euler(-31f * thrust, swing * 39f, -15f * thrust);
				rightArm.localRotation = rightSwing * rightArmRotation;
			}
			if (weapon != null && body != null)
			{
				if (magnet != null && rightArm != null)
				{
					weapon.position = rightArm.TransformPoint(weaponInForearm) - base.transform.forward * recoil * 0.045f;
					weapon.rotation = rightArm.rotation * weaponInForearmRotation;
					magnet.position = rightArm.TransformPoint(magnetInForearm);
				}
				else
				{
					weapon.localPosition = body.localPosition + bodyTurn * (weaponRest - bodyRest) - Vector3.forward * recoil * 0.075f;
					weapon.localRotation = bodyTurn * Quaternion.Euler((0f - recoilAngle) * 10f, 0f, 0f);
				}
				if (couplingSeat != null)
				{
					couplingSeat.localPosition = weapon.localPosition + weapon.localRotation * seatFromMount;
					couplingSeat.localRotation = weapon.localRotation;
				}
				if (exposed != null && armor != null)
				{
					bool released = socketAvailable && !armor.gameObject.activeSelf && weapon.childCount != 0;
					if (exposed.gameObject.activeSelf != released)
					{
						exposed.gameObject.SetActive(released);
					}
					exposed.localPosition = weapon.localPosition + weapon.localRotation * lugsFromMount;
					exposed.localRotation = weapon.localRotation;
				}
			}
			if (armor != null && body != null)
			{
				armor.localRotation = bodyTurn;
				armor.localPosition = body.localPosition - bodyTurn * bodyRest;
			}
			if (contact != null)
			{
				Vector3 p = base.transform.position;
				bool lift = Mathf.Abs(p.x) < 2.42f && Mathf.Abs(p.z + 8f) < 2.42f;
				bool dock = Mathf.Abs(p.x) < 3.5f && Mathf.Abs(p.z - 76f) < 2.5f;
				contact.position = new Vector3(p.x, (lift || dock) ? 0.106f : 0.038f, p.z);
				contact.rotation = Quaternion.Euler(0f, base.transform.eulerAngles.y, 0f);
			}
			recoil = Mathf.MoveTowards(recoil, 0f, dt * 6.8f);
			if (damageTime > 0f)
			{
				damageTime -= dt;
				float blend = Mathf.Clamp01(damageTime / 0.115f) * 0.66f;
				for (int i = 0; i < renderers.Length; i++)
				{
					if (!(renderers[i] == null))
					{
						flashBlock.Clear();
						if (factoryMachine)
						{
							if (panelPaint[i] == null) continue;
							for (int k = 0; k < panelPaint[i].Length; k++)
							{
								if(beast && beast.Imported)flashBlock.SetFloat("_Flash",blend);
                                flashBlock.SetColor("_BaseColor", Color.Lerp(panelPaint[i][k], new Color(1f, .89f, .68f), blend));
								renderers[i].SetPropertyBlock(flashBlock, k);
							}
							continue;
						}
						flashBlock.SetColor("_BaseColor", Color.Lerp(baseColors[i], new Color(1f, 0.89f, 0.68f), blend));
						flashBlock.SetColor("_Color", Color.Lerp(baseColors[i], new Color(1f, 0.89f, 0.68f), blend));
						renderers[i].SetPropertyBlock(flashBlock);
					}
				}
				flashing = true;
			}
			else
			{
				if (!flashing)
				{
					return;
				}
				for (int j = 0; j < renderers.Length; j++)
				{
					if (renderers[j] != null)
					{
						if (factoryMachine)
						{
							if (panelPaint[j] != null)
								for (int k = 0; k < panelPaint[j].Length; k++)
									renderers[j].SetPropertyBlock(null, k);
							continue;
						}
						renderers[j].SetPropertyBlock(null);
					}
				}
				flashing = false;
			}
		}

		private void UpdateTreadHubs(float dt)
		{
			if (treadHubs == null || dt <= 0f) return;
			float yaw = transform.eulerAngles.y;
			float pivot = Mathf.DeltaAngle(previousYaw, yaw) * Mathf.Deg2Rad * .434f;
			previousYaw = yaw;
			float advance = localTravel.z * dt;
			const float degreesPerMeter = Mathf.Rad2Deg / .169f;
			leftHubAngle = Mathf.Repeat(leftHubAngle + (advance + pivot) * degreesPerMeter, 360);
			rightHubAngle = Mathf.Repeat(rightHubAngle + (advance - pivot) * degreesPerMeter, 360);
			foreach (Transform hub in treadHubs)
				hub.localRotation = Quaternion.Euler(hub.localPosition.x < 0 ? leftHubAngle : rightHubAngle, 0, 0);
		}
	}
}
