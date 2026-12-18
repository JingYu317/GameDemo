using System;
using System.IO;
using UnityEngine;

namespace NightShift
{
	[Serializable]
	public sealed class DemoSettings
	{
		private const string MobileSettings = "lastShift.settings";
		private const int ProfileFormat = 1;
		public int SaveFormat;
		[NonSerialized] private bool loadedBackup;
		[NonSerialized] internal bool SaveFailed;
		public int MobileSaveRevision;

#if !UNITY_EDITOR && (UNITY_WEBGL || UNITY_MINIGAME || UNITY_WEIXINMINIGAME)
		[System.Runtime.InteropServices.DllImport("__Internal")]
		private static extern string NightShiftReadSlot(string key);
		[System.Runtime.InteropServices.DllImport("__Internal")]
		private static extern int NightShiftWriteSlot(string key, string json);
#endif
		public float Master = 0.7f;

		public float Music = 0.52f;

		public float Sfx = 0.8f;

		public float Shake = 0.5f;

		public bool Fullscreen;

		public bool ShowDamage;

		public int Width = 1600;

		public int Height = 900;

		public ShiftBindings Bindings = new ShiftBindings();

		public RecoveryRecords Recovery = new RecoveryRecords();
		public int YardBaseBest, YardBankBest, YardBurstBest;
		public int YardBankClears, YardBurstClears;
		public int BreakerCollected, BreakerIntact, BreakerPairs;
		[NonSerialized] internal bool PracticeOnly;
		public ShiftTicket Ticket;
		public ModuleKind ReadyWeapon;
		public SupportKind ReadySupport;
		public int WeaponRevision, SupportRevision, SkillTuning;
		public bool SeenPulseHit, SkipPulseGuide;
		public int[] SkillChoices;
		public WorkshopProgress Workshop = new WorkshopProgress();
		public int DefenseBestWave, DefenseBestScore;
		public float ServiceShiftBest, HotShiftBest;
		public int ChapterReached, MachineMarks;
        public bool CampaignCleared;
        public float CampaignBest;
        public float[] ExpansionBest = new float[20];
        public int ExpansionMarks;
        public float[] ExpansionChallengeBest = new float[20];
        public int ExpansionChallengeMarks;
		public float ServiceLongBest, HotLongBest;
		public float ServiceReflowTotalBest, HotReflowTotalBest;
		public float ReflowBest, ReflowPressureBest;
		public int ReflowToolsBest;
		public float BreakoutRailBest;
		public float BreakoutIsolationBest;

		public static string DataFolder
		{
			get
			{
				string folder = Environment.GetEnvironmentVariable("NIGHTSHIFT_USER_DATA_DIR");
				if (!string.IsNullOrEmpty(folder))
				{
					return Path.GetFullPath(folder);
				}
				return Path.GetFullPath(Path.Combine(Application.dataPath, "../UserData"));
			}
		}

