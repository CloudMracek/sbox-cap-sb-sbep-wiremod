using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_emarker.lua, whole, in the order of the Lua file.

public class GmodWireEmarker : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS("base_wire_entity")
	public GmodWireEmarker()
	{
		PrintName = "Wire Entity Marker";
		WireDebugName = "EMarker";
	}

	// if CLIENT then return end

	/// <summary>self.Mark</summary>
	public Entity? Mark;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );

		WireLib.CreateOutputs( this, new[] { "Entity [ENTITY]" } );
		SetOverlayText( "No linked mark" );
	}

	public bool LinkEnt( Entity ent )
	{
		if ( ent != Mark )
		{
			if ( Mark != null )
			{
				Mark.RemoveCallOnRemove( "EMarker.UnLink" + EntIndex() );
				Mark = null;
			}

			ent.CallOnRemove( "EMarker.UnLink" + EntIndex(), ent => UnlinkEnt() );

			WireLib.SendMarks( this, new List<Entity> { ent } );
			WireLib.TriggerOutput( this, "Entity", ent );
			SetOverlayText( "Linked to: " + ent.GetClass() );
			Mark = ent;

			return true;
		}

		return false;
	}

	public bool UnlinkEnt()
	{
		if ( Mark != null )
		{
			WireLib.SendMarks( this, new List<Entity>() );
			WireLib.TriggerOutput( this, "Entity", null ); // NULL
			SetOverlayText( "No linked mark" );
			Mark.RemoveCallOnRemove( "EMarker.UnLink" + EntIndex() );
			Mark = null;

			return true;
		}

		return false;
	}

	public override void OnRemove()
	{
		if ( Mark != null )
		{
			Mark.RemoveCallOnRemove( "EMarker.UnLink" + EntIndex() );
			Mark = null;
		}

		base.OnRemove(); // BaseClass.OnRemove(self)
	}

	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self)

		if ( Mark != null )
		{
			info["mark"] = (double)Mark.EntIndex();
		}

		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		if ( Lua.Truthy( info.GetValueOrDefault( "mark" ) ) )
		{
			var ent2 = GetEntByID( info["mark"] ); // local ent = GetEntByID(info.mark)

			if ( ent2!.IsValid() )
			{
				LinkEnt( ent2 );
			}
		}
	}

	// ent:LinkEnt / UnlinkEnt by name (the link stools, E2's wiring extension)
	public override bool Has( string name ) => name is "LinkEnt" or "UnlinkEnt" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "LinkEnt" ) return LinkEnt( (Entity)args[0]! );
		if ( name == "UnlinkEnt" ) return UnlinkEnt();
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_emarker", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_emarker", () => new GmodWireEmarker() );
		duplicator.RegisterEntityClass( "gmod_wire_emarker", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
