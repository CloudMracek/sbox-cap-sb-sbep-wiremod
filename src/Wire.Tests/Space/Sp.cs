using System;
using Wire.Entities;
using Wire.Space;
using Xunit;

namespace Wire.Tests.Space;

/// <summary>Builders for the spacebuild tests: a world, a resource grid and devices hooked to it.</summary>
static class Sp
{
	public static WireWorld W() => new();

	/// <summary>A resource node whose network holds a tank of every given resource (name, capacity, stored).</summary>
	public static ResourceNode Grid( WireWorld w, params (string Res, double Max, double Val)[] stock )
	{
		var node = new ResourceNode( w );
		var cell = new Rd3Entity( w );
		foreach ( var (r, m, v) in stock ) cell.AddResource( r, m, v );
		cell.LinkTo( node.NetId );
		return node;
	}

	public static T On<T>( T d, ResourceNode n ) where T : RdDevice { d.LinkTo( n.NetId ); return d; }

	public static double Net( ResourceNode n, string res ) => RdSystem.Of( n.World ).GetNetResourceAmount( n.NetId, res );

	/// <summary>An earth-like planet around the origin.</summary>
	public static SbPlanet2 Earth( WireWorld w, double radius = 1000 )
	{
		var p = new SbPlanet2( w );
		p.CreateEnvironment( radius, 1, 1, 1, 288, 288, 21, 0, 79, 0, 0, "Earth" );
		return p;
	}

	public static void Power( RdDevice d, double v = 1 ) => d.SetActive( v );
}

static class SpExt
{
	public static T Also<T>( this T t, System.Action<T> f ) { f( t ); return t; }
}
