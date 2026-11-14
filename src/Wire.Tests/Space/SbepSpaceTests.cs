using Wire.Space.Ent;
using Wire.Space.Sbep;
using Wire.Gmod;
using Wire.Entities;
using Wire.Space;
using Wire.Tests.Entities;
using System.Collections.Generic;
using SB = Wire.Space.SB;
using Xunit;

namespace Wire.Tests.Space;

[Collection( "space" )]
public class SbepSpaceTests
{
	static LivableModule Mk( out ResourceNode n, WireWorld? w = null, double energy = 100000, double size = 1024 )
	{
		w ??= Sp.W();
		n = Sp.Grid( w, ("energy", 100000, energy), ("oxygen", 100000, 100000), ("water", 10000, 10000), ("nitrogen", 10000, 10000), ("carbon dioxide", 10000, 0), ("hydrogen", 10000, 0) );
		var m = Sp.On( Sp.Make<LivableModule>( w, "livable_module" ), n );
		m.maxsize = size;
		m.currentsize = 100;
		return m;
	}

	[Fact]
	public void ModuleHasUpstreamPorts()
	{
		var m = Mk( out _ );
		Assert.Equal( "livable_module", Sp.Dv( m ).ClassName );
		Assert.Equal( new[] { "On", "Gravity", "Max O2 level" }, Sp.Dv( m ).Inputs!.Keys );
		Assert.Equal( new[] { "On", "Oxygen-Level", "Temperature", "Gravity", "Damaged" }, Sp.Dv( m ).Outputs!.Keys );
	}

	[Fact]
	public void TurningOnRaisesTheRoomAndTurningOffReleasesIt()
	{
		var m = Mk( out var n );
		var sounds = new List<string>();
		m.World.OnEmitSound += ( e, path, l, pt ) => sounds.Add( path );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		Assert.Equal( 1, Dev.N( Sp.Dv( m ), "On" ) );
		Assert.Equal( 100.0, m.sbenvironment["size"] );
		Assert.Equal( 1, m.GetNetworkedInt( "OOO" ) );
		Sp.Dv( m ).TriggerInput( "On", 0.0, null );
		Assert.Equal( 0.0, m.sbenvironment["size"] );
		Assert.Equal( 0.0, m.sbenvironment["temperature"] );
		Assert.Contains( "apc_engine_stop", sounds );
	}

