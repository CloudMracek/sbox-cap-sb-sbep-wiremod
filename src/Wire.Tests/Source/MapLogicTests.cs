using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using Wire.Source;
using Xunit;

namespace Wire.Tests.Source;

/// <summary>
/// The map entities of mapentities.cpp / util.cpp as sb_caexian uses them: lump text -> LINK_ENTITY_TO_CLASS factory -> ParseMapData ->
/// Spawn -> Activate, then the I/O between them over the world's ticks.
/// </summary>
public class MapLogicTests
{
	static (WireWorld w, GmodWorld g, List<CBaseEntity> ents) Load( string lump, params MapEntities.BrushModel[] models )
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		var g = GmodWorld.For( w );
		var q = CEventQueue.For( g );
		q.gEntList.BrushModels.Add( new MapEntities.BrushModel( new Vec3( -1, -1, -1 ), new Vec3( 1, 1, 1 ), new Vec3( 0, 0, 0 ) ) ); // *0 world
		q.gEntList.BrushModels.AddRange( models );
		var ents = MapEntitiesSrc.MapEntity_ParseAllEntities( MapEntities.Parse( lump ), null, true );
		return (w, g, ents);
	}

	static void Run( WireWorld w, double seconds )
	{
		for ( var t = 0.0; t < seconds; t += w.TickInterval ) w.Tick();
	}

	static variant_t FloatV( float f ) { var v = new variant_t(); v.SetFloat( f ); return v; }
	static T Named<T>( List<CBaseEntity> ents, string name ) where T : CBaseEntity => (T)ents.First( e => e.GetEntityName() == name );

	[Fact]
	public void TheFactoryMakesTheLinkedClassesAndRefusesTheOthers()
	{
		var (_, _, ents) = Load( "{\n\"classname\" \"logic_relay\"\n\"targetname\" \"r\"\n}\n{\n\"classname\" \"light\"\n}\n{\n\"classname\" \"func_door_rotating\"\n\"model\" \"*1\"\n}\n"
			+ "{\n\"classname\" \"info_target\"\n\"targetname\" \"t\"\n}\n",
			new MapEntities.BrushModel( new Vec3( -8, -8, -8 ), new Vec3( 8, 8, 8 ), new Vec3() ) );
		Assert.Equal( new[] { "CLogicRelay", "CRotDoor", "CInfoTarget" }, ents.Select( e => e.GetType().Name ).ToArray() );
		Assert.Equal( "func_door_rotating", ents[1].GetClassname() );
		Assert.True( CEntityFactoryDictionary.CanCreateEntityClass( "TRIGGER_MULTIPLE" ) ); // CUtlDict( true ): case-insensitive
		Assert.False( CEntityFactoryDictionary.CanCreateEntityClass( "light" ) );
	}

	[Fact]
	public void LogicAutoFiresOnMapSpawnAfterActivateAndRemovesItself()
	{
		var (w, _, ents) = Load( "{\n\"classname\" \"logic_auto\"\n\"spawnflags\" \"1\"\n\"OnMapSpawn\" \"b,Disable,,0,-1\"\n}\n"
			+ "{\n\"classname\" \"func_brush\"\n\"targetname\" \"b\"\n\"model\" \"*1\"\n}\n",
			new MapEntities.BrushModel( new Vec3( -8, -8, -8 ), new Vec3( 8, 8, 8 ), new Vec3() ) );
		var b = Named<CFuncBrush>( ents, "b" );
		Assert.True( b.IsOn() );
		Run( w, 0.1 );
		Assert.True( b.IsOn() ); // CLogicAuto::Activate thinks at +0.2
		Run( w, 0.3 );
		Assert.False( b.IsOn() );
		Assert.False( ents[0].IsValid() ); // SF_AUTO_FIREONCE: UTIL_Remove
	}

	[Fact]
	public void LogicRelayDelaysAndCancelPendingDropsTheQueuedOutputs()
	{
		var (w, _, ents) = Load( "{\n\"classname\" \"logic_relay\"\n\"targetname\" \"r\"\n\"OnTrigger\" \"b,Toggle,,1,-1\"\n}\n"
			+ "{\n\"classname\" \"func_brush\"\n\"targetname\" \"b\"\n\"model\" \"*1\"\n}\n",
			new MapEntities.BrushModel( new Vec3( -8, -8, -8 ), new Vec3( 8, 8, 8 ), new Vec3() ) );
		var r = Named<CLogicRelay>( ents, "r" );
		var b = Named<CFuncBrush>( ents, "b" );
		r.AcceptInput( "Trigger", null, null, new variant_t(), 0 );
		Run( w, 0.5 );
		Assert.True( b.IsOn() );
		Run( w, 0.6 );
		Assert.False( b.IsOn() );

		r.AcceptInput( "Trigger", null, null, new variant_t(), 0 );
		Run( w, 0.3 );
		r.AcceptInput( "CancelPending", null, null, new variant_t(), 0 );
		Run( w, 1.0 );
		Assert.False( b.IsOn() ); // the second Toggle never arrived
	}

	[Fact]
	public void LogicCaseFiresTheMatchingCaseOrDefault()
	{
		var (w, _, ents) = Load( "{\n\"classname\" \"logic_case\"\n\"targetname\" \"c\"\n\"Case01\" \"7\"\n\"Case02\" \"x\"\n"
			+ "\"OnCase02\" \"b,Disable,,0,-1\"\n\"OnDefault\" \"b2,Disable,,0,-1\"\n}\n"
			+ "{\n\"classname\" \"func_brush\"\n\"targetname\" \"b\"\n\"model\" \"*1\"\n}\n{\n\"classname\" \"func_brush\"\n\"targetname\" \"b2\"\n\"model\" \"*1\"\n}\n",
			new MapEntities.BrushModel( new Vec3( -8, -8, -8 ), new Vec3( 8, 8, 8 ), new Vec3() ) );
		var c = Named<CLogicCase>( ents, "c" );
		var v = new variant_t(); v.SetString( "x" );
		c.AcceptInput( "InValue", null, null, v, 0 );
		Run( w, 0.05 );
		Assert.False( Named<CFuncBrush>( ents, "b" ).IsOn() );
		Assert.True( Named<CFuncBrush>( ents, "b2" ).IsOn() );
		v.SetString( "nope" );
		c.AcceptInput( "InValue", null, null, v, 0 );
		Run( w, 0.05 );
		Assert.False( Named<CFuncBrush>( ents, "b2" ).IsOn() );
	}

	[Fact]
	public void FuncDoorOpensByItsSizeMinusLipAndFiresOnFullyOpen()
	{
		// a 64 high door moving up (movedir -90 0 0) at 100 u/s with lip 4: travel (64 - 2) - 4 = 58 (doors.cpp: vecOBB -= Vector( 2, 2, 2 ))
		var (w, _, ents) = Load( "{\n\"classname\" \"func_door\"\n\"targetname\" \"d\"\n\"model\" \"*1\"\n\"origin\" \"0 0 32\"\n\"movedir\" \"-90 0 0\"\n"
			+ "\"speed\" \"100\"\n\"lip\" \"4\"\n\"wait\" \"-1\"\n\"spawnflags\" \"0\"\n\"OnFullyOpen\" \"b,Disable,,0,-1\"\n}\n"
			+ "{\n\"classname\" \"func_brush\"\n\"targetname\" \"b\"\n\"model\" \"*2\"\n}\n",
			new MapEntities.BrushModel( new Vec3( -32, -4, -32 ), new Vec3( 32, 4, 32 ), new Vec3( 0, 0, 32 ) ),
			new MapEntities.BrushModel( new Vec3( -8, -8, -8 ), new Vec3( 8, 8, 8 ), new Vec3() ) );
		var d = Named<CBaseDoor>( ents, "d" );
		d.AcceptInput( "Open", null, null, new variant_t(), 0 );
		Run( w, 0.3 );
		Assert.Equal( TOGGLE_STATE.TS_GOING_UP, d.m_toggle_state );
		Run( w, 0.5 );
		Assert.Equal( TOGGLE_STATE.TS_AT_TOP, d.m_toggle_state );
		Assert.Equal( 90, d.GetAbsOrigin().Z, 1 );
		Assert.False( Named<CFuncBrush>( ents, "b" ).IsOn() );
	}

	[Fact]
	public void FuncRotatingStartsAtMaxSpeedWithoutAcceleration()
	{
		var (w, _, ents) = Load( "{\n\"classname\" \"func_rotating\"\n\"targetname\" \"f\"\n\"model\" \"*1\"\n\"maxspeed\" \"90\"\n\"spawnflags\" \"1\"\n}\n",
			new MapEntities.BrushModel( new Vec3( -8, -8, -8 ), new Vec3( 8, 8, 8 ), new Vec3() ) );
		var f = Named<CFuncRotating>( ents, "f" );
		Run( w, 1.0 ); // SF_BRUSH_ROTATE_START_ON
		Assert.Equal( 90, f.GetLocalAngularVelocity().Y, 3 );
		var y0 = f.GetLocalAngles().Y;
		Run( w, 0.5 );
		Assert.InRange( System.Math.Abs( ((f.GetLocalAngles().Y - y0) % 360 + 540) % 360 - 180 ), 40, 50 );
		f.AcceptInput( "Stop", null, null, new variant_t(), 0 );
		Run( w, 0.1 );
		Assert.Equal( 0, f.GetLocalAngularVelocity().Y, 3 );
	}

	[Fact]
	public void TriggerMultipleFiresOnStartTouchAndOnEndTouch()
	{
		var (w, g, ents) = Load( "{\n\"classname\" \"trigger_multiple\"\n\"targetname\" \"t\"\n\"model\" \"*1\"\n\"spawnflags\" \"64\"\n\"wait\" \"0.5\"\n"
			+ "\"OnStartTouch\" \"b,Disable,,0,-1\"\n\"OnEndTouchAll\" \"b,Enable,,0,-1\"\n}\n"
			+ "{\n\"classname\" \"func_brush\"\n\"targetname\" \"b\"\n\"model\" \"*1\"\n}\n{\n\"classname\" \"info_target\"\n\"targetname\" \"p\"\n}\n",
			new MapEntities.BrushModel( new Vec3( -8, -8, -8 ), new Vec3( 8, 8, 8 ), new Vec3() ) );
		var p = Named<CInfoTarget>( ents, "p" );
		var inside = false;
		g.TouchProbe = e => inside && e.GetName() == "t" ? new Entity[] { p } : System.Array.Empty<Entity>();
		Run( w, 0.1 );
		var b = Named<CFuncBrush>( ents, "b" );
		Assert.True( b.IsOn() );
		inside = true;
		Run( w, 0.1 );
		Assert.False( b.IsOn() );
		inside = false;
		Run( w, 0.1 );
		Assert.True( b.IsOn() );
	}

	[Fact]
	public void AmbientGenericStartsALoopingSoundOnActivateAndStopsIt()
	{
		var (w, g, ents) = Load( "{\n\"classname\" \"ambient_generic\"\n\"targetname\" \"s\"\n\"message\" \"ambient/hum.wav\"\n\"health\" \"8\"\n\"radius\" \"1250\"\n"
			+ "\"pitch\" \"100\"\n\"pitchstart\" \"100\"\n\"spawnflags\" \"0\"\n}\n" );
		var heard = new List<EmitSound_t>();
		CEventQueue.For( g ).OnSound += ( e, ep ) => heard.Add( ep );
		var s = Named<CAmbientGeneric>( ents, "s" );
		Assert.True( s.m_fActive ); // not START_SILENT, looping: Precache marks it active and Activate sent it before this hook
		s.AcceptInput( "StopSound", null, null, new variant_t(), 0 );
		Assert.Contains( heard, ep => ep.m_nFlags == EmitSound_t.SND_STOP && ep.m_pSoundName == "ambient/hum.wav" );
		s.AcceptInput( "PlaySound", null, null, new variant_t(), 0 );
		var start = heard.Last();
		Assert.Equal( EmitSound_t.SND_NOFLAGS, start.m_nFlags );
		Assert.Equal( 0.8f, start.m_flVolume, 3 ); // health 8 -> volrun 80
		Assert.Equal( (int)(40 + 20 * System.Math.Log10( 1250 / 36.0 )), start.m_SoundLevel );
	}

	[Fact]
	public void FuncButtonPressedByUseFiresOnPressed()
	{
		var (w, _, ents) = Load( "{\n\"classname\" \"func_button\"\n\"targetname\" \"bt\"\n\"model\" \"*1\"\n\"spawnflags\" \"1025\"\n\"speed\" \"5\"\n\"wait\" \"1\"\n"
			+ "\"OnPressed\" \"b,Toggle,,0,-1\"\n}\n{\n\"classname\" \"func_brush\"\n\"targetname\" \"b\"\n\"model\" \"*1\"\n}\n",
			new MapEntities.BrushModel( new Vec3( -8, -8, -8 ), new Vec3( 8, 8, 8 ), new Vec3() ) );
		var bt = Named<CBaseButton>( ents, "bt" );
		bt.AcceptInput( "Press", null, null, new variant_t(), 0 );
		Run( w, 0.1 );
		Assert.False( Named<CFuncBrush>( ents, "b" ).IsOn() );
	}

	static string Asset( string name )
	{
		var dir = new System.IO.DirectoryInfo( System.AppContext.BaseDirectory );
		while ( dir != null && !System.IO.Directory.Exists( System.IO.Path.Combine( dir.FullName, "sources" ) ) ) dir = dir.Parent;
		return System.IO.File.ReadAllText( System.IO.Path.Combine( dir!.FullName, "sbox", "Assets", "maps", name ), System.Text.Encoding.Latin1 );
	}

	[Fact]
	public void SbCaexianSpawnsEveryLinkedEntityAndTheSkyDoorRelayOpensTheDoors()
	{
		var w = new WireWorld { Game = new FakeWorld(), TickInterval = 0.015 };
		var g = GmodWorld.For( w );
		CEventQueue.For( g ).gEntList.BrushModels.AddRange( MapEntities.ParseBrushModels( Asset( "sb_caexian.models" ) ) );
		var ents = MapEntitiesSrc.MapEntity_ParseAllEntities( MapEntities.Parse( Asset( "sb_caexian.ents" ) ), null, true );
		var counts = ents.GroupBy( e => e.GetClassname() ).ToDictionary( x => x.Key, x => x.Count() );
		Assert.Equal( 13, counts["func_door"] );
		Assert.Equal( 12, counts["func_door_rotating"] );
		Assert.Equal( 13, counts["func_button"] );
		Assert.Equal( 9, counts["func_movelinear"] );
		Assert.Equal( 28, counts["func_rotating"] );
		Assert.Equal( 28, counts["func_brush"] );
		Assert.Equal( 20, counts["ambient_generic"] );
		Assert.Equal( 6, counts["trigger_multiple"] );
		Assert.Equal( 4, counts["trigger_hurt"] );
		Assert.Equal( 4, counts["trigger_physics_trap"] );
		Assert.Equal( 2, counts["trigger_teleport"] );
		Assert.Equal( 4, counts["logic_case"] );
		Assert.Equal( 2, counts["logic_relay"] );
		Assert.Equal( 11, counts["info_target"] );

		var relay = Named<CLogicRelay>( ents, "sky_door_relay_open" );
		var door = (CBaseDoor)ents.First( e => e.GetEntityName() == "sky_door_1" );
		var closed = door.GetAbsOrigin();
		relay.AcceptInput( "Trigger", null, null, new variant_t(), 0 );
		Run( w, 30 );
		Assert.Equal( TOGGLE_STATE.TS_AT_TOP, door.m_toggle_state );
		Assert.NotEqual( closed, door.GetAbsOrigin() );
	}

	[Fact]
	public void SpawnPointsWaterLodAndOccluderAreMadeWithTheirKeyvalues()
	{
		var (_, _, ents) = Load( "{\n\"classname\" \"info_player_start\"\n\"origin\" \"1 2 3\"\n}\n"
			+ "{\n\"classname\" \"water_lod_control\"\n\"cheapwaterstartdistance\" \"300\"\n}\n"
			+ "{\n\"classname\" \"func_occluder\"\n\"targetname\" \"o\"\n\"StartActive\" \"0\"\n\"occludernumber\" \"2\"\n\"model\" \"\"\n}\n" );
		Assert.Equal( 3, ents.Count );
		Assert.Equal( 3.0, ents[0].GetAbsOrigin().Z );
		var lod = Assert.IsType<CWaterLODControl>( ents[1] );
		Assert.Equal( 300f, lod.m_flCheapWaterStartDistance );
		Assert.Equal( 2000f, lod.m_flCheapWaterEndDistance ); // the constructor's default
		var v = new variant_t(); v.SetString( "55" );
		lod.AcceptInput( "SetCheapWaterEndDistance", null, null, v, 0 );
		Assert.Equal( 55f, lod.m_flCheapWaterEndDistance );
		var o = Named<CFuncOccluder>( ents, "o" );
		Assert.False( o.m_bActive );
		Assert.Equal( 2, o.m_nOccluderIndex );
		o.AcceptInput( "Toggle", null, null, new variant_t(), 0 );
		Assert.True( o.m_bActive );
	}

	[Fact]
	public void TeslaArcsOnDoSparkAndEveryIntervalWhileOn()
	{
		var (w, _, ents) = Load( "{\n\"classname\" \"point_tesla\"\n\"targetname\" \"t\"\n\"origin\" \"1 2 3\"\n\"m_Color\" \"255 128 0\"\n\"m_flRadius\" \"90\"\n\"interval_min\" \"0.5\"\n\"interval_max\" \"0.5\"\n\"beamcount_min\" \"6\"\n\"beamcount_max\" \"6\"\n}\n" );
		var t = Named<CTesla>( ents, "t" );
		var msgs = new List<CTesla.DoSparkMessage>();
		void On( CTesla.DoSparkMessage m ) { if ( m.Tesla == t ) msgs.Add( m ); }
		CTesla.OnDoSpark += On;
		try
		{
			Run( w, 1.0 );
			Assert.Empty( msgs ); // m_bOn is off: no think
			t.AcceptInput( "DoSpark", null, null, new variant_t(), 0 );
			Assert.Single( msgs );
			Assert.Equal( 90f, msgs[0].Radius );
			Assert.Equal( 6, msgs[0].NumBeams );
			Assert.Equal( new color32( 255, 128, 0, 0 ), msgs[0].Color );
			Assert.Equal( 3.0, msgs[0].Origin.Z );
			t.AcceptInput( "TurnOn", null, null, new variant_t(), 0 );
			Run( w, 2.2 );
			Assert.InRange( msgs.Count, 4, 6 );
			int n = msgs.Count;
			t.AcceptInput( "TurnOff", null, null, new variant_t(), 0 );
			Run( w, 2.0 );
			Assert.Equal( n, msgs.Count );
		}
		finally { CTesla.OnDoSpark -= On; }
	}

	[Fact]
	public void AreaPortalWindowStealsItsTargetsModelAndFadesByDistance()
	{
		var (w, _, ents) = Load( "{\n\"classname\" \"func_brush\"\n\"targetname\" \"glass\"\n\"model\" \"*2\"\n}\n{\n\"classname\" \"func_areaportalwindow\"\n\"targetname\" \"win\"\n\"target\" \"glass\"\n\"portalnumber\" \"7\"\n\"FadeStartDist\" \"88\"\n\"FadeDist\" \"186\"\n}\n",
			new MapEntities.BrushModel( new Vec3( 0, 0, 0 ), new Vec3( 1, 1, 1 ), new Vec3( 0, 0, 0 ) ),
			new MapEntities.BrushModel( new Vec3( -50, -50, -50 ), new Vec3( 50, 50, 50 ), new Vec3( 0, 0, 0 ) ) );
		var win = Named<CFuncAreaPortalWindow>( ents, "win" );
		var glass = Named<CBaseEntity>( ents, "glass" );
		Assert.Equal( 1, AreaPortalEngine.AreaPortalState[7] );
		Assert.True( glass.IsEffectActive( CBaseEntity.EF_NODRAW ) );
		Assert.Equal( glass.GetModelName(), win.GetModelName() );
		Assert.Contains( win, CFuncAreaPortalBase.g_AreaPortals );
		bool open = true;
		Assert.True( win.IsWindowOpen( new Vec3( 200, 0, 0 ), 1 ) );	// 150 from the bounds <= 186 + 10
		Assert.False( win.IsWindowOpen( new Vec3( 300, 0, 0 ), 1 ) );
		Assert.False( win.UpdateVisibility( new Vec3( 300, 0, 0 ), 1, ref open ) );
		Assert.False( open );
		win.AcceptInput( "SetFadeEndDistance", null, null, FloatV( 400 ), 0 );
		Assert.Equal( 400f, win.m_flFadeDist );
	}

	[Fact]
	public void LadderCollectsItsDismountPointsAndKeepsItsEndPointsRelativeToItsOrigin()
	{
		var before = CInfoLadderDismount.GetDismountCount();
		var (w, _, ents) = Load( "{\n\"point1\" \"6284.01 -7846 -10114\"\n\"point0\" \"6284.01 -7846 -9846\"\n\"origin\" \"6284.63 -7847.3 -10113\"\n\"classname\" \"func_useableladder\"\n\"targetname\" \"lad\"\n}\n"
			+ "{\n\"origin\" \"6332 -7854 -9882\"\n\"classname\" \"info_ladder_dismount\"\n}\n"
			+ "{\n\"origin\" \"6284 -7898 -10114\"\n\"classname\" \"info_ladder_dismount\"\n}\n"
			+ "{\n\"origin\" \"0 0 0\"\n\"classname\" \"info_ladder_dismount\"\n}\n"
			+ "{\n\"origin\" \"6284 -7890 -9990\"\n\"classname\" \"info_ladder_dismount\"\n\"target\" \"other\"\n}\n" );
		var lad = Named<CFuncLadder>( ents, "lad" );
		Assert.Equal( before + 4, CInfoLadderDismount.GetDismountCount() );
		Assert.Equal( 2, lad.GetDismountCount() );	// the far one is out of the radius, the targeted one targets another entity
		lad.GetTopPosition( out var top );
		lad.GetBottomPosition( out var bottom );
		Assert.True( top.Z > bottom.Z );
		lad.ComputeLadderDir( out var dir );
		Assert.Equal( top - bottom, dir );
		Assert.True( lad.IsEnabled() );
		lad.AcceptInput( "Disable", null, null, new variant_t(), 0 );
		Assert.False( lad.IsEnabled() );
		Assert.Equal( "ladder", CFuncLadder.FuncLadder_GetSurfaceprops( lad ) );
		Assert.False( lad.DontGetOnLadder() );
	}

	[Fact]
	public void PointSpotlightWithoutNameOrParentLeavesOnlyItsBeam()
	{
		// the map's point_spotlight: spawnflags 3, no targetname, no parent -> efficient path, Activate removes spotlight and end, the beam stays
		var (w, g, ents) = Load( "{\n\"origin\" \"6284 -9166 -10164\"\n\"angles\" \"75 90 -90\"\n\"spotlightwidth\" \"80\"\n\"spotlightlength\" \"800\"\n\"spawnflags\" \"3\"\n\"classname\" \"point_spotlight\"\n}\n" );
		Assert.DoesNotContain( ents, e => e is CPointSpotlight && !e.IsMarkedForDeletion() );
		Assert.DoesNotContain( ents, e => e is CSpotlightEnd && !e.IsMarkedForDeletion() );
		var beam = CEventQueue.For( g ).gEntList.FindEntityByClassnameWithin( null, "beam", new Vec3( 6284, -9166, -10164 ), 100 );
		Assert.IsType<CBeam>( beam );
		Assert.Equal( CBeam.BEAM_POINTS, ((CBeam)beam!).m_nBeamType );
	}

	[Fact]
	public void PropDynamicTakesTheSkinInputAndKeepsItsModel()
	{
		var (w, _, ents) = Load( "{\n\"origin\" \"6150 -8034 -10113.3\"\n\"targetname\" \"console\"\n\"solid\" \"6\"\n\"skin\" \"1\"\n\"health\" \"50\"\n\"model\" \"models/zsdaniel/atlantis_console/console.mdl\"\n\"classname\" \"prop_dynamic_override\"\n}\n"
			+ "{\n\"origin\" \"0 0 0\"\n\"targetname\" \"ghost\"\n\"solid\" \"0\"\n\"model\" \"models/x.mdl\"\n\"classname\" \"prop_dynamic\"\n}\n"
			+ "{\n\"origin\" \"0 0 0\"\n\"targetname\" \"nomodel\"\n\"classname\" \"prop_dynamic\"\n}\n" );
		var c = Named<CDynamicProp>( ents, "console" );
		Assert.Equal( 1, c.m_nSkin );
		Assert.Equal( "models/zsdaniel/atlantis_console/console.mdl", c.GetModelName() );
		Assert.Equal( "prop_dynamic", c.GetClassname() );	// CDynamicProp::Spawn condenses prop_dynamic_override once Spawn has run
		Assert.Equal( 0, c.m_iHealth );	// CBreakableProp::Spawn: no chunks and no interaction (no propdata): health 0, DAMAGE_EVENTS_ONLY
		c.AcceptInput( "Skin", null, null, FloatV( 0 ), 0 );
		Assert.Equal( 0, c.m_nSkin );
		c.AcceptInput( "Skin", null, null, FloatV( 1 ), 0 );
		Assert.Equal( 1, c.m_nSkin );
		Assert.Equal( CBaseEntity.SOLID_VPHYSICS, c.GetSolid() );
		var g = Named<CDynamicProp>( ents, "ghost" );
		Assert.Equal( CBaseEntity.SOLID_OBB, g.GetSolid() );	// not solid prop_dynamic: OBB + FSOLID_NOT_SOLID
		Assert.True( g.IsSolidFlagSet( CBaseEntity.FSOLID_NOT_SOLID ) );
		g.AcceptInput( "TurnOff", null, null, new variant_t(), 0 );
		Assert.True( g.IsEffectActive( CBaseEntity.EF_NODRAW ) );
		g.AcceptInput( "TurnOn", null, null, new variant_t(), 0 );
		Assert.False( g.IsEffectActive( CBaseEntity.EF_NODRAW ) );
	}
}
