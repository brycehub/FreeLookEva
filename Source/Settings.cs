using System;

namespace FreeLookEva
{
	public enum Start { FromInside, Always, Never }

	public class Settings
	{
		public Start FirstPerson = Start.FromInside;
		public bool Sas = true;
		public bool JetpackInSpace = true;
		public bool Tumble = true, Body = true, Helmet = true;

		public static Settings Load()
		{
			var s = new Settings();
			foreach (var node in GameDatabase.Instance.GetConfigNodes("FREELOOKEVA"))
			{
				node.TryGetEnum("firstPerson", ref s.FirstPerson, s.FirstPerson);
				node.TryGetValue("sas", ref s.Sas);
				node.TryGetValue("jetpackInSpace", ref s.JetpackInSpace);
				node.TryGetValue("tumble", ref s.Tumble);
				node.TryGetValue("body", ref s.Body);
				node.TryGetValue("helmet", ref s.Helmet);
			}
			return s;
		}
	}
}
