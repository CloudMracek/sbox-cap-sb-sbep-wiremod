using System;
using System.Collections.Generic;

namespace Wire.Gmod;

// What the translated lua/entities/gmod_wire_*.lua files need on top of the shim: the NetworkVar accessors (Entity:GetNetworkVar /
// SetNetworkVar / GetNetworkVars / RestoreNetworkVars), Entity:SetPoseParameter, string.format, math.deg / atan2 / acos.

public partial class Entity
{
	readonly Dictionary<string, object?> networkVarValues = new();

	/// <summary>Entity:SetNetworkVar(name, value): the value behind the Set&lt;name&gt; that self:NetworkVar( type, slot, name ) made (GAP: kept by the shim, not sent to clients).</summary>
	public void SetNetworkVar( string name, object? value ) => networkVarValues[name] = value;

	/// <summary>Entity:GetNetworkVar(name, fallback): the value behind Get&lt;name&gt;; before a Set it is the zero value of the type (false, 0, "", NULL ...).</summary>
	public object? GetNetworkVar( string name, object? fallback = null )
	{
		if ( networkVarValues.TryGetValue( name, out var v ) ) return v;
		if ( fallback != null ) return fallback;
		if ( !NetworkVars.TryGetValue( name, out var nv ) ) return null;
		return nv.Type switch
		{
			"Bool" => false,
			"Int" or "Float" or "UInt" => 0.0,
			"String" => "",
			"Vector" => Vec3.Zero,
			"Angle" => Ang.Zero,
			_ => null,
		};
	}

	/// <summary>Entity:GetNetworkVars(): name to value of every declared network var (the duplicator saves it as the DT field of the copy).</summary>
	public Dictionary<string, object?> GetNetworkVars()
	{
		var t = new Dictionary<string, object?>();
		foreach ( var name in NetworkVars.Keys ) t[name] = GetNetworkVar( name );
		return t;
	}

	/// <summary>Entity:RestoreNetworkVars(tab): sets the declared network vars the table names (the duplicator's paste).</summary>
	public void RestoreNetworkVars( IReadOnlyDictionary<string, object?> tab )
	{
		foreach ( var (k, v) in tab )
			if ( NetworkVars.ContainsKey( k ) ) SetNetworkVar( k, v );
	}

	readonly Dictionary<string, double> poseParameters = new();

	/// <summary>Entity:SetPoseParameter(name, value) (CLIENT). GAP: the shim keeps the value; the engine layer does not pose the model by it yet.</summary>
	public void SetPoseParameter( string name, double value ) => poseParameters[name] = value;

	/// <summary>Entity:GetPoseParameter(name): the value SetPoseParameter gave (0 before).</summary>
	public double GetPoseParameter( string name ) => poseParameters.TryGetValue( name, out var v ) ? v : 0;
}

public static partial class gmstring
{
	/// <summary>string.format(fmt, ...) of LuaJIT.</summary>
	public static string format( string fmt, params object?[] args ) => Wire.Gates.G.Fmt( fmt, args );
}

public static partial class math
{
	public static double deg( double rad ) => rad * 180.0 / Math.PI;
	public static double atan2( double y, double x ) => Math.Atan2( y, x );
	public static double acos( double x ) => Math.Acos( x );
}
