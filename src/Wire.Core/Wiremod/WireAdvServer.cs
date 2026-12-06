using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// weapons/gmod_tool/stools/wire_adv.lua, the SERVER block: the duplicator modifiers CreateWirelinkOutput / CreateEntityOutput (WireLib fields that
// wirelib.lua calls), removeWirelinkOutput / removeEntityOutput, wireAdvUpload / wireAdvUnwire / wireAdvRemoveUGLinks and the "wire_adv_upload"
// receiver. The TOOL itself (stages, LeftClick, RightClick, Reload, the CLIENT block) is Tools/WireAdv.cs.
// GAP: util.PrecacheSound of the three sounds is the engine's (no S&box counterpart); the tool_loader include at the top is WireLoad's.

public static partial class WireLib
{
	/// <summary>Outputs as the lists the Adjust functions take: names[num], types[num], descs[num]. Returns false when `portname` is already an output.</summary>
	static bool OutputLists( Entity ent, string portname, out List<string> names, out List<string?> types, out List<string?> descs )
	{
		names = new(); types = new(); descs = new();
		foreach ( var v0 in ent.Outputs!.Values )
		{
			var v = (Dictionary<string, object?>)v0!;
			var num = (int)Convert.ToDouble( v["Num"] ) - 1; // names[num]: Lua index 1.. is list index 0..
			while ( names.Count <= num ) { names.Add( null! ); types.Add( null ); descs.Add( null ); }
			names[num] = (string)v["Name"]!;
			if ( (string?)v["Name"] == portname ) return false; // we already have such an output, abort
			types[num] = (string?)v["Type"];
			descs[num] = (string?)v["Desc"];
		}
		return true;
	}

	static bool First( object? data ) => data is IList<object?> l && l.Count > 0 && l[0] is true;

	/// <summary>function WireLib.CreateWirelinkOutput( ply, ent, data )</summary>
	static void CreateWirelinkOutputImpl( Entity? ply, Entity ent, object? data )
	{
		duplicator.StoreEntityModifier( ent, "CreateWirelinkOutput", data );
		if ( First( data ) )
		{
			if ( ent.Outputs != null )
			{
				if ( !OutputLists( ent, "wirelink", out var names, out var types, out var descs ) ) return;
				AdjustSpecialOutputs( ent, names, types, descs );
			}
			else
				CreateSpecialOutputs( ent, new[] { "wirelink" }, new string?[] { "WIRELINK" } );

			ent["extended"] = true;
			TriggerOutput( ent, "wirelink", ent );
		}
	}

	/// <summary>function WireLib.CreateEntityOutput( ply, ent, data )</summary>
	static void CreateEntityOutputImpl( Entity? ply, Entity ent, object? data )
	{
		duplicator.StoreEntityModifier( ent, "CreateEntityOutput", data );
		if ( First( data ) )
		{
			if ( ent.Outputs != null )
			{
				if ( !OutputLists( ent, "entity", out var names, out var types, out var descs ) ) return;
				AdjustSpecialOutputs( ent, names, types, descs );
			}
			else
				CreateSpecialOutputs( ent, new[] { "entity" }, new string?[] { "ENTITY" } );

			TriggerOutput( ent, "entity", ent );
		}
	}

	static void removeWirelinkOutput( Entity ent )
	{
		if ( ent.EntityMods.ContainsKey( "CreateWirelinkOutput" ) && ent.EntityMods["CreateWirelinkOutput"] != null && ent.Outputs != null && ent.Outputs.ContainsKey( "wirelink" ) )
		{
			DisconnectOutput( ent, "wirelink" );
			ent.Outputs.Remove( "wirelink" );
			RemoveOutPort( ent, "wirelink" );
			duplicator.ClearEntityModifier( ent, "CreateWirelinkOutput" );
			_SetOutputs( ent );
		}
	}

	static void removeEntityOutput( Entity ent )
	{
		if ( ent.EntityMods.ContainsKey( "CreateEntityOutput" ) && ent.EntityMods["CreateEntityOutput"] != null && ent.Outputs != null && ent.Outputs.ContainsKey( "entity" ) )
		{
			DisconnectOutput( ent, "entity" );
			ent.Outputs.Remove( "entity" );
			RemoveOutPort( ent, "entity" );
			duplicator.ClearEntityModifier( ent, "CreateEntityOutput" );
			_SetOutputs( ent );
		}
	}

	static T? At<T>( object? list, int luaIndex ) where T : class => list is IList<object?> l && luaIndex - 1 < l.Count ? l[luaIndex - 1] as T : null;

