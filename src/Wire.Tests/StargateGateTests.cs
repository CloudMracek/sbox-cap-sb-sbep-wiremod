using System.Collections.Generic;
using Wire.Gates;
using Xunit;

namespace Wire.Tests;

/// <summary>Carter Addon Pack lua/wire/gates/stargate.lua. G is a stargate (sg1), K a prop, R a ring transporter, A an Atlantis transporter.</summary>
public class StargateGateTests
{
	static string Lbl( string key, object? o, params object?[] a ) => GateActions.Get( key )!.Label!( o!, a! );

	/// <summary>The log with repeats collapsed: a non-timed gate also runs when its other inputs arrive.</summary>
	static string Joined( List<string> log )
	{
		var l = new List<string>();
		foreach ( var x in log ) if ( l.Count == 0 || l[^1] != x ) l.Add( x );
		return string.Join( ";", l );
	}

	sealed class Scene
	{
		public readonly FakeWorld W = new();
		public readonly FakePlayer Bob = new( 1, "Bob" );
		public readonly List<string> Log = new();
		public readonly FakeEntity G = new( 41, "stargate_sg1" ), K = new( 47, "prop_physics" ), R = new( 44, "ring_base" ), A = new( 45, "atl" );
		public readonly FakeCapDevice Dg, Dr, Da;

		public Scene()
		{
			W.GateOwner = Bob;
			Dg = new( "G", Log ) { IsStargate = true, Class = "stargate_sg1", RingRoll = -90, HasOverloader = true, OverloaderFiring = true,
				OverloaderEnergyPerSecond = 10, ExcessPower = 20, ExcessPowerLimit = 100, AsuranBeamFiring = true, IrisActive = true, Unstable = true };
			Dg.SetInitial( a: "ABC", g: "GR", n: "Nm", priv: true, blocked: true );
			Dg.Addresses.Add( new[] { "a", "b", "c" } );
			Dr = new( "R", Log ) { IsRings = true };
			Dr.SetInitial( ring: "123" );
			Da = new( "A", Log ) { IsAtlTP = true };
			Da.SetInitial( an: "ATLN", ag: "ATLG", ap: true );
			Da.Addresses.Add( new[] { "x", "y" } );
			W.CapDevices[G] = Dg; W.CapDevices[R] = Dr; W.CapDevices[A] = Da;
		}

		public GateHarness Run( string key, params (string, object)[] inputs )
		{
			var h = new GateHarness( key, W );
			h.Gate.Owner = Bob;
			foreach ( var (k, v) in inputs ) h.Set( k, v );
			h.Gate.CalcOutput();
			return h;
		}

		public static (string, object) Ent( IWireEntity e ) => ("Ent", WireEntityRef.Of( e ));
	}

	[Fact]
	public void Category() => Assert.Equal( "StarGate", GateActions.Get( "GetAddress" )!.Group );

	[Fact]
	public void StringGetters()
	{
		var s = new Scene();
		Assert.Equal( "ABC", s.Run( "GetAddress", Scene.Ent( s.G ) ).Out() );
		Assert.Equal( "GR", s.Run( "GetGroup", Scene.Ent( s.G ) ).Out() );
		Assert.Equal( "Nm", s.Run( "GetName", Scene.Ent( s.G ) ).Out() );
		Assert.Equal( "", s.Run( "GetAddress", Scene.Ent( s.K ) ).Out() );
		Assert.Equal( "", s.Run( "GetName", ("Ent", WireEntityRef.Null) ).Out() );
		Assert.Equal( "Address = \"ABC\"", Lbl( "GetAddress", "ABC" ) );
		Assert.Equal( "Group = \"GR\"", Lbl( "GetGroup", "GR" ) );
		Assert.Equal( "Name = \"Nm\"", Lbl( "GetName", "Nm" ) );
		Assert.True( GateActions.Get( "GetAddress" )!.Timed );
	}

