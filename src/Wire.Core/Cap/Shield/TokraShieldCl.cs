using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Shield;

/// <summary>
/// lua/entities/tokra_shield/cl_init.lua (Shield Core Buble header in the file, Copyright (C) 2011 Madman07): the client ENT table.
/// The engine layer makes one per networked tokra_shield; the server class is TokraShield (TokraShieldInit.cs).
/// </summary>
public partial class TokraShieldCl : Entity
{
	// include('shared.lua');
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("tokra_shield",SGLanguage.GetMessage("tshield_desc")); end
	// GAP: language.Add is the engine layer's job.
	// include("box.lua") include("bullets.lua");  -- TokraShieldBox.cs; the bullets hook is the server one (TokraShieldBullets.cs)

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "tokra_shield#cl", () => new TokraShieldCl() );
	}

	// if (StarGate==nil or StarGate.Trace==nil) then return end

	/// <summary>
	/// StarGate.Trace:Add("tokra_shield", ...) of cl_init.lua. Not registered here: it is the same condition as the one of
	/// TokraShieldInit.cs and the shim has one StarGate.Trace table for both realms.
	/// </summary>
	public static bool ClientTraceCondition( Entity e, object?[] values, TraceRes trace, bool in_box )
	{
		return true;
	}

	public bool Created, DrawMesh;
	public List<Vec3> RayModel { get; set; } = new();

	public override void Initialize()
	{
		Created = false;
		RayModel = new();
		DrawMesh = false;
	}

	public override bool Think()
	{
		if ( GetNetworkedBool( "DoClientSide", false ) && !Created )
		{
			Created = true;
			DoCollision();
		}
		return false;
	}

	public void DoCollision()
	{
		var convex = new List<MeshVertex>(); // convex = {} (a global in the Lua)
		var length = GetNWInt( "Len", 300 );

		foreach ( var vertex in TokraShieldBox.TokraBoxModel )
		{
			var vec = Vector( vertex.X * length, vertex.Y, vertex.Z );
			convex.Add( Vertex( vec, 1, 1, Vector( 0, 0, 1 ) ) );
		}
		if ( convex.Count == 0 ) return; //safefail

		PhysicsFromMesh( convex );
	}
}
