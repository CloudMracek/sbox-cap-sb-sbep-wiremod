using System;
using System.Collections.Generic;
using Wire;

namespace Wire.Tests;

/// <summary>A scriptable physics object that records what the gates do to it.</summary>
class FakePhysics : IGamePhysics
{
	public bool IsValid { get; set; } = true;
	public Vec3 Pos, Velocity, AngleVelocity, MassCenter, Inertia;
	public Ang Angles;
	public double Mass = 10;
	public bool Moveable = true;
	public readonly List<Vec3> CenterForces = new();
	public readonly List<(Vec3 Force, Vec3 Position)> OffsetForces = new();
	public int SetVelocityCalls, SetAngleVelocityCalls;

	public Vec3 GetPos() => Pos;
	public Ang GetAngles() => Angles;
	public Vec3 GetVelocity() => Velocity;
	public void SetVelocity( Vec3 v ) { Velocity = v; SetVelocityCalls++; }
	public Vec3 GetAngleVelocity() => AngleVelocity;
	public void SetAngleVelocity( Vec3 v ) { AngleVelocity = v; SetAngleVelocityCalls++; }
	public void ApplyForceCenter( Vec3 f ) => CenterForces.Add( f );
	public void ApplyForceOffset( Vec3 f, Vec3 p ) => OffsetForces.Add( (f, p) );
	public double GetMass() => Mass;
	public void SetMass( double m ) => Mass = m;
	public Vec3 GetMassCenter() => MassCenter;
	public Vec3 GetInertia() => Inertia;
	public bool IsMoveable() => Moveable;
	/// <summary>Unrotated: a translation by Pos.</summary>
	public Vec3 LocalToWorld( Vec3 l ) => l + Pos;
	public Vec3 WorldToLocal( Vec3 w ) => w - Pos;
}

/// <summary>
/// An entity with a position and a yaw-only rotation (enough to hand-check the local/world maths):
/// forward = (cos y, sin y, 0), right = (sin y, -cos y, 0), up = (0, 0, 1).
/// </summary>
class FakeEntity : IGameEntity
{
	public FakeEntity( int index, string cls ) { EntIndex = index; ClassName = cls; }

	public bool IsValid { get; set; } = true;
	public int EntIndex { get; }
	public string ClassName { get; }
	public string LuaTypeName => GameEntity.LuaTypeOf( this );
	public override string ToString() => GameEntity.Tostring( this );

	public string Model = "", Material = "";
	public double Skin, HealthValue, Radius, Water;
	public WireColor Color = new( 255, 255, 255 );
	public Vec3 Pos, Velocity, Eye;
	public double Yaw;
	public int MoveType = 6;
	public bool Npc, Vehicle, Weapon, World, OnGround, OnFire, Held;
	public FakePhysics? Phys;
	public IGamePlayer? Owner;
	public IGameEntity? Driver;
	public List<IGameEntity> Children = new();
	public List<GameAttachment>? Attachments;
	public Dictionary<int, AttachmentPose> Poses = new();

	public string GetModel() => Model;
	public string GetMaterial() => Material;
	public double GetSkin() => Skin;
	public WireColor GetColor() => Color;
	public void SetColor( WireColor c ) => Color = c;
	public int RenderMode, RenderFX;
	public int GetRenderMode() => RenderMode;
	public void SetRenderMode( int mode ) => RenderMode = mode;
	public int GetRenderFX() => RenderFX;
	public void SetRenderFX( int fx ) => RenderFX = fx;

