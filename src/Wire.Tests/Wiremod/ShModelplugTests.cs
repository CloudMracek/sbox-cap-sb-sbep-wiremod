using Wire.Entities;
using Wire.Gmod;
using Wire.Tests.Space;
using Xunit;

namespace Wire.Tests.Wiremod;

/// <summary>wire/sh_modelplug.lua: the file level fills list "Wire_Socket_Models", which the plug/socket entities and tools read.</summary>
[Collection( "WireGlobals" )]
public class ShModelplugTests
{
	[Fact]
	public void TheWorldLoadFillsTheSocketModelsTheEntitiesRead()
	{
		GmodWorld.For( Sp.W() ).Enter();
		var m = WireSocketModels.Models;
		Assert.Equal( 10, m.Count );
		var e = m["models/wingf0x/altisasocket.mdl"];
		Assert.Equal( "models/wingf0x/isaplug.mdl", e.Plug );
		Assert.Equal( new Vec3( 0, 0, 2.6 ), e.Pos );
		Assert.Equal( new Ang( 90, 0, 0 ), e.Ang );
		Assert.Equal( new Vec3( 5, 13, 10 ), m["models/props_lab/tpplugholder_single.mdl"].Pos );
	}

	[Fact]
	public void ListAddModelsSetsOneValueForEveryModel()
	{
		ModelPlug.ListAddModels( "ShModelplugTests_List", new[] { "a.mdl", "b.mdl" }, 3.0 );
		var l = list.Get( "ShModelplugTests_List" );
		Assert.Equal( 3.0, l["a.mdl"] );
		Assert.Equal( 3.0, l["b.mdl"] );
	}
}
