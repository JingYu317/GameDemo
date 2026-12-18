using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
	public static partial class DemoVisualFactory
	{
		private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

		private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

		private static readonly Vector3[] SquareProfile = new Vector3[4]
		{
			new Vector3(-0.5f, 0f, -0.5f),
			new Vector3(0.5f, 0f, -0.5f),
			new Vector3(0.5f, 0f, 0.5f),
			new Vector3(-0.5f, 0f, 0.5f)
		};

		private static readonly Vector3[] OctagonalProfile = new Vector3[8]
		{
			new Vector3(-0.38f, 0f, -0.5f),
			new Vector3(0.38f, 0f, -0.5f),
			new Vector3(0.5f, 0f, -0.38f),
			new Vector3(0.5f, 0f, 0.38f),
			new Vector3(0.38f, 0f, 0.5f),
			new Vector3(-0.38f, 0f, 0.5f),
			new Vector3(-0.5f, 0f, 0.38f),
			new Vector3(-0.5f, 0f, -0.38f)
		};

		public static readonly Color WorkYellow = Hex(15185482);

		public static readonly Color EnergyBlue = Hex(6863036);

		public static readonly Color DangerRed = Hex(14179147);

		public static GameObject CreatePlayer()
		{
			GameObject root = new GameObject("Scrapper_Player");
			GameObject workshopPilot = Resources.Load<GameObject>("NightShift/AAA/Mechs/Workshop_Pilot");
			if (workshopPilot != null)
			{
				CampaignMachineModel.MountArticulatedRig(workshopPilot, root.transform, 1.0f);
				FactorySculpt.EquipPilot(root.transform);
				Node(root.transform, "WeaponMount", new Vector3(.44f, 1.06f, .52f));
				Node(root.transform, "MagnetSocket", new Vector3(.42f, 1.08f, .72f));
				Node(root.transform, "AimPoint", new Vector3(0, 1.02f, 0));
				Contact(root.transform, 1.06f, 1.12f);
				root.AddComponent<DemoModelMotion>().Initialize(hovering: false);
				return root;
			}
			Transform fallbackBody = Node(root.transform, "Body", new Vector3(0f, .89f, 0f));
			MachineModels.Build("OperatorBody", fallbackBody, Vector3.zero);
			Transform helmet = MachineModels.Build("OperatorHelmet", Node(fallbackBody, "Head", new Vector3(0f, .65f, 0f)), Vector3.zero);
			helmet.localScale = new Vector3(.86f, .89f, .89f);
			MachineModels.Build("OperatorSleeve", Node(fallbackBody, "LeftArm", new Vector3(-.35f, .34f, 0f)), Vector3.zero);
			MachineModels.Build("OperatorGrapple", Node(fallbackBody, "RightArm", new Vector3(.37f, .29f, .07f)), Vector3.zero);
			for (int side = -1; side <= 1; side += 2)
			{
				var thigh = Node(root.transform, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(side * .167f, .831f, 0f));
				thigh.localScale = new Vector3(.92f, 1.18f, 1f);
				Transform panel = MachineModels.Build("OperatorThigh", thigh, Vector3.zero);
				panel.localScale = new Vector3(side, 1, 1);
				var knee = Node(thigh, "KneeJoint", new Vector3(0, -.33f, .04f));
				MachineModels.Build("OperatorBoot", knee, Vector3.zero);
			}
			Node(root.transform, "WeaponMount", new Vector3(.47f, 1.07f, .58f));
			Node(root.transform, "MagnetSocket", new Vector3(.42f, 1.08f, .75f));
			Node(root.transform, "AimPoint", new Vector3(0, 1, 0));
			Contact(root.transform, .99f, 1.07f);
			root.AddComponent<DemoModelMotion>().Initialize(hovering: false);
			return root;
		}

		internal static void MachineContactShadow(Transform parent, float width, float length) =>
			Contact(parent, width, length);

		public static GameObject CreateEnemy(string role)
		{
			string id = (string.IsNullOrEmpty(role) ? "Chaser" : role);
			GameObject root = new GameObject("Machine_" + id);
			Transform body = Node(root.transform, "Body", new Vector3(0f, 0.7f, 0f));
			Transform armor = Node(root.transform, "Armor", Vector3.zero);
			Vector3 socket = new Vector3(0f, 1.08f, 0.5f);
			bool hovering = id == "Repair";
			if (CampaignMachineModel.Build(id, root.transform, body)) return root;
			if (FoundryMachinePose.Build(id, body))
			{
				bool engine = id == "YardEngine";
				Contact(root.transform, engine ? 2.65f : 1.85f, engine ? 3.45f : 1.64f);
				if (engine) Node(root.transform, "WeaponMount", new Vector3(0, .84f, 1.62f));
				root.AddComponent<DemoModelMotion>().Initialize(hovering: false);
				return root;
			}
			switch (id)
			{
			case "FoundryWarden":
				BuildReflowWarden(root, body);
				return root;
			case "ShearHeron": case "PrismRay": case "ListeningWheel": case "RailSkate": case "FoundryBell":
				root.AddComponent<NightMachineRig>().Assemble((EnemyRole)System.Enum.Parse(typeof(EnemyRole), id), body);
				Contact(root.transform, id=="FoundryBell" ? 3.2f : id=="RailSkate" ? 1.55f : 2.1f, id=="RailSkate" ? 2.82f : 1.6f);
				return root;
			case "RailCrab":
			case "BellowsMoth":
			case "SlagSnail":
				root.AddComponent<BreakerRig>().Assemble((EnemyRole)System.Enum.Parse(typeof(EnemyRole), id), body);
				Contact(root.transform, id == "BellowsMoth" ? 1.6f : 1.85f, 1.6f);
				return root;
			case "Boss":
			{
				body.localPosition = new Vector3(0f, 0.92f, 0f);
				Part(body, "LowerChassis", "bevel", Vector3.zero, new Vector3(2.5f, 0.6f, 2.5f), "steel");
				Tread(root.transform, new Vector3(-1.24f, 0.43f, 0f), 2.9f, 0.72f);
				Tread(root.transform, new Vector3(1.24f, 0.43f, 0f), 2.9f, 0.72f);
				Part(body, "MainTurret", "coat", new Vector3(0f, 0.68f, 0f), new Vector3(1.9f, 1.05f, 1.72f), "dark");
				Part(armor, "LeftCheek", "bevel", new Vector3(-0.76f, 1.55f, 0.4f), new Vector3(0.46f, 0.88f, 1.38f), "yellow", new Vector3(0f, -8f, 0f));
				Part(armor, "RightCheek", "bevel", new Vector3(0.76f, 1.55f, 0.4f), new Vector3(0.46f, 0.88f, 1.38f), "yellow", new Vector3(0f, 8f, 0f));
				Part(armor, "HeadShield", "bevel", new Vector3(0f, 2.09f, 0f), new Vector3(1.62f, 0.25f, 1.62f), "yellow");
				Part(body, "MainEye", "bevel", new Vector3(0f, 0.72f, 0.86f), new Vector3(0.72f, 0.14f, 0.06f), "warning");
				for (int j = -1; j <= 1; j += 2)
				{
					Transform parent = Node(body, (j < 0) ? "LeftArm" : "RightArm", new Vector3((float)j * 1.25f, 0.85f, -0.3f));
					Part(parent, "CraneUpper", "bevel", new Vector3(0f, 0.12f, 0.57f), new Vector3(0.42f, 0.46f, 1.5f), "yellow", new Vector3(-24f, 0f, 0f));
					Part(parent, "Piston", "cylinder", new Vector3(0f, 0.14f, 0.74f), new Vector3(0.16f, 1.1f, 0.16f), "steel", new Vector3(65f, 0f, 0f));
					Part(parent, "Clamp", "bevel", new Vector3(0f, -0.21f, 1.35f), new Vector3(0.65f, 0.75f, 0.58f), "dark");
					Part(parent, "ClampTip", "bevel", new Vector3(0f, -0.47f, 1.61f), new Vector3(0.52f, 0.19f, 0.33f), "steel");
				}
				Part(body, "Reactor", "cylinder", new Vector3(0f, 1.35f, -0.1f), new Vector3(0.6f, 0.27f, 0.6f), "warning");
				Part(body, "HydraulicReservoir", "cylinder", new Vector3(-0.53f, 0.83f, -1.03f), new Vector3(0.67f, 1.35f, 0.67f), "oxide");
				Part(body, "Counterweight", "bevel", new Vector3(0.48f, 0.53f, -1.03f), new Vector3(1.03f, 0.96f, 0.61f), "ochre");
				for (int k = -1; k <= 1; k++)
				{
					Part(armor, "DeckLouvers", "bevel", new Vector3((float)k * 0.24f, 2.222f, -0.46f), new Vector3(0.11f, 0.055f, 0.47f), "dark");
				}
				socket = new Vector3(0f, 1.63f, 1.08f);
				break;
			}
			case "Repair":
			{
				body.localPosition = new Vector3(0f, 1.18f, 0f);
				Part(body, "Core", "octa", Vector3.zero, new Vector3(0.81f, 0.63f, 0.81f), "steel");
				Part(body, "Lens", "bevel", new Vector3(0f, 0.03f, 0.4f), new Vector3(0.38f, 0.11f, 0.06f), "energy");
				Part(armor, "RepairHalo", "ring", new Vector3(0f, 1.18f, 0f), new Vector3(1.38f, 0.16f, 1.38f), "green");
				Part(body, "ServiceCowl", "dome", new Vector3(0f, 0.17f, -0.025f), new Vector3(0.76f, 0.34f, 0.82f), "ivory");
				Part(body, "Aerial", "cylinder", new Vector3(-0.23f, 0.4f, -0.2f), new Vector3(0.045f, 0.39f, 0.045f), "dark");
				Part(body, "AerialHead", "bevel", new Vector3(-0.23f, 0.61f, -0.2f), new Vector3(0.1f, 0.1f, 0.1f), "energy");
				for (int l = 0; l < 4; l++)
				{
					float a = (float)l * MathF.PI * 0.5f + MathF.PI / 4f;
					Vector3 p = new Vector3(Mathf.Sin(a) * 0.62f, -0.13f, Mathf.Cos(a) * 0.62f);
					Part(body, "Thruster", "cylinder", p, new Vector3(0.28f, 0.24f, 0.28f), "dark");
					Part(body, "ThrusterCore", "cylinder", p + Vector3.down * 0.14f, new Vector3(0.2f, 0.025f, 0.2f), "energy");
				}
				socket = new Vector3(0f, 1.1f, 0.5f);
				break;
			}
			case "Chaser":
			case "Dasher":
			{
				bool fast = id == "Dasher";
				Transform drive = MachineModels.Build("PatrolCrawler", body, Vector3.zero);
				drive.localScale = new Vector3(fast ? .95f : 1f, 1f, fast ? 1.12f : 1f);
				Transform hubs = Node(drive, "TreadHubs", Vector3.zero);
				for (int side = -1; side <= 1; side += 2)
				{
					for (int end = -1; end <= 1; end += 2)
					{
						Transform hub = MachineModels.Build("CrawlerHub", hubs, new Vector3(.434f * side, -.505f, .348f * end));
						hub.localScale = new Vector3(side, 1, 1);
					}
				}
				MachineModels.Build(fast ? "DasherShell" : "CrawlerShell", armor, Vector3.zero);
				socket = new Vector3(0, 1.02f, .25f);
				break;
			}
			default:
			{
				bool shield = id == "Shield";
				bool carrier = id == "Carrier";
				float width = (carrier ? 1f : 0.65f);
				string plateCoat = (carrier ? "ochre" : (shield ? "red" : "yellow"));
				Part(body, "Exoskeleton", "bevel", new Vector3(0f, 0.35f, 0f), new Vector3(width, 0.7f, 0.52f), "dark");
				Part(body, "SpinalPiston", "cylinder", new Vector3(0f, 0.3f, -0.32f), new Vector3(0.18f, 0.72f, 0.18f), "steel");
				Part(body, "NeckPivot", "cylinder", new Vector3(0f, 0.74f, -0.02f), new Vector3(0.28f, 0.26f, 0.28f), "rubber");
				Part(body, "SensorHead", "bevel", new Vector3(0f, 0.89f, -0.005f), new Vector3(0.53f, 0.34f, 0.45f), "brightSteel");
				Part(body, "EyeHood", "prow", new Vector3(0f, 0.93f, 0.18f), new Vector3(0.53f, 0.25f, 0.29f), "dark");
				Part(body, "Eye", "bevel", new Vector3(0f, 0.908f, 0.325f), new Vector3(0.36f, 0.1f, 0.046f), "warning");
				MakeLeg(root.transform, "LeftLeg", (0f - width) * 0.32f, "steel", mechanical: true);
				MakeLeg(root.transform, "RightLeg", width * 0.32f, "steel", mechanical: true);
				Part(armor, "ChestPlate", "bevel", new Vector3(0f, 1.09f, 0.29f), new Vector3(width + 0.1f, 0.57f, 0.16f), plateCoat);
				Part(armor, "ShoulderL", "bevel", new Vector3((0f - width) * 0.67f, 1.23f, 0f), new Vector3(0.31f, 0.32f, 0.5f), plateCoat);
				Part(armor, "ShoulderR", "bevel", new Vector3(width * 0.67f, 1.23f, 0f), new Vector3(0.31f, 0.32f, 0.5f), plateCoat);
				if (shield)
				{
					Part(armor, "RiotShield", "bevel", new Vector3(-0.45f, 0.95f, 0.67f), new Vector3(0.82f, 1.35f, 0.17f), "steel", new Vector3(-6f, -15f, 0f));
					Part(armor, "ShieldStripe", "cube", new Vector3(-0.45f, 0.95f, 0.78f), new Vector3(0.15f, 1.05f, 0.03f), "yellow", new Vector3(-6f, -15f, 0f));
					Part(body, "LeftArm", "bevel", new Vector3(-0.42f, 0.24f, 0.25f), new Vector3(0.21f, 0.28f, 0.55f), "steel");
					socket = new Vector3(0.44f, 1.03f, 0.52f);
				}
				else if (carrier)
				{
					Part(body, "TransportBay", "bevel", new Vector3(0f, 0.54f, -0.51f), new Vector3(1.14f, 1.05f, 0.5f), "steel");
					Part(body, "BayLatchA", "cube", new Vector3(-0.39f, 0.54f, -0.78f), new Vector3(0.11f, 0.87f, 0.04f), "yellow");
					Part(body, "BayLatchB", "cube", new Vector3(0.39f, 0.54f, -0.78f), new Vector3(0.11f, 0.87f, 0.04f), "yellow");
					Part(body, "ModuleIndicator", "bevel", new Vector3(0f, 1.12f, -0.48f), new Vector3(0.35f, 0.08f, 0.26f), "energy");
					socket = new Vector3(0f, 1.35f, 0.53f);
				}
				else
				{
					Part(body, "PressureBottle", "cylinder", new Vector3(-0.35f, 0.49f, -0.33f), new Vector3(0.39f, 0.86f, 0.39f), "oxide");
					Part(body, "BottleShoulder", "dome", new Vector3(-0.35f, 0.92f, -0.33f), new Vector3(0.39f, 0.17f, 0.39f), "oxide");
					Part(body, "BottleValve", "cylinder", new Vector3(-0.35f, 1.04f, -0.33f), new Vector3(0.14f, 0.14f, 0.14f), "brass");
					Part(body, "BottleBand", "cylinder", new Vector3(-0.35f, 0.57f, -0.33f), new Vector3(0.408f, 0.11f, 0.408f), "ivory");
					Rod(body, "FeedHose", new Vector3(-0.35f, 0.94f, -0.39f), new Vector3(0.25f, 0.55f, -0.28f), 0.075f, "rubber");
					Part(body, "RightArm", "bevel", new Vector3(0.45f, 0.3f, 0.25f), new Vector3(0.28f, 0.34f, 0.66f), "steel");
					Part(armor, "WelderMantle", "prow", new Vector3(0.12f, 1.44f, -0.04f), new Vector3(0.98f, 0.28f, 0.72f), "yellow");
					Part(armor, "CautionTab", "cube", new Vector3(0.29f, 1.588f, -0.22f), new Vector3(0.13f, 0.022f, 0.25f), "dark", new Vector3(0f, -20f, 0f));
					socket = new Vector3(0.43f, 1.05f, 0.57f);
				}
				break;
			}
			}
			Node(root.transform, "WeaponMount", socket);
			switch (id)
			{
			case "Gunner":
			case "Carrier":
			case "Shield":
			case "Boss":
			{
				Transform parent2 = Node(root.transform, "CouplingSeat", socket + new Vector3(0f, -0.035f, -0.18f));
				Part(parent2, "IsolationCollar", "cylinder", Vector3.zero, new Vector3(0.45f, 0.21f, 0.45f), "rubber", new Vector3(90f, 0f, 0f));
				Part(parent2, "RetainingRing", "ring", new Vector3(0f, 0f, 0.108f), new Vector3(0.43f, 0.08f, 0.43f), "brass", new Vector3(90f, 0f, 0f));
				Transform open = Node(root.transform, "ExposedConnector", socket + new Vector3(0f, 0.1f, -0.19f));
				for (int side = -1; side <= 1; side += 2)
				{
					Part(open, "ReleasedLug", "bevel", new Vector3((float)side * 0.24f, 0.1f, 0.01f), new Vector3(0.12f, 0.16f, 0.46f), "energy", new Vector3(0f, side * 15, 0f));
				}
				open.gameObject.SetActive(value: false);
				break;
			}
			}
			Node(root.transform, "AimPoint", new Vector3(0f, (id == "Boss") ? 1.5f : 0.9f, 0f));
			Contact(root.transform, (id == "Boss") ? 3.68f : ((id == "Carrier") ? 1.48f : 1.24f), (id == "Boss") ? 3.49f : ((id == "Dasher") ? 1.66f : 1.29f));
			root.AddComponent<DemoModelMotion>().Initialize(hovering);
			return root;
		}

		public static GameObject CreateModule(string module)
		{
			string id = (string.IsNullOrEmpty(module) ? "Rivet" : module);
			GameObject root = new GameObject("Module_" + id);
			Transform t = root.transform;
			GameObject gundamWeapon = Resources.Load<GameObject>("NightShift/AAA/Weapons/Weapon_" + id);
			if (gundamWeapon != null)
			{
				GameObject inst = UnityEngine.Object.Instantiate(gundamWeapon, t);
				inst.name = "Weapon_" + id;
				inst.transform.localPosition = Vector3.zero;
				inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				inst.transform.localScale = Vector3.one * 1.12f;
				foreach (var c in inst.GetComponentsInChildren<Collider>()) UnityEngine.Object.Destroy(c);
				CampaignMachineModel.UpgradeWorkshopMaterials(inst);
				float m = id == "Saw" ? 1.02f : 0.96f;
				if (id == "Saw")
				{
					Transform rotorNode = Node(t, "Rotor", new Vector3(0f, 0.04f, 0.66f));
					Blade(rotorNode);
					root.AddComponent<DemoModuleMotion>().Rotor = rotorNode;
				}
				Node(t, "Muzzle", new Vector3(0f, 0.04f, m));
				return root;
			}
			Part(t, "MountLug", "bevel", new Vector3(0f, -0.13f, -0.07f), new Vector3(0.22f, 0.18f, 0.32f), "steel");
			float muzzle = 0.72f;
			switch (id)
			{
			case "Saw":
			{
				// AI 模型提供机身和旧化质感；锯片仍用代码拼装并保持旋转，
				// 因为生成模型是整块网格，锯片和机身焊在一起拆不出来。
				// 资源缺失时 AiModels.Build 返回 null，回退到下面的纯代码版本。
				Transform ai = AiModels.Build("Saw", t, 1.1f);
				if (ai != null)
				{
					Transform rotorNode = Node(t, "Rotor", new Vector3(0f, 0.04f, 0.66f));
					Blade(rotorNode);
					root.AddComponent<DemoModuleMotion>().Rotor = rotorNode;
					muzzle = 0.98f;
					break;
				}
				Part(t, "SawMotor", "bevel", Vector3.zero, new Vector3(0.41f, 0.29f, 0.57f), "oxide");
				Part(t, "DriveRail", "bevel", new Vector3(0f, 0.01f, 0.4f), new Vector3(0.18f, 0.14f, 0.5f), "steel");
				Transform rotor = Node(t, "Rotor", new Vector3(0f, 0.04f, 0.66f));
				Blade(rotor);
				Part(t, "DriveGuard", "bevel", new Vector3(-0.19f, 0.055f, 0.4f), new Vector3(0.15f, 0.15f, 0.56f), "ochre", new Vector3(0f, -13f, 0f));
				Part(t, "MotorLight", "cube", new Vector3(0f, 0.14f, -0.03f), new Vector3(0.19f, 0.025f, 0.17f), "energy");
				root.AddComponent<DemoModuleMotion>().Rotor = rotor;
				muzzle = 0.98f;
				break;
			}
			case "Arc":
			{
				Part(t, "ArcHousing", "bevel", Vector3.zero, new Vector3(0.43f, 0.31f, 0.59f), "oxide");
				for (int i = 0; i < 4; i++)
				{
					Part(t, "Coil", "ring", new Vector3(0f, 0f, 0.14f + (float)i * 0.105f), new Vector3(0.42f, 0.067f, 0.42f), (i % 2 == 0) ? "energy" : "brass", new Vector3(90f, 0f, 0f));
				}
				Part(t, "ElectrodeL", "bevel", new Vector3(-0.17f, 0f, 0.62f), new Vector3(0.095f, 0.13f, 0.39f), "brightSteel", new Vector3(0f, 10f, 0f));
				Part(t, "ElectrodeR", "bevel", new Vector3(0.17f, 0f, 0.62f), new Vector3(0.095f, 0.13f, 0.39f), "brightSteel", new Vector3(0f, -10f, 0f));
				Part(t, "Capacitor", "dome", new Vector3(0f, 0.18f, -0.12f), new Vector3(0.29f, 0.16f, 0.29f), "energy");
				muzzle = 0.78f;
				break;
			}
			case "Grenade":
				Part(t, "LauncherReceiver", "bevel", Vector3.zero, new Vector3(0.42f, 0.33f, 0.46f), "yellow");
				Part(t, "Drum", "cylinder", new Vector3(0f, -0.17f, 0.05f), new Vector3(0.47f, 0.43f, 0.47f), "steel", new Vector3(0f, 0f, 90f));
				Part(t, "Barrel", "cylinder", new Vector3(0f, 0.04f, 0.42f), new Vector3(0.27f, 0.58f, 0.27f), "steel", new Vector3(90f, 0f, 0f));
				Part(t, "MuzzleRim", "ring", new Vector3(0f, 0.04f, 0.72f), new Vector3(0.31f, 0.1f, 0.31f), "yellow", new Vector3(90f, 0f, 0f));
				Part(t, "Bore", "cylinder", new Vector3(0f, 0.04f, 0.7f), new Vector3(0.2f, 0.012f, 0.2f), "rubber", new Vector3(90f, 0f, 0f));
				muzzle = 0.8f;
				break;
			default:
				MachineModels.Build("FieldRiveter", t, Vector3.zero);
				break;
			}
			Node(t, "Muzzle", new Vector3(0f, (id == "Grenade") ? 0.04f : 0f, muzzle));
			return root;
		}

		public static GameObject CreateSawDisc()
		{
			GameObject gameObject = new GameObject("FreeSawDisc");
			Blade(gameObject.transform);
			return gameObject;
		}

		private static void Blade(Transform rotor)
		{
			Part(rotor, "CuttingTeeth", "saw", Vector3.zero, new Vector3(0.91f, 0.07f, 0.91f), "brightSteel");
			Part(rotor, "BladeWeb", "cylinder", new Vector3(0f, 0.038f, 0f), new Vector3(0.57f, 0.035f, 0.57f), "dark");
			Part(rotor, "BladeHub", "cylinder", new Vector3(0f, 0.07f, 0f), new Vector3(0.25f, 0.09f, 0.25f), "ochre");
			Part(rotor, "BalanceMark", "bevel", new Vector3(0.185f, 0.061f, 0f), new Vector3(0.13f, 0.016f, 0.079f), "ivory", new Vector3(0f, 28f, 0f));
		}

		private static void MakeLeg(Transform parent, string name, float x, string material, bool mechanical)
		{
			Transform parent2 = Node(parent, name, new Vector3(x, 0.7f, 0f));
			Part(parent2, "Thigh", "coat", new Vector3(0f, -0.15f, 0f), new Vector3(0.26f, 0.37f, 0.29f), material);
			Transform parent3 = Node(parent2, "KneeJoint", new Vector3(0f, -0.33f, 0.04f));
			Part(parent3, "Knee", "bevel", new Vector3(0f, -0.01f, 0.07f), new Vector3(0.27f, 0.18f, 0.19f), mechanical ? "oxide" : "steel");
			Part(parent3, "Shin", "bevel", new Vector3(0f, -0.14f, -0.04f), new Vector3(0.19f, 0.29f, 0.22f), material);
			Part(parent3, "Boot", "prow", new Vector3(0f, -0.28f, 0.06f), new Vector3(0.29f, 0.18f, 0.48f), "rubber");
		}

		private static void Tread(Transform parent, Vector3 position, float length, float width)
		{
			Transform tread = Node(parent, "Track", position);
			float height = ((width > 0.5f) ? 0.82f : 0.46f);
			Part(tread, "TrackBelt", "bevel", Vector3.zero, new Vector3(width, height, length), "rubber");
			for (int i = -1; i <= 1; i++)
			{
				Part(tread, "RoadWheel", "cylinder", new Vector3(0f, 0f, (float)i * length * 0.3f), new Vector3(height * 0.72f, width + 0.045f, height * 0.72f), "steel", new Vector3(0f, 0f, 90f));
			}
		}

		private static Transform Node(Transform parent, string name, Vector3 position)
		{
			Transform transform = new GameObject(name).transform;
			transform.SetParent(parent, worldPositionStays: false);
			transform.localPosition = position;
			return transform;
		}

		private static GameObject Part(Transform parent, string name, string mesh, Vector3 position, Vector3 scale, string material)
		{
			return Part(parent, name, mesh, position, scale, material, Vector3.zero);
		}

		private static GameObject Part(Transform parent, string name, string mesh, Vector3 position, Vector3 scale, string material, Vector3 angles)
		{
			Transform transform = Node(parent, name, position);
			transform.localScale = scale;
			transform.localRotation = Quaternion.Euler(angles);
			transform.gameObject.AddComponent<MeshFilter>().sharedMesh = GetMesh(mesh);
			MeshRenderer meshRenderer = transform.gameObject.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = GetMaterial(material);
			meshRenderer.shadowCastingMode = ShadowCastingMode.On;
			meshRenderer.receiveShadows = true;
			return transform.gameObject;
		}

		private static void Rod(Transform parent, string name, Vector3 a, Vector3 b, float diameter, string material)
		{
			Vector3 length = b - a;
			Part(parent, name, "cylinder", (a + b) * 0.5f, new Vector3(diameter, length.magnitude, diameter), material).transform.localRotation = Quaternion.FromToRotation(Vector3.up, length.normalized);
		}

		private static void Strut(Transform parent, string name, Vector3 a, Vector3 b, float width, float depth, string material)
		{
			Vector3 length = b - a;
			Part(parent, name, "cube", (a + b) * 0.5f, new Vector3(width, length.magnitude, depth), material).transform.localRotation = Quaternion.FromToRotation(Vector3.up, length.normalized);
		}

		private static void Obstacle(Transform parent, string name, Vector3 position, Vector3 scale, string material)
		{
			Part(parent, name, "bevel", position, scale, material).AddComponent<BoxCollider>();
		}

		internal static Transform Contact(Transform parent, float width, float depth)
		{
			if (!Materials.TryGetValue("contact", out var shade) || shade == null)
			{
				Shader shader = Resources.Load<Shader>("NightShiftFX");
				if (shader == null)
				{
					return null;
				}
				shade = new Material(shader)
				{
					name = "NS_ContactShade",
					renderQueue = 2980
				};
				shade.SetFloat("_Mode", 5f);
				shade.SetInt("_SrcBlend", 5);
				shade.SetInt("_DstBlend", 10);
				Materials["contact"] = shade;
			}
			Transform transform = Node(parent, "ContactShadow", new Vector3(0f, 0.042f, 0f));
			transform.localScale = new Vector3(width, 1f, depth);
			transform.gameObject.AddComponent<MeshFilter>().sharedMesh = GetMesh("surface");
			MeshRenderer meshRenderer = transform.gameObject.AddComponent<MeshRenderer>();
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
			meshRenderer.sharedMaterial = shade;
			return transform;
		}

		private static Material GetMaterial(string id)
		{
			if (Materials.TryGetValue(id, out var found) && found != null)
			{
				return found;
			}
			Shader shader = Shader.Find("Universal Render Pipeline/Lit");
			if (shader == null)
			{
				shader = Shader.Find("Standard");
			}
			if (shader == null)
			{
				shader = Shader.Find("Universal Render Pipeline/Unlit");
			}
			Material mat = new Material(shader)
			{
				name = "NS_" + id,
				enableInstancing = true
			};
			Color color;
			switch (id)
			{
			case "yellow":
				color = WorkYellow;
				break;
			case "energy":
				color = EnergyBlue;
				break;
			case "warning":
				color = DangerRed;
				break;
			case "red":
				color = Hex(10176832);
				break;
			case "ivory":
			case "lamp":
				color = Hex(15657696);
				break;
			case "bulb":
				color = Hex(16769451);
				break;
			case "paint":
				color = Hex(11971985);
				break;
			case "ochre":
				color = Hex(12949328);
				break;
			case "oxide":
				color = Hex(10837058);
				break;
			case "brass":
				color = Hex(11437911);
				break;
			case "steel":
				color = Hex(6583673);
				break;
			case "brightSteel":
				color = Hex(10925233);
				break;
			case "cloth":
				color = Hex(3362397);
				break;
			case "leather":
				color = Hex(6441532);
				break;
			case "visor":
				color = Hex(2379089);
				break;
			case "glass":
				color = Hex(8500920);
				break;
			case "rubber":
				color = Hex(1252127);
				break;
			case "dark":
				color = Hex(2569016);
				break;
			case "green":
				color = Hex(5534314);
				break;
			case "loaderTeal":
				color = Hex(3771280);
				break;
			case "coolantPaint":
				color = Hex(0x467C75);
				break;
			case "marine":
				color = Hex(4022628);
				break;
			case "deck":
				color = new Color(1.46f, 1.32f, 1.37f);
				break;
			case "apron":
				color = new Color(1.36f, 1.29f, 1.36f);
				break;
			case "concrete":
				color = Hex(7830386);
				break;
			case "soot":
				color = Hex(4212550);
				break;
			case "yard":
				color = Hex(4148304);
				break;
			case "workshop":
				color = Hex(4871509);
				break;
			case "dock":
				color = Hex(4148564);
				break;
			case "joint":
				color = Hex(3358531);
				break;
			default:
				color = Hex(4739409);
				break;
			}
			mat.SetColor("_BaseColor", color);
			mat.SetColor("_Color", color);
			bool polished = id == "brightSteel" || id == "brass" || id == "steel";
			float smoothness = ((id == "glass" || id == "visor") ? 0.64f : (polished ? 0.35f : 0.17f));
			mat.SetFloat("_Smoothness", smoothness);
			mat.SetFloat("_Glossiness", smoothness);
			mat.SetFloat("_Metallic", polished ? 0.32f : 0.035f);
			if (id == "deck" || id == "apron")
			{
				bool num = id == "apron";
				Texture2D albedo = Resources.Load<Texture2D>(num ? "ServiceConcrete" : "RecoveryYardDeck");
				string slot = (mat.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex");
				mat.SetTexture(slot, albedo);
				if (num)
				{
					mat.SetTextureScale(slot, new Vector2(20f, 28f));
				}
				mat.SetFloat("_Smoothness", 0.08f);
				mat.SetFloat("_Metallic", 0f);
			}
			switch (id)
			{
			case "energy":
			case "warning":
			case "lamp":
			case "bulb":
				mat.EnableKeyword("_EMISSION");
				mat.SetColor("_EmissionColor", color * ((id == "lamp") ? 1.1f : 1.35f));
				break;
			}
			Materials[id] = mat;
			return mat;
		}

		private static Mesh GetMesh(string id)
		{
			if (Meshes.TryGetValue(id, out var mesh) && mesh != null)
			{
				return mesh;
			}
			int count;
			switch (id)
			{
			case "octa":
				mesh = MakeOctahedron();
				break;
			case "surface":
				mesh = MakeFloorSurface();
				break;
			case "hopper":
				mesh = MakeHopper();
				break;
			case "bevel":
				mesh = MakeLoft(8, true, new Vector4(0.91f, 0.91f, -0.5f, 0f), new Vector4(1f, 1f, -0.36f, 0f), new Vector4(1f, 1f, 0.32f, 0f), new Vector4(0.87f, 0.87f, 0.5f, 0f));
				break;
			case "coat":
				mesh = MakeLoft(8, true, new Vector4(0.75f, 0.86f, -0.5f, -0.025f), new Vector4(0.86f, 0.94f, -0.22f, 0f), new Vector4(1f, 1f, 0.22f, 0f), new Vector4(0.75f, 0.76f, 0.5f, -0.035f));
				break;
			case "dome":
				mesh = MakeLoft(12, false, new Vector4(0.93f, 0.9f, -0.5f, 0f), new Vector4(1f, 1f, -0.3f, 0f), new Vector4(0.85f, 0.85f, 0.15f, -0.01f), new Vector4(0.49f, 0.53f, 0.5f, -0.04f));
				break;
			case "prow":
				mesh = MakeLoft(8, true, new Vector4(0.79f, 0.93f, -0.5f, 0.025f), new Vector4(1f, 1f, -0.2f, 0f), new Vector4(0.83f, 0.66f, 0.5f, -0.14f));
				break;
			case "cylinder":
				mesh = MakePrism(12, square: false, ring: false, teeth: false);
				break;
			case "ring":
				mesh = MakePrism(16, square: false, ring: true, teeth: false);
				break;
			case "saw":
				mesh = MakePrism(28, square: false, ring: false, teeth: true);
				break;
			default:
				count = 8;
				goto IL_0328;
			case "cube":
				{
					count = 4;
					goto IL_0328;
				}
				IL_0328:
				mesh = MakePrism(count, square: true, ring: false, teeth: false);
				break;
			}
			mesh.name = "NS_" + id;
			Meshes[id] = mesh;
			return mesh;
		}

		private static Mesh MakePrism(int count, bool square, bool ring, bool teeth)
		{
			List<Vector3> verts = new List<Vector3>();
			List<int> triangles = new List<int>();
			for (int i = 0; i < count; i++)
			{
				Vector3 a = Profile(i, count, square, teeth);
				Vector3 b = Profile((i + 1) % count, count, square, teeth);
				Vector3 at = a + Vector3.up * 0.5f;
				Vector3 ab = a - Vector3.up * 0.5f;
				Vector3 bt = b + Vector3.up * 0.5f;
				Vector3 bb = b - Vector3.up * 0.5f;
				Quad(verts, triangles, at, bt, bb, ab);
				if (ring)
				{
					Vector3 ai = a * 0.67f;
					Vector3 bi = b * 0.67f;
					Quad(verts, triangles, ai + Vector3.up * 0.5f, ai - Vector3.up * 0.5f, bi - Vector3.up * 0.5f, bi + Vector3.up * 0.5f);
					Quad(verts, triangles, at, ai + Vector3.up * 0.5f, bi + Vector3.up * 0.5f, bt);
					Quad(verts, triangles, ab, bb, bi - Vector3.up * 0.5f, ai - Vector3.up * 0.5f);
				}
				else
				{
					Triangle(verts, triangles, Vector3.up * 0.5f, bt, at);
					Triangle(verts, triangles, Vector3.down * 0.5f, ab, bb);
				}
			}
			return Finish(verts, triangles);
		}

		private static Vector3 Profile(int i, int count, bool square, bool teeth)
		{
			if (square)
			{
				if (count != 4)
				{
					return OctagonalProfile[i];
				}
				return SquareProfile[i];
			}
			float angle = (float)i * MathF.PI * 2f / (float)count;
			float r = ((teeth && i % 2 == 1) ? 0.36f : 0.5f);
			return new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);
		}

		private static Mesh MakeLoft(int sides, bool square, params Vector4[] stations)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			Vector3[,] rings = new Vector3[stations.Length, sides];
			for (int level = 0; level < stations.Length; level++)
			{
				Vector4 s = stations[level];
				for (int i = 0; i < sides; i++)
				{
					Vector3 p = Profile(i, sides, square, teeth: false);
					rings[level, i] = new Vector3(p.x * s.x, s.z, p.z * s.y + s.w);
				}
			}
			int top = stations.Length - 1;
			for (int j = 0; j < sides; j++)
			{
				int j2 = (j + 1) % sides;
				for (int k = 0; k < top; k++)
				{
					Quad(vertices, triangles, rings[k + 1, j], rings[k + 1, j2], rings[k, j2], rings[k, j]);
				}
				Triangle(vertices, triangles, new Vector3(0f, stations[top].z, stations[top].w), rings[top, j2], rings[top, j]);
				Triangle(vertices, triangles, new Vector3(0f, stations[0].z, stations[0].w), rings[0, j], rings[0, j2]);
			}
			return Finish(vertices, triangles);
		}

		private static Mesh MakeFloorSurface()
		{
			Mesh mesh = Finish(new List<Vector3>
			{
				SquareProfile[0],
				SquareProfile[3],
				SquareProfile[2],
				SquareProfile[1]
			}, new List<int> { 0, 1, 2, 0, 2, 3 });
			mesh.uv = new Vector2[4]
			{
				Vector2.zero,
				Vector2.up,
				Vector2.one,
				Vector2.right
			};
			return mesh;
		}

		private static Mesh MakeHopper()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			for (int i = 0; i < 8; i++)
			{
				Vector3 vector = OctagonalProfile[i];
				Vector3 b = OctagonalProfile[(i + 1) % 8];
				Vector3 topA = vector + Vector3.up * 0.5f;
				Vector3 topB = b + Vector3.up * 0.5f;
				Vector3 footA = vector * 0.62f - Vector3.up * 0.5f;
				Vector3 footB = b * 0.62f - Vector3.up * 0.5f;
				Vector3 lipA = vector * 0.925f + Vector3.up * 0.5f;
				Vector3 lipB = b * 0.925f + Vector3.up * 0.5f;
				Vector3 pitA = vector * 0.57f - Vector3.up * 0.36f;
				Vector3 pitB = b * 0.57f - Vector3.up * 0.36f;
				Quad(vertices, triangles, topA, topB, footB, footA);
				Quad(vertices, triangles, topA, lipA, lipB, topB);
				Quad(vertices, triangles, lipA, pitA, pitB, lipB);
				Triangle(vertices, triangles, Vector3.down * 0.36f, pitB, pitA);
				Triangle(vertices, triangles, Vector3.down * 0.5f, footA, footB);
			}
			return Finish(vertices, triangles);
		}

		private static Mesh MakeOctahedron()
		{
			List<Vector3> verts = new List<Vector3>();
			List<int> triangles = new List<int>();
			Vector3[] v = new Vector3[4]
			{
				Vector3.forward * 0.5f,
				Vector3.right * 0.5f,
				Vector3.back * 0.5f,
				Vector3.left * 0.5f
			};
			for (int i = 0; i < 4; i++)
			{
				Triangle(verts, triangles, Vector3.up * 0.5f, v[i], v[(i + 1) % 4]);
				Triangle(verts, triangles, Vector3.down * 0.5f, v[(i + 1) % 4], v[i]);
			}
			return Finish(verts, triangles);
		}

		private static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
		{
			int start = v.Count;
			v.Add(a);
			v.Add(b);
			v.Add(c);
			v.Add(d);
			t.Add(start);
			t.Add(start + 1);
			t.Add(start + 2);
			t.Add(start);
			t.Add(start + 2);
			t.Add(start + 3);
		}

		private static void Triangle(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
		{
			int start = v.Count;
			v.Add(a);
			v.Add(b);
			v.Add(c);
			t.Add(start);
			t.Add(start + 1);
			t.Add(start + 2);
		}

		private static Mesh Finish(List<Vector3> v, List<int> t)
		{
			Mesh mesh = new Mesh();
			mesh.SetVertices(v);
			mesh.SetTriangles(t, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		private static Color Hex(int rgb)
		{
			return new Color((float)((rgb >> 16) & 0xFF) / 255f, (float)((rgb >> 8) & 0xFF) / 255f, (float)(rgb & 0xFF) / 255f, 1f);
		}

		public static Light CreateYardLighting(Transform parent)
		{
			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.ExponentialSquared;
			RenderSettings.fogColor = new Color32(236, 224, 206, 255);
			RenderSettings.fogDensity = .0022f;
			Transform transform = Node(parent, "Yard sunlight", Vector3.zero);
			Light light = transform.gameObject.AddComponent<Light>();
			light.type = LightType.Directional;
			light.shadows = LightShadows.Soft;
			light.shadowBias = 0.043f;
			light.shadowNormalBias = 0.2f;
			RenderSettings.sun = light;

			Transform practical = Node(parent, "SortingBayLight", new Vector3(.2f, 6.5f, -4.6f));
			practical.rotation = Quaternion.Euler(83f, 9f, 0f);
			var bay = practical.gameObject.AddComponent<Light>();
			bay.type = LightType.Spot;
			bay.color = new Color32(255, 206, 154, byte.MaxValue);
			bay.intensity = .85f;
			bay.range = 12f;
			bay.spotAngle = 64f;
			bay.innerSpotAngle = 41f;
			bay.shadows = LightShadows.None;
			return light;
		}

		public static GameObject CreateReturnLiftDeck()
		{
			Transform deck = new GameObject("LiftDeck").transform;
			Part(deck, "RecessFrame", "bevel", new Vector3(0f, 0.042f, 0f), new Vector3(4.9f, 0.076f, 4.9f), "soot");
			for (int panel = -1; panel <= 1; panel++)
			{
				float x = (float)panel * 1.49f;
				Part(deck, "JackPlate", "bevel", new Vector3(x, 0.078f, 0f), new Vector3(1.43f, 0.04f, 4.24f), (panel == 0) ? "marine" : "steel");
				for (int end = -1; end <= 1; end += 2)
				{
					Part(deck, "LiftEye", "bevel", new Vector3(x, 0.101f, (float)end * 1.74f), new Vector3(0.37f, 0.018f, 0.14f), "dark");
					Part(deck, "LiftEyeLip", "bevel", new Vector3(x, 0.111f, (float)end * 1.74f + 0.055f), new Vector3(0.32f, 0.012f, 0.035f), "brightSteel");
				}
			}
			for (int side = -1; side <= 1; side += 2)
			{
				Part(deck, "LiftEdge", "cube", new Vector3((float)side * 2.35f, 0.078f, 0f), new Vector3(0.14f, 0.048f, 4.77f), "steel");
				Part(deck, "ToeGuard", "cube", new Vector3(0f, 0.078f, (float)side * 2.32f), new Vector3(4.63f, 0.048f, 0.2f), "ochre");
				for (int i = -1; i <= 1; i += 2)
				{
					Part(deck, "IndexCorner", "bevel", new Vector3((float)side * 2.34f, 0.106f, (float)i * 1.87f), new Vector3(0.16f, 0.028f, 0.77f), "ochre");
					Part(deck, "LiftLimitLamp", "bevel", new Vector3((float)side * 2.34f, 0.11f, (float)i * 1.08f), new Vector3(0.096f, 0.045f, 0.29f), "energy");
				}
				for (int bracket = -1; bracket <= 1; bracket++)
				{
					Part(deck, "GuardInterval", "cube", new Vector3((float)bracket * 1.13f, 0.107f, (float)side * 2.32f), new Vector3(0.32f, 0.014f, 0.205f), "soot", new Vector3(0f, 12f, 0f));
				}
			}
			return deck.gameObject;
		}

		public static void CreateConveyorBed(Transform belt)
		{
			Part(belt, "BeltBed", "bevel", new Vector3(0f, 0.055f, 0f), new Vector3(3.18f, 0.09f, 11.93f), "dark");
			Part(belt, "LoadedRun", "bevel", new Vector3(0f, 0.091f, 0f), new Vector3(2.77f, 0.065f, 11.38f), "soot");
			for (int cleat = -9; cleat <= 9; cleat++)
			{
				float z = (float)cleat * 0.58f;
				Part(belt, "BeltSplice", "cube", new Vector3(0f, 0.125f, z), new Vector3(2.61f, 0.022f, 0.065f), "dark");
			}
			for (int end = -1; end <= 1; end += 2)
			{
				Part(belt, "ReversingDrum", "cylinder", new Vector3(0f, 0.061f, (float)end * 5.77f), new Vector3(0.25f, 2.78f, 0.25f), "steel", new Vector3(0f, 0f, 90f));
				for (int side = -1; side <= 1; side += 2)
				{
					Part(belt, "BearingBlock", "bevel", new Vector3((float)side * 1.46f, 0.108f, (float)end * 5.76f), new Vector3(0.28f, 0.16f, 0.44f), "ochre");
					Part(belt, "BearingCap", "bevel", new Vector3((float)side * 1.46f, 0.197f, (float)end * 5.76f), new Vector3(0.12f, 0.025f, 0.24f), "brightSteel");
				}
			}
			for (int i = -1; i <= 1; i += 2)
			{
				float x = (float)i * 1.48f;
				Part(belt, "ChannelFrame", "cube", new Vector3(x, 0.095f, 0f), new Vector3(0.18f, 0.11f, 11.35f), "steel");
				for (int j = -1; j <= 1; j++)
				{
					float z2 = (float)j * 3.7f;
					Part(belt, "ServiceCover", "bevel", new Vector3(x, 0.153f, z2), new Vector3(0.25f, 0.058f, 0.94f), "marine");
					Part(belt, "ServiceLatch", "bevel", new Vector3(x, 0.186f, z2 + 0.26f), new Vector3(0.13f, 0.029f, 0.13f), "brightSteel");
				}
			}
		}

		public static GameObject CreateArena()
		{
			GameObject root = new GameObject("RecoveryYard_G1");
			Transform t = root.transform;
			ServiceYard(t);
			Part(t, "BaseSlab", "cube", new Vector3(0f, -0.45f, 34f), new Vector3(40f, 0.9f, 98f), "concrete");
			Part(t, "MarkedWorkFloor", "surface", new Vector3(0f, 0.016f, 34f), new Vector3(40f, 1f, 98f), "deck");
			Node(t, "Zone_0", Vector3.zero);
			Node(t, "Zone_1", new Vector3(0f, 0f, 32f));
			Node(t, "Zone_2", new Vector3(0f, 0f, 65f));
			// Inner ±20m / -15m / +83m boundary walls removed so Yard/Rail stages open seamlessly!
			YardPlanting.Border(t, new Vector3(-18.2f, -.18f, -16.3f), Vector3.right, 15f, 10, 142);
			YardPlanting.Border(t, new Vector3(7.8f, -.18f, -16.3f), Vector3.right, 11f, 8, 281);
			Container(t, new Vector3(-14f, 0f, -5f), new Vector3(6.3f, 2f, 3f), "steel", -6f);
			Separator(t, new Vector3(13f, 0f, 3f));
			Container(t, new Vector3(-14f, 0f, 6f), new Vector3(4f, 1.5f, 2.6f), "oxide", 0f);
			Crates(t, new Vector3(7.5f, 0f, -6f), 3);
			Crates(t, new Vector3(-7f, 0f, 10f), 2);
			Barrier(t, new Vector3(-11f, 0f, 16f), 11f);
			Barrier(t, new Vector3(11f, 0f, 16f), 11f);
			WorkshopBench(t, new Vector3(-12f, 0f, 29f), 0f);
			WorkshopBench(t, new Vector3(12f, 0f, 37f), 180f);
			WorkshopBench(t, new Vector3(-12f, 0f, 40f), 0f);
			Gantry(t, new Vector3(0f, 0f, 43f));
			Container(t, new Vector3(-14f, 0f, 57f), new Vector3(7f, 2.3f, 3.1f), "steel", 0f);
			Container(t, new Vector3(14f, 0f, 61f), new Vector3(7f, 2f, 3.1f), "green", 90f);
			Crates(t, new Vector3(-8.2f, 0f, 69f), 3);
			Crates(t, new Vector3(9.3f, 0f, 76f), 2);
			Terminal(t, "SideEventMarker_0", new Vector3(-12f, 0f, 11f), "energy");
			Terminal(t, "SideEventMarker_1", new Vector3(12f, 0f, 43f), "yellow");
			Terminal(t, "EntryTerminal", new Vector3(-4f, 0f, -9f), "yellow");
			Transform parent = Node(t, "LiftInspectionLight", new Vector3(-4.21f, 0f, -9.17f));
			Rod(parent, "Mast", new Vector3(0f, 0.59f, 0f), new Vector3(0f, 3.42f, 0f), 0.115f, "steel");
			Strut(parent, "LampBracket", new Vector3(0f, 3.39f, 0f), new Vector3(0.66f, 3.49f, 0.13f), 0.14f, 0.13f, "dark");
			WorkFlood(parent, new Vector3(0.68f, 3.46f, 0.13f), new Vector3(4.45f, 0f, 4.28f), 29f, 13.4f, castShadows: true);
			Transform extraction = Node(t, "ExitMarker", new Vector3(0f, 0f, 76f));
			Part(extraction, "ExtractionPlate", "bevel", new Vector3(0f, 0.03f, 0f), new Vector3(7f, 0.06f, 5f), "dark");
			for (int i = -1; i <= 1; i++)
			{
				Part(extraction, "DeckTread", "bevel", new Vector3((float)i * 2.15f, 0.067f, 0f), new Vector3(2.05f, 0.035f, 4.64f), "steel");
			}
			for (int j = -1; j <= 1; j += 2)
			{
				Part(extraction, "GuideRail", "cube", new Vector3((float)j * 3.4f, 0.09f, 0f), new Vector3(0.14f, 0.06f, 4.8f), "energy");
				Part(extraction, "DockBeacon", "cylinder", new Vector3((float)j * 3.2f, 0.54f, 2.5f), new Vector3(0.25f, 1f, 0.25f), "steel");
				Part(extraction, "BeaconLens", "cylinder", new Vector3((float)j * 3.2f, 1.13f, 2.5f), new Vector3(0.27f, 0.21f, 0.27f), "energy");
			}
			for (int k = 0; k < 3; k++)
			{
				Arrow(extraction, new Vector3(0f, 0.1f, -1.45f + (float)k * 1.1f), "energy");
			}
			LiftDrive(t, new Vector3(0f, 0f, 82.45f));
			for (int zone = 0; zone < 3; zone++)
			{
				LampPost(t, new Vector3(-18f, 0f, zone * 32 + 4), 1);
				LampPost(t, new Vector3(18f, 0f, zone * 32 - 5), -1);
			}
			if (Application.isPlaying)
			{
				StaticBatchingUtility.Combine(root);
			}
			return root;
		}

		internal static GameObject CreateMegaHall(Transform parent, int stageNumber = 1, bool preserveCenter = false)
		{
			int sector = stageNumber <= 10 ? 0 : (stageNumber <= 20 ? 1 : 2);
			int variant = Mathf.Abs(stageNumber) % 4;

			GameObject root = new GameObject($"FoundryMegaHall_S{stageNumber:00}");
			Transform t = root.transform;
			if (parent != null) t.SetParent(parent, false);

			// 1. Long concrete pours leave clear space between construction joints.
			int floorTheme = stageNumber switch
			{
				1 or 21 => 0,
				2 or 9 or 14 => 1,
				3 or 10 or 19 or 29 => 2,
				4 or 11 or 13 or 18 or 20 or 25 => 3,
				5 or 16 or 17 or 24 => 4,
				6 or 22 or 23 or 30 => 5,
				7 or 12 or 15 or 26 or 28 => 6,
				_ => 7
			};
			int deckHex = floorTheme switch
			{
				0 => 0x737689, // Sorting: warm architectural sunlit concrete
				1 => 0x657285, // Shear/Press: cool machined steel concrete
				2 => 0x6C606D, // Furnace: warm dark foundry stone
				3 => 0x5B7378, // Power/Battery: clean industrial slate-teal deck
				4 => 0x69777C, // Maintenance/Cooling: crisp workshop concrete
				5 => 0x726E7C, // Dock/Rail: freight apron reinforced concrete
				6 => 0x5E7676, // Acoustic/Steam: pressurized cool concrete
				_ => 0x626D76  // Skybridge/Relay: elevated steel-blue deck
			};
			// MakeFloorSurface is a plane, not a cube. Match the simulation's sole contact height.
            float floorY = -.008f;
			var megaSlab = Part(t, "MegaFactoryDeck", "surface", new Vector3(0f, floorY, 0f), new Vector3(162f, 0.94f, 122f), "apron");
			Material deckMat = PlantFinish($"MegaDeck_S{stageNumber:00}", deckHex, 0.04f, 0.28f);
			BindConcretePatina(deckMat);
			deckMat.SetFloat("_FactoryDeck", 1f);
			deckMat.SetVector("_DeckSpacing", floorTheme switch
			{
				3 => new Vector4(6.3f, 6.3f, 3.15f, 3.15f),
				6 => new Vector4(8.4f, 4.2f, 2.1f, 2.1f),
				5 => new Vector4(4.2f, 8.4f, 2.1f, 2.1f),
				_ => new Vector4(8.4f, 6.3f, 2.1f, 3.15f)
			});
			Surface(megaSlab, deckMat);

			// 2. Perimeter industrial walls + lush sunlit greenery borders on ALL 4 sides (156m x 116m open kiting space!)
			Perimeter(t, "NorthBoundary", new Vector3(0f, 1.05f, 57.6f), new Vector3(156f, 2.1f, 0.8f));
			Perimeter(t, "SouthBoundary", new Vector3(0f, 0.65f, -57.6f), new Vector3(156f, 1.3f, 0.8f));
			Perimeter(t, "WestBoundary", new Vector3(-77.6f, 0.85f, 0f), new Vector3(0.8f, 1.7f, 116f));
			Perimeter(t, "EastBoundary", new Vector3(77.6f, 0.85f, 0f), new Vector3(0.8f, 1.7f, 116f));

			// Abundant bright emerald shrubs & foliage along all perimeter walls
			YardPlanting.Border(t, new Vector3(-70f, -0.15f, -58.8f), Vector3.right, 60f, 22, 142 + stageNumber * 7);
			YardPlanting.Border(t, new Vector3(10f, -0.15f, -58.8f), Vector3.right, 60f, 22, 281 + stageNumber * 11);
			YardPlanting.Border(t, new Vector3(-70f, -0.15f, 58.8f), Vector3.right, 60f, 20, 311 + stageNumber * 5);
			YardPlanting.Border(t, new Vector3(10f, -0.15f, 58.8f), Vector3.right, 60f, 20, 419 + stageNumber * 3);
			YardPlanting.Border(t, new Vector3(-78.8f, -0.15f, -50f), Vector3.forward, 100f, 30, 521 + stageNumber * 9);
			// Warm golden-amber industrial streetlamps lining the full 156m x 116m compound
			for (int i = -3; i <= 3; i++)
			{
				LampPost(t, new Vector3(-74.5f, 0f, i * 16f), 1);
				LampPost(t, new Vector3(74.5f, 0f, i * 16f), -1);
			}
			YardPlanting.Border(t, new Vector3(78.8f, -0.15f, -50f), Vector3.forward, 100f, 30, 613 + stageNumber * 13);

			// 3. Stage-Name-Matched Thematic Hero Machinery & Full-Compound Prop Dressing (ALL 30 STAGES!)
			// Themes: 0=Sorting(01,21), 1=Shear/Press/Hammer(02,09,14), 2=Furnace/Slag(03,10,19,29),
			//         3=Power/Battery/Breaker(04,11,13,18,20,25), 4=Maintenance/Weld(05,16,17,24),
			//         5=Dock/Rail/Cargo(06,22,23,30), 6=Acoustic/Steam/Pump/Cooling(07,12,15,26,28), 7=Bridge/Relay(08,27)
			int theme = stageNumber switch
			{
				1 or 21 => 0,
				2 or 9 or 14 => 1,
				3 or 10 or 19 or 29 => 2,
				4 or 11 or 13 or 18 or 20 or 25 => 3,
				5 or 16 or 17 or 24 => 4,
				6 or 22 or 23 or 30 => 5,
				7 or 12 or 15 or 26 or 28 => 6,
				_ => 7
			};

			FactorySculpt.ServicePorts(t,theme);
			string heroModelA = theme switch
			{
				0 => "SortingGateFrame", 1 => "ForgePressFrame", 2 => "MillForge",
				3 => "MillSwitchgear",   4 => "ServiceBay",      5 => "YardEngine",
				6 => "HeavySteamBoiler", _ => "BridgeTransfer"
			};
			string heroModelB = theme switch
			{
				0 => "MillControlDesk",  1 => "BalingFrame",     2 => "HeavySlagCar",
				3 => "MillCellRack",     4 => "InspectionStand", 5 => "LiftUprights",
				6 => "PressureVessel",   _ => "BridgeDeck"
			};
			string wingModel = theme switch
			{
				0 => "ReinforcedCrate",  1 => "ImpactBaffle",    2 => "MillKiln",
				3 => "MillCompressor",   4 => "MillExchanger",   5 => "HeavySlagCar",
				6 => "MillSteamDrum",    _ => "MillTruss"
			};
			string aaaPropA = theme switch
			{
				3 => "portable_generator", 4 => "portable_welding_cart", 0 or 5 => "steel_frame_shelves_01", _ => "portable_generator"
			};
			string aaaPropB = theme switch
			{
				3 => "utility_box_01", 4 => "steel_frame_shelves_01", 6 => "propane_tank", _ => "portable_welding_cart"
			};

			// 3A. North & South Monumental Stage-Themed Landmarks (Z = +48m & -48m)
			PlaceSolidModel(t, heroModelA, new Vector3(0f, 0f, 50.0f), Quaternion.Euler(0f, 180f, 0f), new Vector3(4.2f, 2.8f, 3.6f));
			PlaceSolidModel(t, heroModelB, new Vector3(-24.0f, 0f, 48.0f), Quaternion.Euler(0f, 165f, 0f), new Vector3(3.4f, 2.5f, 3.2f));
			PlaceSolidModel(t, heroModelB, new Vector3(24.0f, 0f, 48.0f), Quaternion.Euler(0f, -165f, 0f), new Vector3(3.4f, 2.5f, 3.2f));
			PlaceSolidModel(t, wingModel, new Vector3(-48.0f, 0f, 46.0f), Quaternion.Euler(0f, 145f, 0f), new Vector3(3.2f, 2.4f, 3.2f));
			PlaceSolidModel(t, wingModel, new Vector3(48.0f, 0f, 46.0f), Quaternion.Euler(0f, -145f, 0f), new Vector3(3.2f, 2.4f, 3.2f));

			PlaceSolidModel(t, heroModelB, new Vector3(-28.0f, 0f, -48.0f), Quaternion.Euler(0f, 15f, 0f), new Vector3(3.4f, 2.5f, 3.2f));
			PlaceSolidModel(t, heroModelB, new Vector3(28.0f, 0f, -48.0f), Quaternion.Euler(0f, -15f, 0f), new Vector3(3.4f, 2.5f, 3.2f));
			PlaceSolidModel(t, wingModel, new Vector3(-56.0f, 0f, -44.0f), Quaternion.Euler(0f, 35f, 0f), new Vector3(3.2f, 2.4f, 3.2f));
			PlaceSolidModel(t, wingModel, new Vector3(56.0f, 0f, -44.0f), Quaternion.Euler(0f, -35f, 0f), new Vector3(3.2f, 2.4f, 3.2f));

			// 3B. East & West Industrial Wing Bays (X = ±52m .. ±66m) — fills the entire 156m width!
			for (int row = -1; row <= 1; row++)
			{
				float rz = row * 28.0f;
				PlaceSolidModel(t, (row == 0) ? heroModelA : wingModel, new Vector3(-62.0f, 0f, rz), Quaternion.Euler(0f, 90f, 0f), new Vector3(3.6f, 2.5f, 3.4f));
				PlaceSolidModel(t, (row == 0) ? heroModelA : wingModel, new Vector3(62.0f, 0f, rz), Quaternion.Euler(0f, -90f, 0f), new Vector3(3.6f, 2.5f, 3.4f));
			}

			// 4. Sprawling Sunlit Industrial Container Docks, Gantries & Poly Haven AAA Props across the ENTIRE 156m x 116m Yard!
			string cA = sector == 0 ? "green" : (sector == 1 ? "steel" : "oxide");
			string cB = sector == 0 ? "oxide" : (sector == 1 ? "green" : "steel");
			float angleA = (variant % 2 == 0) ? -6f : 8f;
			float angleB = (variant < 2) ? 90f : 78f;

			// Mid-ring Container & Gantry Landmarks (leaves huge 14m+ kiting avenues!)
			Container(t, new Vector3(-42.0f, 0f, 22.0f), new Vector3(7.4f, 2.4f, 3.2f), cA, angleA);
			Container(t, new Vector3(42.0f, 0f, 22.0f), new Vector3(7.4f, 2.4f, 3.2f), cB, -angleA);
			Container(t, new Vector3(-44.0f, 0f, -22.0f), new Vector3(7.0f, 2.3f, 3.2f), cB, angleB);
			Container(t, new Vector3(44.0f, 0f, -22.0f), new Vector3(7.0f, 2.3f, 3.2f), cA, -angleB);
			Gantry(t, new Vector3(-32.0f, 0f, 0f));
			Gantry(t, new Vector3(32.0f, 0f, 0f));
			Gantry(t, new Vector3(0f, 0f, 32.0f));
			Gantry(t, new Vector3(0f, 0f, -32.0f));

			// Stage-Themed Poly Haven AAA Scanned Props distributed across all 4 quadrants
			AaaWorkshopProps.Spawn(t, aaaPropA, new Vector3(-52.0f, 0f, -34.0f), Quaternion.Euler(0f, 35f, 0f), 1.65f, true, 0.45f, 0.35f);
			AaaWorkshopProps.Spawn(t, aaaPropA, new Vector3(52.0f, 0f, -34.0f), Quaternion.Euler(0f, -35f, 0f), 1.65f, true, 0.45f, 0.35f);
			AaaWorkshopProps.Spawn(t, aaaPropB, new Vector3(-54.0f, 0f, 34.0f), Quaternion.Euler(0f, 90f, 0f), 2.2f, true, 0.4f, 0.45f);
			AaaWorkshopProps.Spawn(t, aaaPropB, new Vector3(54.0f, 0f, 34.0f), Quaternion.Euler(0f, -90f, 0f), 2.2f, true, 0.4f, 0.45f);
			AaaWorkshopProps.Spawn(t, "portable_welding_cart", new Vector3(-28.0f, 0f, 32.0f), Quaternion.Euler(0f, 145f, 0f), 1.5f, true, 0.45f, 0.38f);
			AaaWorkshopProps.Spawn(t, "portable_welding_cart", new Vector3(28.0f, 0f, 32.0f), Quaternion.Euler(0f, -145f, 0f), 1.5f, true, 0.45f, 0.38f);
			AaaWorkshopProps.Spawn(t, "steel_frame_shelves_01", new Vector3(-66.0f, 0f, 14.0f), Quaternion.Euler(0f, 90f, 0f), 2.7f, true, 0.4f, 0.45f);
			AaaWorkshopProps.Spawn(t, "steel_frame_shelves_01", new Vector3(66.0f, 0f, -14.0f), Quaternion.Euler(0f, -90f, 0f), 2.7f, true, 0.4f, 0.45f);
			AaaWorkshopProps.Spawn(t, "flood_lights", new Vector3(-48.0f, 0f, 2.0f), Quaternion.Euler(0f, 100f, 0f), 2.9f, false, 0.5f, 0.5f);
			AaaWorkshopProps.Spawn(t, "flood_lights", new Vector3(48.0f, 0f, 2.0f), Quaternion.Euler(0f, -100f, 0f), 2.9f, false, 0.5f, 0.5f);

			// Tactical Road Barriers & Workbenches in Outer & Mid Ring
			AaaWorkshopProps.Spawn(t, "concrete_road_barrier", new Vector3(-22.0f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 1.18f, true, 0.25f, 0.05f);
			AaaWorkshopProps.Spawn(t, "concrete_road_barrier", new Vector3(22.0f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), 1.18f, true, 0.25f, 0.05f);
			AaaWorkshopProps.Spawn(t, "concrete_road_barrier", new Vector3(0f, 0f, -24.0f), Quaternion.Euler(0f, 0f, 0f), 1.18f, true, 0.25f, 0.05f);
			AaaWorkshopProps.Spawn(t, "concrete_road_barrier", new Vector3(0f, 0f, 24.0f), Quaternion.Euler(0f, 0f, 0f), 1.18f, true, 0.25f, 0.05f);

			WorkshopBench(t, new Vector3(-36.0f, 0f, -38.0f), 15f);
			WorkshopBench(t, new Vector3(36.0f, 0f, -38.0f), -15f);
			Separator(t, new Vector3(-56.0f, 0f, -12.0f));
			Separator(t, new Vector3(56.0f, 0f, 12.0f));
			Crates(t, new Vector3(-24.0f, 0f, -36.0f), 3);
			Crates(t, new Vector3(24.0f, 0f, -36.0f), 3);
			Crates(t, new Vector3(-36.0f, 0f, 38.0f), 3);
			Crates(t, new Vector3(36.0f, 0f, 38.0f), 3);

			// 5. Inner Tactical Cover (only when NOT preserving a custom stage's inner machine layout)
			if (!preserveCenter)
			{
				AaaWorkshopProps.Spawn(t, "concrete_road_barrier", new Vector3(-13.5f, 0f, 7.5f), Quaternion.Euler(0f, 90f, 0f), 1.15f, true, 0.25f, 0.05f);
				AaaWorkshopProps.Spawn(t, "concrete_road_barrier", new Vector3(13.5f, 0f, 7.5f), Quaternion.Euler(0f, 90f, 0f), 1.15f, true, 0.25f, 0.05f);
				AaaWorkshopProps.Spawn(t, "concrete_road_barrier", new Vector3(-13.5f, 0f, -9.5f), Quaternion.Euler(0f, 0f, 0f), 1.15f, true, 0.25f, 0.05f);
				AaaWorkshopProps.Spawn(t, "concrete_road_barrier", new Vector3(13.5f, 0f, -9.5f), Quaternion.Euler(0f, 0f, 0f), 1.15f, true, 0.25f, 0.05f);
				Crates(t, new Vector3(-18.5f, 0f, 18.5f), 3);
				Crates(t, new Vector3(18.5f, 0f, 18.5f), 3);
			}

			return root;
		}

		private static Transform PlaceSolidModel(Transform parent, string modelName, Vector3 pos, Quaternion rot, Vector3 colliderSize)
		{
			Transform host = Node(parent, "Prop_" + modelName, pos);
			host.localRotation = rot;
			MachineModels.Build(modelName, host, Vector3.zero);
			var col = host.gameObject.AddComponent<BoxCollider>();
			col.center = new Vector3(0f, colliderSize.y * 0.5f, 0f);
			col.size = colliderSize;
			return host;
		}

		internal static void CreateImpactBaffle(Transform parent, Vector3 position)
		{
			Transform baffle = Node(parent, "RecoveryBaffle", position);
			MachineModels.Build("ImpactBaffle", baffle, Vector3.zero);
			var impactFace = baffle.gameObject.AddComponent<BoxCollider>();
			impactFace.center = Vector3.up * .82f;
			impactFace.size = new Vector3(.56f, 1.64f, 8.15f);
		}

		internal static void CreateRecoveryArena(Transform parent)
		{
			Transform t = Node(parent, "TimedRecoveryBay", Vector3.zero);
			Part(t, "ServiceApron", "surface", new Vector3(0, -.29f, 2), new Vector3(86, 1, 70), "apron");
			for (int i = -7; i <= 7; i++)
			{
				Part(t, "ApronPavementJoint", "cube", new Vector3(-.2f + i * 3.4f, -.282f, -15.6f),
					new Vector3(.038f, .012f, 7.6f), "soot");
				Part(t, "ServiceLaneDivider", "cube", new Vector3(i * 3.9f, -.281f, -16.3f),
					new Vector3(1.16f, .014f, .052f), "ochre");
			}
			Container(t, new Vector3(-20.3f, -.27f, -.3f), new Vector3(2.55f, 2.3f, 5.7f), "marine", 0f);
			Container(t, new Vector3(17.8f, -.26f, 9.5f), new Vector3(4.7f, 2.3f, 2.7f), "oxide", 0f);
			Part(t, "Foundation", "cube", new Vector3(0, -.44f, 1f), new Vector3(38, .88f, 28), "concrete");
			Part(t, "OilStainedDeck", "surface", new Vector3(0, .012f, 1f), new Vector3(38, 1, 28), "deck");
			Perimeter(t, "WestCurb", new Vector3(-14.1f, .54f, .9f), new Vector3(.55f, 1.08f, 23.5f));
			Perimeter(t, "EastCurb", new Vector3(13.7f, .54f, .9f), new Vector3(.55f, 1.08f, 23.5f));
			Perimeter(t, "NorthCurb", new Vector3(-.2f, .54f, 12.45f), new Vector3(28, 1.08f, .55f));
			Perimeter(t, "SouthCurb", new Vector3(-.2f, .54f, -10.9f), new Vector3(28, 1.08f, .55f));
			CreateImpactBaffle(t, new Vector3(3.75f, 0, 2.45f));
			Part(t, "LoadingServiceLane", "cube", new Vector3(-3.7f, .024f, -2.61f), new Vector3(3.46f, .017f, 9.05f), "dark");
			for (int i = 0; i < 8; i++)
			{
				float z = -7.15f + i * 1.24f;
				Part(t, "LaneMark", "cube", new Vector3(-5.55f, .04f, z), new Vector3(.075f, .018f, .65f), "steel");
				Part(t, "LaneMark", "cube", new Vector3(-1.85f, .04f, z), new Vector3(.075f, .018f, .65f), "steel");
			}
			for (int i = 0; i < 3; i++) Arrow(t, new Vector3(-3.7f, .046f, -6.7f + i * .85f), "ochre");
			Container(t, new Vector3(-10.3f, 0f, 8.8f), new Vector3(4.5f, 1.65f, 2.4f), "oxide", 0);
			WorkshopBench(t, new Vector3(-10.9f, 0f, -4.2f), 0);
			Crates(t, new Vector3(10.1f, 0f, 7.0f), 2);
			Gantry(t, new Vector3(5.9f, 0f, 10.3f));
			LampPost(t, new Vector3(-12.9f, 0f, 4.2f), 1);
			WorkFlood(t, new Vector3(-10.8f, 5.2f, -5.3f), new Vector3(-.3f, .8f, 3.2f), 42f, 21f, castShadows: true);
		}

		private static void Perimeter(Transform parent, string name, Vector3 center, Vector3 size)
		{
			Part(parent, name, "cube", center, size, "concrete").AddComponent<BoxCollider>();
			bool alongZ = size.z > size.x;
			int count = (alongZ ? 18 : 8);
			for (int i = 0; i < count; i++)
			{
				float length = (alongZ ? size.z : size.x);
				Vector3 direction = (alongZ ? Vector3.forward : Vector3.right);
				Vector3 p = center + direction * (((float)i + 0.5f) / (float)count - 0.5f) * length;
				Part(parent, "CurbExpansionJoint", "cube", p, new Vector3(alongZ ? 0.615f : 0.058f, size.y + 0.024f, alongZ ? 0.058f : 0.615f), "soot");
				p.y += size.y * 0.5f + 0.025f;
				if (i % 3 == 1)
				{
					Part(parent, "CraneStopReflector", "cube", p, new Vector3(alongZ ? 0.43f : 1.15f, 0.038f, alongZ ? 1.15f : 0.43f), "ochre");
					Part(parent, "ReflectorBreak", "cube", p + Vector3.up * 0.023f, new Vector3(alongZ ? 0.44f : 0.2f, 0.015f, alongZ ? 0.2f : 0.44f), "soot");
				}
			}
		}

		private static void Container(Transform parent, Vector3 position, Vector3 size, string material, float rotation)
		{
			Transform group = Node(parent, "FreightContainer", position);
			group.localRotation = Quaternion.Euler(0f, rotation, 0f);
			Part(group, "Shell", "cube", Vector3.up * size.y * 0.5f, size, material).AddComponent<BoxCollider>();
			for (int side = -1; side <= 1; side += 2)
			{
				float z = (float)side * size.z * 0.5f;
				Part(group, "SideSill", "cube", new Vector3(0f, 0.16f, z), new Vector3(size.x, 0.23f, 0.075f), "dark");
				Part(group, "TopFrame", "cube", new Vector3(0f, size.y, z), new Vector3(size.x + 0.08f, 0.12f, 0.14f), "steel");
				for (int i = -3; i <= 3; i++)
				{
					Part(group, "PressedSideRib", "bevel", new Vector3((float)i * size.x * 0.12f, size.y * 0.52f, z), new Vector3(0.145f, size.y * 0.84f, 0.15f), material);
				}
				for (int end = -1; end <= 1; end += 2)
				{
					float x = (float)end * (size.x * 0.5f - 0.12f);
					Part(group, "CornerPost", "bevel", new Vector3(x, size.y * 0.5f, z), new Vector3(0.16f, size.y, 0.19f), "steel");
					Part(group, "LiftingCasting", "bevel", new Vector3(x, size.y + 0.02f, z), new Vector3(0.31f, 0.17f, 0.27f), "brightSteel");
					Part(group, "CastingSocket", "bevel", new Vector3(x, size.y + 0.111f, z), new Vector3(0.15f, 0.015f, 0.1f), "soot");
				}
			}
			for (int j = -2; j <= 2; j++)
			{
				Part(group, "PressedRoofRib", "bevel", new Vector3((float)j * size.x * 0.17f, size.y + 0.023f, 0f), new Vector3(0.13f, 0.063f, size.z * 0.88f), material);
			}
			float doorX = size.x * 0.5f + 0.018f;
			for (int k = -1; k <= 1; k += 2)
			{
				float z2 = (float)k * size.z * 0.248f;
				Part(group, "EndDoor", "bevel", new Vector3(doorX, size.y * 0.51f, z2), new Vector3(0.065f, size.y * 0.88f, size.z * 0.465f), material);
				Part(group, "DoorLockRod", "cylinder", new Vector3(doorX + 0.067f, size.y * 0.51f, z2), new Vector3(0.082f, size.y * 0.87f, 0.082f), "brightSteel");
				Part(group, "OvercentreLatch", "bevel", new Vector3(doorX + 0.11f, size.y * 0.47f, z2 + 0.13f), new Vector3(0.09f, 0.11f, 0.32f), "dark");
			}
			Part(group, "RepairPlate", "bevel", new Vector3((0f - size.x) * 0.26f, size.y + 0.041f, size.z * 0.18f), new Vector3(size.x * 0.24f, 0.06f, size.z * 0.37f), "steel", new Vector3(0f, 4f, 0f));
			Part(group, "FreightMark", "cube", new Vector3(size.x * 0.25f, size.y + 0.04f, (0f - size.z) * 0.19f), new Vector3(0.29f, 0.025f, size.z * 0.34f), "paint");
		}

		private static void Crates(Transform parent, Vector3 position, int count)
		{
			Transform pile = Node(parent, "PartsCrates", position);
			for (int i = 0; i < count; i++)
			{
				Vector3 p = new Vector3((i == 1) ? 1.1f : (-0.15f), (i == 2) ? 1.1f : 0f, (i == 1) ? 0.3f : 0f);
				Obstacle(pile, "Crate", p + Vector3.up * 0.5f, new Vector3(0.94f, 1f, 0.94f), (i == 1) ? "ochre" : "marine");
				Part(pile, "Skid", "bevel", p + Vector3.up * 0.012f, new Vector3(1f, (i == 2) ? 0.22f : 0.12f, 1f), "dark");
				Part(pile, "Lid", "bevel", p + Vector3.up * 0.89f, new Vector3(1f, 0.18f, 1f), "steel");
				for (int side = -1; side <= 1; side += 2)
				{
					Part(pile, "Webbing", "cube", p + new Vector3((float)side * 0.295f, 0.52f, -0.47f), new Vector3(0.103f, 0.86f, 0.04f), "dark");
					Part(pile, "WebbingTop", "cube", p + new Vector3((float)side * 0.295f, 1.009f, 0f), new Vector3(0.103f, 0.038f, 0.91f), "dark");
					Part(pile, "Latch", "bevel", p + new Vector3((float)side * 0.295f, 0.72f, -0.51f), new Vector3(0.15f, 0.16f, 0.08f), "brightSteel");
				}
				Part(pile, "ShippingLabel", "cube", p + new Vector3(0f, 1.008f, 0.15f), new Vector3(0.21f, 0.025f, 0.28f), "paint", new Vector3(0f, -5f, 0f));
			}
		}

		private static void Barrier(Transform parent, Vector3 position, float width)
		{
			Transform group = Node(parent, "ConcreteDivider", position);
			Obstacle(group, "Divider", new Vector3(0f, 0.43f, 0f), new Vector3(width, 0.86f, 0.7f), "concrete");
			Part(group, "RubRail", "cube", new Vector3(0f, 0.5f, -0.34f), new Vector3(width - 0.42f, 0.22f, 0.09f), "soot");
			for (int i = -1; i <= 1; i++)
			{
				Part(group, "DividerReflector", "cube", new Vector3((float)i * width * 0.32f, 0.52f, -0.397f), new Vector3(0.95f, 0.135f, 0.033f), "ochre");
			}
		}

		private static void WorkshopBench(Transform parent, Vector3 position, float yaw)
		{
			Transform group = Node(parent, "RepairBench", position);
			group.localRotation = Quaternion.Euler(0f, yaw, 0f);
			Obstacle(group, "BenchBody", new Vector3(0f, 0.57f, 0f), new Vector3(4.5f, 1.14f, 1.8f), "steel");
			Part(group, "Worktop", "bevel", new Vector3(0f, 1.21f, 0f), new Vector3(4.8f, 0.16f, 2f), "dark");
			Part(group, "PegBoard", "bevel", new Vector3(0f, 1.92f, 0.83f), new Vector3(4.25f, 1.25f, 0.13f), "steel");
			Part(group, "UnderLight", "cube", new Vector3(0f, 2.61f, 0.6f), new Vector3(3.2f, 0.05f, 0.16f), "lamp");
			for (int i = -1; i <= 1; i++)
			{
				Part(group, "Drawer", "bevel", new Vector3((float)i * 1.35f, 0.65f, -0.93f), new Vector3(1.12f, 0.65f, 0.04f), "dark");
				Part(group, "DrawerHandle", "cube", new Vector3((float)i * 1.35f, 0.84f, -0.98f), new Vector3(0.35f, 0.06f, 0.08f), "steel");
			}
			Part(group, "PartOnBench", "cylinder", new Vector3(0.8f, 1.4f, 0f), new Vector3(0.47f, 0.22f, 0.47f), "yellow");
			Part(group, "BenchVise", "bevel", new Vector3(-1.28f, 1.44f, -0.28f), new Vector3(0.58f, 0.33f, 0.47f), "marine");
			Part(group, "ViseJaws", "cube", new Vector3(-1.28f, 1.66f, -0.28f), new Vector3(0.5f, 0.11f, 0.31f), "brightSteel");
			Rod(group, "ViseScrew", new Vector3(-1.28f, 1.45f, -0.35f), new Vector3(-1.28f, 1.45f, -0.74f), 0.09f, "brightSteel");
			for (int j = -1; j <= 1; j++)
			{
				float x = (float)j * 0.58f;
				Part(group, "ToolOnPeg", "bevel", new Vector3(x, 1.96f, 0.723f), new Vector3(0.094f, 0.64f - 0.1f * (float)j, 0.08f), "brightSteel", new Vector3(0f, 0f, j * 9));
				Part(group, "ToolGrip", "bevel", new Vector3(x + 0.015f * (float)j, 1.78f, 0.71f), new Vector3(0.13f, 0.28f, 0.11f), "ochre", new Vector3(0f, 0f, j * 9));
			}
		}

		private static void Gantry(Transform parent, Vector3 position)
		{
			Transform group = Node(parent, "OverheadRecoveryCrane", position);
			for (int side = -1; side <= 1; side += 2)
			{
				Obstacle(group, "CranePillar", new Vector3((float)side * 8.8f, 2.5f, 0f), new Vector3(0.65f, 5f, 0.75f), "yellow");
				Part(group, "PillarFoot", "bevel", new Vector3((float)side * 8.8f, 0.2f, 0f), new Vector3(1.4f, 0.4f, 1.4f), "steel");
				Part(group, "ColumnGuard", "cube", new Vector3((float)side * 8.8f, 1.06f, 0f), new Vector3(0.7f, 0.61f, 0.79f), "soot");
				Strut(group, "KneeBrace", new Vector3((float)side * 8.75f, 3.37f, 0f), new Vector3((float)side * 7.1f, 4.95f, 0f), 0.23f, 0.28f, "ochre");
			}
			for (int i = -1; i <= 1; i += 2)
			{
				float z = (float)i * 0.39f;
				Part(group, "TrussChord", "cube", new Vector3(0f, 5.05f, z), new Vector3(18.8f, 0.23f, 0.18f), "ochre");
				Part(group, "TrussCap", "cube", new Vector3(0f, 5.88f, z), new Vector3(18.8f, 0.115f, 0.14f), "ochre");
				for (int j = 0; j < 14; j++)
				{
					float x = -9.14f + (float)j * 1.3f;
					Strut(group, "Lattice", new Vector3(x, (j % 2 == 0) ? 5.05f : 5.88f, z), new Vector3(x + 1.3f, (j % 2 == 0) ? 5.88f : 5.05f, z), 0.115f, 0.1f, "ochre");
				}
			}
			Part(group, "HoistCarriage", "bevel", new Vector3(-5f, 4.81f, 0f), new Vector3(1.72f, 0.54f, 1.13f), "marine");
			Part(group, "CableDrum", "cylinder", new Vector3(-5f, 4.47f, 0f), new Vector3(0.58f, 1.04f, 0.58f), "dark", new Vector3(0f, 0f, 90f));
			for (int k = -1; k <= 1; k += 2)
			{
				Rod(group, "WireRope", new Vector3(-5f + (float)k * 0.32f, 4.49f, 0f), new Vector3(-5f + (float)k * 0.17f, 3.16f, 0f), 0.058f, "brightSteel");
			}
			Part(group, "HoistMagnet", "cylinder", new Vector3(-5f, 3.09f, 0f), new Vector3(0.96f, 0.23f, 0.96f), "oxide");
			Part(group, "PoleShoe", "cylinder", new Vector3(-5f, 2.95f, 0f), new Vector3(1.02f, 0.09f, 1.02f), "dark");
			WorkFlood(group, new Vector3(-5.25f, 4.61f, -0.43f), new Vector3(-1.25f, 0f, -3.8f), 36f, 14f, castShadows: false);
		}

		private static void Separator(Transform parent, Vector3 position)
		{
			Transform unit = Node(parent, "MagneticSortingLine", position);
			unit.localRotation = Quaternion.Euler(0f, 90f, 0f);
			Node(unit, "Shell", Vector3.up * 1.15f).gameObject.AddComponent<BoxCollider>().size = new Vector3(5.8f, 2.3f, 3.1f);
			Part(unit, "DripPan", "bevel", new Vector3(0f, 0.1f, 0f), new Vector3(5.78f, 0.2f, 3.04f), "dark");
			for (int side = -1; side <= 1; side += 2)
			{
				float z = (float)side * 1.12f;
				Part(unit, "BedFrame", "cube", new Vector3(0f, 0.88f, z), new Vector3(5.56f, 0.23f, 0.22f), "marine");
				for (int end = -1; end <= 1; end += 2)
				{
					float x = (float)end * 2.37f;
					Part(unit, "Pedestal", "bevel", new Vector3(x, 0.51f, z), new Vector3(0.42f, 0.78f, 0.45f), "steel");
					Part(unit, "RubberMount", "bevel", new Vector3(x, 0.27f, z), new Vector3(0.49f, 0.23f, 0.51f), "rubber");
				}
				Strut(unit, "FrameStay", new Vector3(-2.2f, 0.35f, z), new Vector3(-0.65f, 0.94f, z), 0.13f, 0.16f, "steel");
			}
			Part(unit, "Hopper", "hopper", new Vector3(-1.47f, 1.95f, 0f), new Vector3(2.71f, 1.67f, 2.85f), "oxide");
			Part(unit, "JawFeeder", "bevel", new Vector3(-1.47f, 1.15f, 0f), new Vector3(1.92f, 0.56f, 1.72f), "dark");
			Part(unit, "DiscardedHousing", "ring", new Vector3(-1.6f, 1.64f, 0.07f), new Vector3(0.95f, 0.36f, 0.95f), "steel", new Vector3(14f, 18f, -17f));
			Part(unit, "CrushedCasting", "prow", new Vector3(-1.19f, 1.6f, -0.18f), new Vector3(0.85f, 0.53f, 0.6f), "soot", new Vector3(-12f, -18f, 17f));
			Part(unit, "FeedBelt", "bevel", new Vector3(1.12f, 1.27f, 0f), new Vector3(3.3f, 0.42f, 1.91f), "rubber");
			for (int i = 0; i < 6; i++)
			{
				Part(unit, "ConveyorCleat", "bevel", new Vector3(0.18f + (float)i * 0.42f, 1.494f, 0f), new Vector3(0.11f, 0.09f, 1.83f), "steel");
			}
			for (int j = -1; j <= 1; j += 2)
			{
				Part(unit, "BeltGuard", "bevel", new Vector3(1.21f, 1.49f, (float)j * 1.04f), new Vector3(3f, 0.6f, 0.19f), "marine");
			}
			Part(unit, "MagneticDrum", "cylinder", new Vector3(1.71f, 1.88f, 0f), new Vector3(0.98f, 2.48f, 0.98f), "ochre", new Vector3(90f, 0f, 0f));
			Part(unit, "ShaftFace", "cylinder", new Vector3(1.71f, 1.88f, 1.265f), new Vector3(0.84f, 0.15f, 0.84f), "steel", new Vector3(90f, 0f, 0f));
			Part(unit, "DriveCap", "ring", new Vector3(1.71f, 1.88f, 1.36f), new Vector3(0.59f, 0.095f, 0.59f), "dark", new Vector3(90f, 0f, 0f));
			Part(unit, "FeedMotor", "cylinder", new Vector3(0.47f, 1.1f, 1.11f), new Vector3(0.59f, 1f, 0.59f), "marine", new Vector3(0f, 0f, 90f));
			Part(unit, "DriveGuard", "bevel", new Vector3(0.99f, 1.48f, 1.28f), new Vector3(1.38f, 0.38f, 0.21f), "ochre", new Vector3(0f, 0f, 28f));
			Part(unit, "SwitchBox", "bevel", new Vector3(-1.27f, 1.03f, 1.3f), new Vector3(1.11f, 0.8f, 0.33f), "marine");
			Part(unit, "LockoutSwitch", "bevel", new Vector3(-1.23f, 1.12f, 1.48f), new Vector3(0.33f, 0.27f, 0.075f), "ochre");
			Rod(unit, "BeaconStalk", new Vector3(0.39f, 1.65f, -0.98f), new Vector3(0.39f, 2.72f, -0.98f), 0.093f, "steel");
			Part(unit, "MachineBeacon", "cylinder", new Vector3(0.39f, 2.8f, -0.98f), new Vector3(0.23f, 0.22f, 0.23f), "lamp");
			WorkFlood(unit, new Vector3(0.39f, 2.71f, -0.91f), new Vector3(-1.14f, 0.7f, 0.41f), 10.5f, 6.4f, castShadows: false);
		}

		private static void ServiceYard(Transform parent)
		{
			Transform site = Node(parent, "PerimeterServices", Vector3.zero);
			Part(site, "LowerApron", "surface", new Vector3(0f, -0.81f, 34f), new Vector3(140f, 1f, 196f), "apron");
			Part(site, "RailBed", "cube", new Vector3(0f, -0.8f, -19.9f), new Vector3(91f, 0.1f, 5.65f), "soot");
			for (int side = -1; side <= 1; side += 2)
			{
				float z = -19.9f + (float)side * 0.91f;
				Part(site, "RailFoot", "cube", new Vector3(0f, -0.52f, z), new Vector3(91f, 0.18f, 0.24f), "dark");
				Part(site, "RailHead", "cube", new Vector3(0f, -0.4f, z), new Vector3(91f, 0.1f, 0.125f), "steel");
				Part(site, "PlatformEdge", "cube", new Vector3(0f, -0.59f, -19.9f + (float)side * 3.01f), new Vector3(88f, 0.46f, 0.46f), "concrete");
			}
			for (int i = -32; i <= 32; i++)
			{
				Part(site, "RailSleeper", "bevel", new Vector3((float)i * 1.37f, -0.663f, -19.9f), new Vector3(0.31f, 0.18f, 2.87f), "leather");
			}
			OreWagon(site, new Vector3(6.4f, -0.38f, -19.9f), loaded: true);
			OreWagon(site, new Vector3(13f, -0.38f, -19.9f), loaded: false);
			OreWagon(site, new Vector3(-15f, -0.38f, -19.9f), loaded: false);
			for (int pipe = 0; pipe < 2; pipe++)
			{
				float x = 21.78f + (float)pipe * 1.12f;
				float y = ((pipe == 0) ? 0.25f : (-0.04f));
				float diameter = ((pipe == 0) ? 0.77f : 0.48f);
				string coat = ((pipe == 0) ? "marine" : "oxide");
				Rod(site, "SupplyMain", new Vector3(x, y, -31f), new Vector3(x, y, 103f), diameter, coat);
				for (int j = 0; j < 14; j++)
				{
					float z2 = -28f + (float)j * 9.6f;
					Rod(site, "PipeFlange", new Vector3(x, y, z2), new Vector3(x, y, z2 + 0.18f), diameter * 1.21f, "steel");
					Part(site, "Saddle", "bevel", new Vector3(x, -0.49f, z2 + 0.37f), new Vector3(diameter * 1.5f, 0.64f, 0.4f), "concrete");
				}
			}
			for (int k = 0; k < 3; k++)
			{
				float z3 = (float)(k * 32) - 6.8f;
				Rod(site, "ValveStem", new Vector3(21.78f, 0.38f, z3), new Vector3(21.78f, 1.19f, z3), 0.15f, "brass");
				Part(site, "IsolationWheel", "ring", new Vector3(21.78f, 1.21f, z3), new Vector3(0.79f, 0.12f, 0.79f), "oxide");
				Part(site, "ValveSpoke", "cube", new Vector3(21.78f, 1.21f, z3), new Vector3(0.72f, 0.07f, 0.09f), "oxide", new Vector3(0f, 24f, 0f));
			}
			ServiceShed(site, new Vector3(30.4f, -0.78f, 6f), 0f, "marine");
			ServiceShed(site, new Vector3(-29f, -0.78f, -5f), 90f, "soot");
			ServiceShed(site, new Vector3(30f, -0.78f, 42f), 0f, "soot");
			ServiceShed(site, new Vector3(-28f, -0.78f, 73f), 90f, "marine");
			for (int l = 0; l < 3; l++)
			{
				DustSilo(site, new Vector3(-23.9f, -0.8f, 4.1f + (float)l * 5.4f), (l == 1) ? "marine" : "steel");
			}
			DustSilo(site, new Vector3(25.6f, -0.8f, 72f), "steel");
			DustSilo(site, new Vector3(25.6f, -0.8f, 77.4f), "marine");
		}

		private static void OreWagon(Transform parent, Vector3 position, bool loaded)
		{
			Transform wagon = Node(parent, "ScrapSkipWagon", position);
			Part(wagon, "Underframe", "bevel", new Vector3(0f, 0.66f, 0f), new Vector3(5.64f, 0.28f, 2.66f), "dark");
			for (int end = -1; end <= 1; end += 2)
			{
				for (int side = -1; side <= 1; side += 2)
				{
					Part(wagon, "FlangedWheel", "cylinder", new Vector3((float)end * 1.92f, 0.34f, (float)side * 0.91f), new Vector3(0.66f, 0.22f, 0.66f), "steel", new Vector3(90f, 0f, 0f));
				}
				Part(wagon, "Coupler", "cube", new Vector3((float)end * 2.95f, 0.56f, 0f), new Vector3(0.54f, 0.18f, 0.32f), "dark");
			}
			Part(wagon, "OpenScrapSkip", "hopper", new Vector3(0f, 1.46f, 0f), new Vector3(5.46f, 1.45f, 2.72f), loaded ? "oxide" : "marine");
			for (int i = -1; i <= 1; i += 2)
			{
				Part(wagon, "ChafeStrip", "cube", new Vector3(0f, 2.18f, (float)i * 1.34f), new Vector3(4.1f, 0.085f, 0.11f), "steel");
			}
			if (loaded)
			{
				Part(wagon, "DiscardedMotorCase", "cylinder", new Vector3(-0.73f, 1.32f, -0.1f), new Vector3(1.08f, 1.49f, 1.08f), "steel", new Vector3(58f, 19f, 0f));
				Part(wagon, "TornBodyPanel", "prow", new Vector3(0.63f, 1.3f, -0.07f), new Vector3(1.53f, 0.72f, 1.05f), "soot", new Vector3(18f, -16f, 7f));
				Part(wagon, "Flywheel", "ring", new Vector3(0.63f, 1.6f, 0.15f), new Vector3(1.06f, 0.18f, 1.06f), "brass", new Vector3(18f, -23f, 6f));
			}
		}

		private static void ServiceShed(Transform parent, Vector3 position, float yaw, string color)
		{
			Transform shed = Node(parent, "PumpHouse", position);
			shed.localRotation = Quaternion.Euler(0f, yaw, 0f);
			Part(shed, "Plinth", "cube", new Vector3(0f, 0.27f, 0f), new Vector3(8.55f, 0.54f, 13.1f), "concrete");
			Part(shed, "Walls", "cube", new Vector3(0f, 1.82f, 0f), new Vector3(8.14f, 3.15f, 12.7f), color);
			Part(shed, "Roof", "cube", new Vector3(0f, 3.48f, 0f), new Vector3(8.63f, 0.24f, 13.2f), "soot");
			for (int i = -2; i <= 2; i++)
			{
				Part(shed, "RoofRib", "cube", new Vector3(0f, 3.63f, (float)i * 2.55f), new Vector3(8.5f, 0.08f, 0.12f), "steel");
			}
			Part(shed, "ExtractionFan", "cylinder", new Vector3(1.21f, 3.94f, -2.2f), new Vector3(2.45f, 0.68f, 2.45f), "steel");
			Part(shed, "FanGrille", "cylinder", new Vector3(1.21f, 4.29f, -2.2f), new Vector3(2.11f, 0.09f, 2.11f), "dark");
			for (int j = -1; j <= 1; j++)
			{
				Part(shed, "FanLouver", "bevel", new Vector3(1.21f + 0.47f * (float)j, 4.37f, -2.2f), new Vector3(0.22f, 0.14f, 1.71f - 0.22f * (float)Mathf.Abs(j)), "steel");
			}
			for (int k = -1; k <= 1; k++)
			{
				Part(shed, "Clerestory", "bevel", new Vector3(-4.1f, 2.58f, (float)k * 3.08f), new Vector3(0.11f, 0.83f, 2.72f), "visor");
			}
		}

		private static void DustSilo(Transform parent, Vector3 position, string shell)
		{
			Transform vessel = Node(parent, "DustCyclone", position);
			Part(vessel, "Plinth", "cylinder", new Vector3(0f, 0.35f, 0f), new Vector3(3.87f, 0.72f, 3.87f), "concrete");
			Part(vessel, "Vessel", "cylinder", new Vector3(0f, 2.7f, 0f), new Vector3(3.39f, 4.27f, 3.39f), shell);
			Part(vessel, "DishedHead", "dome", new Vector3(0f, 4.98f, 0f), new Vector3(3.48f, 0.57f, 3.48f), shell);
			Part(vessel, "InspectionHatch", "cylinder", new Vector3(0.38f, 5.32f, 0f), new Vector3(0.87f, 0.17f, 0.87f), "dark");
			for (int i = 0; i < 2; i++)
			{
				Part(vessel, "VesselBand", "cylinder", new Vector3(0f, 1.21f + (float)i * 2.72f, 0f), new Vector3(3.47f, 0.16f, 3.47f), "steel");
			}
			Rod(vessel, "DischargePipe", new Vector3(1.62f, 0.32f, -0.45f), new Vector3(1.62f, 4.43f, -0.45f), 0.31f, "oxide");
		}

		private static void LiftDrive(Transform parent, Vector3 position)
		{
			Transform drive = Node(parent, "FreightLiftDrive", position);
			for (int side = -1; side <= 1; side += 2)
			{
				float x = (float)side * 6.38f;
				Part(drive, "WinchBed", "bevel", new Vector3(x, 0.37f, 0f), new Vector3(2.73f, 0.75f, 2.23f), "concrete");
				Part(drive, "WinchDrum", "cylinder", new Vector3(x, 1.26f, 0f), new Vector3(1.3f, 2.09f, 1.3f), "soot", new Vector3(0f, 0f, 90f));
				for (int end = -1; end <= 1; end += 2)
				{
					Part(drive, "WinchFlange", "cylinder", new Vector3(x + (float)end * 0.96f, 1.26f, 0f), new Vector3(1.55f, 0.21f, 1.55f), "ochre", new Vector3(0f, 0f, 90f));
				}
			}
			Part(drive, "LoadingDoor", "cube", new Vector3(0f, 2.05f, 4.2f), new Vector3(10.4f, 4.55f, 0.85f), "marine");
			for (int i = 0; i < 6; i++)
			{
				Part(drive, "ShutterSlat", "cube", new Vector3(0f, 0.4f + (float)i * 0.62f, 3.73f), new Vector3(9.7f, 0.1f, 0.11f), "steel");
			}
			Part(drive, "DoorHood", "bevel", new Vector3(0f, 4.46f, 3.99f), new Vector3(11.24f, 0.55f, 1.57f), "ochre");
			WorkFlood(drive, new Vector3(-2.6f, 4.1f, 3.52f), new Vector3(0.65f, 0f, -3.65f), 39f, 15f, castShadows: false);
		}

		private static void Terminal(Transform parent, string name, Vector3 position, string accent)
		{
			Transform parent2 = Node(parent, name, position);
			Obstacle(parent2, "TerminalFoot", new Vector3(0f, 0.44f, 0f), new Vector3(0.95f, 0.88f, 0.7f), "steel");
			Part(parent2, "TerminalHead", "bevel", new Vector3(0f, 1.1f, 0.04f), new Vector3(1.1f, 0.44f, 0.55f), "dark", new Vector3(-18f, 0f, 0f));
			Part(parent2, "Display", "bevel", new Vector3(0f, 1.326f, -0.082f), new Vector3(0.67f, 0.035f, 0.28f), "visor", new Vector3(-18f, 0f, 0f));
			Part(parent2, "Readout", "cube", new Vector3(-0.065f, 1.353f, -0.09f), new Vector3(0.38f, 0.027f, 0.11f), accent, new Vector3(-18f, 0f, 0f));
			Part(parent2, "EmergencyStop", "cylinder", new Vector3(0.37f, 1.32f, -0.06f), new Vector3(0.13f, 0.085f, 0.13f), "red");
			Part(parent2, "BeaconPole", "cylinder", new Vector3(-0.44f, 1.5f, -0.17f), new Vector3(0.055f, 1.4f, 0.055f), "steel");
			Part(parent2, "Beacon", "cylinder", new Vector3(-0.44f, 2.23f, -0.17f), new Vector3(0.18f, 0.21f, 0.18f), accent);
		}

		private static void LampPost(Transform parent, Vector3 position, int inward)
		{
			Transform parent2 = Node(parent, "WorkLamp", position);
			Part(parent2, "Pole", "cylinder", new Vector3(0f, 2.1f, 0f), new Vector3(0.12f, 4.2f, 0.12f), "steel");
			Part(parent2, "LampArm", "cube", new Vector3((float)inward * 0.65f, 4.12f, 0f), new Vector3(1.4f, 0.12f, 0.16f), "steel");
			Part(parent2, "LampHousing", "bevel", new Vector3((float)inward * 1.2f, 4.07f, 0f), new Vector3(0.8f, 0.18f, 0.5f), "dark");
			Part(parent2, "LampLens", "cube", new Vector3((float)inward * 1.2f, 3.97f, 0f), new Vector3(0.63f, 0.025f, 0.33f), "lamp");
			Part(parent2, "PoleBase", "bevel", new Vector3(0f, 0.26f, 0f), new Vector3(0.52f, 0.52f, 0.52f), "dark");
			Rod(parent2, "Bracket", new Vector3(0f, 3.53f, 0f), new Vector3((float)inward * 0.72f, 4.06f, 0f), 0.083f, "steel");
			Transform transform = Node(parent2, "TaskLight", new Vector3((float)inward * 1.2f, 3.91f, 0f));
			transform.localRotation = Quaternion.LookRotation(new Vector3((float)inward * 0.64f, -1f, 0.21f));
			SetWorkLight(transform, 19.5f, 11.8f, castShadows: false);
		}

		private static void WorkFlood(Transform parent, Vector3 location, Vector3 aimAt, float intensity, float range, bool castShadows)
		{
			Transform transform = Node(parent, "InspectionFlood", location);
			transform.localRotation = Quaternion.LookRotation(aimAt - location);
			Part(transform, "LampBody", "bevel", Vector3.zero, new Vector3(0.73f, 0.4f, 0.32f), "dark");
			Part(transform, "LampGlass", "bevel", new Vector3(0f, 0f, 0.169f), new Vector3(0.59f, 0.28f, 0.045f), "bulb");
			SetWorkLight(Node(transform, "LampBeam", new Vector3(0f, 0f, 0.24f)), intensity, range, castShadows);
		}

		private static void SetWorkLight(Transform emitter, float intensity, float range, bool castShadows)
		{
			Light light = emitter.gameObject.AddComponent<Light>();
			light.type = LightType.Spot;
			light.range = range;
			light.spotAngle = 91f;
			light.innerSpotAngle = 46f;
			light.color = new Color32(byte.MaxValue, 213, 159, byte.MaxValue);
			light.intensity = intensity;
			light.shadows = (castShadows ? LightShadows.Soft : LightShadows.None);
			light.shadowStrength = 0.66f;
			light.shadowBias = 0.045f;
			light.shadowNormalBias = 0.16f;
		}

		private static void Arrow(Transform parent, Vector3 position, string material)
		{
			Part(parent, "DirectionStem", "cube", position, new Vector3(0.25f, 0.01f, 1.05f), material);
			Part(parent, "DirectionWingA", "cube", position + new Vector3(-0.24f, 0f, 0.3f), new Vector3(0.18f, 0.01f, 0.7f), material, new Vector3(0f, 43f, 0f));
			Part(parent, "DirectionWingB", "cube", position + new Vector3(0.24f, 0f, 0.3f), new Vector3(0.18f, 0.01f, 0.7f), material, new Vector3(0f, -43f, 0f));
		}


		internal static FreightRig CreateFreightYard(Transform parent)
		{
			Transform yard = Node(parent, "熔炉转运站", Vector3.zero);
			FreightRig rig = new FreightRig();
			CreateFreightDeck(yard);
			for (int i = -3; i <= 3; i++)
			{
				Part(yard, "Drain channel", "bevel", new Vector3(i * 3, 0.046f, -11.9f), new Vector3(2.8f, 0.065f, 0.28f), "soot");
				Part(yard, "Kick plate", "cube", new Vector3(i * 3, 0.05f, 12.6f), new Vector3(1.7f, 0.065f, 0.18f), "ochre");
			}
			BuildFoundryBays(yard);
			RailSection(yard, FurnaceRun.StartPoint, FurnaceRun.Junction);
			for (int side = 0; side < 2; side++)
			{
				bool hot = side == 1;
				Vector3 turn = FurnaceRun.Bend(hot);
				RailSection(yard, FurnaceRun.Junction, turn);
				RailSection(yard, turn, FurnaceRun.EndPoint);
				rig.Levers[side] = RailStand(yard, FurnaceRun.Lever(hot), hot ? "warning" : "energy");
				Transform barrier = Node(yard, "Wheel stop", turn);
				barrier.rotation = Quaternion.LookRotation((turn - FurnaceRun.Junction).normalized);
				Part(barrier, "Swivel base", "bevel", new Vector3(-1.22f, 0.23f, 0f), new Vector3(0.44f, 0.5f, 0.65f), "steel");
				Transform hinge = (rig.Gates[side] = Node(barrier, "Hinge", new Vector3(-1.22f, 0.65f, 0f)));
				Part(hinge, "Locking arm", "bevel", new Vector3(1.15f, 0f, 0f), new Vector3(2.52f, 0.24f, 0.24f), "ochre");
				for (int b = 0; b < 3; b++)
				{
					Part(hinge, "Warning stripe", "cube", new Vector3(0.5f + (float)b * 0.62f, 0.008f, 0f), new Vector3(0.25f, 0.25f, 0.25f), "soot");
				}
			}
			DressFreightBoundary(yard);
			RailStand(yard, FurnaceRun.DockSwitch, "yellow");
			Transform station = Node(yard, "Scrap receiver", FurnaceRun.EndPoint);
			for (int sign = -1; sign <= 1; sign += 2)
			{
				Obstacle(station, "Gantry foot", new Vector3((float)sign * 2.1f, 0.25f, 1.2f), new Vector3(0.82f, 0.5f, 1f), "steel");
				Part(station, "Gantry post", "bevel", new Vector3((float)sign * 2.1f, 2.8f, 1.2f), new Vector3(0.32f, 5.15f, 0.45f), "ochre");
				Strut(station, "Gusset", new Vector3((float)sign * 2.1f, 4f, 1.2f), new Vector3(sign, 5.25f, 1.2f), 0.18f, 0.26f, "steel");
			}
			Part(station, "Runway", "bevel", new Vector3(0f, 5.3f, 1.2f), new Vector3(4.9f, 0.45f, 0.6f), "ochre");
			Part(station, "Pulley", "bevel", new Vector3(0f, 5f, 0.66f), new Vector3(0.97f, 0.65f, 1.44f), "marine");
			rig.Hook = Node(station, "Unloader magnet", new Vector3(0f, 4.8f, 0f));
			Part(rig.Hook, "Magnetic head", "cylinder", Vector3.zero, new Vector3(0.89f, 0.24f, 0.89f), "dark");
			rig.Cable = Part(station, "Hoist cable", "cube", new Vector3(0f, 4.95f, 0f), new Vector3(0.055f, 0.3f, 0.055f), "brightSteel").transform;
			Transform furnace = Node(yard, "Induction furnace", new Vector3(11f, 0f, 4.3f));
			Obstacle(furnace, "Furnace pedestal", new Vector3(0f, 0.42f, 0f), new Vector3(4.2f, 0.84f, 4.2f), "oxide");
			Part(furnace, "Crucible", "cylinder", new Vector3(0f, 1.45f, 0f), new Vector3(3.8f, 1.72f, 3.8f), "dark");
			for (int j = 0; j < 3; j++)
			{
				Part(furnace, "Copper winding", "cylinder", new Vector3(0f, 1f + (float)j * 0.48f, 0f), new Vector3(3.92f, 0.14f, 3.92f), "brass");
			}
			Part(furnace, "Molten charge", "cylinder", new Vector3(0f, 2.35f, 0f), new Vector3(3.34f, 0.06f, 3.34f), "warning");
			Part(furnace, "Crust", "bevel", new Vector3(0.2f, 2.4f, 0.24f), new Vector3(1.6f, 0.11f, 0.45f), "oxide", new Vector3(0f, 35f, 0f));
			rig.FurnaceLight = Node(furnace, "Furnace light", Vector3.up * 2.7f).gameObject.AddComponent<Light>();
			rig.FurnaceLight.type = LightType.Point;
			rig.FurnaceLight.range = 11f;
			rig.FurnaceLight.color = new Color(1f, 0.43f, 0.15f);
			rig.FurnaceLight.intensity = 4f;
			Transform coolant = Node(yard, "Cooling station", new Vector3(-11.4f, 0f, 3.2f));
			for (int k = 0; k < 2; k++)
			{
				Vector3 tank = new Vector3(0f, 1.1f, (float)k * 2.2f);
				Obstacle(coolant, "Coolant jacket", tank, new Vector3(2.1f, 2.2f, 1.7f), "coolantPaint");
				Part(coolant, "Gauge glass", "bevel", tank + new Vector3(0.98f, 0.2f, -0.3f), new Vector3(0.16f, 1.14f, 0.26f), "energy");
				Rod(coolant, "Feed pipe", tank + Vector3.up, tank + Vector3.up * 2.25f, 0.27f, "brass");
			}
			rig.Cart = Node(yard, "Charging ladle car", FurnaceRun.StartPoint);
			Part(rig.Cart, "Underframe", "bevel", new Vector3(0f, 0.44f, 0f), new Vector3(2.16f, 0.42f, 2.85f), "dark");
			for (int l = 0; l < 4; l++)
			{
				int sign2 = ((l % 2 != 0) ? 1 : (-1));
				Transform parent2 = (rig.Wheels[l] = Node(rig.Cart, "Flanged axle", new Vector3((float)sign2 * 0.84f, 0.32f, (l < 2) ? (-0.9f) : 0.9f)));
				Part(parent2, "Wheel", "cylinder", Vector3.zero, new Vector3(0.57f, 0.26f, 0.57f), "brightSteel", new Vector3(0f, 0f, 90f));
				Part(parent2, "Axle mark", "bevel", new Vector3((float)sign2 * 0.14f, 0.1f, 0f), new Vector3(0.032f, 0.19f, 0.09f), "ivory");
			}
			Part(rig.Cart, "Cradle", "bevel", Vector3.up * 0.75f, new Vector3(1.93f, 0.29f, 2.4f), "ochre");
			rig.Load = Node(rig.Cart, "Ladle", Vector3.up * 0.95f);
			Part(rig.Load, "Cast iron ladle", "bevel", Vector3.up * 0.32f, new Vector3(1.67f, 0.86f, 1.92f), "oxide");
			Part(rig.Load, "Ladle lip", "bevel", Vector3.up * 0.78f, new Vector3(1.82f, 0.16f, 2.07f), "steel");
			Part(rig.Load, "Heated billets", "bevel", Vector3.up * 0.88f, new Vector3(1.54f, 0.07f, 1.76f), "warning");
			for (int m = -1; m <= 1; m += 2)
			{
				Part(rig.Load, "Cold scrap", "bevel", new Vector3((float)m * 0.35f, 0.96f, (float)m * 0.31f), new Vector3(0.66f, 0.17f, 0.83f), "soot", new Vector3(9f, m * 22, 8f));
			}
			rig.TowWire = Part(yard, "Winch tow cable", "cylinder", Vector3.zero, Vector3.one, "ochre").transform;
			rig.TowWire.gameObject.SetActive(value: false);
			rig.Marker = Node(yard, "Objective arrow", Vector3.zero);
			ShiftWorld.Arrow(rig.Marker, Vector3.zero, DemoGame.Yellow, 0.95f);
			return rig;
		}

		private static void BuildFoundryBays(Transform yard)
		{
			for (int i = 0; i < 6; i++)
			{
				float x = -17.5f + (float)(7 * i);
				Part(yard, "Rear bulkhead", "bevel", new Vector3(x, 0.7f, 15.2f), new Vector3(6.9f, 1.4f, 0.47f), "dark");
				Part(yard, "Reinforcing post", "bevel", new Vector3(x - 3.2f, 1.2f, 15f), new Vector3(0.36f, 2.4f, 0.6f), "marine");
				Part(yard, "Bulkhead lamp", "bevel", new Vector3(x, 1.52f, 14.92f), new Vector3(0.9f, 0.17f, 0.2f), "bulb");
			}
			for (int j = 0; j < 4; j++)
			{
				Vector3 basePoint = new Vector3(-14.3f + (float)j * 1.55f, 0f, -9.6f + (float)(j % 2) * 0.6f);
				Part(yard, "Steel pallet", "bevel", basePoint + Vector3.up * 0.12f, new Vector3(1.5f, 0.23f, 2.7f), "soot");
				for (int k = 0; k < 3; k++)
				{
					Vector3 bar = basePoint + new Vector3((float)k * 0.38f - 0.38f, 0.38f, 0f);
					Rod(yard, "Cold stock", bar - Vector3.forward, bar + Vector3.forward, 0.38f, "steel");
				}
			}
			for (int side = -1; side <= 1; side += 2)
			{
				float x2 = (float)side * 16.8f;
				Rod(yard, "Steam main", new Vector3(x2, 0.78f, -10f), new Vector3(x2, 0.78f, 12f), 0.48f, "oxide");
				for (int l = 0; l < 5; l++)
				{
					float z = -9 + l * 5;
					Part(yard, "Pipe saddle", "bevel", new Vector3(x2, 0.32f, z), new Vector3(0.9f, 0.63f, 0.51f), "dark");
					Rod(yard, "Flange", new Vector3(x2, 0.78f, z - 0.08f), new Vector3(x2, 0.78f, z + 0.08f), 0.68f, "brass");
				}
				Vector3 apron = new Vector3((float)side * 8.2f, 0.055f, -6.6f);
				for (int m = 0; m < 5; m++)
				{
					Part(yard, "Traffic chevron", "cube", apron + Vector3.forward * ((float)m * 0.62f), new Vector3(1.32f, 0.015f, 0.17f), "ochre", new Vector3(0f, side * 28, 0f));
				}
			}
		}

		private static void RailSection(Transform parent, Vector3 a, Vector3 b)
		{
			Vector3 right = Vector3.Cross(Vector3.up, (b - a).normalized);
			int count = Mathf.CeilToInt(Vector3.Distance(a, b) / 0.9f);
			for (int i = 0; i < count; i++)
			{
				Vector3 p = Vector3.Lerp(a, b, ((float)i + 0.5f) / (float)count) + Vector3.up * 0.06f;
				Strut(parent, "Sleeper", p - right * 1.22f, p + right * 1.22f, 0.21f, 0.1f, "oxide");
			}
			for (int sign = -1; sign <= 1; sign += 2)
			{
				Vector3 offset = right * ((float)sign * 0.81f) + Vector3.up * 0.14f;
				Vector3 web = offset - Vector3.up * .06f;
				Strut(parent, "Rail foot", a + web, b + web, .205f, .046f, "steel");
				Strut(parent, "Rail head", a + offset, b + offset, .127f, .09f, "brightSteel");
			}
		}

		private static Transform RailStand(Transform parent, Vector3 ground, string signal)
		{
			Transform parent2 = Node(parent, "Point lever", ground);
			Part(parent2, "Seat", "bevel", Vector3.up * 0.26f, new Vector3(0.95f, 0.48f, 0.84f), "dark");
			Part(parent2, "Signal lens", "cylinder", new Vector3(0f, 0.53f, 0f), new Vector3(0.63f, 0.1f, 0.63f), signal);
			Transform transform = Node(parent2, "Switch handle", Vector3.up * 0.57f);
			Rod(transform, "Lever", Vector3.zero, new Vector3(0f, 0.82f, -0.25f), 0.11f, "brightSteel");
			Part(transform, "Hand grip", "bevel", new Vector3(0f, 0.82f, -0.25f), new Vector3(0.48f, 0.17f, 0.23f), signal);
			return transform;
		}

	}
}
