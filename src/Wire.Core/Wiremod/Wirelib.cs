using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodGlobals;

namespace Wire;

// sources/wiremod_wire lua/wire/server/wirelib.lua, translated so far: PortComparator, TriggerInput, WireLib.DT, GetDefaultForType, ClearPorts, Remove,
// Wire_Unlink, Link_Clear, GetOwner (the parts wireshared.lua's wire_ports section depends on). The rest of the file follows in the order of the Lua
// (docs/wiremod-parity.md). These work on the shim Entity with Lua-shaped Inputs / Outputs tables (name to port table: Dictionary<string, object?>
// with Num, Type, Desc, Src, SrcId, Path, Value, Connected (List of { Entity, Name })); the WireNode overloads of WireLib.cs are the layer the entities
// still run on until each family is migrated.
//
// Compatibility Global: WireAddon = 1

public static partial class WireLib
{
	/// <summary>An entry of WireLib.DT: { Zero, Validator, BiDir }.</summary>
	public sealed class DataType
	{
		public Func<object?> Zero = null!;
		public Func<object?, bool> Validator = null!;
		public bool BiDir;
	}

	public static bool PortComparator( object? a, object? b )
	{
		return Convert.ToDouble( ((Dictionary<string, object?>)a!)["Num"] ) < Convert.ToDouble( ((Dictionary<string, object?>)b!)["Num"] );
	}

	/// <summary>
	/// The CurLink table of the file, per world, is not needed here yet (Link_Start and the rest are not translated).
	/// helper function that pcalls an input
	/// </summary>
	public static void TriggerInput( Entity ent, string name, object? value, params object?[] extra )
	{
		if ( !IsValid( ent ) || !HasPorts( ent ) ) return;

		var inputs = ent["Inputs"] as Dictionary<string, object?>;

		if ( inputs == null ) return;

		inputs.TryGetValue( name, out var inputO );
		var input = inputO as Dictionary<string, object?>;
		if ( input == null ) return;

		DT.TryGetValue( (string)input["Type"]!, out var ty );
		if ( ty != null && !ty.Validator( value ) )
		{
			// Not copying here is fine since data types are immutable outside E2.
			value = ty.Zero();
		}

		input["Value"] = value;
		if ( !ent.Has( "TriggerInput" ) ) return;

		// Limit inputs the same way outputs are limited.
		// This is in case a wire input would somehow trigger itself and stack overflow.
		// Notably this happens with E2 (postexecute hook), but adding this here in case other wire components do it in the future.
		var now = CurTime();
		if ( !Lua.RawEq( input.GetValueOrDefault( "TriggerTime" ), now ) )
		{
			input["TriggerTime"] = now;
			input["TriggerLimit"] = 8.0;
		}
		else if ( Convert.ToDouble( input["TriggerLimit"] ) <= 0 )
		{
			return;
		}
		else
		{
			input["TriggerLimit"] = Convert.ToDouble( input["TriggerLimit"] ) - 1;
		}

		var args = new List<object?> { name, value };
		args.AddRange( extra );
		var ok = ProtectedCall( () => ent.Call( "TriggerInput", args.ToArray() ) );

		if ( !ok )
		{
			var ply = GetOwner( ent );

			if ( IsValid( ply ) )
			{
				ClientError( "Wire error (" + ent + ")", ply );
			}
		}
	}