	[Fact]
	public void FlagGetters()
	{
		var s = new Scene();
		Assert.Equal( 1.0, s.Run( "GetPrivate", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 0.0, s.Run( "GetLocale", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 1.0, s.Run( "GetBlocked", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 0.0, s.Run( "GetGalaxy", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 0.0, s.Run( "GetPrivate", Scene.Ent( s.K ) ).N() );
		Assert.Equal( 1.0, s.Run( "GetIrisActive", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 1.0, s.Run( "GetUnstable", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 0.0, s.Run( "GetUnstable", Scene.Ent( s.K ) ).N() );
		Assert.Equal( "Private = \"1\"", Lbl( "GetPrivate", 1.0 ) );
		Assert.Equal( "Locale = \"0\"", Lbl( "GetLocale", 0.0 ) );
		Assert.Equal( "Blocked = \"1\"", Lbl( "GetBlocked", 1.0 ) );
		Assert.Equal( "Galaxy = \"0\"", Lbl( "GetGalaxy", 0.0 ) );
		Assert.Equal( "Iris Activated = \"1\"", Lbl( "GetIrisActive", 1.0 ) );
		Assert.Equal( "Unstable = \"1\"", Lbl( "GetUnstable", 1.0 ) );
	}

	[Fact]
	public void Setters()
	{
		var s = new Scene();
		s.Run( "SetAddress", Scene.Ent( s.G ), ("Address", "XYZ"), ("Set", 0.0) );
		Assert.Empty( s.Log );
		s.Run( "SetAddress", Scene.Ent( s.G ), ("Address", "XYZ"), ("Set", 1.0) );
		s.Run( "SetGroup", Scene.Ent( s.G ), ("Group", "GG"), ("Set", 1.0) );
		s.Run( "SetName", Scene.Ent( s.G ), ("Name", "NN"), ("Set", 1.0) );
		s.Run( "SetPrivate", Scene.Ent( s.G ), ("Private", 0.0), ("Set", 1.0) );
		s.Run( "SetLocale", Scene.Ent( s.G ), ("Locale", 1.0), ("Set", 1.0) );
		s.Run( "SetBlocked", Scene.Ent( s.G ), ("Blocked", 0.0), ("Set", 1.0) );
		s.Run( "SetGalaxy", Scene.Ent( s.G ), ("Galaxy", 1.0), ("Set", 1.0) );
		s.Run( "SetAddress", Scene.Ent( s.K ), ("Address", "no"), ("Set", 1.0) );
		Assert.Equal( "G:address=XYZ;G:group=GG;G:name=;G:private=False;G:locale=True;G:blocked=False;G:galaxy=True", Joined( s.Log ) );
	}

	[Fact]
	public void OverloadGates()
	{
		var s = new Scene();
		Assert.Equal( 1.0, s.Run( "IsOverload", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 20.0, s.Run( "OverloadPerc", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 8.0, s.Run( "OverloadTime", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 1.0, s.Run( "IsAsuranBeam", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 0.0, s.Run( "OverloadTime", Scene.Ent( s.K ) ).N() );
		s.Dg.IrisClosed = true;
		Assert.Equal( 16.0, s.Run( "OverloadTime", Scene.Ent( s.G ) ).N() );
		s.Dg.IsOverloading = true;
		Assert.Equal( 2.0, s.Run( "IsOverload", Scene.Ent( s.G ) ).N() );
		Assert.Equal( 0.0, s.Run( "OverloadTime", Scene.Ent( s.G ) ).N() );
		s.Dg.IsOverloading = false; s.Dg.OverloaderFiring = false;
		Assert.Equal( -1.0, s.Run( "OverloadTime", Scene.Ent( s.G ) ).N() );
		s.Dg.ExcessPower = 500;
		Assert.Equal( 100.0, s.Run( "OverloadPerc", Scene.Ent( s.G ) ).N() );
		Assert.Equal( "Overload = \"1\"", Lbl( "IsOverload", 1.0 ) );
		Assert.Equal( "Overload percent = \"20\"", Lbl( "OverloadPerc", 20.0 ) );
		Assert.Equal( "Overload time = \"8\"", Lbl( "OverloadTime", 8.0 ) );
		Assert.Equal( "Asuran Beam = \"1\"", Lbl( "IsAsuranBeam", 1.0 ) );
	}

	[Fact]
	public void EnergyAndDistanceKeepTheirLastValue()
	{
		var s = new Scene();
		s.Dg.Energy = 70; s.Dg.Distance = 30;
		Assert.Equal( 0.0, s.Run( "GetEnergyFromAddress", Scene.Ent( s.G ), ("Address", "abcdefghijk"), ("Refresh", 0.0) ).N() );
		Assert.Equal( 70.0, s.Run( "GetEnergyFromAddress", Scene.Ent( s.G ), ("Address", "abcdefghijk"), ("Refresh", 1.0) ).N() );
		Assert.Equal( 70.0, s.Run( "GetEnergyFromAddress", Scene.Ent( s.G ), ("Address", "x"), ("Refresh", 0.0) ).N() );
		Assert.Equal( 30.0, s.Run( "GetDistanceFromAddress", Scene.Ent( s.G ), ("Address", "abc"), ("Refresh", 1.0) ).N() );
		Assert.Equal( 30.0, s.Run( "GetDistanceFromAddress", Scene.Ent( s.G ), ("Address", "abc"), ("Refresh", 0.0) ).N() );
		Assert.Equal( 0.0, s.Run( "GetEnergyFromAddress", Scene.Ent( s.K ), ("Address", "abc"), ("Refresh", 1.0) ).N() );
		Assert.Equal( "G:energy ABCDEFGHI False;G:energy ABC True", Joined( s.Log ) );
		Assert.Equal( "Energy = \"70\"", Lbl( "GetEnergyFromAddress", 70.0 ) );
		Assert.Equal( "Distance = \"30\"", Lbl( "GetDistanceFromAddress", 30.0 ) );
	}

	[Fact]
	public void AddressLists()
	{
		var s = new Scene();
		var none = (List<object>)s.Run( "AddressList", Scene.Ent( s.G ), ("Refresh", 0.0) ).Out();
		Assert.Empty( none );
		var list = (List<object>)s.Run( "AddressList", Scene.Ent( s.G ), ("Refresh", 1.0) ).Out();
		Assert.Equal( new object[] { "c a b" }, list );
		s.Dg.Addresses.Clear();
		Assert.Equal( new object[] { "c a b" }, (List<object>)s.Run( "AddressList", Scene.Ent( s.G ), ("Refresh", 0.0) ).Out() );
		Assert.Empty( (List<object>)s.Run( "AddressList", Scene.Ent( s.K ), ("Refresh", 1.0) ).Out() );
		var atl = (List<object>)s.Run( "GetAtlantisTPList", Scene.Ent( s.A ), ("Refresh", 1.0) ).Out();
		Assert.Equal( new object[] { "x ||| y" }, atl );
		Assert.Equal( new object[] { "x ||| y" }, (List<object>)s.Run( "GetAtlantisTPList", Scene.Ent( s.A ), ("Refresh", 0.0) ).Out() );
		Assert.Empty( (List<object>)s.Run( "GetAtlantisTPList", Scene.Ent( s.G ), ("Refresh", 1.0) ).Out() );
		Assert.Equal( "Addresses: 2", Lbl( "AddressList", new List<object> { "a", "b" } ) );
		Assert.Equal( "Addresses: 0", Lbl( "GetAtlantisTPList", new List<object>() ) );
	}

	[Fact]
	public void Rings()
	{
		var s = new Scene();
		Assert.Equal( "123", s.Run( "GetRingAddress", Scene.Ent( s.R ) ).Out() );
		Assert.Equal( "", s.Run( "GetRingAddress", Scene.Ent( s.G ) ).Out() );
		Assert.Equal( "Address = \"123\"", Lbl( "GetRingAddress", "123" ) );
		s.Run( "SetRingAddress", Scene.Ent( s.R ), ("Address", "45"), ("Set", 1.0) );
		s.Run( "SetRingAddress", Scene.Ent( s.R ), ("Address", "99"), ("Set", 0.0) );
		s.Dr.Modifiable = false;
		s.Run( "SetRingAddress", Scene.Ent( s.R ), ("Address", "77"), ("Set", 1.0) );
		Assert.Equal( "R:ringaddress=45", Joined( s.Log ) );
	}

	[Fact]
	public void Transfers()
	{
		var s = new Scene();
		Assert.Equal( 10.0, s.Run( "TransferEnergy", Scene.Ent( s.G ), ("Value", 5.0), ("Transfer", 1.0) ).N() );
		Assert.Equal( 0.0, s.Run( "TransferEnergy", Scene.Ent( s.G ), ("Value", 5.0), ("Transfer", 0.0) ).N() );
		Assert.Equal( 0.0, s.Run( "TransferEnergy", Scene.Ent( s.K ), ("Value", 5.0), ("Transfer", 1.0) ).N() );
		Assert.Equal( "6", s.Run( "TransferResource", Scene.Ent( s.G ), ("Resource", "water"), ("Value", 3.0), ("Transfer", 1.0) ).Out() );
		Assert.Equal( "", s.Run( "TransferResource", Scene.Ent( s.G ), ("Resource", "water"), ("Value", 3.0), ("Transfer", 0.0) ).Out() );
		Assert.Equal( "G:transfer energy 5;G:transfer water 3", Joined( s.Log ) );
		Assert.Equal( "Transferred = 10", Lbl( "TransferEnergy", 10.0 ) );
		Assert.Equal( "Transferred = 6", Lbl( "TransferResource", "6" ) );
	}

	[Fact]
	public void SystemType()
	{
		var s = new Scene();
		Assert.Equal( 0.0, s.Run( "SystemType" ).N() );
		s.W.GroupSystem = true;
		Assert.Equal( 1.0, s.Run( "SystemType" ).N() );
		Assert.Equal( "Group System", Lbl( "SystemType", 1.0 ) );
		Assert.Equal( "Galaxy System", Lbl( "SystemType", 0.0 ) );
	}

	[Fact]
	public void AtlantisTransporter()
	{
		var s = new Scene();
		Assert.Equal( "ATLN", s.Run( "GetAtlantisTPName", Scene.Ent( s.A ) ).Out() );
		Assert.Equal( "ATLG", s.Run( "GetAtlantisTPGroup", Scene.Ent( s.A ) ).Out() );
		Assert.Equal( 1.0, s.Run( "GetAtlantisTPPrivate", Scene.Ent( s.A ) ).N() );
		Assert.Equal( 0.0, s.Run( "GetAtlantisTPLocal", Scene.Ent( s.A ) ).N() );
		Assert.Equal( "", s.Run( "GetAtlantisTPName", Scene.Ent( s.G ) ).Out() );
		Assert.Equal( 0.0, s.Run( "GetAtlantisTPPrivate", Scene.Ent( s.G ) ).N() );
		Assert.Equal( "Name = \"ATLN\"", Lbl( "GetAtlantisTPName", "ATLN" ) );
		Assert.Equal( "Group = \"ATLG\"", Lbl( "GetAtlantisTPGroup", "ATLG" ) );
		Assert.Equal( "Private = \"1\"", Lbl( "GetAtlantisTPPrivate", 1.0 ) );
		Assert.Equal( "Local = \"0\"", Lbl( "GetAtlantisTPLocal", 0.0 ) );
		s.Run( "SetAtlantisTPName", Scene.Ent( s.A ), ("Name", "n"), ("Set", 1.0) );
		s.Run( "SetAtlantisTPGroup", Scene.Ent( s.A ), ("Group", "g"), ("Set", 1.0) );
		s.Run( "SetAtlantisTPPrivate", Scene.Ent( s.A ), ("Private", 0.0), ("Set", 1.0) );
		s.Run( "SetAtlantisTPLocal", Scene.Ent( s.A ), ("Local", 1.0), ("Set", 1.0) );
		s.Run( "SetAtlantisTPLocal", Scene.Ent( s.A ), ("Local", 0.0), ("Set", 0.0) );
		s.Da.Modifiable = false;
		s.Run( "SetAtlantisTPName", Scene.Ent( s.A ), ("Name", "x"), ("Set", 1.0) );
		Assert.Equal( "A:atlname=n;A:atlgroup=g;A:atlprivate=False;A:atllocal=True", Joined( s.Log ) );
	}

	[Fact]
	public void RingAngle()
	{
		var s = new Scene();
		Assert.Equal( 270.0, s.Run( "GetRingAngle", Scene.Ent( s.G ) ).N() );
		s.Dg.RingRoll = 170;
		Assert.Equal( 170.0, s.Run( "GetRingAngle", Scene.Ent( s.G ) ).N() );
		s.Dg.RingRoll = 190;
		Assert.Equal( 190.0, s.Run( "GetRingAngle", Scene.Ent( s.G ) ).N() );
		s.Dg.Class = "stargate_universe"; s.Dg.GateRoll = 45;
		Assert.Equal( 45.0, s.Run( "GetRingAngle", Scene.Ent( s.G ) ).N() );
		s.Dg.Class = "stargate_atlantis";
		Assert.Equal( -1.0, s.Run( "GetRingAngle", Scene.Ent( s.G ) ).N() );
		s.Dg.Class = "stargate_sg1"; s.Dg.RingRoll = null;
		Assert.Equal( -1.0, s.Run( "GetRingAngle", Scene.Ent( s.G ) ).N() );
		Assert.Equal( -1.0, s.Run( "GetRingAngle", Scene.Ent( s.K ) ).N() );
		Assert.Equal( "Ring Angle = \"270\"", Lbl( "GetRingAngle", 270.0 ) );
	}
}
