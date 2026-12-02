using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The sandbox gamemode calls of Gmod/ShimToolgun.cs against the Lua they translate (player_extension.lua, cleanup.lua, undo.lua, obj_player_extend.lua, ghostentity.lua).</summary>
public class ToolgunShimTests
{
	sealed class Ghost : IToolGhost { public Entity? GhostEntity { get; set; } }

	static (GmodWorld Gw, Entity Ply, WireWorld W) Rig()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		var gw = GmodWorld.For( w ).Enter();
		return (gw, gw.Wrap( new FakePlayer( 1, "p" ) ), w);
	}

	[Fact]
	public void CheckLimitReadsTheSboxMaxConvarAndTheCountOfTheValidEntities()
	{
		var (gw, ply, w) = Rig();
		Assert.False( ply.CheckLimit( "props" ) ); // no convar: cvars.Number( "sbox_max" .. str, 0 ), count 0 > -1
		gw.ConVars["sbox_maxprops"] = new ConVar( "2" );
		Assert.True( ply.CheckLimit( "props" ) );
		var a = gw.Create( "info_target" ); var b = gw.Create( "info_target" );
		ply.AddCount( "props", a ); ply.AddCount( "props", b );
		Assert.Equal( 2, ply.GetCount( "props" ) );
		Assert.False( ply.CheckLimit( "props" ) );
		a.Remove();
		Assert.Equal( 1, ply.GetCount( "props" ) );
		Assert.True( ply.CheckLimit( "props" ) );
		w.Tick(); // QueueUpdateCounts: the timer of the next frame sets the NWInt
		Assert.Equal( 1, ply.GetNWInt( "Count.props" ) );
		gw.ConVars["sbox_maxprops"].SetString( "-1" );
		ply.AddCount( "props", gw.Create( "info_target" ) );
		Assert.True( ply.CheckLimit( "props" ) );
	}

	[Fact]
	public void PlayerCheckLimitHookDecidesAndALimitHitIsNotSentTwiceInOneTick()
	{
		var (gw, ply, w) = Rig();
		var sent = new List<string>();
		gw.OnUmsg += ( name, to, args ) => { if ( name == "SendLua" ) sent.Add( (string)args[0] ); };
		gw.ConVars["sbox_maxprops"] = new ConVar( "0" );
		Assert.False( ply.CheckLimit( "props" ) );
		Assert.False( ply.CheckLimit( "props" ) );
		Assert.Equal( new[] { "hook.Run('LimitHit',\"props\")" }, sent ); // string.format( "hook.Run('LimitHit',%q)", str ), once per tick
		w.Tick();
		Assert.False( ply.CheckLimit( "props" ) );
		Assert.Equal( 2, sent.Count );
		hook.Add( "PlayerCheckLimit", "t", args => (string)args[1]! == "props" ? true : null );
		Assert.True( ply.CheckLimit( "props" ) );
	}

	[Fact]
	public void CleanupOnlyListsRegisteredTypesAndTheCommandRemovesThem()
	{
		var (gw, ply, _) = Rig();
		var sent = new List<string>();
		gw.OnUmsg += ( name, to, args ) => { if ( name == "SendLua" ) sent.Add( (string)args[0] ); };
		cleanup.Register( "all" ); cleanup.Register( "things" ); cleanup.Register( "things" );
		Assert.Equal( new[] { "things" }, cleanup.GetTable() );
		var a = gw.Create( "info_target" ); var b = gw.Create( "info_target" ); var c = gw.Create( "info_target" );
		ply.AddCleanup( "things", a ); ply.AddCleanup( "things", b ); ply.AddCleanup( "things", null ); ply.AddCleanup( "unregistered", c );
		cleanup.CC_Cleanup( ply, "gmod_cleanup", new[] { "unregistered" } );
		Assert.True( c.IsValid() );
		cleanup.CC_Cleanup( ply, "gmod_cleanup", new[] { "things" } );
		Assert.False( a.IsValid() ); Assert.False( b.IsValid() );
		Assert.Equal( new[] { "hook.Run('OnCleanup',\"things\")" }, sent );
	}

	[Fact]
	public void UndoFinishDropsAnEntryWithoutOwnerOrContentAndNumbersTheRest()
	{
		var (gw, ply, _) = Rig();
		var a = gw.Create( "info_target" ); var b = gw.Create( "info_target" );
		undo.Create( "empty" ); undo.SetPlayer( ply ); Assert.False( undo.Finish() );
		undo.Create( "ownerless" ); undo.AddEntity( a ); Assert.False( undo.Finish() );
		undo.Create( "one" ); undo.AddEntity( a ); undo.AddEntity( null ); undo.SetPlayer( ply ); Assert.True( undo.Finish() );
		undo.Create( "two" ); undo.AddEntity( b ); undo.SetPlayer( ply ); Assert.True( undo.Finish() );
		var mine = undo.GetTable()[ply.UniqueID()];
		Assert.Equal( new[] { 1, 2 }, mine.Keys );
		Assert.Equal( "#two", mine[2].NiceText );
		undo.CC_UndoLast( ply, "undo", System.Array.Empty<string>() );
		Assert.False( b.IsValid() ); Assert.True( a.IsValid() );
		Assert.Equal( new[] { 1 }, mine.Keys );
	}

	[Fact]
	public void UndoLastSkipsEntriesThatNoLongerDoAnythingAndRunsTheFunctionsAndHooks()
	{
		var (gw, ply, _) = Rig();
		var a = gw.Create( "info_target" ); var b = gw.Create( "info_target" );
		var log = new List<string>();
		undo.Create( "older" ); undo.AddEntity( a ); undo.SetPlayer( ply ); undo.Finish();
		undo.Create( "newer" ); undo.AddEntity( b ); undo.AddFunction( ( u, args ) => { log.Add( "fn " + args[0] ); return null; }, "x" ); undo.SetPlayer( ply ); undo.Finish();
		hook.Add( "PreUndo", "t", args => { log.Add( "pre" ); return null; } );
		hook.Add( "PostUndo", "t", args => { log.Add( "post " + args[1] ); return null; } );
		b.Remove();
		undo.CC_UndoLast( ply, "undo", System.Array.Empty<string>() ); // functions still count: 1 > 0, no recursion
		Assert.Equal( new[] { "pre", "fn x", "post 1" }, log );
		Assert.True( a.IsValid() );
		undo.CC_UndoLast( ply, "undo", System.Array.Empty<string>() );
		Assert.False( a.IsValid() );
		hook.Add( "CanUndo", "t", args => false );
		undo.Create( "vetoed" ); undo.AddEntity( gw.Create( "info_target" ) ); undo.SetPlayer( ply ); undo.Finish();
		var c = undo.GetTable()[ply.UniqueID()].Values.Last();
		undo.CC_UndoLast( ply, "undo", System.Array.Empty<string>() );
		Assert.Contains( c, undo.GetTable()[ply.UniqueID()].Values );
	}

	[Fact]
	public void FrozenPhysicsObjectsAreKeptAndGivenBackWhenTheGamemodeAllows()
	{
		var (gw, ply, _) = Rig();
		var froze = 0;
		hook.Add( "PlayerFrozeObject", "t", args => { froze++; return null; } );
		var e = gw.Create( "info_target" );
		e.PhysicsInit( 6 );
		var p = e.GetPhysicsObject()!;
		p.EnableMotion( false );
		ply.AddFrozenPhysicsObject( e, p );
		Assert.Equal( 1, froze );
		Assert.Single( ply.GetFrozenPhysicsObjects() );
		e.SetUnFreezable( true );
		Assert.Equal( 0, ply.UnfreezePhysicsObjects() ); // gmod_anchor: GetUnFreezable
		Assert.Empty( ply.GetFrozenPhysicsObjects() ); // the table is dropped all the same
		e.SetUnFreezable( false );
		ply.AddFrozenPhysicsObject( e, p );
		hook.Add( "CanPlayerUnfreeze", "t", args => false );
		Assert.Equal( 0, ply.UnfreezePhysicsObjects() );
		Assert.False( p.IsMoveable() );
		hook.Remove( "CanPlayerUnfreeze", "t" );
		ply.AddFrozenPhysicsObject( e, p );
		Assert.Equal( 1, ply.UnfreezePhysicsObjects() );
		Assert.True( p.IsMoveable() );
		Assert.Equal( 0, ply.PhysgunUnfreeze() ); // no table left
	}

	[Fact]
	public void PrintMessageIsLoggedForTheClient()
	{
		var (gw, ply, _) = Rig();
		ply.PrintMessage( Wire.Gmod.Gmod.HUD_PRINTTALK, "hi" );
		Assert.Equal( (ply, 3, "hi"), gw.PrintedMessages[0] );
	}

	[Fact]
	public void GhostEntityIsMadeOnTheClientOfMultiplayerAndReleased()
	{
		var (gw, _, _) = Rig();
		gw.Register( "prop_physics", () => new Entity() );
		IToolGhost t = new Ghost();
		t.MakeGhostEntity( "models/a.mdl", new Vec3( 1, 2, 3 ), new Ang( 0, 0, 0 ) );
		Assert.Null( t.GhostEntity ); // the server of multiplayer makes none
		gw.IsClient = true;
		t.MakeGhostEntity( "models/a.mdl", new Vec3( 1, 2, 3 ), new Ang( 0, 0, 0 ) );
		var g = t.GhostEntity!;
		Assert.Equal( "models/a.mdl", g.GetModel() );
		Assert.Equal( 150, g.GetColor().A );
		Assert.Equal( GmodConst.RENDERMODE_TRANSCOLOR, g.GetRenderMode() );
		Assert.Equal( true, g["DoNotDuplicate"] ); Assert.Equal( true, g["IsToolGhost"] );
		t.ReleaseGhostEntity();
		Assert.Null( t.GhostEntity ); Assert.False( g.IsValid() );
	}
}