	/// <summary>
	/// Array of data types for Wiremod.
	/// type table&lt;string, { Zero: (fun(): any), Validator: (fun(val: any): boolean) }&gt;
	/// </summary>
	public static readonly Dictionary<string, DataType> DT = new()
	{
		["NORMAL"] = new DataType // Numbers
		{
			Zero = () => 0.0,
			Validator = v => isnumber( v ),
		},
		["VECTOR"] = new DataType
		{
			Zero = () => new Vec3( 0, 0, 0 ),
			Validator = v => v is Vec3,
		},
		["VECTOR2"] = new DataType
		{
			Zero = () => new List<object?> { 0.0, 0.0 },
			Validator = v2 => istable( v2 ) && v2 is IList l && l.Count >= 2 && isnumber( l[0] ) && isnumber( l[1] ),
		},
		["VECTOR4"] = new DataType
		{
			Zero = () => new List<object?> { 0.0, 0.0, 0.0, 0.0 },
			Validator = v4 => istable( v4 ) && v4 is IList l && l.Count >= 4 && isnumber( l[0] ) && isnumber( l[1] ) && isnumber( l[2] ) && isnumber( l[3] ),
		},
		["ANGLE"] = new DataType
		{
			Zero = () => new Ang( 0, 0, 0 ),
			Validator = v => v is Ang,
		},
		["COLOR"] = new DataType
		{
			Zero = () => new WireColor( 0, 0, 0 ),
			Validator = v => v is WireColor,
		},
		["ENTITY"] = new DataType
		{
			Zero = () => null, // NULL
			Validator = v => v == null || v is Entity, // isentity
		},
		["STRING"] = new DataType
		{
			Zero = () => "",
			Validator = v => isstring( v ),
		},
		["TABLE"] = new DataType
		{
			Zero = () => E2Table.New(),
			Validator = t => t is E2Table, // istable(t) and istable(t.n) and istable(t.ntypes) and istable(t.s) and istable(t.stypes) and isnumber(t.size)
		},
		["BIDIRTABLE"] = new DataType
		{
			Zero = () => E2Table.New(), // { n = {}, ntypes = {}, s = {}, stypes = {}, size = 0 }
			Validator = t => t is E2Table,
			BiDir = true,
		},
		["ANY"] = new DataType
		{
			Zero = () => 0.0,
			Validator = _ => true,
		},
		["ARRAY"] = new DataType
		{
			Zero = () => new List<object?>(),
			Validator = v => istable( v ),
		},
		["BIDIRARRAY"] = new DataType
		{
			Zero = () => new List<object?>(),
			Validator = v => istable( v ),
			BiDir = true,
		},
	};

	// WireLib.UnitConv and WireLib.ConvertUnit: UnitConv.cs

	/// <summary>
	/// Gets default value of a WireLib type.
	/// Assumes `type` is a valid string type in the WireLib.DT table.
	/// For example `VECTOR` / `NORMAL` / `ARRAY`
	/// </summary>
	public static object? GetDefaultForType( string type )
	{
		return DT[type].Zero();
	}

	static void ClearPorts( List<object?> ports, Entity? ConnectEnt = null, bool DontSendToCL = false, bool Removing = false )
	{
		bool Valid = true; var EmergencyBreak = 0;

		// There is a strange bug, not all the links get removed at once.
		// It works when you run it multiple times.
		while ( Valid && EmergencyBreak < 32 )
		{
			bool newValid = false;

			for ( var k = 1; k <= ports.Count; k++ )
			{
				var v = (Dictionary<string, object?>)ports[k - 1]!;
				var Ent = v["Entity"] as Entity; var Name = (string)v["Name"]!;
				if ( IsValid( Ent ) && (ConnectEnt == null || ConnectEnt == Ent) )
				{
					var ports_ = Ent!["Inputs"] as Dictionary<string, object?>;
					if ( ports_ != null )
					{
						ports_.TryGetValue( Name, out var port );
						if ( Lua.Truthy( port ) )
						{
							Link_Clear( Ent, Name, DontSendToCL, Removing );
							newValid = true;
						}
					}
				}
			}

			Valid = newValid;
			EmergencyBreak = EmergencyBreak + 1; // Prevents infinite loops if something goes wrong.
		}
	}

	// Set DontUnList to true, if you want to call WireLib._RemoveWire(eid) manually.
	// Usually, you don't need to call this manually

	public static void Remove( Entity ent, bool DontUnList = false )
	{
		// Clear the inputs
		var inputs = ent["Inputs"] as Dictionary<string, object?>;

		if ( inputs != null )
		{
			foreach ( var inport_ in inputs.Values.ToArray() )
			{
				var inport = (Dictionary<string, object?>)inport_!;
				var source = inport.GetValueOrDefault( "Src" ) as Entity;

				if ( IsValid( source ) )
				{
					var outputs_ = source!["Outputs"] as Dictionary<string, object?>;

					if ( outputs_ != null )
					{
						outputs_.TryGetValue( (string)inport.GetValueOrDefault( "SrcId" )!, out var outport );

						if ( Lua.Truthy( outport ) )
						{
							ClearPorts( (List<object?>)((Dictionary<string, object?>)outport!)["Connected"]!, ent, true, true );
						}
					}
				}
			}

			ent["Inputs"] = null;
		}

		// Clear the outputs
		var outputs = ent["Outputs"] as Dictionary<string, object?>;

		if ( outputs != null )
		{
			foreach ( var outport_ in outputs.Values.ToArray() )
			{
				ClearPorts( (List<object?>)((Dictionary<string, object?>)outport_!)["Connected"]! );
			}

			ent["Outputs"] = null;
		}

		if ( !DontUnList )
		{
			_RemoveWire( ent.EntIndex() ); // Remove entity from the list, so it doesn't count as a wire able entity anymore. Very important for IsWire checks!
		}
	}

