using Wire.Gmod;
using Xunit;

namespace Wire.Tests.Cap;

/// <summary>The sandbox gamemode calls of Gmod/ShimToolgun.cs: limits, counts, cleanup, undo, frozen objects, PrintMessage, ghost entity.</summary>
public class ToolgunShimTests
{
	sealed class Ghost : IToolGhost { public Entity? GhostEntity { get; set; } }

	static (GmodWorld Gw, Entity Ply) Rig()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.05 };
		var gw = GmodWorld.For( w ).Enter();
		return (gw, gw.Wrap( new FakePlayer( 1, "p" ) ));
	}

	[Fact]
	public void CheckLimitReadsTheSboxMaxConvarAndTheCountOfTheValidEntities()
	{
		var (gw, ply) = Rig();
		Assert.False( ply.CheckLimit( "props" ) ); // no convar: cvars.Number( ..., 0 )
		gw.ConVars["sbox_maxprops"] = new ConVar( "2" );
		Assert.True( ply.CheckLimit( "props" ) );
		var a = gw.Create( "info_target" ); var b = gw.Create( "info_target" );
		ply.AddCount( "props", a ); ply.AddCount( "props", b );
		Assert.Equal( 2, ply.GetCount( "props" ) );
		Assert.False( ply.CheckLimit( "props" ) );
		a.Remove();
		Assert.Equal( 1, ply.GetCount( "props" ) );
		Assert.True( ply.CheckLimit( "props" ) );
		gw.ConVars["sbox_maxprops"].SetString( "-1" );
		ply.AddCount( "props", gw.Create( "info_target" ) );
		Assert.True( ply.CheckLimit( "props" ) );
	}

	[Fact]
	public void CleanupRemovesTheListedObjectsOfARegisteredType()
	{
		var (gw, ply) = Rig();
		cleanup.Register( "things" );
		var a = gw.Create( "info_target" ); var b = gw.Create( "info_target" );
		ply.AddCleanup( "things", a ); ply.AddCleanup( "things", b ); ply.AddCleanup( "things", null );
		Assert.Equal( 2, cleanup.CC_Cleanup( ply, "things" ) );
		Assert.False( a.IsValid() ); Assert.False( b.IsValid() );
		Assert.Equal( 0, cleanup.CC_Cleanup( ply, "unregistered" ) );
	}

	[Fact]
	public void UndoRemovesTheEntitiesOfTheNewestEntryAndDropsEmptyOnes()
	{
		var (gw, ply) = Rig();
		var a = gw.Create( "info_target" );
		undo.Create( "empty" ); undo.SetPlayer( ply ); undo.Finish();
		undo.Create( "one" ); undo.AddEntity( a ); undo.AddEntity( null ); undo.SetPlayer( ply ); undo.Finish();
		Assert.Single( undo.GetTable( ply ) );
		Assert.True( undo.CC_UndoLast( ply ) );
		Assert.False( a.IsValid() );
		Assert.False( undo.CC_UndoLast( ply ) );
	}

	[Fact]
	public void FrozenPhysicsObjectsAreKeptAndGivenBack()
	{
		var (gw, ply) = Rig();
		var e = gw.Create( "info_target" );
		e.PhysicsInit( 6 );
		var p = e.GetPhysicsObject()!;
		p.EnableMotion( false );
		ply.AddFrozenPhysicsObject( e, p );
		Assert.Single( ply.GetFrozenPhysicsObjects() );
		Assert.Equal( 1, ply.UnfreezePhysicsObjects() );
		Assert.Empty( ply.GetFrozenPhysicsObjects() );
	}

	[Fact]
	public void PrintMessageIsLoggedForTheClient()
	{
		var (gw, ply) = Rig();
		ply.PrintMessage( Wire.Gmod.Gmod.HUD_PRINTTALK, "hi" );
		Assert.Equal( (ply, 3, "hi"), gw.PrintedMessages[0] );
	}

	[Fact]
	public void GhostEntityIsMadeOnTheClientOfMultiplayerAndReleased()
	{
		var (gw, _) = Rig();
		gw.Register( "prop_physics", () => new Entity() );
		IToolGhost t = new Ghost();
		t.MakeGhostEntity( "models/a.mdl", new Vec3( 1, 2, 3 ), new Ang( 0, 0, 0 ) );
		Assert.Null( t.GhostEntity ); // the server of multiplayer makes none
		gw.IsClient = true;
		t.MakeGhostEntity( "models/a.mdl", new Vec3( 1, 2, 3 ), new Ang( 0, 0, 0 ) );
		var g = t.GhostEntity!;
		Assert.Equal( "models/a.mdl", g.GetModel() );
		Assert.Equal( 150, g.GetColor().A );
		t.ReleaseGhostEntity();
		Assert.Null( t.GhostEntity ); Assert.False( g.IsValid() );
	}
}
