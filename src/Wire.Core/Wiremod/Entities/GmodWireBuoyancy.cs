using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_buoyancy.lua, whole, in the order of the Lua file.

public class GmodWireBuoyancy : BaseWireEntity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS("base_wire_entity")
	public GmodWireBuoyancy()
	{
		PrintName = "Wire Buoyancy";
		WireDebugName = "Buoyancy";
	}

	// if CLIENT then return end

	/// <summary>self.Marks (1-based in the Lua: Marks[i] is Marks[i - 1] here) and self.Percent (nil until Setup).</summary>
	public List<Entity> Marks = null!;
	public double? Percent;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		Marks = new List<Entity>();

		Inputs = WireLib.CreateInputs( this, new[] { "Percent" } );
	}

	public void UpdateOverlay()
	{
		SetOverlayText( gmstring.format( "Buoyancy ratio: %.2f\nNumber of entities linked: %i", Percent, (double)Marks.Count ) );
	}

	public void UpdateOutputs()
	{
		UpdateOverlay();
		WireLib.SendMarks( this );
	}

	static void SetBuoyancy( Entity ent, GmodWireBuoyancy controller )
	{
		var phys = ent.GetPhysicsObject();

		if ( phys != null && phys.IsValid() )
		{
			phys.SetBuoyancyRatio( controller.Percent!.Value );
			phys.Wake();
		}
	}

	public void Setup( object? percent )
	{
		// GAP: math.Clamp(nil, -10, 10) is a Lua error for an entity made without Setup arguments (the spawn menu list); here that spawns with 0
		Percent = math.Clamp( Lua.ToNumber( percent ) ?? 0, -10, 10 );

		foreach ( var ent in Marks ) // for _, ent in ipairs(self.Marks) do
		{
			SetBuoyancy( ent, this );
		}

		UpdateOverlay();
	}

	public override void TriggerInput( string name, object? value )
	{
		if ( name == "Percent" )
		{
			Percent = math.Clamp( Lua.ToNumber( value )!.Value, -10, 10 );

			foreach ( var ent in Marks )
			{
				SetBuoyancy( ent, this );
			}

			UpdateOverlay();
		}
	}

	// Buoyancy is reset by the physgun and gravgun
	static object? RestoreBuoyancy( object?[] args ) // function(ply, ent)
	{
		var ent = (Entity)args[1]!;
		if ( ent["WireBuoyancyController"] is GmodWireBuoyancy )
		{
			timer.Simple( 0, () =>
			{
				if ( !ent.IsValid() || ent["WireBuoyancyController"] is not GmodWireBuoyancy controller ) return;
				SetBuoyancy( ent, controller );
			} );
		}
		return null;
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
		SetBuoyancy( ent, this );

		ent.CallOnRemove( "Buoyancy.Unlink" + EntIndex(), ent => UnlinkEnt( ent ) );

		ent["WireBuoyancyController"] = this;
		UpdateOutputs();

		return true;
	}

	public bool UnlinkEnt( Entity ent )
	{
		var (@bool, index) = CheckEnt( ent );

		if ( @bool )
		{
			Marks.RemoveAt( index - 1 ); // table.remove(self.Marks, index)
			ent.RemoveCallOnRemove( "Buoyancy.Unlink" + EntIndex() );
			ent["WireBuoyancyController"] = null;
			UpdateOutputs();
		}

		return @bool;
	}

	public void ClearEntities()
	{
		foreach ( var ent in Marks ) // for index, ent in ipairs(self.Marks) do
		{
			ent.RemoveCallOnRemove( "Buoyancy.Unlink" + EntIndex() );
			ent["WireBuoyancyController"] = null;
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

				if ( ent2!.IsValid() )
				{
					LinkEnt( ent2 );
				}
			}
		}
	}

	// the fields of the entity table the duplicator saves and the tests / tools read
	protected override object? TblMember( string key ) => key switch { "Percent" => Percent, "Marks" => Marks, _ => null };

	// ent:Setup / LinkEnt / UnlinkEnt / ClearEntities / CheckEnt by name (WireLib.MakeWireEnt, the link stools, E2's wiring extension)
	public override bool Has( string name ) => name is "Setup" or "LinkEnt" or "UnlinkEnt" or "ClearEntities" or "CheckEnt" || base.Has( name );
	public override object? Call( string name, params object?[] args )
	{
		if ( name == "Setup" ) { Setup( args.Length > 0 ? args[0] : null ); return null; }
		if ( name == "LinkEnt" ) return LinkEnt( (Entity)args[0]! );
		if ( name == "UnlinkEnt" ) return UnlinkEnt( (Entity)args[0]! );
		if ( name == "CheckEnt" ) return CheckEnt( (Entity)args[0]! ).Item1;
		if ( name == "ClearEntities" ) { ClearEntities(); return null; }
		return base.Call( name, args );
	}

	/// <summary>
	/// The file level after the ENT table: hook.Add("PhysgunDrop" / "GravGunOnDropped", "WireBuoyancy", RestoreBuoyancy) and
	/// duplicator.RegisterEntityClass("gmod_wire_buoyancy", WireLib.MakeWireEnt, "Data", "Percent").
	/// GAP: the engine layer does not raise these two hooks through hook.Call yet, so the ratio the physgun resets is not restored until it does.
	/// </summary>
	public static void Load()
	{
		hook.Add( "PhysgunDrop", "WireBuoyancy", RestoreBuoyancy );
		hook.Add( "GravGunOnDropped", "WireBuoyancy", RestoreBuoyancy );

		GmodWorld.Current.Register( "gmod_wire_buoyancy", () => new GmodWireBuoyancy() );
		duplicator.RegisterEntityClass( "gmod_wire_buoyancy", (System.Func<Entity?, Dictionary<string, object?>, object?[], object>)WireLib.MakeWireEnt, "Data", "Percent" );
	}
}
