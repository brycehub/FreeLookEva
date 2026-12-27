using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FreeLookEva
{
	/// <summary>Keeps the kerbal's own body out of the view. It still throws a shadow, and still shows up in its portrait.</summary>
	class Hidden
	{
		readonly Dictionary<Renderer, ShadowCastingMode> renderers = new Dictionary<Renderer, ShadowCastingMode>(); // and how they were
		readonly HashSet<Renderer> face = new HashSet<Renderer>();
		readonly List<Renderer> all = new List<Renderer>();
		KerbalEVA kerbal;
		Quaternion lamp; bool hasLamp;
		public Transform Head;
		public Vector3 Eyes = new Vector3(0, .3f, .05f);

		public void Start(KerbalEVA k)
		{
			kerbal = k; hasLamp = false;
			Head = Find(k.transform, "bn_headPivot_a01") ?? k.helmetTransform;
			Camera.onPreCull += Before; Camera.onPostRender += After;
			Collect();
		}

		public void Stop()
		{
			Camera.onPreCull -= Before; Camera.onPostRender -= After;
			Show();
			if (hasLamp && kerbal != null && kerbal.headLamp != null) kerbal.headLamp.transform.rotation = kerbal.transform.rotation * lamp;
			renderers.Clear(); face.Clear(); all.Clear(); kerbal = null; hasLamp = false;
		}

		static Transform Find(Transform t, string name)
		{
			if (t.name == name) return t;
			foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
			return null;
		}

		void Collect() // every frame: other mods add things right after you step outside, like Lonapse's eyelids, and those shouldn't show for even a moment
		{
			// KSP's camera hangs on the kerbal too, and visual mods (Deferred, volumetric clouds) hang things on the camera that they draw with. Those aren't the kerbal's
			var camera = FlightCamera.fetch.transform;
			kerbal.GetComponentsInChildren(true, all);
			foreach (var r in all)
			{
				if (renderers.ContainsKey(r) || !(r is MeshRenderer || r is SkinnedMeshRenderer) || r.transform.IsChildOf(camera)) continue;
				renderers.Add(r, r.shadowCastingMode);
				if (OfFace(r.transform)) face.Add(r);
			}
			Hide();
		}

		/// <summary>For the picture of your own suit: everything but the face, which you're looking out of.</summary>
		public void Dress(bool body, bool helmet)
		{
			bool helmetOn = kerbal.helmetMesh != null && kerbal.helmetMesh.enabled && kerbal.helmetMesh.gameObject.activeInHierarchy;
			foreach (var r in renderers)
			{
				if (r.Key == null) continue;
				string on = r.Key.transform.parent == null ? "" : r.Key.transform.parent.name;
				bool ofHelmet = on.Contains("helmet") || (helmetOn && r.Key == kerbal.neckringMesh); // the ring closes the helmet from below
				r.Key.shadowCastingMode = face.Contains(r.Key) || !(ofHelmet ? helmet : body) ? ShadowCastingMode.ShadowsOnly : r.Value;
			}
		}

		// the face, and whatever other mods hang on it: Lonapse gives the eyes lids and lashes
		bool OfFace(Transform t)
		{
			for (; t != null && t != kerbal.transform; t = t.parent)
				if (t.name.Contains("kerbalGirl_mesh") || (t.parent != null && t.parent.name.StartsWith("head0"))) return true; // hers and his are named differently
			return false;
		}

		public void Hide() { foreach (var r in renderers) if (r.Key != null) r.Key.shadowCastingMode = ShadowCastingMode.ShadowsOnly; }
		void Show() { foreach (var r in renderers) if (r.Key != null) r.Key.shadowCastingMode = r.Value; }

		bool Portrait(Camera c) { return kerbal != null && (c == kerbal.kerbalCam00 || c == kerbal.kerbalCam01 || c == kerbal.kerbalPortraitCamera); }
		void Before(Camera c) { if (Portrait(c)) Show(); }
		void After(Camera c) { if (Portrait(c)) Hide(); }

		/// <summary>The headlamp shines where you look.</summary>
		public void Lamp(Quaternion look)
		{
			Collect();
			var l = kerbal.headLamp;
			if (l == null) return;
			if (!hasLamp) { lamp = Quaternion.Inverse(kerbal.transform.rotation) * l.transform.rotation; hasLamp = true; }
			l.transform.rotation = look * lamp;
		}
	}
}
