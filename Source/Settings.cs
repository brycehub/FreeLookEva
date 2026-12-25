using System;

namespace FreeBuildEVA
{
	public enum Start { FromInside, Always, Never }

	public class Settings
	{
		public Start FirstPerson = Start.FromInside;
		public bool Sas = true;
		public bool JetpackInSpace = true;
		public bool Crosshair = true;

		public static Settings Load()
		{
			var s = new Settings();
			foreach (var node in GameDatabase.Instance.GetConfigNodes("FREEBUILDEVA"))
			{
				node.TryGetEnum("firstPerson", ref s.FirstPerson, s.FirstPerson);
				node.TryGetValue("sas", ref s.Sas);
				node.TryGetValue("jetpackInSpace", ref s.JetpackInSpace);
				node.TryGetValue("crosshair", ref s.Crosshair);
			}
			return s;
		}
	}
}
