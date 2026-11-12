using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using Sandbox.Movement;
using Sandbox.Npcs;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

/// <summary>
/// A GMod entity over a GameObject: one instance per object, made by <see cref="SboxGameWorld"/>.
/// S&amp;box has no entity classes, indices or MOVETYPE_*; where a GMod getter has no S&amp;box source it is
/// approximated as noted on the member, and where there is nothing at all it reads GMod's "nothing"
/// value (0, false, "" or NULL).
/// </summary>
class SboxEntity : IGameEntity
{
	public readonly GameObject Go;
	protected readonly SboxGameWorld World;
	SboxPhysics phys;

	public SboxEntity( SboxGameWorld world, GameObject go, int index )
	{
		World = world;
		Go = go;
		EntIndex = index;
	}

	public bool IsValid => Go.IsValid();

	/// <summary>Approximate: a per-world counter in order of first use (S&amp;box has no entity indices).</summary>
	public int EntIndex { get; }

	/// <summary>
	/// Approximate GetClass(): "player" for players, "gmod_wire_gate" for gates, "prop_physics" for props,
	/// otherwise the GameObject's name.
	/// </summary>
	public string ClassName
	{
		get
		{
			if ( !IsValid ) return "";
			if ( Get<Player>() != null ) return "player";
			if ( Get<GateEntity>() != null ) return "gmod_wire_gate";
			if ( Get<Prop>() != null ) return "prop_physics";
			return Go.Name;
		}
	}

	public string LuaTypeName => GameEntity.LuaTypeOf( this );
	public override string ToString() => GameEntity.Tostring( this );

	protected T Get<T>() where T : class => Go.IsValid() ? Go.GetComponent<T>() : null;
	ModelRenderer Renderer => Get<ModelRenderer>();

	// ---- model and appearance ----

	public string GetModel() => Renderer?.Model?.ResourcePath ?? "";
	/// <summary>The material override's path ("" when none, as GMod's GetMaterial without SetMaterial).</summary>
	public string GetMaterial() => Renderer?.MaterialOverride?.ResourcePath ?? "";
	/// <summary>The index of the renderer's material group, S&amp;box's equivalent of a skin.</summary>
	public double GetSkin()
	{
		var r = Renderer;
		if ( r?.Model == null || string.IsNullOrEmpty( r.MaterialGroup ) ) return 0;
		return Math.Max( 0, r.Model.GetMaterialGroupIndex( r.MaterialGroup ) );
	}
	/// <summary>The renderer tint in 0..255.</summary>
	public WireColor GetColor()
	{
		var c = Renderer?.Tint ?? Color.White;
		return new WireColor( Math.Round( c.r * 255.0 ), Math.Round( c.g * 255.0 ), Math.Round( c.b * 255.0 ), Math.Round( c.a * 255.0 ) );
	}
	/// <summary>Sets the renderer tint; components are clamped to 0..255 (Source stores bytes).</summary>
	public void SetColor( WireColor c )
	{
		if ( Renderer is not { } r ) return;
		static float B( double v ) => (float)(Math.Clamp( double.IsNaN( v ) ? 0 : v, 0, 255 ) / 255);
		r.Tint = new Color( B( c.R ), B( c.G ), B( c.B ), B( c.A ) );
	}
	/// <summary>S&amp;box has no render modes or render FX: the last value set is remembered and reported.</summary>
	int renderMode, renderFX;
	public int GetRenderMode() => renderMode;
	public void SetRenderMode( int mode ) => renderMode = mode;
	public int GetRenderFX() => renderFX;
	public void SetRenderFX( int fx ) => renderFX = fx;

	// ---- transform ----

