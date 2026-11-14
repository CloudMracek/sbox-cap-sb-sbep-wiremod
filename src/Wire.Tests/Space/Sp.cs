using System;
using Wire.Entities;
using Wire.Gmod;
using Wire.Space;
using SB = Wire.Space.SB;
using Wire.Space.Ent;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>Builders for the spacebuild tests: a world, a resource grid and the translated entities (Space/Ent) hooked to it.</summary>
static class Sp
{
	/// <summary>A world with the Spacebuild addons started (CAF bootstrap registers the entity classes of lua/entities).</summary>
	/// <summary>A world with CAF started. map: it is a Spacebuild map (sv_spacebuild reads its planets from the logic_case entities of the map, SB_InSpace = 1 and the addon starts).</summary>
	public static WireWorld W( bool game = false, bool map = false )
	{
		var w = new WireWorld();
		if ( game || map ) w.Game = new FakeWorld();
		if ( map ) SpacebuildMap( (FakeWorld)w.Game! );
		SB.Of( w );
		if ( map ) { w.SetTime( w.CurTime + 1.5 ); w.Timers.Run( ( name, ex ) => throw ex ); } // timer.Simple(1, ...) of Register_Environments
		return w;
	}

	/// <summary>The logic_case of a map with one far away planet (Case01 = "planet"): enough for SB_InSpace = 1.</summary>
	public static void SpacebuildMap( FakeWorld game )
	{
		var logic = new FakeEntity( 700, "logic_case" ) { Pos = new Vec3( 1000000, 0, 0 ) };
		foreach ( var (k, v) in new[] { ("Case01", "planet"), ("Case02", "10"), ("Case03", "1"), ("Case04", "1"), ("Case05", "288"), ("Case06", "288"), ("Case07", ""), ("Case08", ""), ("Case15", "0"), ("Case16", "0") } )
			logic.KeyValues.Add( new KeyValuePair<string, object>( k, v ) );
		game.All.Add( logic );
	}

	/// <summary>The water level the engine reports for the entity (Entity:WaterLevel()): needs a world made with W( true ).</summary>
	public static void Wet( Entity e, double level ) => ((FakeEntity)((FakeWorld)e.World.Wire.Game!).EntityOf( Dv( e ) )!).Water = level;

	/// <summary>The engine's way: the registry makes the device and the SpaceHost stands the scripted entity (ents.Create + Spawn) on it.</summary>
	public static T Make<T>( WireWorld w, string cls ) where T : Entity
	{
		var d = (SpaceDevice)EntityRegistry.Create( w, cls )!;
		SpaceHost.For( w ).Flush(); // with a game world the scripted entity stands once the engine entity exists
		w.SetTime( w.CurTime + 0.1 ); // CAF's ents.Create override sets ent.caf 0.1 s after the entity is made
		w.Timers.Run( ( name, ex ) => throw ex );
		return (T)d.Scripted!;
	}

	/// <summary>The device (wire ports) of a scripted entity.</summary>
	public static SpaceDevice Dv( Entity e ) => SpaceHost.For( e.World.Wire ).OwnerOf( e )!;

	public static int NetId( this ResourceNode n ) => (int)n.netid!.Value;

	/// <summary>A resource node whose network holds a tank of every given resource (name, capacity, stored).</summary>
	public static ResourceNode Grid( WireWorld w, params (string Res, double Max, double Val)[] stock )
	{
		var node = Make<ResourceNode>( w, "resource_node" );
		var cell = Make<BaseRd3Entity>( w, "base_rd3_entity" );
		var rd = RD.Of( w );
		foreach ( var (r, m, v) in stock ) rd.AddResource( cell, r, m, v );
		rd.Link( cell, node.NetId() );
		return node;
	}

	/// <summary>RD.Link(ent, netid): the device joins the node's network.</summary>
	public static T On<T>( T d, ResourceNode n ) where T : Entity
	{
		var rd = RD.Of( n.World.Wire );
		rd.RegisterNonStorageDevice( d ); // what the spawn function of the tool does for a device that holds nothing itself (a no-op for one that registered its tanks)
		rd.Link( d, n.NetId() );
		return d;
	}

	public static double Net( ResourceNode n, string res ) => RD.Of( n.World.Wire ).GetNetResourceAmount( n.NetId(), res );

	/// <summary>An earth-like planet around the origin.</summary>
	public static BaseSbPlanet2 Earth( WireWorld w, double radius = 1000 )
	{
		var p = Make<BaseSbPlanet2>( w, "base_sb_planet2" );
		p.CreateEnvironment( radius, 1, 1, 1, 288, 288, 21, 0, 79, 0, 0, "Earth" );
		return p;
	}

	/// <summary>SB.PerformEnvironmentCheckOnEnt(ent): the Spacebuild think that sets ent.environment.</summary>
	public static T Check<T>( T e ) where T : Entity { SB.Of( e.World.Wire ).PerformEnvironmentCheckOnEnt( e ); return e; }

	/// <summary>The environment (sb_space, a planet, a cube...) the Spacebuild think assigns to an entity placed at the position.</summary>
	public static object? EnvAt( WireWorld w, Vec3 pos )
	{
		var probe = Make<BaseRd3Entity>( w, "base_rd3_entity" );
		probe.SetPos( pos );
		Check( probe );
		return probe["environment"];
	}

	/// <summary>env:GetGravity()</summary>
	public static double Gravity( object? env ) => System.Convert.ToDouble( SB.Call( env, "GetGravity" ) );
	/// <summary>env:IsPlanet() / IsStar() / IsSpace()</summary>
	public static bool Is( object? env, string kind ) => SB.Call( env, "Is" + kind ) is true;

	/// <summary>ENT:SetActive(v) of a device.</summary>
	public static void Power( Entity d, double v = 1 ) => d.Call( "SetActive", v );
}

static class SpExt
{
	public static T Also<T>( this T t, System.Action<T> f ) { f( t ); return t; }
}