		public static DemoSettings Load()
		{
			try
			{
				if (ShiftTouch.Platform)
				{
					DemoSettings host = null;
#if !UNITY_EDITOR && (UNITY_WEBGL || UNITY_MINIGAME || UNITY_WEIXINMINIGAME)
					host = DecodeMobile(NightShiftReadSlot(MobileSettings));
#endif
					DemoSettings preferences = null;
					try { preferences = DecodeMobile(PlayerPrefs.GetString(MobileSettings)); }
					catch (Exception ex) { Debug.LogWarning("PlayerPrefs read failed: " + ex.Message); }
					if (host != null && (preferences == null || host.MobileSaveRevision >= preferences.MobileSaveRevision))
						return host;
					return preferences ?? new DemoSettings();
				}
				string path = Path.Combine(DataFolder, "settings.json");
				DemoSettings result = ReadProfile(path);
				if (result != null) return result;
				result = ReadProfile(path + ".bak");
				if (result != null)
				{
					result.loadedBackup = true;
					Debug.LogWarning("Recovered the previous complete NightShift save.");
					return result;
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("Settings could not be loaded: " + ex.Message);
			}
			return new DemoSettings();
		}

		private static DemoSettings ReadProfile(string path)
		{
			if (!File.Exists(path)) return null;
			try { return DecodeMobile(File.ReadAllText(path)); }
			catch (Exception ex) { Debug.LogWarning("Cannot read settings: " + ex.Message); return null; }
		}

		private static DemoSettings DecodeMobile(string saved)
		{
			if (string.IsNullOrWhiteSpace(saved)) return null;
			try
			{
				var result = new DemoSettings();
				JsonUtility.FromJsonOverwrite(saved, result);
				// Unity instantiates inline objects even when older JSON omits the field.
				bool preWorkshop = saved.IndexOf("\"Workshop\"", StringComparison.Ordinal) < 0;
				result.Clamp();
				if (result.SaveFormat < ProfileFormat)
				{
					// Older versions exposed arbitrary practice stages as ChapterReached.
					// Never grant missing clears from that number on a workshop-era profile.
					int completed = result.CampaignCleared ? ShiftRoute.Stops.Length :
						result.Ticket != null ? ShiftRoute.Number(result.Ticket.Leg) - 1 :
						preWorkshop ? result.ChapterReached - 1 : 0;
					result.Workshop.ImportClears(completed);
				}
				return result;
			}
			catch (ArgumentException) { return null; }
		}

		internal int SkillChoice(int slot)
		{
			return SkillChoices != null && SkillChoices.Length == 3
				? Mathf.Clamp(SkillChoices[slot], 0, 2)
				: (SkillTuning >> slot) & 1;
		}

		internal void ChooseSkill(int slot, int variation)
		{
			if (SkillChoices == null || SkillChoices.Length != 3)
				SkillChoices = new[] { SkillChoice(0), SkillChoice(1), SkillChoice(2) };
			SkillChoices[slot] = variation;
		}

		private void Clamp()
		{
			SkillTuning &= 7;
			if (!Enum.IsDefined(typeof(ModuleKind), ReadyWeapon)) ReadyWeapon = ModuleKind.Rivet;
			if (!Enum.IsDefined(typeof(SupportKind), ReadySupport)) ReadySupport = SupportKind.None;
			DefenseBestWave = Mathf.Clamp(DefenseBestWave, 0, DefenseRun.WaveCount);
			DefenseBestScore = Mathf.Max(0, DefenseBestScore);
			BreakerCollected &= 7;
			BreakerIntact &= BreakerCollected;
			BreakerPairs = Mathf.Max(0, BreakerPairs);
			if (Bindings == null)
			{
				Bindings = new ShiftBindings();
			}
			Bindings.Validate();
			if (Ticket != null && !Ticket.Valid) Ticket = null;
            int length = FactoryPlan.Plans.Length;
            ValidateTimes(ref ExpansionBest, length);
            ValidateTimes(ref ExpansionChallengeBest, length);
            ExpansionMarks &= (1 << length) - 1;
            ExpansionChallengeMarks &= (1 << length) - 1;
            if (float.IsNaN(CampaignBest) || float.IsInfinity(CampaignBest) || CampaignBest < 0f) CampaignBest = 0f;
            if (SaveFormat == 0 && !CampaignCleared && Ticket == null && ChapterReached == 10 && (ServiceReflowTotalBest > 0 || HotReflowTotalBest > 0))
            {
                bool hot = ServiceReflowTotalBest <= 0;
                Ticket = new ShiftTicket { Leg = ShiftLeg.Distribution, Seed = 7317, Weapon = ModuleKind.Rivet,
                    Risk = hot, Seconds = hot ? HotReflowTotalBest : ServiceReflowTotalBest };
                ChapterReached = 11;
            }
			if (Workshop == null) Workshop = new WorkshopProgress();
			Workshop.Validate();
			if (SkillChoices != null && SkillChoices.Length == 3)
				for (int slot = 0; slot < 3; slot++) SkillChoices[slot] = SkillChoice(slot);
			if (Recovery == null) Recovery = new RecoveryRecords();
			Recovery.Validate();
			if (float.IsNaN(BreakoutRailBest) || float.IsInfinity(BreakoutRailBest) || BreakoutRailBest < 0) BreakoutRailBest = 0;
			if (float.IsNaN(BreakoutIsolationBest) || float.IsInfinity(BreakoutIsolationBest) || BreakoutIsolationBest < 0) BreakoutIsolationBest = 0;
			Master = SafeVolume(Master);
			Music = SafeVolume(Music);
			Sfx = SafeVolume(Sfx);
			Shake = SafeVolume(Shake);
			Width = Mathf.Clamp(Width, 1280, 3840);
			Height = Mathf.Clamp(Height, 720, 2160);
		}

        private static void ValidateTimes(ref float[] times, int length)
        {
            if (times == null || times.Length != length) Array.Resize(ref times, length);
            for (int i = 0; i < times.Length; i++)
                if (float.IsNaN(times[i]) || float.IsInfinity(times[i]) || times[i] < 0f) times[i] = 0f;
        }

		private static float SafeVolume(float value)
		{
			if (!float.IsNaN(value) && !float.IsInfinity(value))
			{
				return Mathf.Clamp01(value);
			}
			return 0.5f;
		}

		public void Save() => TrySave();

		internal bool TrySave()
		{
			if (PracticeOnly) return false;
			int previousRevision = MobileSaveRevision;
			int previousFormat = SaveFormat;
			SaveFailed = false;
			try
			{
				SaveFormat = ProfileFormat;
				Clamp();
				if (ShiftTouch.Platform)
				{
					if (MobileSaveRevision < int.MaxValue) MobileSaveRevision++;
					string json = JsonUtility.ToJson(this);
#if !UNITY_EDITOR && (UNITY_WEBGL || UNITY_MINIGAME || UNITY_WEIXINMINIGAME)
					if (NightShiftWriteSlot(MobileSettings, json) != 0) return true;
#endif
					PlayerPrefs.SetString(MobileSettings, json);
					PlayerPrefs.Save();
					return true;
				}
				Directory.CreateDirectory(DataFolder);
				string path = Path.Combine(DataFolder, "settings.json");
				string temporary = path + ".tmp";
				File.WriteAllText(temporary, JsonUtility.ToJson(this, prettyPrint: true));
				if (ReadProfile(temporary)?.SaveFormat != ProfileFormat)
					throw new InvalidDataException("Checkpoint verification failed.");
				if (File.Exists(path))
				{
					if (previousFormat < ProfileFormat && !loadedBackup && !File.Exists(path + ".legacy"))
						File.Copy(path, path + ".legacy");
					// Do not overwrite a known-good backup with the corrupt primary.
					File.Replace(temporary, path, loadedBackup ? null : path + ".bak");
				}
				else
				{
					File.Move(temporary, path);
				}
				loadedBackup = false;
				return true;
			}
			catch (Exception ex)
			{
				MobileSaveRevision = previousRevision;
				SaveFormat = previousFormat;
				SaveFailed = true;
				Debug.LogWarning("Settings could not be saved: " + ex.Message);
				return false;
			}
		}
	}
}
