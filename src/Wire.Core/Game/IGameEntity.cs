using System.Collections.Generic;
using Wire.Gates;

namespace Wire;

/// <summary>
/// What wire (gates now, Expression 2's entity library later) needs from a game entity: a mirror of
/// GMod's Entity metatable, named after it. Units are Source's: positions in inches, angles in
/// degrees with pitch positive downwards, x forward / y left / z up.
/// <para>
/// Contract for implementations:
/// one object per engine entity (wire compares entities by reference, like GMod's unique userdata);
/// <see cref="IWireEntity.IsValid"/> is Entity:IsValid() (false once removed, and false for the world
/// entity as in GMod); <see cref="IWireEntity.ClassName"/> is GetClass(); <see cref="IsPlayer"/> is true
/// exactly when the object also implements <see cref="IGamePlayer"/>; ToString() returns GMod's
/// tostring(ent), see <see cref="GameEntity.Tostring"/>; <see cref="ILuaTypeName.LuaTypeName"/> is type(ent).
/// Methods are only called on entities that exist (NULL is a null reference, never an IGameEntity).
/// </para>
/// </summary>
public interface IGameEntity : IWireEntity, ILuaTypeName
{
	string GetModel();
	/// <summary>The material override, "" for none.</summary>
	string GetMaterial();
	double GetSkin();
	WireColor GetColor();
	/// <summary>Entity:SetColor(Color(r, g, b, a)); components are already at most 255 (Color() clamps).</summary>
	void SetColor( WireColor color );
	/// <summary>Entity:GetRenderMode(): RENDERMODE_* (0 NORMAL ... 4 TRANSALPHA ... 10 NONE).</summary>
	int GetRenderMode();
	void SetRenderMode( int mode );
	/// <summary>Entity:GetRenderFX(): kRenderFx* (0 none ... 16 hologram, 24 pulse fast wider).</summary>
	int GetRenderFX();
	void SetRenderFX( int fx );

	Vec3 GetPos();
	Ang GetAngles();
	Vec3 GetForward();
	Vec3 GetRight();
	Vec3 GetUp();
	/// <summary>World velocity in inches per second.</summary>
	Vec3 GetVelocity();
	Vec3 LocalToWorld( Vec3 local );
	Vec3 WorldToLocal( Vec3 world );
	Ang LocalToWorldAngles( Ang local );
	Ang WorldToLocalAngles( Ang world );
	/// <summary>Eye position (players and NPCs); the origin for other entities, as in GMod.</summary>
	Vec3 EyePos();

	double BoundingRadius();
	double Health();
	/// <summary>0 not in water, 1 feet, 2 waist, 3 fully submerged.</summary>
	double WaterLevel();
	/// <summary>MOVETYPE_* (0 NONE ... 6 VPHYSICS ... 8 NOCLIP ... 11 CUSTOM).</summary>
	int GetMoveType();

	bool IsPlayer();
	bool IsNPC();
	bool IsVehicle();
	bool IsWeapon();
	bool IsWorld();
	bool IsOnGround();
	bool IsOnFire();
	bool IsPlayerHolding();

	/// <summary>Entity:GetPhysicsObject(); null stands for an invalid PhysObj.</summary>
	IGamePhysics? GetPhysicsObject();
	/// <summary>
	/// The owning player as WireLib.GetOwner / E2Lib.getOwner (or CPPIGetOwner) resolve it: the player who
	/// spawned the entity, null if none.
	/// </summary>
	IGamePlayer? GetPlayer();
	/// <summary>Vehicle:GetDriver(): null when empty, and for entities that are not vehicles.</summary>
	IGameEntity? GetDriver();
	/// <summary>Entities parented to this one.</summary>
	IReadOnlyList<IGameEntity> GetChildren();

	/// <summary>Entity:GetAttachments(): the model's attachments, or null (GMod returns nil without a model).</summary>
	IReadOnlyList<GameAttachment>? GetAttachments();
	/// <summary>Entity:LookupAttachment(name): the attachment id, 0 or -1 when there is none.</summary>
	int LookupAttachment( string name );
	/// <summary>Entity:GetAttachment(id): world position and angles, or null for an unknown id.</summary>
	AttachmentPose? GetAttachment( int id );
}

/// <summary>One entry of Entity:GetAttachments(): { id = n, name = "..." }.</summary>
public sealed record GameAttachment( int Id, string Name );

/// <summary>Entity:GetAttachment(id): { Pos = Vector, Ang = Angle }.</summary>
public sealed record AttachmentPose( Vec3 Pos, Ang Ang );

