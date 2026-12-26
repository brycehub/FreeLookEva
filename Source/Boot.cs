// FreeLookEva: go outside with FreeIva's controls.
// Inside, FreeIva moves you. Outside, this turns the same keys and the same mouse look into what KSP's own EVA code
// expects, so walking, hopping, ladders, the jetpack and its fuel all stay KSP's.

using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

[assembly: AssemblyTitle("FreeLookEva")]
[assembly: AssemblyVersion(FreeLookEva.Boot.Version + ".0")]
[assembly: KSPAssembly("FreeLookEva", 0, 3, 2)]
[assembly: KSPAssemblyDependency("FreeIva", 0, 2, 0)]

namespace FreeLookEva
{
	[KSPAddon(KSPAddon.Startup.MainMenu, true)]
	public class Boot : MonoBehaviour
	{
		public const string Version = "0.3.2";
		static Harmony harmony;

		void Start()
		{
			if (AssemblyLoader.loadedAssemblies.Any(a => a.assembly.GetName().Name == "ThroughTheEyes"))
				StayOff("ThroughTheEyes and FreeLookEva both do first person EVA", "ThroughTheEyes");
			else if (AssemblyLoader.loadedAssemblies.Any(a => a.assembly.GetName().Name == "FreeBuildEVA" && a.assembly.GetName().Version < new Version(0, 3)))
				StayOff("This FreeBuildEVA has the same first person EVA built in", "FreeBuildEVA");
			else Go();
		}

		/// <summary>Both would fight over the camera.</summary>
		static void StayOff(string why, string folder)
		{
			Debug.LogWarning("[FreeLookEva] " + why + ", so FreeLookEva stays off.");
			PopupDialog.SpawnPopupDialog(new Vector2(.5f, .5f), new Vector2(.5f, .5f), "FreeLookEva", "FreeLookEva",
				why + ", so FreeLookEva is off.\nRemove the " + folder + " folder from GameData to use it.", "OK", false, HighLogic.UISkin);
		}

		public static void Go()
		{
			if (harmony != null) return;
			harmony = new Harmony("FreeLookEva");
			harmony.PatchAll(Assembly.GetExecutingAssembly());
			Debug.Log("[FreeLookEva] " + Version + " ready");
		}

		public static void Stop() // for swapping in a new build while testing
		{
			if (harmony != null) harmony.UnpatchAll(harmony.Id);
			harmony = null;
		}
	}
}
