using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FreeLookEva
{
	/// <summary>Keeps the kerbal's own body out of the view. It still throws a shadow, and still shows up in its portrait.</summary>
	class Hidden
	{
		readonly Dictionary<Renderer, ShadowCastingMode> renderers = new Dictionary<Renderer, ShadowCastingMode>(); // and how they were
		KerbalEVA kerbal;
		float next;
		Quaternion lamp; bool hasLamp;
		public Transform Head;
		public Vector3 Eyes = new Vector3(0, .3f, .05f);

		public void Start(KerbalEVA k)
		{
			kerbal = k; next = 0; hasLamp = false;
			Head = Find(k.transform, "bn_headPivot_a01") ?? k.helmetTransform;
			Camera.onPreCull += Before; Camera.onPostRender += After;
			Collect();
		}

		public void Stop()
		{
			Camera.onPreCull -= Before; Camera.onPostRender -= After;
			Show();
			if (hasLamp && kerbal != null && kerbal.headLamp != null) kerbal.headLamp.transform.rotation = kerbal.transform.rotation * lamp;
			renderers.Clear(); kerbal = null; hasLamp = false;
		}

		static Transform Find(Transform t, string name)
		{
			if (t.name == name) return t;
			foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
			return null;
		}

		void Collect() // again now and then: a chute, a tool or a jetpack may have been added
		{
			next = Time.realtimeSinceStartup + 1;
			// KSP's camera hangs on the kerbal too, and visual mods (Deferred, volumetric clouds) hang things on the camera that they draw with. Those aren't the kerbal's
			var camera = FlightCamera.fetch.transform;
			foreach (var r in kerbal.GetComponentsInChildren<Renderer>(true)) if ((r is MeshRenderer || r is SkinnedMeshRenderer) && !renderers.ContainsKey(r) && !r.transform.IsChildOf(camera)) renderers.Add(r, r.shadowCastingMode);
			Hide();
		}

		/// <summary>For the picture of your own suit: everything but the face, which you're looking out of.</summary>
		public void Dress(bool body, bool helmet)
		{
			bool helmetOn = kerbal.helmetMesh != null && kerbal.helmetMesh.enabled && kerbal.helmetMesh.gameObject.activeInHierarchy;
			foreach (var r in renderers)
			{
				if (r.Key == null) continue;
				string name = r.Key.name, on = r.Key.transform.parent == null ? "" : r.Key.transform.parent.name;
				bool face = on.StartsWith("head0") || name.Contains("kerbalGirl_mesh"); // his and hers are named differently
				bool ofHelmet = on.Contains("helmet") || (helmetOn && r.Key == kerbal.neckringMesh); // the ring closes the helmet from below
				r.Key.shadowCastingMode = face || !(ofHelmet ? helmet : body) ? ShadowCastingMode.ShadowsOnly : r.Value;
			}
		}

		public void Hide() { foreach (var r in renderers) if (r.Key != null) r.Key.shadowCastingMode = ShadowCastingMode.ShadowsOnly; }
		void Show() { foreach (var r in renderers) if (r.Key != null) r.Key.shadowCastingMode = r.Value; }

		bool Portrait(Camera c) { return kerbal != null && (c == kerbal.kerbalCam00 || c == kerbal.kerbalCam01 || c == kerbal.kerbalPortraitCamera); }
		void Before(Camera c) { if (Portrait(c)) Show(); }
		void After(Camera c) { if (Portrait(c)) Hide(); }

		/// <summary>The headlamp shines where you look.</summary>
		public void Lamp(Quaternion look)
		{
			if (Time.realtimeSinceStartup > next) Collect();
			var l = kerbal.headLamp;
			if (l == null) return;
			if (!hasLamp) { lamp = Quaternion.Inverse(kerbal.transform.rotation) * l.transform.rotation; hasLamp = true; }
			l.transform.rotation = look * lamp;
		}
	}
}
