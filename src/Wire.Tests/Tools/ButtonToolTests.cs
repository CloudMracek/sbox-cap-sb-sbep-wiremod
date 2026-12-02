using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class ButtonToolTests
{
	static FakeToolEnv Mk( string name = "button" ) => new( ToolRegistry.Create( name )! );
	static readonly Vec3 Up = new( 0, 0, 1 );

	[Fact]
	public void LeftClickOnWorldSpawnsWeldedButton()
	{
		var env = Mk();
		Assert.Equal( "button", env.Tool.ToolName );
		Assert.Equal( "wire_button", env.Tool.Mode );
		env.ConVars.Set( "toggle", "1" );
		env.ConVars.Set( "value_on", "5" );
		var world = new FakeEntity( 0, "worldspawn" ) { World = true };
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( world, new Vec3( 10, 20, 30 ), Up ) ) );
		var e = Assert.Single( env.Made );
		var b = Assert.IsType<GmodWireButton>( ((WireEntDevice)env.DeviceOf( e )).Scripted );
		Assert.Equal( true, b.toggle );
		Assert.Equal( 5.0, b.value_on );
		Assert.Equal( 0.0, b.value_off );
		// surface angle of an up normal is pitch 270, plus 90 = 360 (Lua does not wrap); the ghost sits on the surface by -OBBMins.z * normal
		Assert.Equal( new Vec3( 10, 20, 33 ), e.Pos );
		Assert.Equal( "make gmod_wire_button models/props_c17/clock01.mdl pos=10 20 30 ang=360 0 0", env.Log[1] );
		Assert.Contains( "weld bone=0 world=False", env.Log );
		Assert.Contains( "collisiongroup world", env.Log );
		Assert.Equal( ("gmod_wire_button", 2), env.Undos[0] );
	}

	[Fact]
	public void LeftClickOnOwnClassUpdatesInstead()
	{
		var env = Mk();
		var world = new FakeEntity( 0, "worldspawn" ) { World = true };
		env.Tool.LeftClick( FakeToolEnv.Hit( world, Vec3.Zero, Up ) );
		var e = env.Made[0];
		env.ConVars.Set( "description", "go" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( e, Vec3.Zero, Up ) ) );
		Assert.Single( env.Made );
		// ENT:Setup drops the description (only the tool's convar holds it); the update ran Setup again with the new values
		Assert.Equal( "(0 - 1) = 0", env.DeviceOf( e ).OverlayText );
	}

	[Fact]
	public void LimitBadModelAndPlayersRefuse()
	{
		var env = Mk();
		var world = new FakeEntity( 0, "worldspawn" ) { World = true };
		env.LimitReached = true;
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( world, Vec3.Zero, Up ) ) );
		env.LimitReached = false;
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( env.Player, Vec3.Zero, Up ) ) );
		env.BadModels.Add( "models/props_c17/clock01.mdl" );
		Assert.True( env.Tool.LeftClick( FakeToolEnv.Hit( world, Vec3.Zero, Up ) ) );
		Assert.Equal( "models/props_c17/clock01.mdl", env.Tool.ClientConVar["model"] );
		Assert.Equal( "models/props_c17/clock01.mdl", env.Made[0].Model ); // fallback is the convar default itself
	}

	[Fact]
	public void ReloadUnparents()
	{
		var env = Mk();
		var parent = new FakeEntity( 3, "prop_physics" ) { Phys = new FakePhysics() };
		var child = new FakeEntity( 4, "prop_physics" ) { Parent = parent, Phys = new FakePhysics() };
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( child, Vec3.Zero, Up ) ) );
		Assert.Contains( "unparent", env.Log );
		Assert.False( env.Tool.Reload( FakeToolEnv.Hit( child, Vec3.Zero, Up ) ) );
	}
}
