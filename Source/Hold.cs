using System.Collections.Generic;
using UnityEngine;

namespace FreeBuildEVA
{
	/// <summary>
	/// SAS for a kerbal: the jetpack stops you from spinning, and from drifting off when you let go of the keys.
	/// Next to a ship that means still relative to the ship. Near the ground you come down softly instead of hovering, which would empty the jetpack.
	/// Everything goes through the jetpack's own thrusters and costs its fuel.
	/// </summary>
	public class Hold
	{
		public Part Ship { get; private set; } // the nearest part of the nearest ship
		public bool TurnsAlong { get; private set; } // it turns slowly enough to go along with
		float nextSearch;
		const float SlowTurn = .35f, SlowSwing = 1.5f, NearShip = 40; // rad/s, m/s, m

		public static bool Works(KerbalEVA k) { return k.JetpackDeployed && k.Fuel > 0 && !k.isRagdoll && !k.vessel.packed; }
		public static bool On(KerbalEVA k) { return k.vessel.ActionGroups[KSPActionGroup.SAS]; }
		/// <summary>The body is being kept in line with the view: by SAS, or because you're steering right now.</summary>
		public bool Steady(View view) { return Works(view.Kerbal) && Eva.Floating(view.Kerbal) && (On(view.Kerbal) || Time.time - view.LastSteer < .3f); }

		void Search(KerbalEVA k, float within)
		{
			if (Time.time < nextSearch && (Ship == null || Ship.vessel != null)) return;
			nextSearch = Time.time + .25f;
			Part best = null; float closest = within;
			var at = k.transform.position;
			foreach (var v in FlightGlobals.VesselsLoaded)
			{
				if (v == k.vessel || v.isEVA || v.packed || v.vesselType == VesselType.Flag || v.vesselType == VesselType.Debris) continue;
				bool same = Ship != null && Ship.vessel == v; // two ships about as close: stay with the one you had
				foreach (var p in v.parts)
				{
					if (p.Rigidbody == null) continue;
					float d = Vector3.Distance(p.transform.position, at) * (same ? .6f : 1);
					if (d < closest) { closest = d; best = p; }
				}
			}
			Ship = best;
			TurnsAlong = false;
			if (best == null) return;
			float spin = best.Rigidbody.angularVelocity.magnitude;
			TurnsAlong = spin < SlowTurn && closest < NearShip && spin * Vector3.Distance(best.vessel.CoM, at) < SlowSwing;
		}

		/// <summary>How fast you move past whatever you're holding on to. False: nothing near enough.</summary>
		bool Drift(View view, KerbalEVA k, out Vector3 drift)
		{
			Search(k, view.Settings.HoldDistance);
			drift = Vector3.zero;
			var body = k.part.rb;
			if (body == null) return false;
			if (Ship != null && !(view.Level && !Ship.vessel.LandedOrSplashed)) drift = body.velocity - (TurnsAlong ? Ship.Rigidbody.GetPointVelocity(body.worldCenterOfMass) : Ship.Rigidbody.velocity);
			else if (view.Level) drift = k.vessel.srf_velocity;
			else return false;
			return drift.magnitude < view.Settings.HoldSpeed;
		}

		/// <summary>The push for the jetpack, 1 = everything it has.</summary>
		public Vector3 Push(View view, KerbalEVA k, Vector3 keys)
		{
			Vector3 drift;
			if (!On(k) || !Works(k) || !Drift(view, k, out drift)) return keys;
			float strength = Eva.PackAcceleration(k);
			var stop = -drift / (strength * .25f); // gone in about a quarter of a second once it's slow enough

			if (view.Level)
			{
				float lift = Vector3.Dot(keys, view.Up);
				Vector3 along = keys - view.Up * lift, side = Vector3.ProjectOnPlane(stop, view.Up);
				if (along != Vector3.zero) side -= along.normalized * Vector3.Dot(side, along.normalized);
				if (lift == 0) lift = SoftLanding(view, k, -Vector3.Dot(drift, view.Up), strength);
				lift = Mathf.Clamp(lift, -1, 1);
				return view.Up * lift + Vector3.ClampMagnitude(along + side, Mathf.Sqrt(1 - lift * lift));
			}
			if (keys != Vector3.zero) stop -= keys.normalized * Vector3.Dot(stop, keys.normalized); // only what's off to the side
			stop = Vector3.ClampMagnitude(stop, 1);
			if (stop.magnitude < .01f) stop = Vector3.zero; // below that the puffs would never end
			return Vector3.ClampMagnitude(keys + stop, 1);
		}

		/// <summary>Falls freely until it's time to brake, then touches down at walking pace.</summary>
		static float SoftLanding(View view, KerbalEVA k, float falling, float strength)
		{
			float gravity = ((Vector3)FlightGlobals.getGeeForceAtPosition(k.transform.position)).magnitude, spare = strength - gravity;
			if (spare < .2f || FlightGlobals.getStaticPressure(k.transform.position) > 0) return 0; // too heavy for the jetpack
			float height = Mathf.Max(0, (float)k.vessel.heightFromTerrain - k.halfHeight);
			RaycastHit hit; // a ship or a base can be closer than the ground
			if (Physics.Raycast(k.transform.position - view.Up * (k.halfHeight + .15f), -view.Up, out hit, 100, LayerUtil.DefaultEquivalent | 1 << 15, QueryTriggerInteraction.Ignore)) height = Mathf.Min(height, hit.distance);
			float allowed = .8f + Mathf.Sqrt(2 * spare * .6f * height);
			return falling < allowed - .3f ? 0 : (gravity + (falling - allowed) / .2f) / strength;
		}

		/// <summary>Turns the body to face where you look, and stops it from spinning. Used in place of KSP's own, which gets stuck facing backwards.</summary>
		public Vector3 Turn(View view, KerbalEVA k)
		{
			var body = k.part.rb;
			if (body == null || !Steady(view)) return Vector3.zero;
			var spin = body.angularVelocity;
			if (On(k) && !view.Level && Ship != null && TurnsAlong) spin -= Ship.Rigidbody.angularVelocity;

			float angle; Vector3 axis;
			(Movement.Facing(view) * Quaternion.Inverse(body.rotation)).ToAngleAxis(out angle, out axis);
			if (angle > 180) angle -= 360;
			if (float.IsNaN(axis.x) || float.IsInfinity(axis.x)) { angle = 0; axis = Vector3.up; }
			float off = angle * Mathf.Deg2Rad;
			// as fast as can still be stopped in time
			var wanted = axis * Mathf.Sign(off) * Mathf.Min(Mathf.Abs(off) * 6, Mathf.Sqrt(8 * Mathf.Abs(off)));
			var push = Quaternion.Inverse(body.rotation * body.inertiaTensorRotation) * ((wanted - spin) / .12f);
			push = body.rotation * body.inertiaTensorRotation * Vector3.Scale(push, body.inertiaTensor);
			push /= Mathf.Max(k.massMultiplier * k.rotPower * k.thrustPercentage * .01f, 1e-4f);
			return push.magnitude < .004f ? Vector3.zero : Vector3.ClampMagnitude(push, 1);
		}
	}
}
