using System.Collections.Generic;
using UnityEngine;
using Theirs = FreeIva.Settings;

namespace FreeBuildEVA
{
	/// <summary>FreeIva's keys, read the way KSP reads its own: nothing while something else has the keyboard.</summary>
	public static class Keys
	{
		static readonly Dictionary<KeyCode, KeyBinding> bindings = new Dictionary<KeyCode, KeyBinding>();
		static KeyBinding Key(KeyCode code)
		{
			KeyBinding b;
			if (!bindings.TryGetValue(code, out b)) bindings[code] = b = new KeyBinding(code, ControlTypes.EVA_INPUT);
			return b;
		}

		public static bool Free { get { return InputLockManager.IsUnlocked(ControlTypes.EVA_INPUT) && !FlightDriver.Pause; } }

		static float Axis(KeyCode plus, KeyCode minus) { return (Key(plus).GetKey() ? 1 : 0) - (Key(minus).GetKey() ? 1 : 0); }

		/// <summary>x right, y up, z forward</summary>
		public static Vector3 Move
		{
			get
			{
				if (!Free) return Vector3.zero;
				var stick = new Vector3(GameSettings.axis_EVA_translate_x.GetAxis(), GameSettings.axis_EVA_translate_y.GetAxis(), GameSettings.axis_EVA_translate_z.GetAxis());
				return Vector3.ClampMagnitude(stick + new Vector3(Axis(Theirs.RightKey, Theirs.LeftKey), Axis(Theirs.UpKey, Theirs.DownKey), Axis(Theirs.ForwardKey, Theirs.BackwardKey)), 1);
			}
		}

		public static float Roll { get { return Free ? Axis(Theirs.RollCCWKey, Theirs.RollCWKey) : 0; } }
		public static bool HatchDown { get { return Free && Key(Theirs.OpenHatchKey).GetKeyDown(); } }
		public static bool SeatDown { get { return Free && Key(Theirs.UnbuckleKey).GetKeyDown(); } }

		// KSP's EVA code asks these for the keys. While you're in first person they are FreeIva's.
		static KeyBinding theirUse, theirJump, theirRun;
		static bool swapped;

		public static void Swap(bool hatchInView, bool onLadder)
		{
			if (swapped) return;
			theirUse = GameSettings.EVA_Use; theirJump = GameSettings.EVA_Jump; theirRun = GameSettings.EVA_Run;
			GameSettings.EVA_Use = Key(hatchInView ? KeyCode.None : Theirs.OpenHatchKey); // the hatch comes before the ladder next to it
			GameSettings.EVA_Jump = Key(Theirs.JumpKey);
			if (onLadder) GameSettings.EVA_Run = Key(KeyCode.None); // up in FreeIva, "lean" in KSP
			swapped = true;
		}

		public static void SwapBack()
		{
			if (!swapped) return;
			GameSettings.EVA_Use = theirUse; GameSettings.EVA_Jump = theirJump; GameSettings.EVA_Run = theirRun;
			swapped = false;
		}
	}
}
