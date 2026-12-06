using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

static class GroupAT
{
	public static FakeToolEnv Mk( string name ) => new( ToolRegistry.Create( name )! );
	public static readonly Vec3 Up = new( 0, 0, 1 );
	public static FakeEntity World() => new( 0, "worldspawn" ) { World = true };
	public static FakeEntity Prop( int id = 5 ) => new( id, "prop_physics" ) { Phys = new FakePhysics() };
	public static TraceResult OnWorld( Vec3? pos = null ) => FakeToolEnv.Hit( World(), pos ?? new Vec3( 10, 20, 30 ), Up );
}

public class GroupATests1
{
	static FakeToolEnv Mk( string name ) => GroupAT.Mk( name );
	static void Near( Vec3 e, Vec3 a ) { Assert.InRange( a.X, e.X - 1e-3, e.X + 1e-3 ); Assert.InRange( a.Y, e.Y - 1e-3, e.Y + 1e-3 ); Assert.InRange( a.Z, e.Z - 1e-3, e.Z + 1e-3 ); }

	[Fact]
	public void SevenSegMakesSevenWeldedIndicators()
	{
		var env = Mk( "7seg" );
		Assert.Equal( "7seg", env.Tool.ToolName );
		Assert.Equal( "wire_indicators", env.Tool.MaxLimitName );
		env.ConVars.Set( "ar", "300" ); // math.Clamp to 255
		Assert.True( env.Tool.LeftClick( GroupAT.OnWorld() ) );
		Assert.Equal( 7, env.Made.Count );
		var g = (WireIndicator)env.DeviceOf( env.Made[0] );
		Assert.Equal( 0, g.A );
		Assert.Equal( 255, g.Ar );
		Assert.Equal( 70, g.Ag );
		Assert.Equal( 1, g.B_ );
		Assert.Equal( 255, g.Br );
		// up normal = pitch 270, GhostAngle +90, final +90 = 450; segment G sits at the hit (PostMake_SetPos is empty)
		Assert.Contains( "make gmod_wire_indicator models/segment.mdl pos=10 20 30 ang=450 0 0", env.Log );
		// A: local (0, 0, -2 * 5) with pitch 90 (up = +x) goes to x - 10
		Near( new Vec3( 0, 20, 30 ), env.Made[1].Pos );
		// B: local (0, 5, -5), roll offset 90
		Near( new Vec3( 5, 25, 30 ), env.Made[2].Pos );
		Assert.EndsWith( "ang=450 0 90", env.Log.Where( l => l.StartsWith( "make" ) ).ElementAt( 2 ) );
		// 1+2+3+4+5+6 welds between segments, plus one per segment to the world
		Assert.Equal( 21 + 7, env.Log.Count( l => l.StartsWith( "weld" ) ) );
		Assert.Equal( ("Wire7Seg", 14), env.Undos[0] );
	}

