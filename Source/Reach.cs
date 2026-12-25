using System.Collections.Generic;
using KSP.Localization;
using UnityEngine;
using Theirs = FreeIva.Settings;

namespace FreeBuildEVA
{
	/// <summary>What you can use by looking at it: hatches (F) and outside seats (Y), from as close as inside.</summary>
	public class Reach
	{
		public Collider Hatch { get; private set; }
		Part hatchPart; KerbalSeat seat;
		float next;
		static readonly Collider[] found = new Collider[200];
		static readonly string openHatch = Localizer.Format("#FreeIVA_Message_OpenHatch"), enterSeat = Localizer.Format("#FreeIVA_Message_EnterSeat");
		const float Distance = 1.1f;

		public void Clear() { Hatch = null; hatchPart = null; seat = null; }

		public void Update(View view)
		{
			var k = view.Kerbal;
			if (k.isRagdoll || k.InConstructionMode) { Clear(); return; }
			if (Time.time >= next) { next = Time.time + .1f; Look(view, k); }

			if (Hatch != null && hatchPart != null)
			{
				Say(openHatch, Theirs.OpenHatchKey);
				if (Keys.HatchDown) Board(k);
			}
			if (seat != null)
			{
				Say(enterSeat, Theirs.UnbuckleKey);
				if (Keys.SeatDown) seat.BoardSeat();
			}
		}

		static void Say(string what, KeyCode key) { ScreenMessages.PostScreenMessage(what + " [" + key + "]", .1f, ScreenMessageStyle.LOWER_CENTER); }

		void Look(View view, KerbalEVA k)
		{
			Clear();
			var eyes = FlightCamera.fetch.transform.position;
			var ahead = view.Look * Vector3.forward;
			int n = Physics.OverlapSphereNonAlloc(eyes, Distance, found, ~0, QueryTriggerInteraction.Collide);
			float best = 1, bestSeat = 1;
			for (int i = 0; i < n; ++i)
			{
				var c = found[i];
				if (c == null || c.transform.IsChildOf(k.transform)) continue;
				if (c.CompareTag("Airlock"))
				{
					var part = FlightGlobals.GetPartUpwardsCached(c.gameObject);
					float score = Score(eyes, ahead, c.bounds.center, c.bounds.Contains(eyes) ? 75 : 40);
					if (part != null && part.CrewCapacity > 0 && score < best) { best = score; Hatch = c; hatchPart = part; }
				}
				else if (!c.isTrigger)
				{
					var part = FlightGlobals.GetPartUpwardsCached(c.gameObject);
					var s = part == null ? null : part.FindModuleImplementing<KerbalSeat>();
					if (s == null || s.Occupant != null) continue;
					float score = Score(eyes, ahead, part.transform.position, 45);
					if (score < bestSeat) { bestSeat = score; seat = s; }
				}
			}
		}

		/// <summary>0 = straight ahead, 1 = too far to the side</summary>
		static float Score(Vector3 eyes, Vector3 ahead, Vector3 at, float widest)
		{
			var to = at - eyes;
			return to.magnitude < .15f ? 0 : Vector3.Angle(ahead, to) / widest;
		}

		void Board(KerbalEVA k)
		{
			Eva.Airlock[k] = Hatch; Eva.AirlockPart[k] = hatchPart; // FreeIva puts you down inside this hatch
			FreeIva.FreeIva.BoardPartFromAirlock(k, true);
			Clear();
		}
	}
}
