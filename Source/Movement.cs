using UnityEngine;

namespace FreeBuildEVA
{
	/// <summary>Turns the keys and the view into what KerbalEVA works with. Used in place of its own HandleMovementInput while you're in first person.</summary>
	static class Movement
	{
		public static void Drive(View view, KerbalEVA k)
		{
			var keys = Keys.Move;
			Vector3 up = view.Up, ahead = Flat(view.Look, up), right = Vector3.Cross(up, ahead);
			k.CharacterFrameMode = true; // sideways is sideways
			Eva.ManualAxis[k] = false;
			Eva.Chute[k] = new Vector3(keys.z, keys.x, 0);

			if (k.isRagdoll) // knocked out: KSP lets the kerbal come round once it's asked to walk, also in space. Any key for moving will do
			{
				Eva.Walk[k] = keys != Vector3.zero || Keys.Roll != 0 ? (view.Look * (keys + Vector3.forward * .01f)).normalized : Vector3.zero;
				return;
			}
			if (Eva.OnLadder[k]) // up and down with either pair of keys
			{
				Eva.Climb[k] = k.transform.up * Mathf.Clamp(keys.y + keys.z, -1, 1) + k.transform.right * keys.x;
				return;
			}
			if (Eva.OnGround(k))
			{
				Eva.Walk[k] = (ahead * keys.z + right * keys.x).normalized;
				Eva.Forward[k] = ahead; Eva.Up[k] = up;
				if (keys.y > 0) Eva.Pack[k] = up * keys.y; // lifts off
				return;
			}
			var target = Facing(view);
			Eva.Forward[k] = target * Vector3.forward; Eva.Up[k] = target * Vector3.up;
			// with an up and a down, forward stays level however far you look down
			Eva.Pack[k] = view.Level ? ahead * keys.z + right * keys.x + up * keys.y : view.Look * keys;
		}

		public static Vector3 Flat(Quaternion look, Vector3 up)
		{
			var f = Vector3.ProjectOnPlane(look * Vector3.forward, up);
			if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(look * Vector3.up, up); // straight down: the top of the view is ahead
			return f.normalized;
		}

		public static Quaternion Facing(View view) { return view.Level ? Quaternion.LookRotation(Flat(view.Look, view.Up), view.Up) : view.Look; }

		/// <summary>KSP only turns a kerbal that's walking. Standing still, the body turns with the view too, so ladders, edges and hatches in front of you are in front of it.</summary>
		public static void TurnOnTheSpot(View view, KerbalEVA k)
		{
			if (Eva.Walk[k] != Vector3.zero || !Eva.OnGround(k)) return;
			var body = k.part.rb;
			if (body == null || body.isKinematic) return;
			body.angularVelocity = view.Up * Mathf.Clamp(OffBy(view, k) * Mathf.Deg2Rad * 8, -k.turnRate, k.turnRate);
		}

		public static float OffBy(View view, KerbalEVA k) { return Vector3.SignedAngle(Vector3.ProjectOnPlane(k.transform.forward, view.Up), Flat(view.Look, view.Up), view.Up); }
	}
}