	static void Wire_Unlink( Entity ent, string iname, bool DontSendToCL = false, bool Removing = false )
	{
		if ( !HasPorts( ent ) ) return;

		var input = ((Dictionary<string, object?>)ent["Inputs"]!).GetValueOrDefault( iname ) as Dictionary<string, object?>;
		if ( input != null )
		{
			if ( input.GetValueOrDefault( "Src" ) is Entity Src && IsValid( Src ) )
			{
				var outputs = Src["Outputs"] as Dictionary<string, object?> ?? new Dictionary<string, object?>();
				var SrcId = (string)input["SrcId"]!;
				outputs.TryGetValue( SrcId, out var output_ );
				var output = output_ as Dictionary<string, object?>;
				if ( output != null )
				{
					var connected = (List<object?>)output["Connected"]!;
					for ( var k = 1; k <= connected.Count; k++ )
					{
						var v = (Dictionary<string, object?>)connected[k - 1]!;
						if ( v["Entity"] == ent && (string)v["Name"]! == iname )
						{
							connected.RemoveAt( k - 1 );
						}
					}
					// untested
					if ( Src.Has( "OnOutputWireLink" ) )
					{
						// ENT:OnOutputWireLink(oName, oType, iEnt, iName, iType)
						Src.Call( "OnOutputWireLink", SrcId, ((Dictionary<string, object?>)outputs[SrcId]!)["Type"], ent, iname, input["Type"] );
					}
				}
				// untested
				if ( ent.Has( "OnInputWireUnlink" ) )
				{
					// ENT:OnInputWireUnlink(iName, iType, oEnt, oName, oType)
					ent.Call( "OnInputWireUnlink", iname, input["Type"], Src, SrcId, ((Dictionary<string, object?>)outputs[SrcId]!)["Type"] );
				}
			}

			input["Src"] = null;
			input["SrcId"] = null;
			input["Path"] = null;

			if ( Removing ) return;
			TriggerInput( ent, iname, GetDefaultForType( (string)input["Type"]! ) );

			if ( DontSendToCL ) return;
			_SetLink( input );
		}
	}

	public static void Link_Clear( Entity ent, string iname, bool DontSendToCL = false, bool Removing = false )
	{
		Paths.Add( new Dictionary<string, object?> { ["Entity"] = ent, ["Name"] = iname, ["Width"] = 0.0 } );
		Wire_Unlink( ent, iname, DontSendToCL, Removing );
	}

	static Dictionary<string, object?> NewInputPort( Entity ent, string name, string? desc, string tp, int n, bool keep )
	{
		var port = new Dictionary<string, object?>
		{
			["Entity"] = ent,
			["Name"] = name,
			["Desc"] = desc,
			["Type"] = tp,
			["Value"] = GetDefaultForType( tp ),
			["Material"] = "tripmine_laser",
			["Color"] = new WireColor( 255, 255, 255, 255 ),
			["Width"] = 1.0,
		};
		if ( keep ) port["Keep"] = true;
		port["Num"] = (double)n;
		return port;
	}

	static string TypeOf( IList<string?>? types, int n ) => types != null && n >= 1 && n <= types.Count && Lua.Truthy( types[n - 1] ) ? types[n - 1]! : "NORMAL";
	static string? DescOf( IList<string?>? descs, int n ) => descs != null && n >= 1 && n <= descs.Count ? descs[n - 1] : null;

