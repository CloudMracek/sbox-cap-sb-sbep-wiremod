using System.Collections.Generic;
using System.Linq;
using Wire.Entities;
using Wire.Tools;
using Xunit;

namespace Wire.Tests.Tools;

public class GroupBTests2
{
	[Fact]
	public void ForcerSettingsAndGhostOffset()
	{
		var env = GBT.Mk( "forcer" );
		Assert.Equal( "forcer", env.Tool.ToolName );
		var s = env.Tool.GetConVars();
		Assert.Equal( 1.0, s["Force"] );
		Assert.Equal( 100.0, s["Length"] );
		Assert.Equal( true, s["ShowBeam"] ); // beam == 1
		Assert.Equal( false, s["Reaction"] );
		env.ConVars.Set( "multiplier", "5" );
		env.ConVars.Set( "length", "200" );
		env.ConVars.Set( "beam", "0" );
		env.ConVars.Set( "reaction", "1" );
		var e = GBT.Spawn( env );
		var d = env.DeviceOf( e );
		Assert.Equal( 5.0, d.Settings["Force"] );
		Assert.Equal( 200.0, d.Settings["Length"] );
		Assert.Equal( false, d.Settings["ShowBeam"] );
		Assert.Equal( true, d.Settings["Reaction"] );
		// ghost: OBBMins.z is -3; the grabber/forcer model sits 20 higher on the min
		var trace = GBT.Hit( GBT.World() );
		Assert.Equal( new Vec3( 0, 0, 3 ), env.Tool.PlacePos( e, trace ) );
		env.ConVars.Set( "model", "models/jaanus/wiretool/wiretool_grabber_forcer.mdl" );
		Assert.Equal( new Vec3( 0, 0, -17 ), env.Tool.PlacePos( e, trace ) );
	}

	[Fact]
	public void FreezerLinksManyWithShiftAndThinkLetsGo()
	{
		var env = GBT.Mk( "freezer" );
		Assert.Equal( "freezer", env.Tool.ToolName );
		var ctl = GBT.Spawn( env );
		var fr = (WireFreezer)env.DeviceOf( ctl );
		var a = GBT.Prop( 70 );
		var b = GBT.Prop( 71 );
		env.Tool.RightClick( GBT.Hit( ctl ) );
		env.Player.Keys.Add( GBT.InSpeed );
		Assert.True( env.Tool.RightClick( GBT.Hit( a ) ) );
		Assert.True( env.Tool.RightClick( GBT.Hit( b ) ) );
		Assert.Equal( 2, fr.Marks.Count );
		Assert.Equal( 1, env.Tool.Stage );
		env.Tool.Think();
		Assert.Equal( 1, env.Tool.Stage ); // shift still down
		env.Player.Keys.Clear();
		env.Tool.Think();
		Assert.Equal( 0, env.Tool.Stage );
		Assert.True( env.Tool.Reload( GBT.Hit( ctl ) ) );
		Assert.Empty( fr.Marks );
		Assert.Equal( "All entities unlinked from the Freezer", env.Notes.Last() );
	}

	[Fact]
	public void FriendsListNetStoresTruncatedIdsAndUpdatesEntities()
	{
		var env = GBT.Mk( "friendslist" );
		var tool = (FriendsListTool)env.Tool;
		Assert.Equal( "friendslist", tool.ToolName );
		Assert.Equal( 8, tool.MaxDefault );
		var longId = new string( 'A', 40 );
		tool.ReceiveFriends( env.Player, new[] { "STEAM_0:0:1", longId } );
		Assert.Equal( new[] { "STEAM_0:0:1", new string( 'A', 32 ) }, tool.FriendsOf( env.Player ) );
		env.ConVars.Set( "sync_with_cppi", "1" );
		var s = tool.GetConVars();
		Assert.Equal( "STEAM_0:0:1\n" + new string( 'A', 32 ), s["steamids"] );
		Assert.Equal( true, s["sync_with_cppi"] );
		Assert.Equal( false, s["save_on_entity"] );
		env.Game.GateOwner = env.Player; // the fake world answers GetPlayer() through its entity's owner
		var e = GBT.Spawn( env );
		var fl = (WireFriendsList)env.DeviceOf( e );
		Assert.Equal( new[] { "STEAM_0:0:1", new string( 'A', 32 ) }, fl.SteamIds );
		Assert.True( fl.SyncWithCppi );
		// the client sends a new list: the owner's friends lists follow
		tool.ReceiveFriends( env.Player, new[] { "STEAM_0:1:9" } );
		Assert.Equal( new[] { "STEAM_0:1:9" }, fl.SteamIds );
		// right click copies the entity's ids to the player (and sends them to the client)
		IReadOnlyList<string>? sent = null;
		tool.SendToClient += l => sent = l;
		tool.ReceiveFriends( env.Player, new[] { "x" } );
		fl.UpdateFriendslist( new[] { "STEAM_0:0:5" } );
		Assert.False( tool.RightClick( GBT.Hit( GBT.Prop( 80 ) ) ) );
		Assert.True( tool.RightClick( GBT.Hit( e ) ) );
		Assert.Equal( new[] { "STEAM_0:0:5" }, sent );
		Assert.Equal( new[] { "STEAM_0:0:5" }, tool.FriendsOf( env.Player ) );
	}

