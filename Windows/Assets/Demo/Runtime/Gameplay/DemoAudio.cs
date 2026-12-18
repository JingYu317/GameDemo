using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	public sealed partial class DemoAudio : MonoBehaviour
	{
		private readonly Dictionary<string, AudioClip> bank = new Dictionary<string, AudioClip>(StringComparer.Ordinal);

		private readonly AudioSource[] beds = new AudioSource[2];
		private readonly AudioSource[] contacts = new AudioSource[5];
		private readonly float[] contactLevels = new float[5];

		private AudioSource effects;
        internal float ArrivalGain => effects ? effects.volume*.62f : 0;
		private AudioSource warnings;
		private AudioSource debris;
		private float duck = 1f, backgroundGain = 1f, requestedGain = 1f;
		private float bossRestUntil = -1f;
		private int strikeIndex, voiceSequence;
		private readonly Dictionary<string, float> nextAttack = new Dictionary<string, float>();
		private float warningUntil;
		private float bodyUntil;
		private readonly float[] trim = new float[2] { 1f, 1f };
		internal string Mood => mood;
		private AudioSource atmosphere;

		private int activeBed;

		private string mood;

		private float musicGain;

		private float blend = 1f;

		private float lastLightHit = -1f;

		private const string AudioRoot = "NightShift/Audio/";
		private static readonly string[] FirstFight = {
			"music_combat", "dispatch_launch", "yard_step_a", "yard_step_b", "rivet", "hit_rivet",
			"armor_pulse", "dash", "ram_windup", "crane_lock", "ram_contact", "ram_aftershock",
			"yard_grit", "yard_rattle", "yard_clank", "yard_heavy", "yard_break", "boss_warn"
		};
		private int warming;
		private ResourceRequest pending;
		private string pendingId;

		private static string ClipPath(string id)
		{
			if (id.StartsWith("breakout_", StringComparison.Ordinal)) return AudioRoot + "Breakout/" + id;
			if (id.StartsWith("dispatch_", StringComparison.Ordinal)) return AudioRoot + "Dispatch/" + id;
			switch (id)
			{
				case "bell_drop": case "echo_return": case "heron_cut": case "prism_latch": case "skate_flange":
				case "yard_coil": case "yard_conjugate": case "yard_feed": case "yard_furnace":
				case "yard_unseal": case "yard_wedge": return AudioRoot + "Dispatch/" + id;
			}
			if (id.StartsWith("yard_", StringComparison.Ordinal)) return AudioRoot + "YardFoley/" + id;
			return AudioRoot + id;
		}

		private bool TryClip(string id, out AudioClip clip)
		{
			if (id == "ram_impact") id = "ram_contact";
			if (!bank.TryGetValue(id, out clip))
				bank[id] = clip = Resources.Load<AudioClip>(ClipPath(id));
			return clip != null;
		}

		// Keep one async request in flight. Menu frames prefetch only the common combat bank.
		private void WarmNext()
		{
			if (pending != null)
			{
				if (!pending.isDone) return;
				if (pending.asset is AudioClip ready) bank[pendingId] = ready;
				pending = null;
			}
			string id = null;
			if (warming < FirstFight.Length) id = FirstFight[warming++];
			else if (warming == FirstFight.Length && (mood == "combat" || mood == "boss"))
			{
				++warming;
				id = "music_boss";
			}
			else if (warming == FirstFight.Length + 1 && mood == "boss")
			{
				++warming;
				id = "music_extraction";
			}
			else if (nextCueClip < cueClips.Length && (mood == "combat" || mood == "boss"))
				id = cueClips[nextCueClip++];
			if (id == null || bank.ContainsKey(id)) return;
			pendingId = id;
			pending = Resources.LoadAsync<AudioClip>(ClipPath(id));
		}

		private void Awake()
		{
			effects = Source(loop: false);
			warnings = Source(loop: false);
			warnings.priority = 16;
			debris = Source(loop: false);
			debris.priority = 154;
			CreateBossVoices();
			beds[0] = Source(loop: true);
			beds[1] = Source(loop: true);
			for (int i = 0; i < contacts.Length; i++)
			{
				var emitter = new GameObject("ContactAudio." + i);
				emitter.transform.SetParent(transform, false);
				AudioSource voice = emitter.AddComponent<AudioSource>();
				voice.playOnAwake = false;
				voice.spatialBlend = .48f;
				voice.minDistance = 12f;
				voice.maxDistance = 43f;
				voice.dopplerLevel = 0f;
				contacts[i] = voice;
			}
			SetMusicState("workshop");
		}

		private AudioSource Source(bool loop)
		{
			AudioSource audioSource = base.gameObject.AddComponent<AudioSource>();
			audioSource.playOnAwake = false;
			audioSource.loop = loop;
			audioSource.spatialBlend = 0f;
			return audioSource;
		}

		public void SetLevels(DemoSettings settings)
		{
			effects.volume = settings.Master * settings.Sfx * 0.68f;
			warnings.volume = effects.volume;
			RefreshBossVolume();
			debris.volume = effects.volume * .44f;
			for (int i = 0; i < contacts.Length; i++)
				contacts[i].volume = contactLevels[i] * effects.volume;
			if (atmosphere != null) atmosphere.volume = effects.volume * .32f;
			musicGain = settings.Master * settings.Music * 0.46f;
			Mix();
		}

		public void SetMusicState(string state)
		{
			string next = state == "result" || state == "defeat" ? "workshop" : state;
			if (next == "workshop" || next == "extraction") ClearBossVoices();
			if (next == "combat" || next == "boss") QueueBossClips(CampaignMachineModel.ActiveStageNumber);
			if (next == mood || !TryClip("music_" + next, out AudioClip clip)) return;

			AudioSource previous = beds[activeBed];
			activeBed = 1 - activeBed;
			AudioSource source = beds[activeBed];
			mood = next;
			// All four masters share a 64-second transport. Reserve headroom for alarm calls.
			trim[activeBed] = next == "boss" ? .79f : next == "combat" ? .88f : next == "extraction" ? .94f : 1f;
			bossRestUntil = next == "boss" ? Time.unscaledTime + .18f : -1f;
			if (source.isPlaying && source.clip == clip)
			{
				blend = 1f - blend;
				Mix();
				return;
			}

			source.Stop();
			source.clip = clip;
			blend = previous.isPlaying ? 0f : 1f;
			source.volume = musicGain * blend;
			if (previous.isPlaying && previous.clip != null)
			{
				float phase = (float)previous.timeSamples / previous.clip.samples;
				source.timeSamples = Mathf.Min(clip.samples - 1, Mathf.FloorToInt(phase * clip.samples));
			}
			source.Play();
			Mix();
		}

		internal void DuckImpact()
		{
			duck = Mathf.Min(duck, .49f);
			bodyUntil = Time.unscaledTime + .115f;
			Mix();
		}

		internal void MenuMix(bool subdued)
		{
			PauseBossVoices(subdued);
			requestedGain = subdued ? .562f : 1f;
			if (subdued) debris.Stop();
		}

		internal void Strike(Vector3 at, bool second, bool hit, bool shattered)
		{
			if (!hit)
			{
				PlayContact("yard_clank", at, .50f, .83f);
				return;
			}
			DuckImpact();
			Play(second ? "ram_aftershock" : "ram_contact", second ? .95f : .84f);
			PlayContact(shattered ? "yard_break" : "yard_heavy", at, .75f, second ? .78f : .90f);
			// A dedicated tail survives a busy contact pool. Never alter the gameplay RNG.
			int variant = ++strikeIndex % 3;
			string id = variant == 0 ? "yard_grit" : variant == 1 ? "yard_rattle" : "yard_clank";
			if (!TryClip(id, out var clip)) return;
			debris.Stop();
			debris.clip = clip;
			debris.pitch = (second ? .84f : .96f) + variant * .06f;
			debris.PlayDelayed(.065f + .017f * variant);
		}

		private void Update()
		{
			TickForge();
            if (pending != null || warming <= FirstFight.Length + 1 || nextCueClip < cueClips.Length) WarmNext();
			if (blend >= 1f && duck >= 1f && requestedGain == backgroundGain && bossRestUntil < 0f) return;
			float dt = Time.unscaledDeltaTime;
			backgroundGain = Mathf.MoveTowards(backgroundGain, requestedGain, dt * (.438f / .18f));
			if (Time.unscaledTime > bodyUntil) duck = Mathf.MoveTowards(duck, 1f, dt * 1.85f);
			if (Time.unscaledTime >= bossRestUntil)
			{
				bossRestUntil = -1f;
				if (blend < 1f)
				{
					blend = Mathf.Min(1f, blend + dt * (mood == "boss" ? 4.6f : 1.75f));
					if (blend >= 1f) beds[1 - activeBed].Stop();
				}
			}
			Mix();
		}

		private void Mix()
		{
			float bedGain = section>0||release02>0?0:musicGain * backgroundGain * duck;
			if (bossRestUntil > Time.unscaledTime)
			{
				float rest = bossRestUntil - Time.unscaledTime;
				bedGain *= Mathf.SmoothStep(.08f, 1f, Mathf.Max(rest - .12f, .06f - rest) / .06f);
			}
			beds[activeBed].volume = bedGain * trim[activeBed] * Mathf.Sqrt(blend);
			beds[1 - activeBed].volume = bedGain * trim[1 - activeBed] * Mathf.Sqrt(1f - blend);
			if (atmosphere != null) atmosphere.volume = effects.volume * .32f * backgroundGain * duck;
		}

		public void Play(string id, float level = 1f)
		{
			if(id=="rivet"){Iron("gun",level);return;}
            if (!TryClip(id, out var clip)) return;
            if (id.StartsWith("hit_", StringComparison.Ordinal))
			{
				if (Time.unscaledTime - lastLightHit < 0.055f)
				{
					return;
				}
				lastLightHit = Time.unscaledTime;
				level *= 0.65f;
			}
			var bus = id == "boss_warn" || id == "warn" || id == "breakout_alarm" ? warnings : effects;
			float now = Time.unscaledTime;
			if (bus == warnings)
			{
				if (now < warningUntil && id == "warn") return;
				warningUntil = now + (id == "warn" ? .24f : .48f);
				duck = Mathf.Min(duck, .60f);
				Mix();
			}
			else if (id is "impact" or "break" or "explode" or "rivet" or "saw" or "arc" or "pickup")
			{
				if (nextAttack.TryGetValue(id, out float after) && now < after) return;
				nextAttack[id] = now + (id == "explode" ? .125f : .053f);
				if (now < warningUntil || now < bodyUntil) level *= .58f;
			}
			bus.PlayOneShot(clip, Mathf.Clamp01(level));
		}

		internal AudioSource Ambient(Transform parent, string id)
		{
			if (!TryClip(id, out AudioClip clip)) return null;
			if (atmosphere != null) atmosphere.Stop();
			var voice = parent.gameObject.AddComponent<AudioSource>();
			voice.playOnAwake = false;
			voice.loop = true;
			voice.spatialBlend = .50f;
			voice.minDistance = 13f;
			voice.maxDistance = 43f;
			voice.dopplerLevel = 0f;
			voice.clip = clip;
			voice.volume = effects.volume * .32f;
			voice.Play();
			return atmosphere = voice;
		}

		internal void PlayContact(string id, Vector3 point, float level, float pitch = 1f)
		{
			if (!TryClip(id, out AudioClip clip)) return;
			int slot = -1;
			float weakest = level - .12f;
			for (int i = 0; i < contacts.Length; i++)
			{
				if (!contacts[i].isPlaying) { slot = i; break; }
				if (contactLevels[i] < weakest) { weakest = contactLevels[i]; slot = i; }
			}
			if (slot < 0) return;
			AudioSource voice = contacts[slot];
			voice.Stop();
			voice.transform.position = point;
			contactLevels[slot] = Mathf.Clamp01(level);
			voice.volume = effects.volume * contactLevels[slot];
			// Deterministic variation for repeated contacts, independent of combat RNG.
			voiceSequence = (voiceSequence + 5) % 13;
			voice.pitch = pitch * (1f + (voiceSequence - 6) * .009f);
			voice.clip = clip;
			voice.Play();
		}
	}
}
