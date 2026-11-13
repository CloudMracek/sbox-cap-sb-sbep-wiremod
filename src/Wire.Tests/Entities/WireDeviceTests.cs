using Wire.Entities;
using Xunit;

namespace Wire.Tests.Entities;

public class WireDeviceTests
{
	sealed class Plain : WireDevice { public Plain( WireWorld w ) : base( w ) { } }

	[Fact]
	public void BaseEntityDefaults()
	{
		var d = new Plain( new WireWorld() );
		Assert.Equal( "base_wire_entity", d.ClassName );
		Assert.Equal( "Wire Unnamed Ent", d.PrintName );
		Assert.Equal( "Unnamed Ent", d.WireDebugName ); // PrintName:sub(6)
		Assert.Equal( "- Wire Unnamed Ent -", d.GetOverlayText() );
	}

	[Fact]
	public void OverlayHeaderUsesWireNameAndTextIsCapped()
	{
		var d = new Plain( new WireWorld() );
		d.WireName = "Door";
		d.SetOverlayText( "abc" );
		Assert.Equal( "- Door -\nabc", d.GetOverlayText() );
		d.SetOverlayText( new string( 'x', 13000 ) );
		Assert.Equal( 12000, d.OverlayText.Length );
	}

	[Fact]
	public void RegistryCreatesByClassNameAndRejectsUnknown()
	{
		var w = new WireWorld();
		Assert.Null( EntityRegistry.Create( w, "gmod_wire_nonexistent" ) );
		Assert.Contains( "gmod_wire_button", EntityRegistry.Names );
		Assert.Equal( "gmod_wire_input", EntityRegistry.Create( w, "gmod_wire_input" )!.ClassName );
	}
}
