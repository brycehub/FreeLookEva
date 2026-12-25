using System;
using System.Reflection.Emit;
using HarmonyLib;

namespace FreeBuildEVA
{
	/// <summary>Reads and writes a field that isn't public, without the cost of reflection.</summary>
	public class Field<TOwner, T> where TOwner : class
	{
		readonly Func<TOwner, T> get;
		readonly Action<TOwner, T> set;

		public Field(string name)
		{
			var field = AccessTools.Field(typeof(TOwner), name);
			if (field == null) throw new MissingFieldException(typeof(TOwner).Name, name);
			var g = new DynamicMethod("get " + name, typeof(T), new[] { typeof(TOwner) }, typeof(TOwner), true);
			var il = g.GetILGenerator();
			il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, field); il.Emit(OpCodes.Ret);
			get = (Func<TOwner, T>)g.CreateDelegate(typeof(Func<TOwner, T>));
			var s = new DynamicMethod("set " + name, null, new[] { typeof(TOwner), typeof(T) }, typeof(TOwner), true);
			il = s.GetILGenerator();
			il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Stfld, field); il.Emit(OpCodes.Ret);
			set = (Action<TOwner, T>)s.CreateDelegate(typeof(Action<TOwner, T>));
		}

		public T this[TOwner o] { get { return get(o); } set { set(o, value); } }
	}
}