	double Cos => Math.Cos( Yaw * Math.PI / 180 );
	double Sin => Math.Sin( Yaw * Math.PI / 180 );
	public Vec3 GetPos() => Pos;
	public Ang GetAngles() => new( 0, Yaw, 0 );
	public Vec3 GetForward() => new( Cos, Sin, 0 );
	public Vec3 GetRight() => new( Sin, -Cos, 0 );
	public Vec3 GetUp() => new( 0, 0, 1 );
	public Vec3 GetVelocity() => Velocity;
	public Vec3 LocalToWorld( Vec3 l ) => Pos + new Vec3( l.X * Cos - l.Y * Sin, l.X * Sin + l.Y * Cos, l.Z );
	public Vec3 WorldToLocal( Vec3 w )
	{
		var d = w - Pos;
		return new Vec3( d.X * Cos + d.Y * Sin, -d.X * Sin + d.Y * Cos, d.Z );
	}
	public Ang LocalToWorldAngles( Ang l ) => new( l.P, l.Y + Yaw, l.R );
	public Ang WorldToLocalAngles( Ang w ) => new( w.P, w.Y - Yaw, w.R );
	public Vec3 EyePos() => Eye;

	public double BoundingRadius() => Radius;
	public double Health() => HealthValue;
	public double WaterLevel() => Water;
	public int GetMoveType() => MoveType;

	public virtual bool IsPlayer() => false;
	public bool IsNPC() => Npc;
	public bool IsVehicle() => Vehicle;
	public bool IsWeapon() => Weapon;
	public bool IsWorld() => World;
	public bool IsOnGround() => OnGround;
	public bool IsOnFire() => OnFire;
	public bool IsPlayerHolding() => Held;

	public IGamePhysics? GetPhysicsObject() => Phys;
	public IGamePlayer? GetPlayer() => Owner;
	public IGameEntity? GetDriver() => Driver;
	public IReadOnlyList<IGameEntity> GetChildren() => Children;
	public IReadOnlyList<GameAttachment>? GetAttachments() => Attachments;
	public int LookupAttachment( string name )
	{
		foreach ( var a in Attachments ?? new() ) if ( a.Name == name ) return a.Id;
		return -1;
	}
	public AttachmentPose? GetAttachment( int id ) => Poses.TryGetValue( id, out var p ) ? p : null;
}

class FakePlayer : FakeEntity, IGamePlayer
{
	public FakePlayer( int index, string nick ) : base( index, "player" ) => NickName = nick;

	public string NickName, Steam = "STEAM_0:1:2345";
	public bool IsAlive = true, IsCrouching, InVeh;
	public double ArmorValue, Kills, DeathCount, Connected;
	public int TeamIndex = 1001;
	public IGameEntity? Vehicle_, ActiveWeapon;
	public List<IGameEntity> Weapons = new();
	public Vec3 Aim;
	public TraceResult EyeTrace = new();

	public override bool IsPlayer() => true;
	public string Nick() => NickName;
	public string SteamID() => Steam;
	public bool Alive() => IsAlive;
	public double Armor() => ArmorValue;
	public bool Crouching() => IsCrouching;
	public double Frags() => Kills;
	public double Deaths() => DeathCount;
	public int Team() => TeamIndex;
	public double TimeConnected() => Connected;
	public bool InVehicle() => InVeh;
	public IGameEntity? GetVehicle() => Vehicle_;
	public IGameEntity? GetActiveWeapon() => ActiveWeapon;
	public IReadOnlyList<IGameEntity> GetWeapons() => Weapons;
	public Vec3 GetAimVector() => Aim;
	public TraceResult GetEyeTraceNoCursor() => EyeTrace;
	public readonly List<string> Chat = new();
	public void ChatPrint( string text ) => Chat.Add( text );
	public Vec3 PlayerColor = new( 0.24, 0.34, 0.41 ), WeaponColor = new( 0.3, 1.8, 2.1 );
	public Vec3 GetPlayerColor() => PlayerColor;
	public void SetPlayerColor( Vec3 c ) => PlayerColor = c;
	public Vec3 GetWeaponColor() => WeaponColor;
	public void SetWeaponColor( Vec3 c ) => WeaponColor = c;
	public readonly Dictionary<string, double> InfoNums = new();
	public double GetInfoNum( string cvar, double def ) => InfoNums.TryGetValue( cvar, out var v ) ? v : def;
	public readonly List<(int Type, string Text)> Messages = new();
	public void PrintMessage( int type, string text ) => Messages.Add( (type, text) );
	public readonly List<(string Text, int Type, double Duration)> Notifies = new();
	public void AddNotify( string text, int type, double duration ) => Notifies.Add( (text, type, duration) );
	public readonly List<string> Prints = new();
	public void E2Print( string text ) => Prints.Add( text );
	public readonly List<(IGamePlayer? Author, bool Console, IReadOnlyList<object?> Parts)> ColorPrints = new();
	public void E2PrintColor( IGamePlayer? author, bool console, IReadOnlyList<object?> parts ) => ColorPrints.Add( (author, console, parts) );
	public readonly List<string> Clipboard = new();
	public void E2SetClipboardText( string text ) => Clipboard.Add( text );
	public readonly List<(string Text, double Duration, bool FromPlayer)> Captions = new();
	public void E2Caption( string text, double duration, bool fromPlayer ) => Captions.Add( (text, duration, fromPlayer) );
	public readonly List<string> ClientErrors = new();
	public void WireClientError( string message ) => ClientErrors.Add( message );
}

