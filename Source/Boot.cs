// FreeBuildEVA: go outside with FreeIva's controls.
// Inside, FreeIva moves you. Outside, this turns the same keys and the same mouse look into what KSP's own EVA code
// expects, so walking, hopping, ladders, the jetpack and its fuel all stay KSP's.

using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

[assembly: AssemblyTitle("FreeBuildEVA")]
[assembly: AssemblyVersion(FreeBuildEVA.Boot.Version + ".0")]
[assembly: KSPAssembly("FreeBuildEVA", 0, 2, 2)]
[assembly: KSPAssemblyDependency("FreeIva", 0, 2, 0)]

namespace FreeBuildEVA
{
	[KSPAddon(KSPAddon.Startup.MainMenu, true)]
	public class Boot : MonoBehaviour
	{
		public const string Version = "0.2.2";
		static Harmony harmony;

		void Start()
		{
			if (AssemblyLoader.loadedAssemblies.Any(a => a.assembly.GetName().Name == "ThroughTheEyes"))
			{
				// both would fight over the camera
				Debug.LogWarning("[FreeBuildEVA] ThroughTheEyes is installed, which also does first person EVA. FreeBuildEVA stays off.");
				PopupDialog.SpawnPopupDialog(new Vector2(.5f, .5f), new Vector2(.5f, .5f), "FreeBuildEVA", "FreeBuildEVA",
					"ThroughTheEyes and FreeBuildEVA both do first person EVA, so FreeBuildEVA is off.\nRemove the ThroughTheEyes folder from GameData to use it.", "OK", false, HighLogic.UISkin);
				return;
			}
			Go();
		}

		public static void Go()
		{
			if (harmony != null) return;
			harmony = new Harmony("FreeBuildEVA");
			harmony.PatchAll(Assembly.GetExecutingAssembly());
			Debug.Log("[FreeBuildEVA] " + Version + " ready");
		}

		public static void Stop() // for swapping in a new build while testing
		{
			if (harmony != null) harmony.UnpatchAll(harmony.Id);
			harmony = null;
		}
	}
}
