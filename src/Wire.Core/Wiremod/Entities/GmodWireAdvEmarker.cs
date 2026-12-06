using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_adv_emarker.lua, whole, in the order of the Lua file.

public class GmodWireAdvEmarker : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS("base_wire_entity")
	public GmodWireAdvEmarker()
	{
		PrintName = "Adv Wire Entity Marker";
		WireDebugName = "Adv EMarker";
	}

	// if CLIENT then return end

	/// <summary>self.Marks (1-based in the Lua: Marks[i] is Marks[i - 1] here) and self.Target.</summary>
	public List<Entity> Marks = null!;
	public Entity? Target;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		Marks = new List<Entity>();

		WireLib.CreateInputs( this, new[]
		{
			"Entity (This entity will be added or removed once the other two inputs are changed) [ENTITY]",
			"Add Entity (Change to non-zero value to add the entity specified by the 'Entity' input)",
			"Remove Entity (Change to non-zero value to remove the entity specified by the 'Entity' input)",
			"Clear Entities (Removes all entities from the marker)",
		} );

		WireLib.CreateOutputs( this, new[]
		{
			"Entities [ARRAY]",
			"Nr (Number of entities linked)",
			"Entity1 [ENTITY]",
			"Entity2 [ENTITY]",
			"Entity3 [ENTITY]",
			"Entity4 [ENTITY]",
			"Entity5 [ENTITY]",
			"Entity6 [ENTITY]",
			"Entity7 [ENTITY]",
			"Entity8 [ENTITY]",
			"Entity9 [ENTITY]",
			"Entity10 [ENTITY]",
		} );

		SetOverlayText( "Number of entities linked: 0" );
	}

	public override void TriggerInput( string name, object? value )
	{
		if ( name == "Entity" )
		{
			if ( IsValid( value as Entity ) )
			{
				Target = (Entity)value!;
			}
		}
		else if ( name == "Add Entity" )
		{
			if ( value is not 0.0 && IsValid( Target ) && !CheckEnt( Target! ).Item1 )
			{
				LinkEnt( Target! );
			}
		}
		else if ( name == "Remove Entity" )
		{
			if ( value is not 0.0 && IsValid( Target ) && CheckEnt( Target! ).Item1 )
			{
				UnlinkEnt( Target! );
			}
		}
		else if ( name == "Clear Entities" )
		{
			ClearEntities();
		}
	}

	public void UpdateOutputs()
	{
		var marks = Marks;
		WireLib.TriggerOutput( this, "Entities", marks.Cast<object?>().ToList() );
		WireLib.TriggerOutput( this, "Nr", (double)marks.Count );
		for ( var i = 1; i <= 10; i++ )
		{
			WireLib.TriggerOutput( this, "Entity" + i, i <= marks.Count ? marks[i - 1] : null );
		}

		SetOverlayText( "Number of entities linked: " + Lua.Num( marks.Count ) );
		WireLib.SendMarks( this );
	}

	public (bool, int) CheckEnt( Entity checkent )
	{
		var index = 0;
		foreach ( var ent in Marks ) // for index, ent in ipairs(self.Marks) do
		{
			index++;
			if ( checkent == ent )
			{
				return (true, index);
			}
		}

		return (false, 0);
	}

	public bool LinkEnt( Entity ent )
	{
		if ( CheckEnt( ent ).Item1 ) return false;

		Marks.Add( ent ); // table.insert(self.Marks, ent)

		ent.CallOnRemove( "AdvEMarker.Unlink" + EntIndex(), ent => UnlinkEnt( ent ) );

		UpdateOutputs();

		return true;
	}

	public bool UnlinkEnt( Entity ent )
	{
		var (@bool, index) = CheckEnt( ent );

		if ( @bool )
		{
			Marks.RemoveAt( index - 1 ); // table.remove(self.Marks, index)
			ent.RemoveCallOnRemove( "AdvEMarker.Unlink" + EntIndex() );
			UpdateOutputs();
		}

		return @bool;
	}

	public void ClearEntities()
	{
		foreach ( var ent in Marks ) // for index, ent in ipairs(self.Marks) do
		{
			ent.RemoveCallOnRemove( "AdvEMarker.Unlink" + EntIndex() );
		}

		Marks = new List<Entity>();
		UpdateOutputs();
	}

	public override void OnRemove()
	{
		ClearEntities();
		base.OnRemove(); // BaseClass.OnRemove(self)
	}

	public override Dictionary<string, object?> BuildDupeInfo()
	{
		var info = base.BuildDupeInfo(); // BaseClass.BuildDupeInfo(self)

		if ( Marks.Count > 0 )
		{
			var tab = new List<object?>();

			foreach ( var ent in Marks ) // for index, ent in ipairs(self.Marks) do
			{
				tab.Add( (double)ent.EntIndex() );
			}

			info["marks"] = tab;
		}

		return info;
	}

	public override void ApplyDupeInfo( Entity? ply, Entity ent, Dictionary<string, object?> info, System.Func<object?, Entity?> GetEntByID )
	{
		base.ApplyDupeInfo( ply, ent, info, GetEntByID ); // BaseClass.ApplyDupeInfo(self, ply, ent, info, GetEntByID)

		if ( Lua.Truthy( info.GetValueOrDefault( "marks" ) ) )
		{
			foreach ( var entid in (List<object?>)info["marks"]! ) // for index, entid in ipairs(info.marks) do
			{
				var ent2 = GetEntByID( entid ); // local ent = GetEntByID(entid)

				if ( IsValid( ent2 ) )
				{
					Marks.Add( ent2! );

					ent2!.CallOnRemove( "AdvEMarker.Unlink" + EntIndex(), ent => UnlinkEnt( ent ) );
				}
			}

			UpdateOutputs();
		}
	}

	// ent:LinkEnt / UnlinkEnt / ClearEntities by name (the link stools, E2's wiring extension)
	public override bool Has( string name ) => name is "LinkEnt" or "UnlinkEnt" or "ClearEntities" or "CheckEnt" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "LinkEnt" ) return LinkEnt( (Entity)args[0]! );
		if ( name == "UnlinkEnt" ) return UnlinkEnt( (Entity)args[0]! );
		if ( name == "CheckEnt" ) return CheckEnt( (Entity)args[0]! ).Item1;
		if ( name == "ClearEntities" ) { ClearEntities(); return null; }
		return base.Call( name, args );
	}

	/// <summary>The file level after the ENT table: duplicator.RegisterEntityClass("gmod_wire_adv_emarker", WireLib.MakeWireEnt, "Data")</summary>
	public static void Load()
	{
		GmodWorld.Current.Register( "gmod_wire_adv_emarker", () => new GmodWireAdvEmarker() );
		duplicator.RegisterEntityClass( "gmod_wire_adv_emarker", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data" );
	}
}