	[Fact]
	public void TickPumpsOxygenAndPowerIsNotChargedForSize()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.Think();
		Assert.True( Air( m, "o2" ) > 0 );
		Assert.True( Dev.N( Sp.Dv( m ), "Oxygen-Level" ) > 0 );
		Assert.True( Sp.Net( n, "oxygen" ) < 100000 );
		Assert.True( Sp.Net( n, "energy" ) < 100000 );
	}

	[Fact]
	public void BuildsUpFromOtherGasesFirst()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.sbenvironment["air"] = Air0( 0, 1000 );
		m.Think();
		Assert.True( Air( m, "co2" ) < 1000 );
		Assert.True( Sp.Net( n, "carbon dioxide" ) > 0 );
	}

	[Fact]
	public void StopsWithoutEnoughEnergy()
	{
		var m = Mk( out var n, energy: 2 );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.Think();
		Assert.Equal( 0.0, m["Active"] );
	}

	[Fact]
	public void GravityAndOxygenLevelInputs()
	{
		var m = Mk( out _ );
		Sp.Dv( m ).TriggerInput( "Gravity", -3.0, null );
		Assert.Equal( 0.0, m.sbenvironment["gravity"] );
		Sp.Dv( m ).TriggerInput( "Gravity", 0.5, null );
		Assert.Equal( 0.5, m.sbenvironment["gravity"] );
		Sp.Dv( m ).TriggerInput( "Max O2 level", 250.0, null );
		Assert.Equal( 100, m.maxO2Level );
		Sp.Dv( m ).TriggerInput( "Max O2 level", 49.6, null );
		Assert.Equal( 50, m.maxO2Level );
	}

	[Fact]
	public void ColdRoomIsHeatedInSteps()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.sbenvironment["temperature"] = 200.0;
		m.Think();
		Assert.Equal( 258.0, m.sbenvironment["temperature"] );
		Assert.Equal( 258, Dev.N( Sp.Dv( m ), "Temperature" ) );
	}

	[Fact]
	public void HotRoomIsCooledWithNitrogenFirst()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.sbenvironment["temperature"] = 400.0;
		m.Think();
		Assert.True( (double)m.sbenvironment["temperature"]! < 400 );
		Assert.True( Sp.Net( n, "nitrogen" ) < 10000 );
	}

	[Fact]
	public void DamageMayShutItDownAndRepairMendsIt()
	{
		var m = Mk( out _ );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		math.randomseed( 1 );
		for ( int i = 0; i < 200 && Lua.RawEq( m["Active"], 1.0 ); i++ ) m.Damage(); // math.random(1, 10) <= 3 turns it off
		Assert.Equal( 0.0, m["Active"] );
		Assert.Equal( 1, m.damaged );
		m.Repair();
		Assert.Equal( 0, m.damaged );
	}

	[Fact]
	public void DupeKeepsActiveAndDamage()
	{
		var m = Mk( out var n );
		Sp.Dv( m ).TriggerInput( "On", 1.0, null );
		m.damaged = 1;
		m.PreEntityCopy(); // duplicator.StoreEntityModifier(self, "livable_module", {Active, damaged})
		var mod = (Dictionary<string, object?>)m.EntityMods["livable_module"]!;
		var m2 = Mk( out _ );
		Assert.Equal( 1.0, mod["Active"] );
		Assert.Equal( 1.0, mod["damaged"] );
		var data = new Dictionary<string, object?> { ["Class"] = "livable_module", ["EntityMods"] = new Dictionary<string, object?> { ["livable_module"] = mod } };
		var ent = (LivableModule)LivableModule.MakeLivableModule( m.World.Enter().Wrap( Dev.Player() ), data );
		Assert.Equal( 1, ent.damaged );
	}

	static Dictionary<string, object?> Air0( double o2, double co2 ) => new() { ["o2"] = o2, ["co2"] = co2, ["n"] = 0.0, ["h"] = 0.0, ["max"] = 1000000.0, ["o2per"] = 0.0, ["co2per"] = 0.0, ["nper"] = 0.0, ["hper"] = 0.0, ["emptyper"] = 100.0 };
	static double Air( BaseSbEnvironment e, string k ) => (double)((Dictionary<string, object?>)e.sbenvironment["air"]!)[k]!;

	[Fact]
	public void SpriteTypesAndRotation()
	{
		var s = Sp.Make<SbepBaseSprite>( Sp.W(), "sbep_base_sprite" );
		Assert.Equal( "SWSH", s.GetSpriteType() );
		Assert.Null( s.SetSpriteType( "ELRG" ) );
		Assert.True( s.RotMode );
		Assert.False( s.SetSpriteType( "NOPE" ) );
		Assert.Equal( "ELRG", s.GetSpriteType() );
		Assert.Null( s.SetSpriteType( "LRC3" ) );
		Assert.False( s.RotMode );
	}

	[Fact]
	public void SpriteFollowsItsOwnerAndDiesWithoutOne()
	{
		var w = Sp.W();
		var s = Sp.Make<SbepBaseSprite>( w, "sbep_base_sprite" );
		var owner = Sp.Make<ResourceNode>( w, "resource_node" );
		owner.SetPos( new Vec3( 10, 0, 0 ) );
		s.SEO = owner; s.Offset = new Vec3( 1, 2, 3 ); s.Dir = new Ang( 0, 0, 0 ); s.Following = true;
		Assert.True( s.Think() );
		Assert.Equal( new Vec3( 11, 2, 3 ), s.GetPos() );
		owner.Remove();
		Assert.False( s.Think() );
		Assert.Equal( 10, s.TD );
		w.SetTime( w.CurTime + 11 );
		Assert.False( s.Think() );
		Assert.False( s.IsValid() );
	}

	[Fact]
	public void SpriteStopsFollowingWithoutAnOffset()
	{
		var w = Sp.W();
		var s = Sp.Make<SbepBaseSprite>( w, "sbep_base_sprite" );
		s.SEO = Sp.Make<ResourceNode>( w, "resource_node" );
		s.Following = true;
		s.Think();
		Assert.False( s.Following );
	}

	[Fact]
	public void CopyingASpriteRemovesIt()
	{
		var s = Sp.Make<SbepBaseSprite>( Sp.W(), "sbep_base_sprite" );
		s.PreEntityCopy();
		Assert.False( s.IsValid() );
	}
}

/// <summary>sbep_global.lua, sv_sbep_menu.lua and sbep_dupe_fix.lua.</summary>
public class SbepAutorunTests
{
	[Fact]
	public void DupeFixReplacesTheRenamedModels()
	{
		var w = Sp.W();
		var gw = Wire.Gmod.GmodWorld.For( w ).Enter();
		Wire.Space.Sbep.SBEP.Load();
		Wire.Space.Sbep.SbepDupeFix.Load();
		Wire.Gmod.gmfile.Write( "data/sbep/smallbridge_filename_changes.lua", "-- header\r\nmodels/old/Part.mdl | models/new/part.mdl\r\n" );
		Wire.Gmod.gmfile.Write( "adv_duplicator/a.txt", "{models/old/Part.mdl}" );
		Wire.Space.Sbep.SbepDupeFix.SBEP_FixDupe( null, null, new[] { "adv_duplicator/a.txt" } );
		Assert.Equal( "{models/new/part.mdl}", Wire.Gmod.gmfile.Read( "adv_duplicator/a.txt.new.txt" ) );
		Assert.Equal( "\"1.1.0\"", Wire.Space.Sbep.SBEP.Version );
	}

	[Fact]
	public void VersionRequestIsAnsweredThroughNet()
	{
		var w = Sp.W();
		var gw = Wire.Gmod.GmodWorld.For( w ).Enter();
		Wire.Space.Sbep.SvSbepMenu.Load();
		var sent = new System.Collections.Generic.List<string>();
		gw.OnNet += ( name, ply, values ) => sent.Add( name + ":" + values[0] );
		gw.ReceiveNet( "Requesting SBEP Version Info", null!, new object?[0] );
		Assert.Equal( new[] { "Send SV SBEP Info:\"1.1.0\"" }, sent );
	}
}
