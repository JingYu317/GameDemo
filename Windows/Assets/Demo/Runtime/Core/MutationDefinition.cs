namespace NightShift
{
	public sealed class MutationDefinition
	{
		public readonly string Id;

		public readonly ModuleKind Module;

		public readonly string Name;

		public readonly string Description;

		public readonly string Combination;

		public MutationDefinition(string id, ModuleKind module, string name, string description, string combination)
		{
			Id = id;
			Module = module;
			Name = name;
			Description = description;
			Combination = combination;
		}
	}
}