	public static Dictionary<string, object?> AdjustSpecialInputs( Entity ent, IList<string> names, IList<string?>? types = null, IList<string?>? descs = null )
	{
		types ??= new List<string?>();
		descs ??= new List<string?>();

		var ent_ports = ent["Inputs"] as Dictionary<string, object?>;
		if ( ent_ports == null ) { ent_ports = new Dictionary<string, object?>(); ent["Inputs"] = ent_ports; }

		for ( var n = 1; n <= names.Count; n++ )
		{
			var (name, desc, tp) = ParsePortName( names[n - 1], TypeOf( types, n ), DescOf( descs, n ) );

			if ( ent_ports.TryGetValue( name, out var existing ) && existing != null )
			{
				var p = (Dictionary<string, object?>)existing;
				if ( tp != (string?)p["Type"] )
				{
					var nm = name;
					timer.Simple( 0, () => Link_Clear( ent, nm ) );
					p["Value"] = GetDefaultForType( tp );
					p["Type"] = tp;
				}
				p["Keep"] = true;
				p["Num"] = (double)n;
				p["Desc"] = desc;
			}
			else
			{
				ent_ports[name] = NewInputPort( ent, name, desc, tp, n, true );
			}
		}

		foreach ( var (portname, portO) in ent_ports.ToArray() )
		{
			var port = (Dictionary<string, object?>)portO!;
			if ( Lua.Truthy( port.GetValueOrDefault( "Keep" ) ) )
			{
				port["Keep"] = null;
			}
			else
			{
				Link_Clear( ent, portname );

				ent_ports.Remove( portname );
			}
		}

		_SetInputs( ent );

		return ent_ports;
	}

	public static Dictionary<string, object?> AdjustSpecialOutputs( Entity ent, List<string> names, List<string?>? types = null, IList<string?>? descs = null )
	{
		types ??= new List<string?>();
		descs ??= new List<string?>();

		var ent_ports = ent["Outputs"] as Dictionary<string, object?>;
		if ( ent_ports == null ) { ent_ports = new Dictionary<string, object?>(); ent["Outputs"] = ent_ports; }

		var ent_mods = ent["EntityMods"] as Dictionary<string, object?>;
		if ( ent_mods != null )
		{
			var n = names.Count;
			if ( Lua.Truthy( ent_mods.GetValueOrDefault( "CreateEntityOutput" ) ) )
			{
				n = n + 1;

				SetAt( names, n, "entity" );
				SetAt( types, n, "ENTITY" );
			}
			if ( Lua.Truthy( ent_mods.GetValueOrDefault( "CreateWirelinkOutput" ) ) )
			{
				n = n + 1;

				SetAt( names, n, "wirelink" );
				SetAt( types, n, "WIRELINK" );
			}
		}

		for ( var n = 1; n <= names.Count; n++ )
		{
			var (name, desc, tp) = ParsePortName( names[n - 1], TypeOf( types, n ), DescOf( descs, n ) );

			ent_ports.TryGetValue( name, out var portO );
			var port = portO as Dictionary<string, object?>;
			if ( port != null )
			{
				if ( tp != (string?)port["Type"] )
				{
					DisconnectOutput( ent, name );
					port["Type"] = tp;
				}
				port["Keep"] = true;
				port["Num"] = (double)n;
				port["Desc"] = desc;
			}
			else
			{
				port = new Dictionary<string, object?>
				{
					["Keep"] = true,
					["Name"] = name,
					["Desc"] = desc,
					["Type"] = tp,
					["Value"] = GetDefaultForType( tp ),
					["Connected"] = new List<object?>(),
					["TriggerLimit"] = 8.0,
					["Num"] = (double)n,
				};

				ent_ports[name] = port;
			}
		}

		foreach ( var (portname, portO) in ent_ports.ToArray() )
		{
			var port = (Dictionary<string, object?>)portO!;
			if ( Lua.Truthy( port.GetValueOrDefault( "Keep" ) ) )
			{
				port["Keep"] = null;
			}
			else
			{
				DisconnectOutput( ent, portname );
				RemoveOutPort( ent, portname );
				ent_ports.Remove( portname );
			}
		}

		_SetOutputs( ent );

		return ent_ports;
	}

	/// <summary>t[n] = v on an array table (n is at most #t + 1).</summary>
	static void SetAt<T>( List<T> t, int n, T v ) { if ( n <= t.Count ) t[n - 1] = v; else { while ( t.Count < n - 1 ) t.Add( default! ); t.Add( v ); } }

	/// <summary>Disconnects all wires from the given output.</summary>
	public static void DisconnectOutput( Entity entity, string output_name )
	{
		((Dictionary<string, object?>)entity["Outputs"]!).TryGetValue( output_name, out var o );
		var output = o as Dictionary<string, object?>;
		if ( output == null ) return;
		foreach ( var (_, inputO) in pairs_consume( (List<object?>)output["Connected"]! ) )
		{
			var input = (Dictionary<string, object?>)inputO!;
			if ( IsValid( input["Entity"] as Entity ) )
			{
				Link_Clear( (Entity)input["Entity"]!, (string)input["Name"]! );
			}
		}
	}

