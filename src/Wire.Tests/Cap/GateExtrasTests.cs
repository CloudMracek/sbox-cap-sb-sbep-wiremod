using System.Linq;
using Wire.Cap.GateExtras;
using Wire.Entities;
using Wire.Gmod;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Cap;

/// <summary>floorchevron, brazier, kino_dispenser, mobile_dhd, gravitycontroller and destiny_console are registered and get an engine device (GateExtrasHost).</summary>
public class GateExtrasTests
{
	[Fact]
	public void TheClassesAreRegisteredAndHandled()
	{
		var w = new WireWorld();
		var g = GateExtrasClasses.Register( w );
		g.Enter();
		foreach ( var c in new[] { "floorchevron", "brazier", "kino_dispenser", "mobile_dhd", "gravitycontroller", "destiny_console" } )
		{
			Assert.NotNull( ents.Create( c ) );
		}
		Assert.Equal( 1, GetConVar( "CAP_dispenser_max" ).GetInt() );
		Assert.Equal( 5, GetConVar( "CAP_destcon_max" ).GetInt() );
	}

	[Fact]
	public void TheConsoleButtonTableHasEighteenButtons()
	{
		Assert.Equal( 18, DestinyConsoleEntity.ButtonPos.Count );
	}

	[Fact]
	public void ProtectedEntitiesRefusePhysgunAndToolUnlessLinkTools()
	{
		var w = new WireWorld();
		GateExtrasClasses.Register( w ).Enter();
		var e = ents.Create( "prop_physics" );
		e.GateSpawnerProtected = true;
		e.SetNWBool( "GateSpawnerProtected", true );
		Assert.Equal( false, hook.Call( "PhysgunPickup", null, e ) );
		var tr = new TraceRes { Entity = e };
		Assert.Equal( false, hook.Call( "CanTool", null, tr, "weld" ) );
		Assert.Null( hook.Call( "CanTool", null, tr, "wire_adv" ) );
		e.SetNWBool( "GateSpawnerProtected", false );
		Assert.Null( hook.Call( "PhysgunPickup", null, e ) );
	}
}