/// <summary>GMod's Player metatable on top of <see cref="IGameEntity"/>.</summary>
public interface IGamePlayer : IGameEntity
{
	string Nick();
	string SteamID();
	bool Alive();
	double Armor();
	bool Crouching();
	double Frags();
	double Deaths();
	int Team();
	/// <summary>Seconds since the player connected.</summary>
	double TimeConnected();
	bool InVehicle();
	/// <summary>The seat the player sits in, null if none.</summary>
	IGameEntity? GetVehicle();
	IGameEntity? GetActiveWeapon();
	IReadOnlyList<IGameEntity> GetWeapons();
	/// <summary>Unit aim direction.</summary>
	Vec3 GetAimVector();
	/// <summary>Player:GetEyeTraceNoCursor(): a trace along the aim from the eyes (filtering the player).</summary>
	TraceResult GetEyeTraceNoCursor();
	/// <summary>Player:ChatPrint(text): a line in the player's chat.</summary>
	void ChatPrint( string text );
	/// <summary>Player:GetPlayerColor(): components in 0..1.</summary>
	Vec3 GetPlayerColor();
	void SetPlayerColor( Vec3 color );
	/// <summary>Player:GetWeaponColor(): components in 0..1.</summary>
	Vec3 GetWeaponColor();
	void SetWeaponColor( Vec3 color );

	/// <summary>Player:GetInfoNum(cvar, default): the client's convar as a number, the default when it is unset or not numeric.</summary>
	double GetInfoNum( string cvar, double def );
	/// <summary>Player:PrintMessage(HUD_PRINT*, text): 1 notify, 2 console, 3 talk (chat), 4 centre of the screen.</summary>
	void PrintMessage( int type, string text );
	/// <summary>WireLib.AddNotify(ply, text, NOTIFY_*, duration): a hint popup (type 0 generic).</summary>
	void AddNotify( string text, int type, double duration );
	/// <summary>The "wire_expression2_print" net message: an E2 print() line in the chat.</summary>
	void E2Print( string text );
	/// <summary>
	/// The "wire_expression2_printColor" net message (chat.AddText / MsgC when <paramref name="console"/>): parts are
	/// numbers (double), strings, colours (<see cref="WireColor"/>, the bytes sent) and entities (IGameEntity, null for NULL).
	/// </summary>
	void E2PrintColor( IGamePlayer? author, bool console, IReadOnlyList<object?> parts );
	/// <summary>The "wire_expression2_set_clipboard_text" net message.</summary>
	void E2SetClipboardText( string text );
	/// <summary>The "wire_expression2_caption" net message: a closed caption for <paramref name="duration"/> seconds.</summary>
	void E2Caption( string text, double duration, bool fromPlayer );
	/// <summary>WireLib.ClientError: the "wire_clienterror" net message (shown to the player as an error).</summary>
	void WireClientError( string message );
}

/// <summary>
/// GMod's PhysObj. Masses in kg, positions in inches, forces as GMod passes them (ApplyForceCenter is
/// an impulse in kg*in/s), angular velocity as a local-space vector in degrees per second
/// (x roll, y pitch, z yaw axis).
/// </summary>
public interface IGamePhysics
{
	bool IsValid { get; }
	Vec3 GetPos();
	Ang GetAngles();
	Vec3 GetVelocity();
	void SetVelocity( Vec3 velocity );
	Vec3 GetAngleVelocity();
	void SetAngleVelocity( Vec3 angVel );
	void ApplyForceCenter( Vec3 force );
	void ApplyForceOffset( Vec3 force, Vec3 position );
	double GetMass();
	void SetMass( double mass );
	/// <summary>Local center of mass.</summary>
	Vec3 GetMassCenter();
	/// <summary>Principal moments of inertia (local).</summary>
	Vec3 GetInertia();
	/// <summary>False when frozen.</summary>
	bool IsMoveable();
	Vec3 LocalToWorld( Vec3 local );
	Vec3 WorldToLocal( Vec3 world );
}

/// <summary>Helpers implementations share.</summary>
public static class GameEntity
{
	/// <summary>type(ent) in GMod: "Player", "Weapon", "NPC", "Vehicle" or "Entity".</summary>
	public static string LuaTypeOf( IGameEntity e )
		=> e.IsPlayer() ? "Player" : e.IsWeapon() ? "Weapon" : e.IsNPC() ? "NPC" : e.IsVehicle() ? "Vehicle" : "Entity";

	/// <summary>tostring(ent): "Player [1][Nick]", "Entity [42][prop_physics]" ("Weapon", "NPC", "Vehicle" alike).</summary>
	public static string Tostring( IGameEntity e )
		=> $"{LuaTypeOf( e )} [{e.EntIndex}][{(e is IGamePlayer p ? p.Nick() : e.ClassName)}]";
}
