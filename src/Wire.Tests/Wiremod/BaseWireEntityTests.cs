using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Space.Ent;
using Wire.Tests.Space;
using Xunit;
using static Wire.Gmod.Gmod;

namespace Wire.Tests.Wiremod;

/// <summary>entities/base_wire_entity.lua: the overlay data and its syncing, the halos, the dupe hooks and ColorByLinkStatus.</summary>
[Collection( "WireGlobals" )]
public class BaseWireEntityTests
{
	static void Run( WireWorld w, double dt = 0.1 ) { w.SetTime( w.CurTime + dt ); w.Timers.Run( ( name, ex ) => throw ex ); }

	static (WireWorld w, GmodWorld g) World()
	{
		var w = Sp.W( game: true );
		var g = GmodWorld.For( w ).Enter();
		g.Register( "base_wire_entity", () => new BaseWireEntity() );
		return (w, g);
	}

	static Entity Ply( WireWorld w )
	{
		var p = new Victim();
		((FakeWorld)w.Game!).Players.Add( p );
		return GmodWorld.For( w ).Enter().Wrap( p );
	}

	[Fact]
	public void SetOverlayTextCutsAt12000AndStampsTheTimeOnlyOnAChange()
	{
		var (w, _) = World();
		var e = (BaseWireEntity)ents.Create( "base_wire_entity" );
		e.SetOverlayText( new string( 'a', 12005 ) );
		Assert.Equal( 12000, ((string)e.GetOverlayData()!["txt"]!).Length );
		var t0 = (double)e.OverlayData!["__time"]!;
		Run( w );
		e.SetOverlayText( new string( 'a', 12000 ) );
		Assert.Equal( t0, (double)e.OverlayData!["__time"]! );
		e.SetOverlayText( "b" );
		Assert.True( (double)e.OverlayData!["__time"]! > t0 );
		Assert.Equal( "- Wire Unnamed Ent -\nb", e.GetOverlayText() );
	}

	[Fact]
	public void ARequestSendsTheOverlayOnceAndTheTimerStopsWhenNobodyLooks()
	{
		var (w, g) = World();
		var ply = Ply( w );
		var sent = new List<(string, Entity?, object?[])>();
		g.OnNet += ( name, target, args ) => sent.Add( (name, target, args.ToArray()) );
		var e = (BaseWireEntity)ents.Create( "base_wire_entity" );
		Run( w ); // __time must be newer than the 0 of the request
		e.SetOverlayText( "hello" );

		g.ReceiveNet( "wire_overlay_request", ply, true, e, 0.0 );
		Assert.Single( sent );
		Assert.Equal( "wire_overlay_data", sent[0].Item1 );
		Assert.Same( ply, sent[0].Item2 );
		Assert.Same( e, sent[0].Item3[0] );
		Assert.True( timer.Exists( "WireOverlayUpdate" ) );

		Run( w ); // nothing new: the row holds the __time already sent
		Assert.Single( sent );
		e.SetOverlayText( "changed" );
		Run( w );
		Assert.Equal( 2, sent.Count );

		g.ReceiveNet( "wire_overlay_request", ply, false );
		Assert.True( timer.Exists( "WireOverlayUpdate" ) );
		Run( w, 0.2 );
		Assert.False( timer.Exists( "WireOverlayUpdate" ) );
	}

	[Fact]
	public void TheClientStoresTheReceivedTable()
	{
		var (_, g) = World();
		var e = (BaseWireEntity)ents.Create( "base_wire_entity" );
		var data = new Dictionary<string, object?> { ["txt"] = "x", ["__time"] = 1.0 };
		g.ReceiveNetClient( "wire_overlay_data", e, data );
		Assert.Same( data, e.OverlayData );
	}

	[Fact]
	public void TheOutlineQueuesEachEntityOnceAndPreDrawHalosFlushesTheList()
	{
		World();
		var a = (BaseWireEntity)ents.Create( "base_wire_entity" );
		var b = (BaseWireEntity)ents.Create( "base_wire_entity" );
		ClientDraw.Calls.Clear();
		a.DrawEntityOutline(); a.DrawEntityOutline(); b.DrawEntityOutline();
		hook.Call( "PreDrawHalos" );
		Assert.Equal( $"halo.Add({a.EntIndex()},{b.EntIndex()},100,100,255,3,3,1,True,True)", Assert.Single( ClientDraw.Calls ) );
		hook.Call( "PreDrawHalos" );
		Assert.Single( ClientDraw.Calls );
	}

	[Fact]
	public void InitializeNamesTheDebugNameAfterThePrintName()
	{
		World();
		var e = (BaseWireEntity)ents.Create( "base_wire_entity" );
		e.Initialize();
		Assert.Equal( "Unnamed Ent", e.WireDebugName );
		var f = (BaseWireEntity)ents.Create( "base_wire_entity" );
		f.WireDebugName = "Kept";
		f.Initialize();
		Assert.Equal( "Kept", f.WireDebugName );
	}

	[Fact]
	public void TheCopyDropsTheOverlayAndTheDebugName()
	{
		World();
		var e = (BaseWireEntity)ents.Create( "base_wire_entity" );
		e.PreEntityCopy();
		Assert.True( e.EntityMods.ContainsKey( "WireDupeInfo" ) );
		var t = new Dictionary<string, object?> { ["OverlayData"] = 1, ["lastWireOverlayUpdate"] = 2, ["WireDebugName"] = "n", ["Other"] = 3 };
		e.OnEntityCopyTableFinish( t );
		Assert.Equal( new[] { "Other" }, t.Keys.ToArray() );
	}

	[Fact]
	public void ThePasteAppliesTheDupeInfoAndClearsTheFlag()
	{
		World();
		var e = (BaseWireEntity)ents.Create( "base_wire_entity" );
		e.OnDuplicated();
		Assert.True( e.DuplicationInProgress );
		e.EntityMods["WireDupeInfo"] = new Dictionary<string, object?>();
		e.PostEntityPaste( null, e, new Dictionary<int, Entity>() );
		Assert.Null( e.DuplicationInProgress );
	}

	[Fact]
	public void ColorByLinkStatusKeepsTheAlpha()
	{
		World();
		var e = (BaseWireEntity)ents.Create( "base_wire_entity" );
		e.SetColor( new WireColor( 1, 2, 3, 40 ) );
		e.ColorByLinkStatus( BaseWireEntity.LINK_STATUS_UNLINKED );
		Assert.Equal( new WireColor( 255, 0, 0, 40 ), e.GetColor() );
		e.ColorByLinkStatus( BaseWireEntity.LINK_STATUS_INACTIVE );
		Assert.Equal( new WireColor( 255, 165, 0, 40 ), e.GetColor() );
		e.ColorByLinkStatus( BaseWireEntity.LINK_STATUS_ACTIVATED );
		Assert.Equal( new WireColor( 0, 255, 0, 40 ), e.GetColor() );
		e.ColorByLinkStatus( 7 );
		Assert.Equal( new WireColor( 255, 255, 255, 40 ), e.GetColor() );
	}
}