	[Fact]
	public void FriendsListReadValuesCutsLengthAndTotal()
	{
		Assert.Equal( new[] { new string( 'b', 32 ) }, FriendsListTool.ReadValues( new[] { new string( 'b', 100 ) } ) );
		// 700 strings of 100 bytes: reading stops once more than 32 * 2^11 = 65536 bytes were read (the 656th string crosses it)
		var many = Enumerable.Repeat( new string( 'c', 100 ), 700 ).ToList();
		Assert.Equal( 656, FriendsListTool.ReadValues( many ).Count );
	}

	[Fact]
	public void FxEmitterClampsDelayAndMapsEffect()
	{
		var env = GBT.Mk( "fx_emitter" );
		Assert.Equal( "fx_emitter", env.Tool.ToolName );
		var s = env.Tool.GetConVars();
		Assert.Equal( 0.07, s["delay"] );
		Assert.Equal( 2.0, s["effect"] ); // "sparks" is the second registered effect
		env.ConVars.Set( "Delay", "0.01" );
		env.ConVars.Set( "Effect", "metalsparks" );
		s = env.Tool.GetConVars();
		Assert.Equal( 0.05, s["delay"] );
		Assert.Equal( 10.0, s["effect"] );
		env.ConVars.Set( "Delay", "30" );
		Assert.Equal( 20.0, env.Tool.GetConVars()["delay"] );
		env.ConVars.Set( "Effect", "bogus" );
		Assert.False( env.Tool.GetConVars().ContainsKey( "effect" ) ); // nil in the Lua
		env.ConVars.Set( "Delay", "0.5" );
		env.ConVars.Set( "Effect", "muzzle" );
		var e = GBT.Spawn( env );
		var d = (WireFxEmitter)env.DeviceOf( e );
		Assert.Equal( 0.5, d.Delay );
		Assert.Equal( 3.0, d.Effect );
		// createflat is 1 (no extra pitch); GhostMin "y" uses OBBMins.y = -2
		Assert.Contains( "make gmod_wire_fx_emitter models/props_lab/tpplug.mdl pos=0 0 0 ang=270 0 0", env.Log );
		Assert.Equal( new Vec3( 0, 0, 2 ), e.Pos );
	}

	[Fact]
	public void GimbalReloadCopiesModel()
	{
		var env = GBT.Mk( "gimbal" );
		Assert.Equal( "gimbal", env.Tool.ToolName );
		Assert.Equal( "Gimbal (Facer)", env.Tool.DisplayName );
		Assert.Equal( 8, env.Tool.MaxDefault );
		Assert.Equal( "Copy model", env.Tool.ReloadHelp );
		var e = GBT.Spawn( env );
		Assert.IsType<WireGimbal>( env.DeviceOf( e ) );
		Assert.Contains( "make gmod_wire_gimbal models/props_c17/canister01a.mdl pos=0 0 0 ang=360 0 0", env.Log );
		e.Model = "models/props_c17/oildrum001.mdl";
		Assert.True( env.Tool.Reload( GBT.Hit( e ) ) );
		Assert.Contains( "convar wire_gimbal_model=models/props_c17/oildrum001.mdl", env.Log );
		Assert.False( env.Tool.Reload( FakeToolEnv.Hit( null, Vec3.Zero, GBT.Up ) ) );
	}
}
