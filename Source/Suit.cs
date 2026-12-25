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
		const float Lean = .12f, Rise = .14f, Tilt = 20; // and forward and up when you look down, to see over the collar. Tilted a bit further, or your body would hide behind the navball
		const float FadeFrom = 30, FadeTo = 50; // degrees down. The helmet's solid below the glass, it would hide the whole body
		readonly Hidden body;
		readonly CommandBuffer lay = new CommandBuffer { name = "FreeLookEva suit" };
		readonly List<Renderer> others = new List<Renderer>();
		Camera close, main;
		readonly RenderTexture[] pictures = new RenderTexture[2]; // the body without and with the helmet
		readonly Material[] over = new Material[2];
		readonly bool[] fresh = new bool[2]; // an old picture mustn't stay on the screen
		float helmet; // how much of it is left to see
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
			close = null; ready = false;
		}

		/// <summary>Takes the pictures, from where the head is. The flight camera may be somewhere else: further back at a wall, or on its way around the body in space.</summary>
		public void Take(KerbalEVA k, Vector3 eyes, Quaternion look, Settings settings)
		{
			ready = fresh[0] = fresh[1] = false;
			if (close == null || main == null) return;
			float down = Mathf.Asin(Mathf.Clamp(-Vector3.Dot(look * Vector3.forward, k.transform.up), -1, 1)) * Mathf.Rad2Deg;
			float lean = settings.Body && !k.isRagdoll ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FadeFrom, FadeTo, down)) : 0;
			helmet = settings.Helmet ? 1 - lean : 0;
			close.transform.position = eyes - look * Vector3.forward * Back * (1 - lean) + (k.transform.forward * Lean + k.transform.up * Rise) * lean;
			close.transform.rotation = look * Quaternion.Euler(Mathf.Clamp(91 - down, 0, Tilt) * lean, 0, 0); // no further than straight down, there's only the neck to see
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
				if (helmet < 1 && settings.Body) Picture(0, settings.Body, false);
				if (helmet > 0) Picture(1, settings.Body, true);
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

		void Picture(int i, bool withBody, bool withHelmet)
		{
			int w = Mathf.Max(main.pixelWidth, 16), h = Mathf.Max(main.pixelHeight, 16);
			var p = pictures[i];
			if (p == null || p.width != w || p.height != h)
			{
				if (p != null) { p.Release(); Object.Destroy(p); }
				p = pictures[i] = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = 4, name = "FreeLookEva suit" };
			}
			body.Dress(withBody, withHelmet);
			close.targetTexture = p;
			close.Render();
			fresh[i] = true;
		}

		void Before(Camera c)
		{
			if (c != main || !ready || laid) return;
			lay.Clear();
			if (fresh[0]) lay.Blit(pictures[0], BuiltinRenderTextureType.CameraTarget, over[0]);
			if (fresh[1]) { over[1].color = new Color(1, 1, 1, helmet); lay.Blit(pictures[1], BuiltinRenderTextureType.CameraTarget, over[1]); }
			main.AddCommandBuffer(CameraEvent.AfterForwardAlpha, lay); // after everything in the world, before the effects
			laid = true;
		}
		void After(Camera c) { if (c == main) Lift(); }
		void Lift() { if (laid && main != null) main.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, lay); laid = false; }
	}
}
