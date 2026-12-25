using UnityEngine;

namespace FreeBuildEVA
{
	/// <summary>
	/// SAS for a kerbal: the jetpack stops you from spinning and keeps you facing where you look. That's all it does, like on a ship:
	/// it never moves you. Turning goes through the jetpack's own thrusters and costs its fuel.
	/// </summary>
	static class Hold
	{
		static bool Works(KerbalEVA k) { return k.JetpackDeployed && k.Fuel > 0 && !k.isRagdoll && !k.vessel.packed; }

		/// <summary>The body is being kept in line with the view: by SAS, or because you're steering right now.</summary>
		public static bool Steady(View view) { return Works(view.Kerbal) && Eva.Floating(view.Kerbal) && (view.Sas || Time.time - view.LastSteer < .3f); }

		/// <summary>Turns the body to face where you look, and stops it from spinning. Used in place of KSP's own, which gets stuck facing backwards.</summary>
		public static Vector3 Turn(View view, KerbalEVA k)
		{
			var body = k.part.rb;
			if (body == null || !Steady(view)) return Vector3.zero;
			float angle; Vector3 axis;
			(Movement.Facing(view) * Quaternion.Inverse(body.rotation)).ToAngleAxis(out angle, out axis);
			if (angle > 180) angle -= 360;
			if (float.IsNaN(axis.x) || float.IsInfinity(axis.x)) { angle = 0; axis = Vector3.up; }
			float off = angle * Mathf.Deg2Rad;
			// as fast as can still be stopped in time
			var wanted = axis * Mathf.Sign(off) * Mathf.Min(Mathf.Abs(off) * 6, Mathf.Sqrt(8 * Mathf.Abs(off)));
			var push = Quaternion.Inverse(body.rotation * body.inertiaTensorRotation) * ((wanted - body.angularVelocity) / .12f);
			push = body.rotation * body.inertiaTensorRotation * Vector3.Scale(push, body.inertiaTensor);
			push /= Mathf.Max(k.massMultiplier * k.rotPower * k.thrustPercentage * .01f, 1e-4f);
			return push.magnitude < .004f ? Vector3.zero : Vector3.ClampMagnitude(push, 1);
		}
	}
}
