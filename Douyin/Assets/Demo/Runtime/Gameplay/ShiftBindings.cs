using System;
using UnityEngine.InputSystem;

namespace NightShift
{
	[Serializable]
	public sealed class ShiftBindings
	{
		private static readonly Key[] Defaults =
		{
			Key.W,
			Key.S,
			Key.A,
			Key.D,
			Key.Space,
			Key.Q,
			Key.E,
			Key.R,
			Key.F,
			Key.G,
			Key.X,
			Key.V,
			Key.T
		};

		internal static readonly string[] Names =
		{
			"向上移动", "向下移动", "向左移动", "向右移动", "冲刺", "拆卸武器", "交互", "手动散热（按住）", "震甲锤", "放锚 / 收索",
			"落锤（按住瞄准）", "步行近战", "召唤叉车"
		};

		private static readonly string[] Tokens =
		{
			"{Up}", "{Down}", "{Left}", "{Right}", "{Dash}", "{Salvage}", "{Interact}", "{Vent}", "{Pulse}", "{Reel}",
			"{Crane}", "{Melee}", "{Summon}"
		};

		public Key[] Keys = (Key[])Defaults.Clone();

		internal static int Count => Defaults.Length;

		public Key this[ShiftControl control] => Keys[(int)control];

		public void Reset()
		{
			Keys = (Key[])Defaults.Clone();
		}

		internal static bool Allowed(Key key)
		{
			if ((key < Key.A || key > Key.Z) && key != Key.Space && key != Key.LeftShift && key != Key.RightShift && key != Key.LeftCtrl)
			{
				return key == Key.RightCtrl;
			}
			return true;
		}

		internal void Validate()
		{
			// Keep both legacy layouts, even if the new default was rebound earlier.
			while (Keys != null && Keys.Length >= Count - 2 && Keys.Length < Count)
			{
				int last = Keys.Length;
				Key extra = Defaults[last];
				if (Array.IndexOf(Keys, extra) >= 0)
				{
					for (Key candidate = Key.A; candidate <= Key.Z; candidate++)
					{
						if (Array.IndexOf(Keys, candidate) >= 0) continue;
						extra = candidate;
						break;
					}
				}
				Array.Resize(ref Keys, last + 1);
				Keys[last] = extra;
			}
			if (Keys == null || Keys.Length != Count)
			{
				Reset();
				return;
			}
			for (int i = 0; i < Count; i++)
			{
				if (!Allowed(Keys[i]) || Array.IndexOf(Keys, Keys[i]) != i)
				{
					Reset();
					break;
				}
			}
		}

		internal string Problem(int action, Key key)
		{
			if (action < 0 || action >= Count || !Allowed(key))
			{
				return "可用字母、空格、Shift 或 Ctrl";
			}
			int other = Array.IndexOf(Keys, key);
			if (other < 0 || other == action)
			{
				return "";
			}
			return Label(key) + " 已用于「" + Names[other] + "」";
		}

		internal bool TrySet(int action, Key key)
		{
			if (Problem(action, key).Length > 0)
			{
				return false;
			}
			Keys[action] = key;
			return true;
		}

		public static string Label(Key key)
		{
			return key switch
			{
				Key.Space => "空格", 
				Key.LeftShift => "左Shift", 
				Key.RightShift => "右Shift", 
				Key.LeftCtrl => "左Ctrl", 
				Key.RightCtrl => "右Ctrl", 
				_ => key.ToString(), 
			};
		}

		internal string Format(string text)
		{
			if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
			{
				return text;
			}
			for (int i = 0; i < Tokens.Length; i++)
			{
				if (text.Contains(Tokens[i]))
				{
					text = text.Replace(Tokens[i], Label(Keys[i]));
				}
			}
			return text;
		}
	}
}
