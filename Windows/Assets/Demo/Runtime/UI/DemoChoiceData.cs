using System;
using UnityEngine;

namespace NightShift
{
	[Serializable]
	public sealed class DemoChoiceData
	{
		public string Id;

		public string Title;

		public string Description;

		public string Tag;

		public Color Accent = new Color32(231, 182, 74, byte.MaxValue);

		public DemoChoiceData()
		{
		}

		public DemoChoiceData(string id, string title, string description, string tag, Color accent)
		{
			Id = id;
			Title = title;
			Description = description;
			Tag = tag;
			Accent = accent;
		}
	}
}
