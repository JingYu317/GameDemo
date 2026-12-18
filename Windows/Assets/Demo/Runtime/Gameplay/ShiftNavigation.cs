using UnityEngine;

namespace NightShift
{
	internal sealed class ShiftNavigation
	{
		private sealed class Field
		{
			internal int Target = -1;

			internal readonly short[] Steps;

			internal Field(int size) { Steps = new short[size]; }
		}

		private const float Cell = 1.25f;

		private readonly bool shear;
        internal ShiftNavigation(bool shear=false){this.shear=shear;}
        private bool wholeHall;
		private float left, near;
		private int width, height;
		private bool[] free, openTile;
		private byte[] passages;
		private int[] queue;

		private readonly Field[] fields = new Field[8];

		private static readonly int[] Dx = new int[4] { 1, 0, -1, 0 };

		private static readonly int[] Dz = new int[4] { 0, 1, 0, -1 };

		private int nextField;

		private void Configure(bool fullHall)
		{
			if (free != null && fullHall == wholeHall) return;
			wholeHall = fullHall;
			int halfX = Mathf.FloorToInt(DemoGame.MegaHalfX / Cell);
			int halfZ = Mathf.FloorToInt(DemoGame.MegaHalfZ / Cell);
			width = fullHall ? 2 * halfX + 1 : 29;
			height = fullHall ? 2 * halfZ + 1 : 75;
			left = fullHall ? -halfX * Cell : -17.5f;
			if(fullHall&&shear){left=-225f;width=205;}
            near = fullHall ? -halfZ * Cell : -11.25f;
			int size = width * height;
			free = new bool[size];
			openTile = new bool[size];
			passages = new byte[size];
			queue = new int[size];
			System.Array.Clear(fields, 0, fields.Length);
			nextField = 0;
		}

		// A vacant tile needs just one overlap query. Include the positive X/Z edges
		// leading into the next tiles, so thin rails between two free cells still block.
		private void ScanTiles(float maxZ)
		{
			const int span = 6;
			const float half = span * Cell * .5f;
			var extent = new Vector3(half + .52f, .52f, half + .52f);
			for (int z = 0; z < height; z += span)
			for (int x = 0; x < width; x += span)
			{
				var center = new Vector3(left + x * Cell + half, .7f, near + z * Cell + half);
				bool open = wholeHall && !Physics.CheckBox(center, extent, Quaternion.identity, -1, QueryTriggerInteraction.Ignore);
				int endX = Mathf.Min(width, x + span), endZ = Mathf.Min(height, z + span);
				for (int row = z; row < endZ; row++)
				for (int col = x; col < endX; col++)
				{
					int key = row * width + col;
					openTile[key] = open;
					free[key] = near + row * Cell <= maxZ && (open ||
						!Physics.CheckSphere(Point(key) + Vector3.up * .7f, .52f, -1, QueryTriggerInteraction.Ignore));
				}
			}
		}

		internal void Rebuild(float maxZ, bool fullHall = false)
		{
			Configure(fullHall);
			Physics.SyncTransforms();
			System.Array.Clear(passages, 0, passages.Length);
			ScanTiles(maxZ);
			for (int j = 0; j < free.Length; j++)
			{
				if (!free[j])
				{
					continue;
				}
				for (int k = 0; k < 2; k++)
				{
					int next = Key(j % width + Dx[k], j / width + Dz[k]);
					if (next >= 0 && free[next] && (openTile[j] || Clear(Point(j), Point(next))))
					{
						passages[j] |= (byte)(1 << k);
						passages[next] |= (byte)(1 << k + 2);
					}
				}
			}
			for (int l = 0; l < fields.Length; l++)
			{
				if (fields[l] != null)
				{
					fields[l].Target = -1;
				}
			}
		}

		internal Vector3 Next(Vector3 from, Vector3 to)
		{
			from.y = (to.y = 0f);
			if (free == null || Clear(from, to))
			{
				return to;
			}
			int current = Nearest(from, requireReachable: true);
			int target = Nearest(to, requireReachable: false);
			if (current < 0 || target < 0)
			{
				return to;
			}
			Field field = GetField(target);
			int choice = current;
			for (int i = 0; i < 6; i++)
			{
				int next = Closer(field, current, from, to);
				if (next == current)
				{
					break;
				}
				choice = (current = next);
			}
			return Point(choice);
		}

