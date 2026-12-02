using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// custom/wiring.lua and custom/remoteupload.lua on <see cref="GameScene"/>: P carries a freezer (inputs Activate, Disable Collisions), V a button
/// (output Out, input Set), F (Eve's) a button, X (Eve's, "%mine%" makes it Bob's) another expression2 chip. Expected: S; with a "?" the text is
/// produced from what the fakes saw: S, then the freezer's Activate wire, its linked props and the chip X's state.
/// </summary>
public class WiringLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number entity:createWire(entity ent2, string inputname, string outputname)", "S = \"\"+P:createWire(V, \"Activate\", \"Out\")", "1|gmod_wire_button.Out cable/rope w=0 c=255,255,255|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname)", "S = \"\"+P:createWire(V, \"Activate\", \"Out\") + P:createWire(V, \"Activate\", \"Out\")", "10|gmod_wire_button.Out cable/rope w=0 c=255,255,255|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname)", "S = \"\"+P:createWire(V, \"Nope\", \"Out\") + P:createWire(V, \"Activate\", \"Nope\") + P:createWire(V, \"\", \"Out\") + P:createWire(F, \"Activate\", \"Out\") + P:createWire(N, \"Activate\", \"Out\")", "00000|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname)", "S = \"\"+F:createWire(P, \"Set\", \"Out\")", "0|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname, width, vector color, string mat)", "S = \"\"+P:createWire(V, \"Activate\", \"Out\", 3, vec(1,2,3), \"cable/xbeam\")", "1|gmod_wire_button.Out cable/xbeam w=3 c=1,2,3|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname, width, vector color, string mat)", "S = \"\"+P:createWire(V, \"Activate\", \"Out\", 3, vec(1,2,3), \"hydra\")", "1|gmod_wire_button.Out cable/hydra w=3 c=1,2,3|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname, width, vector color, string mat)", "S = \"\"+P:createWire(V, \"Activate\", \"Out\", 3, vec(1,2,3), \"arrowire2\")", "1|gmod_wire_button.Out arrowire/arrowire2 w=3 c=1,2,3|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname, width, vector color, string mat)", "S = \"\"+P:createWire(V, \"Activate\", \"Out\", 3, vec(1,2,3), \"bogus\")", "0|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname, width, vector color, string mat)", "!S = \"\"+P:createWire(N, \"Activate\", \"Out\", 3, vec(1,2,3), \"rope\")", "error: One or more invalid entities in createWire!" },
		{ "number entity:createWire(entity ent2, string inputname, string outputname, width, vector color, string mat)", "!S = \"\"+P:createWire(F, \"Activate\", \"Out\", 3, vec(1,2,3), \"rope\")", "error: You do not own one or more of these entities!" },
		{ "number entity:deleteWire(string inputname)", "P:createWire(V, \"Activate\", \"Out\") S = \"\"+P:deleteWire(\"Activate\")", "1|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:deleteWire(string inputname)", "!P:deleteWire(\"Activate\")", "error: Invalid inputname!" },
		{ "number entity:deleteWire(string inputname)", "!N:deleteWire(\"Activate\")", "error: Invalid entity!" },
		{ "number entity:deleteWire(string inputname)", "!F:deleteWire(\"Set\")", "error: You do not own this entity!" },
		{ "array entity:getWireInputs()", "S = P:getWireInputs():concat(\",\")", "Activate,Disable Collisions|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "array entity:getWireInputs()", "!N:getWireInputs()", "error: Invalid entity!" },
		{ "array entity:getWireOutputs()", "S = V:getWireOutputs():concat(\",\")", "Out|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "array entity:getWireOutputs()", "S = \"\"+B:getWireOutputs():count()", "0|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "array entity:getWireOutputs()", "!F:getWireOutputs()", "error: You do not own this entity!" },
		{ "wirelink entity:wirelink()", "S = \"\"+P:wirelink():entity():id()", "21|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "wirelink entity:wirelink()", "S = \"\"+B:wirelink():entity():id()", "0|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "wirelink entity:wirelink()", "!F:wirelink()", "error: You do not own this entity!" },
		{ "wirelink entity:createWirelink()", "S = \"\"+V:createWirelink():entity():id() + V:getWireOutputs():concat(\",\")", "25Out,wirelink|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "wirelink entity:createWirelink()", "!N:createWirelink()", "error: Invalid entity!" },
		{ "number entity:linkTo(entity ent2)", "S = \"\"+P:linkTo(V) + P:linkTo(V)", "10|unwired|marks=1|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:linkTo(entity ent2)", "!V:linkTo(P)", "error: Entity can't be linked" },
		{ "number entity:linkTo(entity ent2)", "!P:linkTo(F)", "error: You do not own this entity" },
		{ "number entity:unlinkFrom(entity ent2)", "P:linkTo(V) S = \"\"+P:unlinkFrom(V) + P:unlinkFrom(V)", "10|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "number entity:unlinkFrom(entity ent2)", "!V:unlinkFrom(P)", "error: Entity can't be unlinked" },
		{ "void entity:clearLinks()", "P:linkTo(V) P:clearLinks() S = \"\"+P:unlinkFrom(V)", "0|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "void entity:clearLinks()", "!V:clearLinks()", "error: Entity links cannot be cleared!" },
		{ "void entity:clearLinks()", "!N:clearLinks()", "error: Invalid Entity!" },
		{ "void entity:remoteUpload( string filepath )", "%mine%X:remoteUpload(\"a/b.txt\") S = \"\"", "|unwired|marks=0|uploads=26:a/b.txt|other=@name Other/print(1)|inc=" },
		{ "void entity:remoteUpload( string filepath )", "%mine%X:remoteUpload(\"a.txt\") X:remoteUpload(\"b.txt\") S = \"\"", "|unwired|marks=0|uploads=26:a.txt|other=@name Other/print(1)|inc=" },
		{ "void entity:remoteUpload( string filepath )", "!V:remoteUpload(\"a.txt\")", "error: Cannot remoteSetCode non-expression2 chips!" },
		{ "void entity:remoteUpload( string filepath )", "!N:remoteUpload(\"a.txt\")", "error: Invalid entity!" },
		{ "void entity:remoteUpload( string filepath )", "!X:remoteUpload(\"a.txt\")", "error: You do not own this chip!" },
		{ "void entity:remoteSetCode( string code )", "%mine%X:remoteSetCode(\"@name Remote\\nprint(1)\") S = \"\"", "|unwired|marks=0|uploads=|other=@name Remote/print(1)|inc=" },
		{ "void entity:remoteSetCode( string code )", "%mine%X:remoteSetCode(\"a\") X:remoteSetCode(\"b\") S = \"\"", "|unwired|marks=0|uploads=|other=a|inc=" },
		{ "void entity:remoteSetCode( string main, table includes )", "%mine%X:remoteSetCode(\"@name R\\n#include \\\"inc\\\"\", table(\"inc\" = \"# hi\")) S = \"\"", "|unwired|marks=0|uploads=|other=@name R/#include \"inc\"|inc=inc:# hi" },
		{ "void entity:remoteSetCode( string main, table includes )", "!%mine%X:remoteSetCode(\"x\", table(\"inc\" = 5))", "error: Non-string value given to remoteSetCode" },
		{ "string getCode()", "S = getCode():left(5)", "@inpu|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
		{ "table getCodeIncludes()", "local T = getCodeIncludes() S = \"\"+T:count()", "0|unwired|marks=0|uploads=|other=@name Other/print(1)|inc=" },
	};

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		string original = code;
		var sc = new GameScene();
		var fz = new WireFreezer( sc.Wire );
		var btn = new WireEntDevice( sc.Wire, "gmod_wire_button" );
		var btnF = new WireEntDevice( sc.Wire, "gmod_wire_button" );
		var other = new E2Chip( sc.Wire ) { Owner = sc.Eve };
		other.Setup( "@name Other\nprint(1)" );
		sc.World.AttachWireNode( fz, sc.Prop );
		sc.World.AttachWireNode( btn, sc.Npc );
		sc.World.AttachWireNode( btnF, sc.EveProp );
		sc.World.AttachWireNode( other, sc.EveNpc );
		WireEntHost.For( sc.Wire ).Flush(); // the buttons' translated entities stand on their engine entities
		if ( code.Contains( "%mine%" ) ) { sc.EveNpc.Owner = sc.Bob; code = code.Replace( "%mine%", "" ); }
		string got = sc.Run( code, () => sc.Wire.Timers.Run() );
		if ( expected.Contains( "|marks=" ) )
		{
			var link = fz.Inputs!["Activate"];
			got += "|" + (link.Src == null ? "unwired" : link.Src.ClassName + "." + link.SrcId + " " + link.Material + " w=" + link.Width + " c=" + link.Color.R + "," + link.Color.G + "," + link.Color.B)
				+ "|marks=" + fz.Marks.Count + "|uploads=" + string.Join( ",", sc.World.Uploads ) + "|other=" + other.Original!.Replace( "\n", "/" )
				+ "|inc=" + string.Join( ",", other.IncludeFiles.Select( kv => kv.Key + ":" + kv.Value ) );
		}
		if ( Environment.GetEnvironmentVariable( "CC_REGEN" ) != null )
			System.IO.File.AppendAllText( "/tmp/cc_actual.tsv", signature + "\t" + original + "\t" + got.Replace( "\n", " " ) + "\n" );
		Assert.Equal( expected, got );
		_ = signature;
	}
}
