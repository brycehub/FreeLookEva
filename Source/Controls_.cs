using FreeIva;
using KSP.Localization;
using UnityEngine;
using Theirs = FreeIva.Settings;

namespace FreeBuildEVA
{
	/// <summary>FreeIva's box with the controls, for outside. It's there when FreeIva's is, and closing one for good closes both.</summary>
	static class Controls_
	{
		static Rect at = new Rect(Screen.width * .75f, Screen.height * .1f, 10, 10);
		static uint closedFor;
		static int lines, linesBefore;

		public static void Draw(View view)
		{
			if (!Theirs.ShowTutorial || Theirs.TutorialWasClosedForever || closedFor == view.Kerbal.part.flightID) return;
			if (lines != linesBefore) { at.height = 10; linesBefore = lines; } // it grows by itself, but never shrinks
			at = GUILayout.Window(0x46424556, at, id => Window(view), "FreeBuildEVA " + Boot.Version, GUILayout.Width(250));
		}

		static void Line(string text, object key) { ++count; GuiUtils.label(Localizer.Format(text), key); }
		static int count;

		static void Window(View view)
		{
			var k = view.Kerbal;
			if (k == null) return;
			count = 0;
			bool ladder = Eva.OnLadder[k], ground = !ladder && Eva.OnGround(k);
			GUILayout.BeginVertical();
			Line("#FreeIVA_Tutorial_MouseLook", "Right Click");
			if (ladder)
			{
				Line("#FreeIVA_Tutorial_MoveUp", Theirs.UpKey);
				Line("#FreeIVA_Tutorial_MoveDown", Theirs.DownKey);
				Line("#FreeIVA_Tutorial_ReleaseLadder", Theirs.JumpKey);
			}
			else
			{
				Line("#FreeIVA_Tutorial_Forward", Theirs.ForwardKey);
				Line("#FreeIVA_Tutorial_Backward", Theirs.BackwardKey);
				Line("#FreeIVA_Tutorial_StrafeLeft", Theirs.LeftKey);
				Line("#FreeIVA_Tutorial_StrafeRight", Theirs.RightKey);
				if (!ground || k.JetpackDeployed) Line("#FreeIVA_Tutorial_MoveUp", Theirs.UpKey);
				if (!ground) Line("#FreeIVA_Tutorial_MoveDown", Theirs.DownKey);
				if (ground) { Line("#FreeIVA_Tutorial_Jump", Theirs.JumpKey); if (!k.JetpackDeployed) Line("Run", GameSettings.EVA_Run.primary); }
				if (!view.Level) { Line("#FreeIVA_Tutorial_RollCCW", Theirs.RollCCWKey); Line("#FreeIVA_Tutorial_RollCW", Theirs.RollCWKey); }
			}
			Line("Hatch, ladder", Theirs.OpenHatchKey);
			if (k.HasJetpack) { Line("Jetpack (RCS)", GameSettings.EVA_TogglePack.primary); Line("SAS", GameSettings.SAS_TOGGLE.primary); }
			Line("Outside view", GameSettings.CAMERA_MODE.primary);
			if (Event.current.type == EventType.Repaint) lines = count;
			GUILayout.BeginHorizontal();
			if (GUILayout.Button(Localizer.Format("#FreeIVA_Tutorial_Close"))) closedFor = k.part.flightID;
			if (GUILayout.Button(Localizer.Format("#FreeIVA_Tutorial_CloseForever"))) { Theirs.ShowTutorial = false; Theirs.TutorialWasClosedForever = true; }
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			GUI.DragWindow();
		}
	}
}
