using System;

namespace NightShift
{
	public sealed class HeatModel
	{
		private const float CoolingDelay = 0.08f;

		private const float MinimumOverheatLock = 0.14f;

		private float coolingDelayRemaining;

		private float lockRemaining;

		public float Capacity { get; private set; }

		public float CoolingPerSecond { get; private set; }

		public float RestartFraction { get; private set; }

		public float Current { get; private set; }

		public float Normalized => Current / Capacity;

		public bool Overheated { get; private set; }

		public bool CanFire => !Overheated;

		public float LockRemaining => lockRemaining;

		public float DamageMultiplier => 1f + 0.25f * Math.Max(0f, (Normalized - 0.55f) / 0.45f);

		public HeatModel(float maxHeat = 100f, float coolRate = 64f, float restartFraction = 0.80f)
		{
			if (!Valid(maxHeat) || maxHeat <= 0f)
			{
				throw new ArgumentOutOfRangeException("maxHeat");
			}
			if (!Valid(coolRate) || coolRate <= 0f)
			{
				throw new ArgumentOutOfRangeException("coolRate");
			}
			if (!Valid(restartFraction) || restartFraction < 0f || restartFraction >= 1f)
			{
				throw new ArgumentOutOfRangeException("restartFraction");
			}
			Capacity = maxHeat;
			CoolingPerSecond = coolRate;
			RestartFraction = restartFraction;
		}

		public bool Fire(float heat)
		{
			if (!Valid(heat) || heat < 0f || Overheated)
			{
				return false;
			}
			// Zero-heat buffs (e.g. Tactical Frenzy /免过热) must ALWAYS allow firing!
			if (heat == 0f)
			{
				return true;
			}
			Current = Math.Min(Capacity, Current + heat);
			coolingDelayRemaining = CoolingDelay;
			if (Current >= Capacity)
			{
				Overheated = true;
				lockRemaining = MinimumOverheatLock;
			}
			return true;
		}

		public void Tick(float dt)
		{
			if (Valid(dt) && !(dt <= 0f))
			{
				lockRemaining = Math.Max(0f, lockRemaining - dt);
				float coolingTime = Math.Max(0f, dt - coolingDelayRemaining);
				coolingDelayRemaining = Math.Max(0f, coolingDelayRemaining - dt);
				if (coolingTime > 0f)
				{
					Current = Math.Max(0f, Current - CoolingPerSecond * coolingTime);
				}
				CheckRestart();
			}
		}

		public void Recover(float amount)
		{
			if (Valid(amount) && !(amount <= 0f))
			{
				Current = Math.Max(0f, Current - amount);
				CheckRestart();
			}
		}

		public void Reset()
		{
			Current = 0f;
			Overheated = false;
			lockRemaining = 0f;
			coolingDelayRemaining = 0f;
		}

		private void CheckRestart()
		{
			if (Overheated && lockRemaining <= 0f && Current <= Capacity * RestartFraction)
			{
				Overheated = false;
			}
		}

		private static bool Valid(float value)
		{
			if (!float.IsNaN(value))
			{
				return !float.IsInfinity(value);
			}
			return false;
		}
	}
}