		private static bool Clear(Vector3 a, Vector3 b)
		{
			Vector3 delta = b - a;
			float length = delta.magnitude;
			Vector3 raised = a + Vector3.up * 0.7f;
			if (!(length < 0.015f))
			{
				RaycastHit hit;
				if (!Physics.Raycast(raised, delta / length, length, -1, QueryTriggerInteraction.Ignore))
				{
					return !Physics.SphereCast(raised, 0.45f, delta / length, out hit, length, -1, QueryTriggerInteraction.Ignore);
				}
				return false;
			}
			return true;
		}

		private bool Reachable(Vector3 p, int key, bool mover)
		{
			if (mover) return Clear(p, Point(key));
			// A player standing against a rail can be closer to a cell on its far side.
			return !wholeHall || !Physics.Linecast(p + Vector3.up * .7f, Point(key) + Vector3.up * .7f,
				-1, QueryTriggerInteraction.Ignore);
		}

		private int Nearest(Vector3 p, bool requireReachable)
		{
			int x = Mathf.Clamp(Mathf.RoundToInt((p.x - left) / Cell), 0, width - 1);
			int z = Mathf.Clamp(Mathf.RoundToInt((p.z - near) / Cell), 0, height - 1);
			int rounded = z * width + x;
			if (free[rounded] && Reachable(p, rounded, requireReachable))
			{
				return rounded;
			}
			float distance = float.MaxValue;
			int best = -1;
			for (int dz = -3; dz <= 3; dz++)
			{
				for (int dx = -3; dx <= 3; dx++)
				{
					int key = Key(x + dx, z + dz);
					if (key >= 0 && free[key])
					{
						float d = (Point(key) - p).sqrMagnitude;
						if (d < distance && Reachable(p, key, requireReachable))
						{
							distance = d;
							best = key;
						}
					}
				}
			}
			return best;
		}

		private Field GetField(int target)
		{
			for (int i = 0; i < fields.Length; i++)
			{
				if (fields[i] != null && fields[i].Target == target)
				{
					return fields[i];
				}
			}
			int slot = nextField++ % fields.Length;
			Field field = fields[slot] ?? (fields[slot] = new Field(free.Length));
			field.Target = target;
			for (int j = 0; j < field.Steps.Length; j++)
			{
				field.Steps[j] = -1;
			}
			field.Steps[target] = 0;
			int read = 0;
			int write = 0;
			queue[write++] = target;
			while (read < write)
			{
				int key = queue[read++];
				int links = passages[key];
				for (int k = 0; k < 4; k++)
				{
					if ((links & (1 << k)) != 0)
					{
						// Links only exist between in-bounds, free cells.
						int n = key + Dx[k] + Dz[k] * width;
						if (field.Steps[n] < 0)
						{
							field.Steps[n] = (short)(field.Steps[key] + 1);
							queue[write++] = n;
						}
					}
				}
			}
			return field;
		}

		private int Closer(Field field, int current, Vector3 from, Vector3 target)
		{
			int x = current % width;
			int z = current / width;
			int best = current;
			float score = float.MaxValue;
			for (int i = 0; i < 4; i++)
			{
				if ((passages[current] & (1 << i)) == 0)
				{
					continue;
				}
				int n = Key(x + Dx[i], z + Dz[i]);
				if (n >= 0 && field.Steps[n] >= 0 && field.Steps[n] < field.Steps[current])
				{
					float candidate = (Point(n) - target).sqrMagnitude;
					if (candidate < score && Clear(from, Point(n)))
					{
						best = n;
						score = candidate;
					}
				}
			}
			return best;
		}

		private int Key(int x, int z)
		{
			if (x >= 0 && x < width && z >= 0 && z < height)
			{
				return z * width + x;
			}
			return -1;
		}

		private Vector3 Point(int key)
		{
			return ShiftWorld.At(left + (key % width) * Cell, near + (key / width) * Cell);
		}
	}
}
