using System;
using System.Collections.Generic;

namespace Wire;

/// <summary>
/// The game around wire: GMod's global libraries (ents.*, player.*, util.*, game.*, physenv.*, team.*)
/// and the prop-protection hooks, as one interface the engine layer implements. Units as in
/// <see cref="IGameEntity"/>. Hooked into <see cref="WireWorld.Game"/>; without one,
/// <see cref="EmptyGameWorld"/> answers.
/// </summary>
public interface IGameWorld
{
	/// <summary>Entity(index): null for no entity. Index 0 is the world entity (IsValid() false, as in GMod).</summary>
	IGameEntity? GetEntity( int index );
	/// <summary>The engine entity carrying a wire node (a gate's own entity, "self" in Lua), or null.</summary>
	IGameEntity? EntityOf( WireNode node );
	/// <summary>The wire node an engine entity carries (the reverse of <see cref="EntityOf"/>), or null.</summary>
	WireNode? NodeOf( IGameEntity entity );
	/// <summary>ents.GetAll(): every entity, in index order.</summary>
	IReadOnlyList<IGameEntity> GetAll();
	/// <summary>player.GetAll(); player.GetCount() is its Count.</summary>
	IReadOnlyList<IGamePlayer> GetAllPlayers();
	/// <summary>ents.FindInSphere(center, radius).</summary>
	IReadOnlyList<IGameEntity> FindInSphere( Vec3 center, double radius );
	/// <summary>ents.FindInBox(mins, maxs), mins/maxs already ordered.</summary>
	IReadOnlyList<IGameEntity> FindInBox( Vec3 mins, Vec3 maxs );

	/// <summary>util.TraceLine(tracedata).</summary>
	TraceResult TraceLine( TraceData data );
	/// <summary>util.TraceHull(tracedata): a box from Mins to Maxs swept from Start to EndPos.</summary>
	TraceResult TraceHull( TraceData data );
	/// <summary>util.IsInWorld(pos).</summary>
	bool IsInWorld( Vec3 pos );
	/// <summary>util.PointContents(pos): the CONTENTS_* bit flags at a point (0 = CONTENTS_EMPTY).</summary>
	int PointContents( Vec3 pos );

	/// <summary>WireLib.CanTool(player, ent, toolname): the CanTool hook / CPPI.</summary>
	bool CanTool( IGamePlayer player, IGameEntity ent, string toolname );
	/// <summary>WireLib.CanPhysgun(player, ent): the PhysgunPickup hook / CPPI.</summary>
	bool CanPhysgun( IGamePlayer player, IGameEntity ent );
	/// <summary>WireLib.CanProperty(player, ent, property): hook.Run("CanProperty", ...) ~= false / CPPI. The player may be null (nil).</summary>
	bool CanProperty( IGamePlayer? player, IGameEntity ent, string property );
	/// <summary>WireLib.CanEditVariable(ent, player, key, value, editor): hook.Run("CanEditVariable", ...) ~= false / CPPI.</summary>
	bool CanEditVariable( IGameEntity ent, IGamePlayer? player, string key, string value, string editType );
	/// <summary>hook.Run("Wire_CanName", name, ent, player) ~= false.</summary>
	bool WireCanName( string name, IGameEntity ent, IGamePlayer? player );

	/// <summary>GetHostName().</summary>
	string GetHostName();
	/// <summary>game.GetIPAddress(): "ip:port".</summary>
	string GetIPAddress();
	/// <summary>game.GetMap().</summary>
	string GetMap();
	/// <summary>game.MaxPlayers().</summary>
	int MaxPlayers();
	/// <summary>game.IsDedicated().</summary>
	bool IsDedicated();
	/// <summary>engine.ActiveGamemode().</summary>
	string ActiveGamemode();
	/// <summary>team.GetName(index).</summary>
	string TeamGetName( int index );

	/// <summary>physenv.GetAirDensity().</summary>
	double GetAirDensity();
	/// <summary>physenv.GetGravity() in inches/s^2 (GMod default 0, 0, -600).</summary>
	Vec3 GetGravity();
	/// <summary>physenv.GetPerformanceSettings().MaxVelocity (GMod default 4000); WireLib.clampForce derives its limit from it.</summary>
	double GetMaxVelocity();

	/// <summary>
	/// constraint.GetAllConstrainedEntities(ent): the entity and everything joined to it through constraints,
	/// directly or not; null (no value) for an invalid entity.
	/// </summary>
	IReadOnlyList<IGameEntity>? GetAllConstrainedEntities( IGameEntity ent );
}

