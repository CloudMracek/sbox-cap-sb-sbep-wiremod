using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Sg1;
using Wire.Cap.SgcMonitor;
using Wire.Cap.Weapons;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>lua/entities/sgc_server.lua on the GMod shim (Cap/SgcMonitor/SgcServer.cs).</summary>
public class SgcServerTests
{
	sealed class Rig
	{
		public WireWorld W = new();
		public GmodWorld Gw;
		public SgcServer S;
		public Rig()
		{
			W.Game = new FakeWorld(); W.TickInterval = 0.05;
			Sg1Classes.Register( W );
			Gw = SgcMonitorClasses.Register( W );
			Gw.Register( "iris_computer", () => new IrisComputer() );
			S = (SgcServer)Gw.Create( "sgc_server" );
			S.Initialize();
		}
		public void Run( double s ) { for ( var i = 0; i < s / W.TickInterval; i++ ) W.Tick(); }
	}

	[Fact]
	public void Power_boots_through_the_load_states_to_minus_one()
	{
		var r = new Rig();
		r.S.Think();
		Assert.Equal( 0, r.S.GetNW2Int( "LoadState" ) ); // State nil networks 0
		r.S.TriggerInput( "Power", 1.0 );
		Assert.True( r.S.On );
		Assert.Equal( 0, r.S.State );
		var seen = new List<int>();
		for ( var i = 0; i < 400; i++ )
		{
			r.W.Tick(); r.S.Think();
			var st = r.S.State!.Value;
			if ( seen.Count == 0 || seen[^1] != st ) seen.Add( st );
		}
		Assert.Equal( new[] { 0, -2, 1, 2, 3, 4, 5, 6, -1 }, seen );
		Assert.Equal( -1, r.S.GetNW2Int( "LoadState" ) );
		Assert.True( r.S.GetNW2Bool( "On" ) );
		Assert.False( r.S.GetNW2Bool( "Connected" ) );
		r.S.TriggerInput( "Power", 1.0 );
		Assert.False( r.S.On );
	}

	[Fact]
	public void Use_on_a_running_server_switches_it_off_after_0_8_seconds()
	{
		var r = new Rig();
		r.S.Use( null );
		Assert.True( r.S.On );
		r.S.Use( null );
		Assert.True( r.S.On );
		r.Run( 1 ); r.S.Think();
		Assert.False( r.S.On );
		r.S.TriggerInput( "Disable Use", 1.0 );
		r.S.Use( null );
		Assert.False( r.S.On );
	}

	[Fact]
	public void Touch_locks_a_group_gate_and_then_an_iris_computer()
	{
		var r = new Rig();
		var gate = (StargateSg1)r.Gw.Create( "stargate_sg1" );
		r.S.Touch( gate );
		Assert.Same( gate, r.S.LockedGate );
		Assert.Same( r.S, gate["SGCServer"] );
		Assert.Same( gate, r.S.GetNW2Entity( "Gate" ) );

		var idc = (IrisComputer)r.Gw.Create( "iris_computer" );
		idc.GDOStatus = 3;
		r.S.Touch( idc );
		Assert.Same( idc, r.S.IDCReceiver );
		Assert.True( idc.ManualOpen );

		r.S.OnRemove();
		Assert.Null( gate["SGCServer"] );
		Assert.False( idc.ManualOpen );
	}

	[Fact]
	public void InitCodes_sends_the_code_tables_with_the_menu_bit()
	{
		var r = new Rig();
		var sent = new List<(string N, object?[] A)>();
		r.Gw.OnNet += ( n, _, a ) => sent.Add( (n, a.ToArray()) );
		r.S.SelfDestructCodes["12345678"] = "Test1";
		var ply = r.Gw.Create( "player" );
		r.S.InitCodes( ply, true );
		var (name, args) = Assert.Single( sent );
		Assert.Equal( "SGCScreen", name );
		Assert.Same( r.S, args[0] );
		Assert.Equal( true, args[1] );
		var tbl = (Dictionary<object, object?>)args[2]!;
		Assert.Same( r.S.SelfDestructCodes, tbl["codes"] );
		Assert.Equal( 1.0, tbl["two_players"] );
	}

	[Fact]
	public void Server_takes_codes_only_from_the_owner()
	{
		var r = new Rig();
		var owner = r.Gw.Create( "player" );
		var other = r.Gw.Create( "player" );
		r.S.Owner = owner;
		var tbl = new Dictionary<object, object?> { ["codes"] = new Dictionary<object, object?> { ["111"] = "a" }, ["two_players"] = 0.0 };
		r.Gw.ReceiveNet( "SGCScreen", other, r.S, tbl );
		Assert.Empty( r.S.SelfDestructCodes );
		Assert.True( r.S.RequireTwoPlayers );
		r.Gw.ReceiveNet( "SGCScreen", owner, r.S, tbl );
		Assert.Equal( "a", r.S.SelfDestructCodes["111"] );
		Assert.Empty( r.S.SelfDestructResetCodes ); // tbl.reset_codes or {}
		Assert.False( r.S.RequireTwoPlayers );
	}

	[Fact]
	public void CRC_is_the_crc32_as_a_decimal_string()
	{
		Assert.Equal( "3421780262", util.CRC( "123456789" ) );
		Assert.Equal( "0", util.CRC( "" ) );
	}

	[Fact]
	public void JSON_round_trip_turns_numeric_keys_into_numbers()
	{
		var json = util.TableToJSON( new Dictionary<object, object?> { ["codes"] = new Dictionary<object, object?> { ["12345678"] = "Test1" }, ["two_players"] = 1.0 }, true );
		var back = util.JSONToTable( json )!;
		Assert.Equal( 1.0, back["two_players"] );
		var codes = (Dictionary<object, object?>)back["codes"]!;
		Assert.Equal( "Test1", codes[12345678.0] );
		Assert.Null( util.JSONToTable( "not json" ) );
	}

	[Fact]
	public void Code_menu_adds_codes_and_save_sends_them_with_the_reset_add_button_clicked_twice()
	{
		var r = new Rig();
		SgcServerCl.LoadClient( r.Gw );
		var sent = new List<(string N, object?[] A)>();
		r.Gw.OnNet += ( n, _, a ) => sent.Add( (n, a.ToArray()) );
		r.Gw.ReceiveNetClient( "SGCScreen", r.S, true, new Dictionary<object, object?> { ["codes"] = new Dictionary<object, object?>(), ["reset_codes"] = new Dictionary<object, object?>(), ["two_players"] = 1.0 } );
		var frame = SgcServerCl.Menu!;
		var entries = frame.Children.OfType<DTextEntry>().ToList();
		Assert.Equal( 4, entries.Count );
		entries[0].SetText( "12a34" ); entries[0].OnTextChanged!( entries[0] );
		Assert.Equal( "1234", entries[0].GetValueString() );
		entries[1].SetText( "Main" );
		var add = frame.Children.OfType<DButton>().First( b => b.X == 205 && b.Y == 205 ); // add (codes); the frame's own buttons come first
		add.DoClick!( add );
		entries[2].SetText( "5678" ); entries[3].SetText( "Reset" );
		SgcServerCl.saveCodes!();
		var (name, args) = Assert.Single( sent );
		Assert.Equal( "SGCScreen", name );
		var tbl = (Dictionary<object, object?>)args[1]!;
		Assert.Equal( "Main", ( (Dictionary<object, object?>)tbl["codes"]! )["1234"] );
		Assert.Equal( "Reset", ( (Dictionary<object, object?>)tbl["reset_codes"]! )["5678"] );
	}
}
