using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace FreeBuildEVA
{
	/// <summary>The parts of KSP's KerbalEVA that aren't public.</summary>
	static class Eva
	{
		static Field<KerbalEVA, T> Ref<T>(string name) { return new Field<KerbalEVA, T>(name); }

		public static readonly Field<KerbalEVA, Vector3> Walk = Ref<Vector3>("tgtRpos"), Climb = Ref<Vector3>("ladderTgtRPos"), Pack = Ref<Vector3>("packTgtRPos"),
			Forward = Ref<Vector3>("tgtFwd"), Up = Ref<Vector3>("tgtUp"), Turn = Ref<Vector3>("cmdRot"), Chute = Ref<Vector3>("parachuteInput"), Direction = Ref<Vector3>("cmdDir");
		public static readonly Field<KerbalEVA, bool> ManualAxis = Ref<bool>("manualAxisControl"), OnLadder = Ref<bool>("onLadder"), Anchored = Ref<bool>("isAnchored");
		public static readonly Field<KerbalEVA, float> AnchorTime = Ref<float>("kerbalAnchorTimeCounter"), Speed = Ref<float>("tgtSpeed");
		public static readonly Field<KerbalEVA, Part> AirlockPart = Ref<Part>("currentAirlockPart");
		public static readonly Field<KerbalEVA, Collider> Airlock = Ref<Collider>("currentAirlockTrigger");
		static readonly System.Action<KerbalEVA> removeAnchor = (System.Action<KerbalEVA>)System.Delegate.CreateDelegate(typeof(System.Action<KerbalEVA>), AccessTools.Method(typeof(KerbalEVA), "RemoveRBAnchor"));
		static readonly System.Func<KerbalEVA, bool> touching = (System.Func<KerbalEVA, bool>)System.Delegate.CreateDelegate(typeof(System.Func<KerbalEVA, bool>), AccessTools.Method(typeof(KerbalEVA), "SurfaceOrSplashed"));

		public static void Unanchor(KerbalEVA k) { if (Anchored[k]) removeAnchor(k); AnchorTime[k] = 0; }
		public static bool OnGround(KerbalEVA k) { return touching(k); }
		public static bool Floating(KerbalEVA k) { return k.fsm != null && k.fsm.CurrentState != null && k.fsm.CurrentState == k.st_idle_fl; }

		/// <summary>The strongest push the jetpack can give right now, in m/s².</summary>
		public static float PackAcceleration(KerbalEVA k) { return k.linPower * k.thrustPercentage * .01f / Mathf.Max((float)k.part.mass, .01f); }
	}
}