/// <summary>A game world whose every wire node is one entity, owned by <see cref="GateOwner"/>.</summary>
class FakeWorld : IGameWorld
{
	public readonly Dictionary<int, IGameEntity> Entities = new();
	public readonly List<IGamePlayer> Players = new();
	public IGamePlayer? GateOwner;
	public List<IGameEntity> Found = new();
	public (Vec3 A, Vec3 B, double R)? LastFind;
	public TraceData? LastTrace;
	public string? LastTraceKind;
	public TraceResult? NextTrace;
	public bool AllowTool = true, AllowPhysgun = true;
	public readonly List<string> ToolChecks = new();
	public double MaxVelocity = 4000;
	readonly Dictionary<WireNode, FakeEntity> nodes = new();

	public IGameEntity? GetEntity( int index ) => Entities.TryGetValue( index, out var e ) ? e : null;
	public IGameEntity? EntityOf( WireNode node )
	{
		if ( !nodes.TryGetValue( node, out var e ) )
			nodes[node] = e = new FakeEntity( 100 + nodes.Count, "gmod_wire_gate" );
		e.Owner = GateOwner;
		return e;
	}
	public IReadOnlyList<IGamePlayer> GetAllPlayers() => Players;
	public IReadOnlyList<IGameEntity> FindInSphere( Vec3 c, double r ) { LastFind = (c, c, r); return Found; }
	public IReadOnlyList<IGameEntity> FindInBox( Vec3 mins, Vec3 maxs ) { LastFind = (mins, maxs, 0); return Found; }
	public TraceResult TraceLine( TraceData d ) { LastTrace = d; LastTraceKind = "line"; return NextTrace ?? TraceResult.Miss( d ); }
	public TraceResult TraceHull( TraceData d ) { LastTrace = d; LastTraceKind = "hull"; return NextTrace ?? TraceResult.Miss( d ); }
	public bool IsInWorld( Vec3 pos ) => true;
	public Func<Vec3, int> PointContentsAt { get; set; } = _ => 0;
	public int PointContents( Vec3 pos ) => PointContentsAt( pos );
	public bool CanTool( IGamePlayer p, IGameEntity e, string tool ) { ToolChecks.Add( tool ); return AllowTool; }
	public bool CanPhysgun( IGamePlayer p, IGameEntity e ) => AllowPhysgun;
	public string GetHostName() => "Wire Test Server";
	public string GetIPAddress() => "10.0.0.5:27015";
	public string GetMap() => "gm_construct";
	public int MaxPlayers() => 24;
	public bool IsDedicated() => true;
	public string ActiveGamemode() => "sandbox";
	public string TeamGetName( int index ) => index == 1001 ? "Unassigned" : "Team " + index;
	public double GetAirDensity() => 2;
	public Vec3 GetGravity() => new( 0, 0, -600 );
	public double GetMaxVelocity() => MaxVelocity;
}