/// <summary>The util.TraceLine / util.TraceHull argument table.</summary>
public sealed class TraceData
{
	public Vec3 Start { get; init; }
	public Vec3 EndPos { get; init; }
	/// <summary>Hull traces only.</summary>
	public Vec3 Mins { get; init; }
	public Vec3 Maxs { get; init; }
	/// <summary>Entities the trace ignores; null for none.</summary>
	public IReadOnlyList<IGameEntity>? Filter { get; init; }
}

/// <summary>
/// GMod's TraceResult table, as RANGER values carry it. A class (not a record) on purpose: like a Lua
/// table it compares by reference.
/// </summary>
public sealed class TraceResult
{
	/// <summary>The entity hit; null is NULL.</summary>
	public IGameEntity? Entity { get; init; }
	public double Fraction { get; init; }
	public double FractionLeftSolid { get; init; }
	public bool Hit { get; init; }
	public double HitBox { get; init; }
	public double HitGroup { get; init; }
	public bool HitNoDraw { get; init; }
	public bool HitNonWorld { get; init; }
	public Vec3 HitNormal { get; init; }
	public Vec3 HitPos { get; init; }
	public bool HitSky { get; init; }
	public string HitTexture { get; init; } = "";
	public bool HitWorld { get; init; }
	public double MatType { get; init; }
	/// <summary>Unit direction of the trace.</summary>
	public Vec3 Normal { get; init; }
	public double PhysicsBone { get; init; }
	public Vec3 StartPos { get; init; }
	public double SurfaceProps { get; init; }
	public bool StartSolid { get; init; }
	public bool AllSolid { get; init; }
	public double SurfaceFlags { get; init; }
	public double DispFlags { get; init; }
	public double Contents { get; init; }

	/// <summary>A trace that hit nothing: Fraction 1, HitPos at the end, "**empty**" texture.</summary>
	public static TraceResult Miss( TraceData data )
	{
		var d = data.EndPos - data.Start;
		double l = d.Length;
		return new TraceResult
		{
			Fraction = 1,
			HitPos = data.EndPos,
			StartPos = data.Start,
			Normal = l == 0 ? Vec3.Zero : d / l,
			HitTexture = "**empty**",
		};
	}
}

/// <summary>
/// The world without an engine: no entities or players, traces hit nothing, everything is allowed,
/// GMod's defaults for the physics environment.
/// </summary>
public sealed class EmptyGameWorld : IGameWorld
{
	public static readonly EmptyGameWorld Instance = new();

	public IGameEntity? GetEntity( int index ) => null;
	public IGameEntity? EntityOf( WireNode node ) => null;
	public WireNode? NodeOf( IGameEntity entity ) => null;
	public IReadOnlyList<IGameEntity> GetAll() => Array.Empty<IGameEntity>();
	public IReadOnlyList<IGamePlayer> GetAllPlayers() => Array.Empty<IGamePlayer>();
	public IReadOnlyList<IGameEntity> FindInSphere( Vec3 center, double radius ) => Array.Empty<IGameEntity>();
	public IReadOnlyList<IGameEntity> FindInBox( Vec3 mins, Vec3 maxs ) => Array.Empty<IGameEntity>();
	public TraceResult TraceLine( TraceData data ) => TraceResult.Miss( data );
	public TraceResult TraceHull( TraceData data ) => TraceResult.Miss( data );
	public bool IsInWorld( Vec3 pos ) => true;
	public int PointContents( Vec3 pos ) => 0;
	public bool CanTool( IGamePlayer player, IGameEntity ent, string toolname ) => true;
	public bool CanPhysgun( IGamePlayer player, IGameEntity ent ) => true;
	public bool CanProperty( IGamePlayer? player, IGameEntity ent, string property ) => true;
	public bool CanEditVariable( IGameEntity ent, IGamePlayer? player, string key, string value, string editType ) => true;
	public bool WireCanName( string name, IGameEntity ent, IGamePlayer? player ) => true;
	public string GetHostName() => "";
	public string GetIPAddress() => "loopback";
	public string GetMap() => "";
	public int MaxPlayers() => 1;
	public bool IsDedicated() => false;
	public string ActiveGamemode() => "";
	public string TeamGetName( int index ) => "";
	public double GetAirDensity() => 2;
	public Vec3 GetGravity() => new( 0, 0, -600 );
	public double GetMaxVelocity() => 4000;
	public IReadOnlyList<IGameEntity>? GetAllConstrainedEntities( IGameEntity ent ) => ent.IsValid ? new[] { ent } : null;
}