	[Fact]
	public void SevenSegUpdateAndLimit()
	{
		var env = Mk( "7seg" );
		env.LimitReached = true;
		Assert.False( env.Tool.LeftClick( GroupAT.OnWorld() ) );
		Assert.Empty( env.Made );
		env.LimitReached = false;
		env.Tool.LeftClick( GroupAT.OnWorld() );
		env.ConVars.Set( "br", "17" );
		// updating returns nothing (LeftClick_PostMake gets true, not a table)
		Assert.False( env.Tool.LeftClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) ) );
		Assert.Equal( 7, env.Made.Count );
		Assert.Equal( 17, ((WireIndicator)env.DeviceOf( env.Made[0] )).Br );
	}

	[Fact]
	public void AdvEmarkerLinksAndClears()
	{
		var env = Mk( "adv_emarker" );
		Assert.Equal( "adv_emarker", env.Tool.ToolName );
		Assert.Equal( 10, env.Tool.MaxDefault );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var marker = env.Made[0];
		var d = (GmodWireAdvEmarker)((WireEntDevice)env.DeviceOf( marker )).Scripted!;
		var prop = GroupAT.Prop();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( marker, Vec3.Zero, GroupAT.Up ) ) );
		Assert.Equal( 1, env.Tool.Stage );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( prop, Vec3.Zero, GroupAT.Up ) ) );
		Assert.Single( d.Marks );
		Assert.Equal( 0, env.Tool.Stage ); // shift not held
		// reload on the marker clears everything
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( marker, Vec3.Zero, GroupAT.Up ) ) );
		Assert.Empty( d.Marks );
		Assert.Contains( "All entities unlinked from the Adv Entity Marker", env.Notes );
	}

	[Fact]
	public void AdvInputSettings()
	{
		var env = Mk( "adv_input" );
		Assert.Equal( "adv_input", env.Tool.ToolName );
		env.ConVars.Set( "keymore", "9" );
		env.ConVars.Set( "toggle", "1" );
		env.ConVars.Set( "speed", "2.5" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var d = (GmodWireAdvInput)((WireEntDevice)env.DeviceOf( env.Made[0] )).Scripted!;
		Assert.Equal( 9.0, d.keymore );
		Assert.Equal( 1.0, d.keyless );
		Assert.Equal( true, d.toggle );
		Assert.Equal( 10.0, d.value_max );
		Assert.Equal( 2.5, d.speed );
		Assert.Equal( "models/beer/wiremod/numpad.mdl", env.Made[0].Model );
	}

	[Fact]
	public void AddressBusSettingsAndRightClickCopiesSpaces()
	{
		var env = Mk( "addressbus" );
		Assert.Equal( "addressbus", env.Tool.ToolName );
		env.ConVars.Set( "addrspace1st", "100" );
		env.ConVars.Set( "addrspace1sz", "16" );
		env.ConVars.Set( "addrspace1rw", "7" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var bus = (GmodWireAddressbus)((WireEntDevice)env.DeviceOf( env.Made[0] )).Scripted!;
		Assert.Equal( 100, bus.MemStart[0] );
		Assert.Equal( 115, bus.MemEnd[0] );
		Assert.Equal( 7, bus.MemOffsets[0] );
		env.Log.Clear();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) ) );
		Assert.Contains( "convar wire_addressbus_addrspace1sz=16", env.Log );
		Assert.Contains( "convar wire_addressbus_addrspace1st=100", env.Log );
		Assert.Contains( "convar wire_addressbus_addrspace2sz=0", env.Log ); // MemEnd - MemStart + 1 = -1 - 0 + 1
		Assert.Equal( 8, env.Log.Count( l => l.StartsWith( "convar" ) ) );
		Assert.False( env.Tool.RightClick( FakeToolEnv.Hit( env.Player, Vec3.Zero, GroupAT.Up ) ) );
	}

	[Fact]
	public void BalloonDeployerSettings()
	{
		var env = Mk( "balloondeployer" );
		Assert.Equal( "balloondeployer", env.Tool.ToolName );
		Assert.Equal( 5, env.Tool.MaxDefault );
		env.ConVars.Set( "weld", "1" );
		env.ConVars.Set( "ballontype", "3" );
		env.ConVars.Set( "force", "750" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var d = Assert.IsType<GmodWireBalloondeployer>( ((WireEntDevice)env.DeviceOf( env.Made[0] )).Scripted );
		Assert.Equal( true, d.Weld );
		Assert.Equal( true, d.Popable );
		Assert.Equal( 750, d.Force );
		Assert.Equal( 64, d.Length );
		Assert.Equal( 3, d.BalloonType );
	}

	[Fact]
	public void BuoyancySettingsAndLinking()
	{
		var env = Mk( "buoyancy" );
		Assert.Equal( "buoyancy", env.Tool.ToolName );
		env.ConVars.Set( "percent", "2.5" );
		env.Tool.LeftClick( GroupAT.OnWorld() );
		var b = Assert.IsType<GmodWireBuoyancy>( ((WireEntDevice)env.DeviceOf( env.Made[0] )).Scripted );
		Assert.Equal( 2.5, b.Percent );
		var prop = GroupAT.Prop();
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) ) );
		Assert.True( env.Tool.RightClick( FakeToolEnv.Hit( prop, Vec3.Zero, GroupAT.Up ) ) );
		Assert.Contains( b.Marks, m => m.Backing == prop );
		// stage 0 again: selecting the buoyancy and reloading on the prop unlinks it
		env.Tool.RightClick( FakeToolEnv.Hit( env.Made[0], Vec3.Zero, GroupAT.Up ) );
		Assert.True( env.Tool.Reload( FakeToolEnv.Hit( prop, Vec3.Zero, GroupAT.Up ) ) );
		Assert.DoesNotContain( b.Marks, m => m.Backing == prop );
	}
}