	public Vec3 GetPos() => IsValid ? ToW( Go.WorldPosition ) : Vec3.Zero;
	public Ang GetAngles() => IsValid ? ToW( Go.WorldRotation ) : Ang.Zero;
	public Vec3 GetForward() => IsValid ? ToW( Go.WorldRotation.Forward ) : Vec3.Zero;
	public Vec3 GetRight() => IsValid ? ToW( Go.WorldRotation.Right ) : Vec3.Zero;
	public Vec3 GetUp() => IsValid ? ToW( Go.WorldRotation.Up ) : Vec3.Zero;

	public virtual Vec3 GetVelocity()
	{
		var rb = Get<Rigidbody>();
		return rb != null ? ToW( rb.Velocity ) : Vec3.Zero;
	}

	public Vec3 LocalToWorld( Vec3 l ) => IsValid ? ToW( Unscaled( Go ).PointToWorld( ToS( l ) ) ) : Vec3.Zero;
	public Vec3 WorldToLocal( Vec3 w ) => IsValid ? ToW( Unscaled( Go ).PointToLocal( ToS( w ) ) ) : Vec3.Zero;
	public Ang LocalToWorldAngles( Ang l ) => IsValid ? ToW( Go.WorldRotation * Rot( l ) ) : Ang.Zero;
	public Ang WorldToLocalAngles( Ang w ) => IsValid ? ToW( Go.WorldRotation.Inverse * Rot( w ) ) : Ang.Zero;
	/// <summary>Non-players: the origin (GMod's EyePos is the origin for most entities).</summary>
	public virtual Vec3 EyePos() => GetPos();

	// ---- state ----

	/// <summary>Half the diagonal of the model bounds, scaled: the radius of the box's enclosing sphere.</summary>
	public double BoundingRadius()
	{
		var r = Renderer;
		if ( r?.Model == null ) return 0;
		var size = r.Model.Bounds.Size * Go.WorldScale;
		return size.Length * 0.5;
	}

	/// <summary>Player, NPC or Prop health; 0 for anything else (GMod's default max health is 0 too).</summary>
	public virtual double Health()
	{
		if ( Get<Npc>() is { } npc ) return npc.Health;
		if ( Get<Prop>() is { } prop ) return prop.Health;
		return 0;
	}

	/// <summary>Approximate: S&amp;box has no water level for props, so they read 0 (dry).</summary>
	public virtual double WaterLevel() => 0;

	/// <summary>Approximate MOVETYPE_*: VPHYSICS (6) for moving rigidbodies, NONE (0) otherwise.</summary>
	public virtual int GetMoveType() => Get<Rigidbody>() is { MotionEnabled: true } ? 6 : 0;

	public virtual bool IsPlayer() => false;
	public bool IsNPC() => Get<Npc>() != null;
	/// <summary>Anything that can be sat in (a chair or a vehicle seat).</summary>
	public bool IsVehicle() => Get<ISitTarget>() != null;
	public bool IsWeapon() => Get<BaseSandboxWeapon>() != null;
	/// <summary>The map is not handed out as an entity, so nothing is the world (it would be invalid anyway).</summary>
	public bool IsWorld() => false;
	public virtual bool IsOnGround() => false;
	/// <summary>The sandbox gamemode's own test: a FireDamage component in the object's hierarchy.</summary>
	public bool IsOnFire() => IsValid && Go.GetComponentInChildren<FireDamage>( true ).IsValid();
	/// <summary>Physgun holds, as reported by the gamemode's IPhysgunEvent and tracked by the world.</summary>
	public bool IsPlayerHolding() => World.IsHeld( Go );

	// ---- related entities ----

	public IGamePhysics GetPhysicsObject()
	{
		var rb = Get<Rigidbody>();
		if ( rb == null ) return null;
		return phys ??= new SboxPhysics( rb );
	}

	/// <summary>The sandbox gamemode's Ownable owner, as a player.</summary>
	public IGamePlayer GetPlayer()
	{
		if ( !IsValid ) return null;
		var conn = Go.Root.GetComponent<Ownable>()?.Owner;
		return conn == null ? null : World.Wrap( Player.FindForConnection( conn )?.GameObject ) as IGamePlayer;
	}

