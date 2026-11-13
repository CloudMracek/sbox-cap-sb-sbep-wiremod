using System;
using System.Collections;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

/// <summary>
/// lua/entities/shield_core_buble/cl_init.lua (Shield Core Buble, Copyright (C) 2011 Madman07): the client ENT table.
/// The engine layer makes one per networked shield_core_buble; the server class is ShieldCoreBuble (ShieldCoreBubleInit.cs).
/// </summary>
public partial class ShieldCoreBubleCl : Entity, IShieldCoreShape
{
	// include('shared.lua');
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("shield_core_buble",SGLanguage.GetMessage("ship_core_buble")); end
	// GAP: language.Add is the engine layer's job.

	// include("modules/sphere.lua") include("modules/box.lua") include("modules/atlantis.lua") include("modules/bullets.lua");
	// -- the mesh tables are ShieldCoreBubleSphere / Box / Atlantis; the bullets hook runs on the server (ShieldCoreBubleBullets.cs, its client
	// half only calls the callback and has no tracer or Hit)

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "shield_core_buble#cl", () => new ShieldCoreBubleCl() );
	}

	// if (StarGate==nil or StarGate.Trace==nil) then return end

	/// <summary>
	/// The first StarGate.Trace:Add("shield_core_buble", ...) of cl_init.lua. The second Add of the same class replaces it (Trace:Add keeps
	/// one condition per class), so this one never runs in GMod either. Not registered here: the shim has one StarGate.Trace table for
	/// both realms, and it would replace the server condition of ShieldCoreBubleInit.cs.
	/// </summary>
	public static bool ClientTraceCondition1( Entity e, object?[] values, TraceRes trace, bool in_box )
	{
		if ( !e.GetNetworkedBool( "depleted", false ) && e.GetNWBool( "Enabled", false ) )
		{
			// local own = e;
			// if (type(values[3]) == "table") then
			// own = values[3][1]:GetNWEntity("SC_Owner", e); // readed from serverside
			// ...

			return true; // Fix it!
		}
		else
		{
			return false;
		}
	}

	/// <summary>The second StarGate.Trace:Add("shield_core_buble", ...) of cl_init.lua (the one that is in effect on the client). Not registered, see above.</summary>
	public static bool ClientTraceCondition2( Entity ent, object?[] values, TraceRes trace, bool in_box )
	{
		var e = (ShieldCoreBubleCl)ent;
		if ( !e.Depleted && e.Enabled )
		{
			Entity? own = e;
			var v3 = values[2];
			if ( v3 is IList list && v3 is not Entity )
			{
				var first = list.Count > 0 ? list[0] as Entity : null;
				own = StarGate.GetMultipleOwner( first! );
				first!.SetNWEntity( "SC_Owner", own ); // for clientside prediction
			}
			else
			{
				var v = v3 as Entity;
				own = StarGate.GetMultipleOwner( v! );
				v!.SetNWEntity( "SC_Owner", own );
			}
			if ( !(GmodLib.IsValid( own ) && own!.IsPlayer()) ) return true;

			if ( e.nocollide.Contains( own ) || (e.Parent!.Immunity && e.Parent.Owner == own) )
			{
				return false;
			}
			else
			{
				return true;
			}
		}
		else
		{
			return false;
		}
	}

	// e.Depleted, e.Enabled, e.nocollide, e.Parent of the second condition: the client entity has none of them set (all nil in GMod, the
	// Lua would index nil for e.Parent.Immunity); they stay at their defaults.
	public bool Depleted, Enabled;
	public List<Entity> nocollide = new();
	public ShieldCore? Parent;

	public bool Created;
	public List<Vec3> RayModel { get; set; } = new();
	public int ShShap;
	public Vec3 Size;

	// IShieldCoreShape
	int IShieldCoreShape.ShShap => ShShap;
	Vec3 IShieldCoreShape.CoreSize => Size;
	bool IShieldCoreShape.CoreDepleted => Depleted;
	bool IShieldCoreShape.HasEnabled => Enabled;

	/// <summary>function ENT:GetTraceSize() of shared.lua (the client has no init.lua override).</summary>
	public Vec3 GetTraceSize()
	{
		return ShieldCoreBubleShared.GetTraceSize( this );
	}

	public override void Initialize()
	{
		Created = false;
		RayModel = new();
		SetCustomCollisionCheck( true );
	}

	public override bool Think()
	{
		if ( GetNWBool( "DoPhysicClientside", false ) && !Created )
		{
			Created = true;
			SetCollisionScale();
		}
		return false;
	}

	public void SetCollisionScale()
	{
		var model = GetNWInt( "PhysicModel", 1 );
		var size = GetNWVector( "PhysicScale", Vector( 1, 1, 1 ) );

		Vec3 vec;
		MeshVertex vect;
		var convex = new List<MeshVertex>();
		var i = 0;
		Vec3[]? ShieldModel = null;

		if ( model == 1 ) ShieldModel = ShieldCoreBubleSphere.SphereModel;
		else if ( model == 2 ) ShieldModel = ShieldCoreBubleBox.BoxModel;
		else if ( model == 3 ) ShieldModel = ShieldCoreBubleAtlantis.AtlantisModel;

		// pairs(nil) is a Lua error
		if ( ShieldModel == null ) throw new InvalidOperationException( "bad argument #1 to 'pairs' (table expected, got nil)" );

		foreach ( var vertex in ShieldModel )
		{
			vec = Vector( vertex.X * size.X, vertex.Y * size.Y, vertex.Z * size.Z );
			vect = Vertex( vec, 1, 1, Vector( 0, 0, 1 ) );
			convex.Add( vect );
			RayModel.Add( vec );
		}

		if ( convex.Count == 0 ) return; //safefail

		PhysicsFromMesh( convex );

		ShShap = model;
		Size = size;
	}
}
