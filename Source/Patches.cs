using System.Collections;
using HarmonyLib;
using KSP.UI.Screens.Flight;
using UnityEngine;

namespace FreeLookEva
{
	[HarmonyPatch(typeof(FlightCamera), "LateUpdate")]
	static class CameraPatch { static void Postfix(FlightCamera __instance) { if (View.Instance != null) View.Instance.PlaceCamera(__instance); } }

	[HarmonyPatch(typeof(KerbalEVA), "HandleMovementInput")]
	static class MovementPatch
	{
		static bool Prefix(KerbalEVA __instance)
		{
			if (!View.Is(__instance) || !View.Instance.Controls) return true;
			if (__instance.vessel.state == Vessel.State.ACTIVE && !EVAConstructionModeController.MovementRestricted) Movement.Drive(View.Instance, __instance);
			return false;
		}
	}

	[HarmonyPatch(typeof(KerbalEVA), "getCoordinateFrame")]
	static class FramePatch
	{
		static void Postfix(KerbalEVA __instance)
		{
			if (!View.Is(__instance)) return;
			var v = View.Instance;
			__instance.fUp = v.Level ? v.Up : v.Look * Vector3.up;
			__instance.fFwd = v.Level ? Movement.Flat(v.Look, v.Up) : v.Look * Vector3.forward;
			__instance.fRgt = Vector3.Cross(__instance.fUp, __instance.fFwd);
		}
	}

	[HarmonyPatch(typeof(KerbalEVA), "UpdateHeading")]
	static class HeadingPatch { static void Postfix(KerbalEVA __instance) { if (View.Is(__instance) && !__instance.vessel.packed) Movement.TurnOnTheSpot(View.Instance, __instance); } }

	[HarmonyPatch(typeof(KerbalEVA), "AnchorUpdate")]
	static class AnchorPatch // KSP pins a standing kerbal to the ground, which also stops it from turning
	{
		static bool Prefix(KerbalEVA __instance)
		{
			if (!View.Is(__instance) || Mathf.Abs(Movement.OffBy(View.Instance, __instance)) < 5) return true;
			Eva.Unanchor(__instance);
			return false;
		}
	}

	[HarmonyPatch(typeof(KerbalEVA), "UpdateOrientationPID")]
	static class TurnPatch
	{
		static bool Prefix(KerbalEVA __instance)
		{
			if (!View.Is(__instance)) return true;
			Eva.Turn[__instance] = Hold.Turn(View.Instance, __instance);
			return false;
		}
	}

	[HarmonyPatch(typeof(KerbalEVA), "PostInteractionScreenMessage")]
	static class MessagePatch // the hatch has its own message
	{
		static readonly string board = (string)AccessTools.Field(typeof(KerbalEVA), "cacheAutoLOC_114358").GetValue(null);
		static bool Prefix(KerbalEVA __instance, string message) { return !(View.Is(__instance) && (View.Instance.Reach.Hatch != null || message == board)); }
	}

	[HarmonyPatch(typeof(KerbalEVA), "Update")]
	static class KeysInUpdate
	{
		static void Prefix(KerbalEVA __instance) { if (View.Is(__instance)) Keys.Swap(View.Instance.Reach.Hatch != null, Eva.OnLadder[__instance]); }
		static void Finalizer() { Keys.SwapBack(); }
	}

	[HarmonyPatch(typeof(KerbalEVA), "FixedUpdate")]
	static class KeysInFixedUpdate
	{
		static void Prefix(KerbalEVA __instance) { if (View.Is(__instance)) Keys.Swap(View.Instance.Reach.Hatch != null, Eva.OnLadder[__instance]); }
		static void Finalizer() { Keys.SwapBack(); }
	}

	[HarmonyPatch(typeof(FlightInputHandler), "Update")]
	static class SasKeyPatch // on EVA KSP has the SAS key switch a setting for its own camera. In first person the key is View's, and that setting stays as it was
	{
		static void Prefix(out bool __state) { __state = GameSettings.EVA_ROTATE_ON_MOVE; }
		static void Postfix(bool __state) { if (View.Instance != null && View.Instance.Controls) GameSettings.EVA_ROTATE_ON_MOVE = __state; }
	}

	[HarmonyPatch(typeof(SASDisplay), "LateUpdate")]
	static class SasLightPatch // and on EVA the SAS light shows that same setting, not SAS
	{
		static readonly System.Action<SASDisplay, string> show = (System.Action<SASDisplay, string>)System.Delegate.CreateDelegate(typeof(System.Action<SASDisplay, string>), AccessTools.Method(typeof(SASDisplay), "SetNewState"));
		static bool Prefix(SASDisplay __instance)
		{
			if (View.Instance == null || !View.Instance.Controls) return true;
			show(__instance, View.Instance.Sas ? "On" : "Off");
			return false;
		}
	}

	[HarmonyPatch(typeof(VesselAutopilot), "Update")]
	static class AutopilotPatch // a kerbal has no autopilot. Its SAS belongs to View.cs, this would switch it off again
	{
		static bool Prefix(VesselAutopilot __instance) { return !(View.Instance != null && __instance.Vessel != null && __instance.Vessel.isEVA); }
	}

	[HarmonyPatch(typeof(KerbalEVA), "StartNonCollidePeriod")]
	static class LeavingPatch
	{
		static void Postfix(KerbalEVA __instance, ref IEnumerator __result, float standoff, Part fromPart, Transform airlockTrf) { if (View.Is(__instance)) __result = FloatOut(__instance, standoff, fromPart, airlockTrf); }

		/// <summary>KSP keeps you at the hatch for a second, facing it. This does the same for a moment only, facing the way you look, or like KSP has you when there's a ladder to grab.</summary>
		static IEnumerator FloatOut(KerbalEVA k, float standoff, Part from, Transform airlock)
		{
			foreach (var c in k.characterColliders) c.isTrigger = true;
			var facing = Quaternion.Inverse(airlock.rotation) * k.transform.rotation;
			for (float end = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < end && airlock != null && from != null && View.Is(k);)
			{
				k.transform.rotation = View.Instance.FloatingOut ? Movement.Facing(View.Instance) : airlock.rotation * facing;
				k.transform.position = airlock.position + airlock.rotation * (Vector3.back * standoff);
				var body = k.GetComponent<Rigidbody>();
				body.velocity = from.Rigidbody.GetPointVelocity(k.transform.position);
				body.angularVelocity = Vector3.zero;
				yield return new WaitForFixedUpdate();
			}
			if (k != null) foreach (var c in k.characterColliders) c.isTrigger = false;
		}
	}
}
