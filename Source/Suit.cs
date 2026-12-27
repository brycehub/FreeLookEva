using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FreeLookEva
{
	/// <summary>
	/// Your own body and the inside of the helmet. KSP's flight camera draws nothing closer than 20 cm, and has to stay that way for volumetric clouds (see View.StepBack).
	/// So a second camera takes a picture of just the suit, and that's laid over the flight camera's picture before the effects of visual mods, which makes it look like the rest.
	/// </summary>
	class Suit
	{
		const int Kerbals = 17; // KSP's layer for them
		const float Closest = .01f, Furthest = 5;
		const float Back = .17f; // further back in the helmet than the eyes, else its edge would only show from the corner of your eye
		const float High = .03f; // and a bit higher, for as much edge above as below
		const float Lean = .12f, Rise = .14f, Tilt = 20; // and forward and up when you look down, to see over the collar. Tilted a bit further, or your body would hide behind the navball
		const float LeanFrom = 25, LeanTo = 50; // degrees down
		const float OldNod = 50; // the old suit's helmet sits lower, and has to cover the neck
		const float Nod = 12; // degrees. The helmet is solid below the glass and would hide your whole body, so beyond this it tilts along with your head
		readonly Hidden body;
		readonly CommandBuffer lay = new CommandBuffer { name = "FreeLookEva suit" }, solid = new CommandBuffer { name = "FreeLookEva solid suit" };
		readonly List<Renderer> others = new List<Renderer>();
		Camera close, main;
		readonly RenderTexture[] pictures = new RenderTexture[2]; // the body, and the helmet that goes over it
		readonly Material[] over = new Material[2];
		readonly bool[] fresh = new bool[2]; // an old picture mustn't stay on the screen
		Material whole; Mesh sheet;
		Light[] lamps; int[] shinesOn; KerbalEVA lampsOf; // the headlamp
		float sun = 1, nextLook; bool shaded;
		bool ready, laid;

		public Suit(Hidden body) { this.body = body; }

		public void Start(FlightCamera c)
		{
			main = c.mainCamera;
			var o = new GameObject("FreeLookEva suit camera");
			close = o.AddComponent<Camera>();
			close.enabled = false; // it only takes a picture when it's told to
			close.renderingPath = RenderingPath.Forward; close.allowHDR = true;
			close.clearFlags = CameraClearFlags.SolidColor; close.backgroundColor = Color.clear;
			close.nearClipPlane = Closest; close.farClipPlane = Furthest; close.cullingMask = 1 << Kerbals;
			for (int i = 0; i < 2; ++i) over[i] = new Material(Shader.Find("Sprites/Default"));
			MakeSolid();
			Camera.onPreRender += Before; Camera.onPostRender += After;
		}

		public void Stop()
		{
			Camera.onPreRender -= Before; Camera.onPostRender -= After;
			Lift();
			if (close != null) Object.Destroy(close.gameObject);
			for (int i = 0; i < 2; ++i)
			{
				if (pictures[i] != null) { pictures[i].Release(); Object.Destroy(pictures[i]); }
				if (over[i] != null) Object.Destroy(over[i]);
				pictures[i] = null; over[i] = null;
			}
			if (whole != null) Object.Destroy(whole);
			if (sheet != null) Object.Destroy(sheet);
			whole = null; sheet = null;
			close = null; ready = false;
		}

		/// <summary>
		/// Every lamp that shines on the suit draws it once more on top, and adds to how solid it is as well: with one headlamp the picture is 200% solid, and laying it over the world takes the world away from it.
		/// So behind everything solid goes a sheet that sets that back to 100%, and leaves the colours alone. Before the glass, which has to stay see-through.
		/// </summary>
		void MakeSolid()
		{
			whole = new Material(Shader.Find("Hidden/Internal-Colored"));
			whole.SetColor("_Color", new Color(0, 0, 0, 1));
			whole.SetInt("_SrcBlend", (int)BlendMode.OneMinusDstAlpha); whole.SetInt("_DstBlend", (int)BlendMode.One); // (1 - solid) + solid
			whole.SetInt("_ZTest", (int)CompareFunction.Greater); whole.SetInt("_ZWrite", 0); whole.SetInt("_Cull", (int)CullMode.Off); // only where there's something in front of it
			const float far = Furthest * .98f, wide = Furthest * 100;
			sheet = new Mesh { name = "FreeLookEva sheet", vertices = new[] { new Vector3(-wide, -wide, far), new Vector3(-wide, wide, far), new Vector3(wide, wide, far), new Vector3(wide, -wide, far) }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
			close.AddCommandBuffer(CameraEvent.AfterForwardOpaque, solid);
		}

		/// <summary>Takes the pictures, from where the head is. The flight camera may be somewhere else: further back at a wall, or on its way around the body in space.</summary>
		public void Take(KerbalEVA k, Vector3 eyes, Quaternion look, Settings settings)
		{
			ready = fresh[0] = fresh[1] = false;
			if (close == null || main == null) return;
			float down = Mathf.Asin(Mathf.Clamp(-Vector3.Dot(look * Vector3.forward, k.transform.up), -1, 1)) * Mathf.Rad2Deg;
			float lean = k.isRagdoll ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(LeanFrom, LeanTo, down));
			float nod = k.part.partInfo.name.Contains("Vintage") ? OldNod : Nod;
			float along = k.isRagdoll || down < 0 ? 0 : down - nod * (1 - Mathf.Exp(-down / nod)); // how far the helmet tilts with you
			var tilted = look * Quaternion.Euler(-along, 0, 0);
			close.fieldOfView = main.fieldOfView; close.aspect = main.aspect;
			foreach (var v in FlightGlobals.VesselsLoaded) // somebody right behind a wall would show through it
				if (v.isEVA && v != k.vessel && (v.transform.position - eyes).sqrMagnitude < (Furthest + 2) * (Furthest + 2))
					foreach (var r in v.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; others.Add(r); }
			// the close camera doesn't see ships and buildings, so it doesn't know when one keeps the sun off you
			var light = Sun.Instance == null ? null : Sun.Instance.sunLight;
			float normal = light == null ? 0 : light.intensity;
			if (light != null)
			{
				if (Time.time >= nextLook) { nextLook = Time.time + .1f; shaded = Physics.Raycast(k.transform.position + k.transform.up * .1f, -light.transform.forward, 500, View.Solid, QueryTriggerInteraction.Ignore); }
				sun = Mathf.MoveTowards(sun, shaded ? 0 : 1, 5 * Time.deltaTime);
			}
			try
			{
				if (light != null) light.intensity = normal * sun;
				// the body no further than straight down, there's only the neck to see
				if (settings.Body) Picture(0, eyes + (k.transform.forward * Lean + k.transform.up * Rise) * lean, look * Quaternion.Euler(Mathf.Clamp(91 - down, 0, Tilt) * lean, 0, 0));
				if (settings.Helmet)
				{
					if (lampsOf != k) { lampsOf = k; lamps = k.headLamp == null ? new Light[0] : k.headLamp.GetComponentsInChildren<Light>(true); shinesOn = new int[lamps.Length]; }
					for (int i = 0; i < lamps.Length; ++i) if (lamps[i] != null) { shinesOn[i] = lamps[i].cullingMask; lamps[i].cullingMask &= ~(1 << Kerbals); } // it's on the outside, but would shine right through
					try { Picture(1, eyes + tilted * new Vector3(0, High, -Back), tilted); }
					finally { for (int i = 0; i < lamps.Length; ++i) if (lamps[i] != null) lamps[i].cullingMask = shinesOn[i]; }
				}
				ready = true;
			}
			finally // whatever happens, the rest of the game gets its light and kerbals back
			{
				if (light != null) light.intensity = normal;
				body.Hide();
				foreach (var r in others) if (r != null) r.forceRenderingOff = false;
				others.Clear();
			}
		}

		void Picture(int i, Vector3 from, Quaternion look)
		{
			int w = Mathf.Max(main.pixelWidth, 16), h = Mathf.Max(main.pixelHeight, 16);
			var p = pictures[i];
			if (p == null || p.width != w || p.height != h)
			{
				if (p != null) { p.Release(); Object.Destroy(p); }
				p = pictures[i] = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4, name = "FreeLookEva suit" };
			}
			body.Dress(i == 0, i == 1);
			close.transform.position = from; close.transform.rotation = look;
			close.targetTexture = p;
			solid.Clear(); solid.DrawMesh(sheet, close.transform.localToWorldMatrix, whole);
			close.Render();
			fresh[i] = true;
		}

		void Before(Camera c)
		{
			if (c != main || !ready || laid) return;
			lay.Clear();
			if (fresh[0]) lay.Blit(pictures[0], BuiltinRenderTextureType.CameraTarget, over[0]);
			if (fresh[1]) lay.Blit(pictures[1], BuiltinRenderTextureType.CameraTarget, over[1]);
			main.AddCommandBuffer(CameraEvent.AfterForwardAlpha, lay); // after everything in the world, before the effects
			laid = true;
		}
		void After(Camera c) { if (c == main) Lift(); }
		void Lift() { if (laid && main != null) main.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, lay); laid = false; }
	}
}
