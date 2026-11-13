using System.Collections.Generic;
using Wire.E2;
using Wire.Gates;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/wirelink.lua. W is a node with inputs In (number), Vec (vector), Str (string), X, Y, Z (numbers) and outputs
/// Out = 5, Name = "hi", X, Y, Z = 1, 2, 3, Pos = vec(4, 5, 6); memory 10..12 = 7, 8, 9 and 40..42 = "AB\0" with cells
/// 0..1999 writable. It is owned by Bob (the chip's owner). Code prefixes: '-' makes Eve its owner, 'm' takes the memory
/// away (no ReadCell / WriteCell), 'r' makes the memory read-only. The result is S.
/// </summary>
public class WirelinkLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number operator_is(wirelink this)", "if (W) { S = \"y\" } else { S = \"n\" }", "y" },
		{ "number operator_is(wirelink this)", "-if (W) { S = \"y\" } else { S = \"n\" }", "n" },
		{ "number operator_is(wirelink this)", "local X = nowirelink() if (X) { S = \"y\" } else { S = \"n\" }", "n" },
		{ "number wirelink:isHiSpeed()", "S = \"\" + W:isHiSpeed()", "1" },
		{ "number wirelink:isHiSpeed()", "mS = \"\" + W:isHiSpeed()", "0" },
		{ "number wirelink:isHiSpeed()", "-S = \"\" + W:isHiSpeed()", "0" },
		{ "entity wirelink:entity()", "S = \"\" + W:entity():isValid() + \"/\" + nowirelink():entity():isValid()", "1/0" },
		{ "number wirelink:hasInput(string portname)", "S = \"\" + W:hasInput(\"In\") + W:hasInput(\"Nope\") + W:hasOutput(\"Out\") + W:hasOutput(\"In\")", "1010" },
		{ "number wirelink:hasOutput(string portname)", "-S = \"\" + W:hasOutput(\"Out\")", "0" },
		{ "vector wirelink:xyz()", "local V = W:xyz() S = \"\" + V:x() + V:y() + V:z()", "123" },
		{ "vector wirelink:xyz()", "-local V = W:xyz() S = \"\" + V:x() + V:y() + V:z()", "000" },
		{ "void wirelink:setXyz(vector value)", "W:setXyz(vec(1, 2, 3)) S = \"ok\"", "ok" },
		{ "wirelink wirelink()", "S = \"\" + wirelink():hasOutput(\"S\") + wirelink():isHiSpeed()", "11" },
		{ "wirelink nowirelink()", "S = \"\" + nowirelink():hasInput(\"In\")", "0" },
		{ "array wirelink:inputs()", "S = W:inputs():concat(\",\")", "In,Vec,Str,X,Y,Z" },
		{ "array wirelink:inputs()", "-S = \"\" + W:inputs():count()", "0" },
		{ "array wirelink:outputs()", "S = W:outputs():concat(\",\")", "Out,Name,X,Y,Z,Pos" },
		{ "string wirelink:inputType(string Input)", "S = W:inputType(\"In\") + W:inputType(\"Vec\") + \"|\" + W:inputType(\"Zz\")", "numbervector|" },
		{ "string wirelink:outputType(string Output)", "S = W:outputType(\"Name\") + \"|\" + W:outputType(\"Out\") + \"|\" + W:outputType(\"Zz\")", "string|number|" },
		{ "number wirelink:writeCell(address, value)", "S = \"\" + W:writeCell(3, 42) + W:readCell(3)", "142" },
		{ "number wirelink:writeCell(address, value)", "S = \"\" + W:writeCell(2000, 1) + W:writeCell(-1, 1)", "00" },
		{ "number wirelink:writeCell(address, value)", "rS = \"\" + W:writeCell(3, 42) + W:readCell(3)", "00" },
		{ "number wirelink:readCell(address)", "S = \"\" + W:readCell(10) + W:readCell(11) + W:readCell(99)", "780" },
		{ "array wirelink:readArray(start, size)", "S = W:readArray(10, 3):concat(\",\")", "7,8,9" },
		{ "array wirelink:readArray(start, size)", "S = W:readArray(11, 4):concat(\",\")", "8,9" },
		{ "array wirelink:readArray(start, size)", "S = \"\" + W:readArray(10, -1):count() + W:readArray(10, 0):count() + W:readArray(10, 0/0):count()", "000" },
		{ "array wirelink:readArray(start, size)", "-S = \"\" + W:readArray(10, 3):count()", "0" },
		{ "number wirelink:writeString(address, string data)", "S = \"\" + W:writeString(50, \"abc\") + \",\" + W[50] + W[51] + W[52] + W[53]", "54,9798990" },
		{ "number wirelink:writeString(address, string data)", "S = \"\" + W:writeString(1998, \"abcd\")", "0" },
		{ "string wirelink:readString(address)", "S = W:readString(40) + \"|\" + W:readString(60)", "AB|" },
		{ "number wirelink:writeArray(address, array data)", "S = \"\" + W:writeArray(60, array(1, 2)) + \",\" + W[60] + \",\" + W[61] + \",\" + W[62]", "63,1,2,0" },
		{ "number wirelink:writeArray(address, array data)", "S = \"\" + W:writeArray(60, array(1, \"ab\")) + \",\" + W[61] + \",\" + W[63] + \",\" + W[64] + \",\" + W[65]", "66,63,97,98,0" },
		{ "number wirelink:writeArray(address, array data)", "S = \"\" + W:writeArray(60, array(vec(1, 2, 3))) + \",\" + W[60] + \",\" + W[62] + W[63] + W[64]", "66,62,123" },
		{ "number wirelink:writeArray(address, array data)", "local M = matrix2(1, 2, 3, 4) local A = array(M, M) S = \"\" + W:writeArray(60, A) + \",\" + W[60] + \",\" + W[61] + \",\" + W[63] + \",\" + W[66]", "68,63,63,1,4" },
		{ "number wirelink:writeArray(address, array data)", "S = \"\" + W:writeArray(1999, array(1, 2))", "0" },
		{ "number wirelink:writeTable(address, table data )", "S = \"\" + W:writeTable(60, table(1, 2)) + \",\" + W[60] + \",\" + W[61] + \",\" + W[62]", "63,1,2,0" },
		{ "number wirelink:writeArraySimple(address, array data)", "S = \"\" + W:writeArraySimple(70, array(1, \"x\", 3)) + \",\" + W[70] + \",\" + W[71] + \",\" + W[72]", "2,1,0,3" },
		{ "number wirelink:writeTableSimple(address, table data)", "S = \"\" + W:writeTableSimple(80, table(1, 2)) + \",\" + W[80] + \",\" + W[81]", "2,1,2" },
		{ "number wirelink:writeTableSimple(address, table data)", "-S = \"\" + W:writeTableSimple(80, table(1, 2))", "0" },
		{ "number wirelink:writeCell(address, value)", "W[3] = 5 S = \"\" + W[3] + W[10]", "57" },
		{ "number wirelink:readCell(address)", "-S = \"\" + W[10] + W:readCell(10)", "00" },
		{ "array wirelink:readArray(start, size)", "W[20, vector] = vec(1, 2, 3) local V = W[20, vector] S = \"\" + V:x() + V:y() + V:z() + W[22]", "1233" },
		{ "number wirelink:readCell(address)", "W[30, string] = \"Hi\" S = W[30, string] + W:readString(30) + W[40, string]", "HiHiAB" },
		{ "void wirelink:setXyz(vector value)", "S = \"\" + W[\"Out\", number] + W[\"Name\", string] + W[\"Out\", string] + W[\"Nope\", number] + W:number(\"Out\") + W:string(\"Name\") + W:vector(\"Pos\"):z()", "5hi05hi6" },
		{ "void wirelink:setXyz(vector value)", "-S = \"\" + W[\"Out\", number] + W[\"Name\", string]", "0" },
		{ "void hispeedReturnValue(number value)", "hispeedReturnValue(1) S = \"ok\"", "ok" },
		{ "void hispeedSetError(number value)", "hispeedSetError(1) hispeedSetError(0) S = \"ok\"", "ok" },
		{ "void wirelink:writeString(string text, x, y)", "W:writeString(\"Hi\", 0, 0) S = \"\" + W[0] + \",\" + W[1] + \",\" + W[2] + \",\" + W[3]", "72,999,105,999" },
		{ "void wirelink:writeString(string text, x, y, textcolor)", "W:writeString(\"A\", 1, 2, 5) S = \"\" + W[122] + \",\" + W[123]", "65,5" },
		{ "void wirelink:writeString(string text, x, y, textcolor, bgcolor)", "W:writeString(\"A\", 0, 0, 5, 7) S = \"\" + W[1]", "7005" },
		{ "void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeString(\"A\", 1, 2, 5, 7, 1) S = \"\" + W[122] + \",\" + W[123]", "65,1007005" },
		{ "void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeString(\"A\", 0, 0, 5000, -3, 9) S = \"\" + W[1]", "1000999" },
		{ "void wirelink:writeString(string text, x, y, vector textcolor) = e2function void wirelink:writeString(string text, x, y, textcolor)", "W:writeString(\"A\", 0, 0, vec(56, 0, 280)) S = \"\" + W[1]", "209" },
		{ "void wirelink:writeString(string text, x, y, textcolor, vector bgcolor) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor)", "W:writeString(\"A\", 0, 0, 1, vec(28, 28, 28)) S = \"\" + W[1]", "111001" },
		{ "void wirelink:writeString(string text, x, y, vector textcolor, bgcolor) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor)", "W:writeString(\"A\", 0, 0, vec(0, 28, 56), 2) S = \"\" + W[1]", "2012" },
		{ "void wirelink:writeString(string text, x, y, vector textcolor, vector bgcolor) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor)", "W:writeString(\"A\", 0, 0, vec(28, 0, 0), vec(0, 0, 56)) S = \"\" + W[1]", "2100" },
		{ "void wirelink:writeString(string text, x, y, textcolor, vector bgcolor, flash) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeString(\"A\", 0, 0, 1, vec(28, 28, 28), 1) S = \"\" + W[1]", "1111001" },
		{ "void wirelink:writeString(string text, x, y, vector textcolor, bgcolor, flash) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeString(\"A\", 0, 0, vec(28, 28, 28), 2, 1) S = \"\" + W[1]", "1002111" },
		{ "void wirelink:writeString(string text, x, y, vector textcolor, vector bgcolor, flash) = e2function void wirelink:writeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeString(\"A\", 0, 0, vec(28, 0, 0), vec(0, 28, 0), 5) S = \"\" + W[1]", "1010100" },
		{ "void wirelink:writeString(string text, x, y, vector textcolor) = e2function void wirelink:writeString(string text, x, y, textcolor)", "-W:writeString(\"A\", 0, 0, vec(28, 0, 0)) S = \"\" + W[0]", "0" },
		{ "void wirelink:writeString(string text, x, y)", "W:writeString(\"a\\nb\", 2, 0) S = \"\" + W[4] + \",\" + W[64]", "97,98" },
		{ "void wirelink:writeString(string text, x, y)", "W:writeString(\"ab\", 29, 0) S = \"\" + W[58] + \",\" + W[60]", "97,98" },
		{ "void wirelink:writeString(string text, x, y)", "W:writeString(\"a\", 0, 18) S = \"\" + W[1080]", "0" },
		{ "void wirelink:writeString(string text, x, y)", "W:writeString(\"a\", 0, -1) S = \"\" + W[-60]", "0" },
		{ "void wirelink:writeString(string text, x, y)", "mW:writeString(\"a\", 0, 0) S = \"\" + W[0]", "0" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(\"Hi\", 0, 0) S = \"\" + W[0] + \",\" + W[1] + \",\" + W[2] + \",\" + W[3]", "72,999,105,999" },
		{ "void wirelink:writeUnicodeString(string text, x, y, textcolor)", "W:writeUnicodeString(\"A\", 1, 2, 5) S = \"\" + W[122] + \",\" + W[123]", "65,5" },
		{ "void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor)", "W:writeUnicodeString(\"A\", 0, 0, 5, 7) S = \"\" + W[1]", "7005" },
		{ "void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeUnicodeString(\"A\", 1, 2, 5, 7, 1) S = \"\" + W[122] + \",\" + W[123]", "65,1007005" },
		{ "void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeUnicodeString(\"A\", 0, 0, 5000, -3, 9) S = \"\" + W[1]", "1000999" },
		{ "void wirelink:writeUnicodeString(string text, x, y, vector textcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor)", "W:writeUnicodeString(\"A\", 0, 0, vec(56, 0, 280)) S = \"\" + W[1]", "209" },
		{ "void wirelink:writeUnicodeString(string text, x, y, textcolor, vector bgcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor)", "W:writeUnicodeString(\"A\", 0, 0, 1, vec(28, 28, 28)) S = \"\" + W[1]", "111001" },
		{ "void wirelink:writeUnicodeString(string text, x, y, vector textcolor, bgcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor)", "W:writeUnicodeString(\"A\", 0, 0, vec(0, 28, 56), 2) S = \"\" + W[1]", "2012" },
		{ "void wirelink:writeUnicodeString(string text, x, y, vector textcolor, vector bgcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor)", "W:writeUnicodeString(\"A\", 0, 0, vec(28, 0, 0), vec(0, 0, 56)) S = \"\" + W[1]", "2100" },
		{ "void wirelink:writeUnicodeString(string text, x, y, textcolor, vector bgcolor, flash) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeUnicodeString(\"A\", 0, 0, 1, vec(28, 28, 28), 1) S = \"\" + W[1]", "1111001" },
		{ "void wirelink:writeUnicodeString(string text, x, y, vector textcolor, bgcolor, flash) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeUnicodeString(\"A\", 0, 0, vec(28, 28, 28), 2, 1) S = \"\" + W[1]", "1002111" },
		{ "void wirelink:writeUnicodeString(string text, x, y, vector textcolor, vector bgcolor, flash) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor, bgcolor, flash)", "W:writeUnicodeString(\"A\", 0, 0, vec(28, 0, 0), vec(0, 28, 0), 5) S = \"\" + W[1]", "1010100" },
		{ "void wirelink:writeUnicodeString(string text, x, y, vector textcolor) = e2function void wirelink:writeUnicodeString(string text, x, y, textcolor)", "-W:writeUnicodeString(\"A\", 0, 0, vec(28, 0, 0)) S = \"\" + W[0]", "0" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(\"a\\nb\", 2, 0) S = \"\" + W[4] + \",\" + W[64]", "97,98" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(\"ab\", 29, 0) S = \"\" + W[58] + \",\" + W[60]", "97,98" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(\"a\", 0, 18) S = \"\" + W[1080]", "0" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(\"a\", 0, -1) S = \"\" + W[-60]", "0" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "mW:writeUnicodeString(\"a\", 0, 0) S = \"\" + W[0]", "0" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(toChar(195) + toChar(169), 0, 0) S = \"\" + W[0] + \",\" + W[1]", "233,999" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(toChar(226) + toChar(130) + toChar(172) + \"A\", 0, 0) S = \"\" + W[0] + \",\" + W[2]", "8364,65" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(toChar(240) + toChar(159) + toChar(152) + toChar(128) + \"A\", 0, 0) S = \"\" + W[0] + \",\" + W[2]", "128512,65" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(toChar(226) + \"A\", 0, 0) S = \"\" + W[0] + \",\" + W[2]", "0,0" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(toChar(128) + \"A\", 0, 0) S = \"\" + W[0] + \",\" + W[2]", "0,65" },
		{ "void wirelink:writeUnicodeString(string text, x, y)", "W:writeUnicodeString(\"a\\nb\", 2, 0) S = \"\" + W[4] + \",\" + W[64]", "97,98" },
	};

	sealed class WlNode : WireNode, IWireMemory
	{
		public readonly Dictionary<double, double> Mem = new();
		public bool CanRead = true, CanWrite = true;
		public readonly List<(string Name, object Value)> Triggers = new();
		public WlNode( WireWorld w ) : base( w ) { }
		public bool HasReadCell => CanRead;
		public bool HasWriteCell => CanWrite;
		public double? ReadCell( double address ) => Mem.TryGetValue( address, out var v ) ? v : null;
		public bool WriteCell( double address, double value )
		{
			if ( address < 0 || address >= 2000 ) return false;
			Mem[address] = value;
			return true;
		}
		public override void TriggerInput( string name, object value, OutputIterator? iter ) => Triggers.Add( (name, value) );
	}

	static (GameScene Sc, WlNode Node, E2Chip Chip) Make( ref string code )
	{
		var sc = new GameScene();
		bool foreign = false, noMem = false, readOnly = false;
		int i = 0;
		for ( ; i < code.Length && "-mr".IndexOf( code[i] ) >= 0; i++ )
		{
			if ( code[i] == '-' ) foreign = true;
			else if ( code[i] == 'm' ) noMem = true;
			else readOnly = true;
		}
		code = code.Substring( i );
		if ( foreign ) sc.World.GateOwner = sc.Eve;
		var node = new WlNode( sc.Wire ) { CanRead = !noMem, CanWrite = !noMem && !readOnly };
		WireLib.CreateInputs( node, new[] { "In", "Vec", "Str", "X", "Y", "Z" }, new[] { "NORMAL", "VECTOR", "STRING", "NORMAL", "NORMAL", "NORMAL" } );
		WireLib.CreateOutputs( node, new[] { "Out", "Name", "X", "Y", "Z", "Pos" }, new[] { "NORMAL", "STRING", "NORMAL", "NORMAL", "NORMAL", "VECTOR" } );
		node.Outputs!["Out"].Value = 5.0; node.Outputs["Name"].Value = "hi";
		node.Outputs["X"].Value = 1.0; node.Outputs["Y"].Value = 2.0; node.Outputs["Z"].Value = 3.0;
		node.Outputs["Pos"].Value = new Vec3( 4, 5, 6 );
		node.Mem[10] = 7; node.Mem[11] = 8; node.Mem[12] = 9;
		node.Mem[40] = 65; node.Mem[41] = 66; node.Mem[42] = 0;
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		chip.Setup( "@inputs W:wirelink Q\n@outputs S:string\nif (inputClkName() == \"Q\") {\n" + code + "\n}" );
		Assert.False( chip.HasError, chip.LastError );
		return (sc, node, chip);
	}

	static string Go( string code )
	{
		var (_, node, chip) = Make( ref code );
		WireLib.TriggerInput( chip, "W", node );
		WireLib.TriggerInput( chip, "Q", 1.0 );
		return chip.HasError ? "error: " + GameScene.Message( chip.LastError! ) : (string)chip.GetVar( "S" )!;
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( code ) );
	}

	static WlNode Fire( string code, out E2Chip chip )
	{
		var (_, node, c) = Make( ref code );
		chip = c;
		WireLib.TriggerInput( c, "W", node );
		WireLib.TriggerInput( c, "Q", 1.0 );
		Assert.False( c.HasError, c.LastError );
		return node;
	}

	[Fact]
	public void SettersAreDeferredToAfterTheExecutionAndTheLastWriteWins()
	{
		var node = Fire( "W[\"In\", number] = 3 W:setNumber(\"In\", 4) W[\"Str\", string] = \"a\" W[\"Str\", string] = \"b\" W[\"Vec\", vector] = vec(1, 2, 3)", out _ );
		Assert.Equal( new (string, object)[] { ("In", 4.0), ("Str", "b"), ("Vec", new Vec3( 1, 2, 3 )) }, node.Triggers );
		Assert.Equal( 4.0, node.Inputs!["In"].Value );
	}

	[Fact]
	public void SettersIgnoreAWrongTypeAnUnknownPortAndAForeignNode()
	{
		var node = Fire( "W[\"In\", string] = \"x\" W[\"Nope\", number] = 1 W:setVector(\"In\", vec(1, 1, 1))", out _ );
		Assert.Empty( node.Triggers );
		node = Fire( "-W[\"In\", number] = 3 W:setXyz(vec(1, 2, 3))", out _ );
		Assert.Empty( node.Triggers );
	}

	[Fact]
	public void SetXyzWritesTheThreeNumberPorts()
	{
		var node = Fire( "W:setXyz(vec(1, 2, 3))", out _ );
		Assert.Equal( new (string, object)[] { ("X", 1.0), ("Y", 2.0), ("Z", 3.0) }, node.Triggers );
	}

	[Fact]
	public void ReadArrayBeyondTheTickQuotaIsAnError()
	{
		var code = "W:readArray(0, 30000)";
		var (_, node, chip) = Make( ref code );
		WireLib.TriggerInput( chip, "W", node );
		WireLib.TriggerInput( chip, "Q", 1.0 );
		Assert.True( chip.HasError );
		Assert.Contains( "tick quota exceeded", chip.LastError );
	}

	[Fact]
	public void AChipIsReadAndWrittenThroughItsEvents()
	{
		var sc = new GameScene();
		var mem = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		mem.Setup( "@outputs Last:number\nevent readCell(Address:number) { if (Address < 0) { hispeedSetError(1) } else { hispeedReturnValue(Address * 2) } }\nevent writeCell(Address:number, Value:number) { if (Address == 99) { hispeedSetError(1) } else { Last = Address + Value } }" );
		Assert.False( mem.HasError, mem.LastError );
		Assert.True( mem.HasReadCell );
		Assert.Equal( 8.0, mem.ReadCell( 4 ) );
		Assert.Null( mem.ReadCell( -1 ) );
		Assert.True( mem.WriteCell( 3, 4 ) );
		Assert.Equal( 7.0, mem.GetVar( "Last" ) );
		Assert.False( mem.WriteCell( 99, 4 ) );

		var reader = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		reader.Setup( "@inputs W:wirelink\n@outputs S:string\nS = \"\" + W:isHiSpeed() + W[5] + W:readCell(-1) + W:writeCell(3, 1) + W:writeCell(99, 1)" );
		Assert.False( reader.HasError, reader.LastError );
		WireLib.TriggerInput( reader, "W", mem );
		Assert.Equal( "110010", (string)reader.GetVar( "S" )! );
	}

	[Fact]
	public void AChipWithoutHandlersReadsNil()
	{
		var sc = new GameScene();
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		chip.Setup( "@outputs S:string" );
		Assert.Null( chip.ReadCell( 1 ) );
		Assert.False( chip.WriteCell( 1, 2 ) );
	}
}