	public static void RetypeInputs( Entity ent, string iname, string? itype, string? descs )
	{
		if ( !HasPorts( ent ) ) return;

		var ent_ports = (Dictionary<string, object?>)ent["Inputs"]!;
		if ( !ent_ports.TryGetValue( iname, out var pO ) || pO == null || itype == null ) return;
		var p = (Dictionary<string, object?>)pO;
		if ( itype != (string?)p["Type"] )
		{
			Link_Clear( ent, iname );
			p["Type"] = itype;
		}
		p["Desc"] = descs;
		p["Value"] = GetDefaultForType( itype );

		_SetInputs( ent );
	}

	public static void RetypeOutputs( Entity ent, string oname, string? otype, string? descs )
	{
		if ( !HasPorts( ent ) ) return;

		var ent_ports = (Dictionary<string, object?>)ent["Outputs"]!;
		if ( !ent_ports.TryGetValue( oname, out var pO ) || pO == null || otype == null ) return;
		var p = (Dictionary<string, object?>)pO;
		if ( otype != (string?)p["Type"] )
		{
			DisconnectOutput( ent, oname );
			p["Type"] = otype;
		}
		p["Desc"] = descs;
		p["Value"] = GetDefaultForType( otype );

		_SetOutputs( ent );
	}

	/// <summary>force_outputs is only needed for existing components to allow them to be updated</summary>
	public static void Restored( Entity ent, string[]? force_outputs = null )
	{
		if ( !HasPorts( ent ) ) return;

		var ent_ports = ent["Inputs"] as Dictionary<string, object?>;
		if ( ent_ports != null )
		{
			foreach ( var (name, portO) in ent_ports )
			{
				var port = (Dictionary<string, object?>)portO!;
				if ( !Lua.Truthy( port.GetValueOrDefault( "Material" ) ) ) // Must be an old save
				{
					port["Name"] = name;

					if ( port.GetValueOrDefault( "Ropes" ) is IEnumerable<object?> ropes )
					{
						foreach ( var rope in ropes ) ((Entity)rope!).Remove();
						port["Ropes"] = null;
					}
				}

				port["Entity"] = ent;
				port["Type"] = port.GetValueOrDefault( "Type" ) ?? "NORMAL";
				port["Material"] = port.GetValueOrDefault( "Material" ) ?? "cable/blue_elec";
				port["Color"] = port.GetValueOrDefault( "Color" ) ?? new WireColor( 255, 255, 255, 255 );
				port["Width"] = port.GetValueOrDefault( "Width" ) ?? 2.0;
				port["StartPos"] = port.GetValueOrDefault( "StartPos" ) ?? new Vec3( 0, 0, 0 );
				if ( Lua.Truthy( port.GetValueOrDefault( "Src" ) ) && !Lua.Truthy( port.GetValueOrDefault( "Path" ) ) )
				{
					port["Path"] = new List<object?> { new Dictionary<string, object?> { ["Entity"] = port["Src"], ["Pos"] = new Vec3( 0, 0, 0 ) } };
				}
			}
		}

		var out_ports = ent["Outputs"] as Dictionary<string, object?>;
		if ( out_ports != null )
		{
			foreach ( var (_, portO) in out_ports )
			{
				var port = (Dictionary<string, object?>)portO!;
				port["Entity"] = ent;
				port["Type"] = port.GetValueOrDefault( "Type" ) ?? "NORMAL";
			}
		}
		else if ( force_outputs != null )
		{
			// GAP: ent.Outputs = WireLib.CreateOutputs(ent, force_outputs) waits for the Lua-shaped CreateOutputs (the families still run on Wire_CreateOutputs).
			ent["Outputs"] = Wire.Gmod.Gmod.Wire_CreateOutputs( ent, force_outputs );
		}
	}

	/// <summary>function WireLib.GetOwner(ent): `return E2Lib.getOwner({}, ent)`.</summary>
	public static Entity? GetOwner( Entity ent )
	{
		// GAP: E2Lib.getOwner of e2lib.lua is not translated yet; GmodWorld.E2LibGetOwner is what it will be.
		return GmodWorld.Current.E2LibGetOwner?.Invoke( ent );
	}
}