	static void wireAdvUpload( Entity ply, IList<object?> wirings )
	{
		var tool = WireToolHelpers.GetActiveTOOL( "wire_adv", ply );
		if ( tool == null ) return;

		var cv = tool.Env.ConVars;
		var material = cv.Info( "material" );
		var width = cv.Num( "width" );
		var color = new WireColor( cv.Num( "r" ), cv.Num( "g" ), cv.Num( "b" ) );

		var uid = ply.UniqueID();

		for ( var i = 1; i <= wirings.Count; i++ )
		{
			var wiring = (IList<object?>)wirings[i - 1]!;

			var inputentity = wiring[3 - 1] as Entity;
			var outputentity = wiring[5 - 1] as Entity;

			if ( IsValid( inputentity ) && IsValid( outputentity ) &&
				CanTool( ply, inputentity!, "wire_adv" ) &&
				CanTool( ply, outputentity!, "wire_adv" ) )
			{
				var inputname = (string)wiring[1 - 1]!;
				var inputpos = (Vec3)wiring[2 - 1]!;
				if ( Link_Start( uid, inputentity!, inputpos, inputname, material, color, width ) )
				{
					var nodes = (IList<object?>)wiring[4 - 1]!;
					for ( var j = 1; j <= nodes.Count; j++ )
					{
						var node = (IList<object?>)nodes[j - 1]!;
						Link_Node( uid, (Entity)node[1 - 1]!, (Vec3)node[2 - 1]! );
					}
					var outputpos = (Vec3)wiring[6 - 1]!;
					var outputname = (string)wiring[7 - 1]!;

					if ( outputname == "Create Wirelink" && (outputentity!.Outputs == null || !outputentity.Outputs.ContainsKey( "wirelink" )) )
					{
						CreateWirelinkOutput!( ply, outputentity, new List<object?> { true } );
						outputname = "wirelink";
					}
					else if ( outputname == "Create Wirelink" && outputentity!.Outputs != null && outputentity.Outputs.ContainsKey( "wirelink" ) )
					{
						outputname = "wirelink";
					}
					else if ( outputname == "Create Entity" && (outputentity!.Outputs == null || !outputentity.Outputs.ContainsKey( "entity" )) )
					{
						CreateEntityOutput!( ply, outputentity, new List<object?> { true } );
						outputname = "entity";
					}
					else if ( outputname == "Create Entity" && outputentity!.Outputs != null && outputentity.Outputs.ContainsKey( "entity" ) )
					{
						outputname = "entity";
					}

					Link_End( uid, outputentity!, outputpos, outputname, ply );
				}
			}
		}
	}

	static void wireAdvUnwire( Entity ply, Entity? ent, IList<object?> tbl )
	{
		if ( CanTool( ply, ent!, "wire_adv" ) )
		{
			for ( var i = 1; i <= tbl.Count; i++ )
				Link_Clear( ent!, (string)tbl[i - 1]! );
		}
	}

	static void wireAdvRemoveUGLinks( Entity ply, Entity? ent )
	{
		if ( CanTool( ply, ent!, "wire_adv" ) )
		{
			if ( ent!.IsValid() )
			{
				removeEntityOutput( ent );
				removeWirelinkOutput( ent );
			}
		}
	}

	/// <summary>The SERVER block of wire_adv.lua.</summary>
	public static void LoadWireAdvServer()
	{
		CreateWirelinkOutput = CreateWirelinkOutputImpl;
		duplicator.RegisterEntityModifier( "CreateWirelinkOutput", CreateWirelinkOutput );
		CreateEntityOutput = CreateEntityOutputImpl;
		duplicator.RegisterEntityModifier( "CreateEntityOutput", CreateEntityOutput );

		util.AddNetworkString( "wire_adv_upload" );
		net.Receive( "wire_adv_upload", ( int _, Entity? ply ) =>
		{
			var flag = net.ReadUInt( 8 );

			if ( flag == 1 )
				wireAdvUpload( ply!, (IList<object?>)net.ReadTable()! );
			else if ( flag == 2 )
				wireAdvUnwire( ply!, net.ReadEntity(), (IList<object?>)net.ReadTable()! );
			else if ( flag == 3 )
				wireAdvRemoveUGLinks( ply!, net.ReadEntity() );
		} );

		WireToolHelpers.SetupSingleplayerClickHacks( null ); // WireToolHelpers.SetupSingleplayerClickHacks(TOOL)
	}
}
