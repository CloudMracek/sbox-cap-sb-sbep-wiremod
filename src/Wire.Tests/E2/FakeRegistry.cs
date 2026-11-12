using System.Collections.Generic;
using Wire.E2;

namespace Wire.Tests.E2;

/// <summary>Stands in for wire_expression_types / wire_expression2_funcs with the stock types.</summary>
public sealed class FakeRegistry : IE2Registry
{
	static readonly Dictionary<string, string> Types = new()
	{
		["NORMAL"] = "n", ["STRING"] = "s", ["ENTITY"] = "e", ["VECTOR"] = "v", ["VECTOR2"] = "xv2", ["VECTOR4"] = "xv4",
		["ANGLE"] = "a", ["TABLE"] = "t", ["ARRAY"] = "r", ["QUATERNION"] = "q", ["COMPLEX"] = "c", ["MATRIX"] = "m",
		["MATRIX2"] = "xm2", ["MATRIX4"] = "xm4", ["WIRELINK"] = "xwl", ["RANGER"] = "xrd", ["BONE"] = "b",
		["DAMAGE"] = "xdm", ["EFFECT"] = "xef", ["GTABLE"] = "xgt", ["EGPOBJECT"] = "xeo", ["USERCMD"] = "xuc",
		["MOVEDATA"] = "xmv", ["FUNCTION"] = "f", ["COLLISION"] = "xcd",
	};

	public HashSet<string> Functions { get; } = new() { "print(...)", "pos(e:)", "entity()" };
	public HashSet<string> Models { get; } = new();

	public string? TypeId( string upperName ) => Types.TryGetValue( upperName, out var id ) ? id : null;
	public bool HasFunction( string signature ) => Functions.Contains( signature );
	public bool IsValidModel( string model ) => Models.Contains( model );
}
