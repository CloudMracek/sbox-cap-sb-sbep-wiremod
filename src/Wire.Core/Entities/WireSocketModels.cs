using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>list.Get("Wire_Socket_Models") (filled by wire/sh_modelplug.lua, Wiremod/ShModelplug.cs): socket model -> its plug model, the link position (local to the socket) and the angle the tools add.</summary>
public static class WireSocketModels
{
	public sealed record Entry( string Plug, Vec3 Pos, Ang Ang );
	public static IReadOnlyDictionary<string, Entry> Models
	{
		get
		{
			var r = new Dictionary<string, Entry>();
			foreach ( var (k, v) in Wire.Gmod.list.Get( "Wire_Socket_Models" ) )
			{
				var d = (Dictionary<string, object?>)v!;
				r[k] = new Entry( (string)d["plug"]!, (Vec3)d["pos"]!, (Ang)d["ang"]! );
			}
			return r;
		}
	}
}
