using KSP.UI;
using UnityEngine;

namespace FreeBuildEVA
{
	/// <summary>A small cross in the middle of the view: what a right-click or F is aimed at.</summary>
	static class Crosshair
	{
		const int Size = 19, Middle = Size / 2, Gap = 2, Arm = 7;
		static Texture2D cross;

		public static void Draw()
		{
			if (Event.current.type != EventType.Repaint || (UIMasterController.Instance != null && !UIMasterController.Instance.IsUIShowing)) return; // F2 hides it too
			if (cross == null) cross = Make();
			int size = Size * Mathf.Max(1, Mathf.RoundToInt(Screen.height / 1080f * GameSettings.UI_SCALE)); // whole pixels stay sharp
			GUI.DrawTexture(new Rect((Screen.width - size) / 2, (Screen.height - size) / 2, size, size), cross);
		}

		static bool Line(int x, int y)
		{
			int across = Mathf.Abs(x - Middle), down = Mathf.Abs(y - Middle);
			return (across == 0 && down >= Gap && down <= Arm) || (down == 0 && across >= Gap && across <= Arm) || (across == 0 && down == 0);
		}

		static Texture2D Make()
		{
			var t = new Texture2D(Size, Size, TextureFormat.ARGB32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
			for (int x = 0; x < Size; ++x) for (int y = 0; y < Size; ++y)
			{
				bool edge = false; // dark around it, so it shows on snow and clouds too
				for (int i = -1; i <= 1; ++i) for (int j = -1; j <= 1; ++j) edge |= Line(x + i, y + j);
				t.SetPixel(x, y, Line(x, y) ? new Color(1, 1, 1, .9f) : edge ? new Color(0, 0, 0, .45f) : Color.clear);
			}
			t.Apply();
			return t;
		}
	}
}