	/// <summary>The player sitting in this seat.</summary>
	public IGameEntity GetDriver()
	{
		if ( Get<ISitTarget>() is not BaseChair chair ) return null;
		return World.Wrap( chair.GetOccupant()?.GameObject );
	}

	public IReadOnlyList<IGameEntity> GetChildren()
		=> IsValid ? Go.Children.Select( World.Wrap ).Where( e => e != null ).ToList() : new List<IGameEntity>();

	// ---- attachments ----

	/// <summary>The model's attachments, numbered from 1 in model order as GMod does.</summary>
	public IReadOnlyList<GameAttachment> GetAttachments()
	{
		var all = Renderer?.Model?.Attachments?.All;
		if ( all == null ) return null;
		return all.Select( ( a, i ) => new GameAttachment( i + 1, a.Name ) ).ToList();
	}

	public int LookupAttachment( string name )
	{
		var list = GetAttachments();
		if ( list == null ) return -1;
		foreach ( var a in list ) if ( a.Name == name ) return a.Id;
		return -1;
	}

	public AttachmentPose GetAttachment( int id )
	{
		var list = GetAttachments();
		if ( list == null || id < 1 || id > list.Count ) return null;
		var name = list[id - 1].Name;
		Transform? world;
		if ( Get<SkinnedModelRenderer>() is { } skinned ) world = skinned.GetAttachment( name, true );
		else if ( Renderer.Model.Attachments.GetTransform( name ) is { } local ) world = Go.WorldTransform.ToWorld( local );
		else world = null;
		if ( world is not { } t ) return null;
		return new AttachmentPose( ToW( t.Position ), ToW( t.Rotation ) );
	}
}

/// <summary>
/// A GMod player over the sandbox gamemode's <see cref="Player"/>. Approximations:
/// - Alive: players are destroyed on death, so a valid player is alive while its health is above 0.
/// - Team: S&amp;box has no teams; everyone is TEAM_UNASSIGNED (1001), as in GMod's sandbox.
/// - Frags / Deaths: the gamemode's PlayerData Kills / Deaths. Armor: Player.Armour.
/// - TimeConnected: from the connection's ConnectionTime (Connection.Time is always 0).
/// - WaterLevel: 3 (submerged) while swimming, otherwise 0; S&amp;box has no partial levels for players.
/// - GetMoveType: NOCLIP (8) while noclipping, WALK (2) otherwise.
/// </summary>
sealed class SboxPlayer : SboxEntity, IGamePlayer
{
	public SboxPlayer( SboxGameWorld world, GameObject go, int index ) : base( world, go, index ) { }

	Player P => Get<Player>();
	PlayerController C => P?.Controller;
	Connection Conn => Go.IsValid() ? Go.Network.Owner : null;

	public override bool IsPlayer() => true;
	public override double Health() => P?.Health ?? 0;
	public override Vec3 GetVelocity() => C != null ? ToW( C.Velocity ) : Vec3.Zero;
	public override Vec3 EyePos() => P != null ? ToW( P.EyeTransform.Position ) : GetPos();
	public override double WaterLevel() => C is { IsSwimming: true } ? 3 : 0;
	public override int GetMoveType() => P is { IsNoclipping: true } ? 8 : 2;
	public override bool IsOnGround() => C?.IsOnGround ?? false;

	public string Nick() => Conn?.DisplayName ?? "";

	/// <summary>The legacy "STEAM_0:Y:Z" form GMod returns, from the 64-bit id.</summary>
	public string SteamID()
	{
		if ( Conn == null ) return "";
		ulong id = Conn.SteamId.ValueUnsigned;
		if ( id < 76561197960265728UL ) return "STEAM_ID_PENDING";
		ulong account = id - 76561197960265728UL;
		return $"STEAM_0:{account & 1}:{account >> 1}";
	}

	public bool Alive() => P is { Health: > 0 };
	public double Armor() => P?.Armour ?? 0;
	public bool Crouching() => C?.IsDucking ?? false;
	public double Frags() => P?.PlayerData?.Kills ?? 0;
	public double Deaths() => P?.PlayerData?.Deaths ?? 0;
	public int Team() => SboxGameWorld.TeamUnassigned;
	public double TimeConnected() => Conn == null ? 0 : Math.Max( 0, (DateTimeOffset.UtcNow - Conn.ConnectionTime).TotalSeconds );

	ISitTarget Seat => Go.IsValid() ? Go.GetComponentInParent<ISitTarget>( false ) : null;
	public bool InVehicle() => Seat != null;
	public IGameEntity GetVehicle() => World.Wrap( (Seat as Component)?.GameObject );

	PlayerInventory Inventory => Go.IsValid() ? Go.GetComponentInChildren<PlayerInventory>( true ) : null;
	public IGameEntity GetActiveWeapon() => World.Wrap( Inventory?.ActiveWeapon?.GameObject );
	public IReadOnlyList<IGameEntity> GetWeapons()
		=> Inventory?.Weapons.Select( x => World.Wrap( x.GameObject ) ).Where( e => e != null ).ToList() ?? new List<IGameEntity>();

	public Vec3 GetAimVector() => P != null ? ToW( P.EyeTransform.Rotation.Forward ) : GetForward();

	/// <summary>A 32768-unit line from the eyes along the aim, ignoring the player (util.GetPlayerTrace).</summary>
	public TraceResult GetEyeTraceNoCursor()
	{
		var start = EyePos();
		var end = start + GetAimVector() * 32768;
		return World.TraceLine( new TraceData { Start = start, EndPos = end, Filter = new IGameEntity[] { this } } );
	}

	/// <summary>No chat channel to a single player yet: logged.</summary>
	public void ChatPrint( string text ) => Log.Info( $"[{Nick()}] {text}" );

	/// <summary>No player/weapon colour in S&amp;box: remembered per wrapper, GMod's default (0.24, 0.34, 0.41) otherwise.</summary>
	Vec3 playerColor = new( 0.24, 0.34, 0.41 ), weaponColor = new( 0.3, 1.8, 2.1 );
	public Vec3 GetPlayerColor() => playerColor;
	public void SetPlayerColor( Vec3 c ) => playerColor = c;
	public Vec3 GetWeaponColor() => weaponColor;
	public void SetWeaponColor( Vec3 c ) => weaponColor = c;

	/// <summary>No client convars: every Player:GetInfoNum gives its default.</summary>
	public double GetInfoNum( string cvar, double def ) => def;

	/// <summary>No HUD channels to a single player yet: logged with the HUD_PRINT* type.</summary>
	public void PrintMessage( int type, string text ) => Log.Info( $"[{Nick()}:{type}] {text}" );
	public void AddNotify( string text, int type, double duration ) => Log.Info( $"[{Nick()} hint {duration:0.##}s] {text}" );
	public void E2Print( string text ) => ChatPrint( text );
	public void E2PrintColor( IGamePlayer author, bool console, IReadOnlyList<object> parts )
		=> Log.Info( $"[{Nick()}{(console ? " console" : "")}] " + string.Concat( parts.Select( p => p switch
		{
			double d => Lua.Num( d ),
			string str => str,
			IGameEntity e => e is IGamePlayer pl ? pl.Nick() : e.ToString(),
			_ => "",
		} ) ) );
	public void E2SetClipboardText( string text ) => Log.Info( $"[{Nick()} clipboard] {text}" );
	public void E2Caption( string text, double duration, bool fromPlayer ) => Log.Info( $"[{Nick()} caption {duration:0.##}s] {text}" );
	public void WireClientError( string message ) => Log.Warning( $"[{Nick()} wire error] {message}" );
}
