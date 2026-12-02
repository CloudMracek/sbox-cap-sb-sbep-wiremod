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

	public static Dictionary<string, object?> CreateSpecialInputs( Entity ent, IList<string> names, IList<string?>? types = null, IList<string?>? descs = null )
	{
		types ??= new List<string?>();
		descs ??= new List<string?>();
		var ent_ports = new Dictionary<string, object?>();
		ent["Inputs"] = ent_ports;
		for ( var n = 1; n <= names.Count; n++ )
		{
			var v = names[n - 1];
			var (name, desc, tp) = ParsePortName( v, TypeOf( types, n ), DescOf( descs, n ) );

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
				["Num"] = (double)n,
			};

			ent_ports[name] = port;
		}

		_SetInputs( ent );

		return ent_ports;
	}

	public static Dictionary<string, object?> CreateSpecialOutputs( Entity ent, IList<string> names, IList<string?>? types = null, IList<string?>? descs = null )
	{
		types ??= new List<string?>();
		descs ??= new List<string?>();
		var ent_ports = new Dictionary<string, object?>();
		ent["Outputs"] = ent_ports;
		for ( var n = 1; n <= names.Count; n++ )
		{
			var v = names[n - 1];
			var (name, desc, tp) = ParsePortName( v, TypeOf( types, n ), DescOf( descs, n ) );

			var port = new Dictionary<string, object?>
			{
				["Entity"] = ent,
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

		_SetOutputs( ent );

		return ent_ports;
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

	public static void TriggerOutput( Entity ent, string oname, object? value, LuaOutputIterator? iter = null, bool force = false )
	{
		if ( !IsValid( ent ) ) return;
		if ( !HasPorts( ent ) ) return;

		if ( ent["Outputs"] is not Dictionary<string, object?> outputs ) return;

		outputs.TryGetValue( oname, out var outputO );
		if ( outputO is not Dictionary<string, object?> output ) return;

		DT.TryGetValue( (string)output["Type"]!, out var ty );
		if ( ty != null && !ty.Validator( value ) )
		{
			// Not copying here is fine since data types are immutable outside E2.
			value = ty.Zero();
		}

		var otype = (string)output["Type"]!;
		if ( !Lua.RawEq( value, output["Value"] ) || otype == "ARRAY" || otype == "TABLE" || (otype == "ENTITY" && !ReferenceEquals( value, output["Value"] ) /*Covers the NULL==NULL case*/) || force )
		{
			var timeOfFrame = CurTime();
			if ( !Lua.RawEq( timeOfFrame, output.GetValueOrDefault( "TriggerTime" ) ) )
			{
				// Reset the TriggerLimit every frame
				output["TriggerLimit"] = 8.0;
				output["TriggerTime"] = timeOfFrame;
			}
			else if ( Convert.ToDouble( output["TriggerLimit"] ) <= 0 )
			{
				return;
			}
			output["TriggerLimit"] = Convert.ToDouble( output["TriggerLimit"] ) - 1;

			output["Value"] = value;
			// Engine layer: the port's value goes to the engine device that stands for the entity (GmodWorld.OnSetWire), whose links are still
			// the typed ones until the wire entities are migrated (docs/wiremod-parity.md staging note).
			ent.World?.RaiseWire( ent, oname, value );
			var outputConnected = (List<object?>)output["Connected"]!;

			if ( iter != null )
			{
				foreach ( var dstO in outputConnected.ToArray() )
				{
					var dst = (Dictionary<string, object?>)dstO!;
					var dstEnt = dst["Entity"] as Entity;
					if ( IsValid( dstEnt ) )
					{
						iter.Add( dstEnt!, (string)dst["Name"]!, value );
					}
				}
				return;
			}

			iter = CreateOutputIterator();

			foreach ( var dstO in outputConnected.ToArray() )
			{
				var dst = (Dictionary<string, object?>)dstO!;
				var dstEnt = dst["Entity"] as Entity;
				if ( IsValid( dstEnt ) )
				{
					TriggerInput( dstEnt!, (string)dst["Name"]!, value, iter );
				}
			}

			iter.Process();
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

		var ent_mods = ent.EntityMods;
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

	static Dictionary<object, Dictionary<string, object?>> CurLink => GmodWorld.Current.WireLibCurLink;

	static void Wire_Link( Entity dst, string dstid, Entity src, string srcid, List<object?>? path )
	{
		var dstInputs = IsValid( dst ) && HasPorts( dst ) ? dst["Inputs"] as Dictionary<string, object?> : null;
		if ( dstInputs == null || !Lua.Truthy( dstInputs.GetValueOrDefault( dstid ) ) )
		{
			Msg( "Wire_link: Invalid destination!\n" );
			return;
		}
		var srcOutputs = IsValid( src ) && HasPorts( src ) ? src["Outputs"] as Dictionary<string, object?> : null;
		if ( srcOutputs == null || !Lua.Truthy( srcOutputs.GetValueOrDefault( srcid ) ) )
		{
			Msg( "Wire_link: Invalid source!\n" );
			return;
		}

		var input = (Dictionary<string, object?>)dstInputs[dstid]!;
		var output = (Dictionary<string, object?>)srcOutputs[srcid]!;

		if ( IsValid( input.GetValueOrDefault( "Src" ) as Entity ) )
		{
			var inputSrc = (Entity)input["Src"]!;
			if ( inputSrc["Outputs"] is Dictionary<string, object?> oldOutputs )
			{
				oldOutputs.TryGetValue( (string)input["SrcId"]!, out var oldO );
				if ( oldO is Dictionary<string, object?> oldOutput )
				{
					var connected = (List<object?>)oldOutput["Connected"]!;
					for ( var k = 1; k <= connected.Count; k++ )
					{
						var v = (Dictionary<string, object?>)connected[k - 1]!;
						if ( v["Entity"] == (object)dst && (string?)v["Name"] == dstid )
						{
							connected.RemoveAt( k - 1 ); // table.remove inside ipairs: the next element is skipped, as in the original
						}
					}
				}
			}
		}

		input["Src"] = src;
		input["SrcId"] = srcid;
		input["Path"] = path;

		Paths.Add( input );
		_SetLink( input );

		((List<object?>)output["Connected"]!).Add( new Dictionary<string, object?> { ["Entity"] = dst, ["Name"] = dstid } );

		if ( dst.Has( "OnInputWireLink" ) )
		{
			// ENT:OnInputWireLink(iName, iType, oEnt, oName, oType)
			dst.Call( "OnInputWireLink", dstid, input["Type"], src, srcid, output["Type"] );
		}

		if ( src.Has( "OnOutputWireLink" ) )
		{
			// ENT:OnOutputWireLink(oName, oType, iEnt, iName, iType)
			src.Call( "OnOutputWireLink", srcid, output["Type"], dst, dstid, input["Type"] );
		}

		TriggerInput( dst, dstid, output["Value"] );
	}

	public static bool Link_Start( object idx, Entity ent, Vec3 pos, string iname, string material, WireColor color, double width )
	{
		if ( !IsValid( ent ) ) return false;
		if ( !HasPorts( ent ) ) return false;
		var inputs = ent["Inputs"] as Dictionary<string, object?>;
		if ( inputs == null || !Lua.Truthy( inputs.GetValueOrDefault( iname ) ) ) return false;

		var input = (Dictionary<string, object?>)inputs[iname]!;

		if ( !Lua.Truthy( input.GetValueOrDefault( "Path" ) ) ) input["Path"] = new List<object?>();
		var ipath = (List<object?>)input["Path"]!;

		var link = new Dictionary<string, object?>
		{
			["Dst"] = ent,
			["DstId"] = iname,
			["Path"] = ipath,
			["OldPath"] = new List<object?>(),
		};
		CurLink[idx] = link;
		for ( var i = 1; i <= ipath.Count; i++ )
		{
			((List<object?>)link["OldPath"]!).Add( ipath[i - 1] );
		}
		ipath.Clear(); // input.Path[i] = nil for every i

		input["StartPos"] = pos;
		input["Material"] = material;
		input["Color"] = color;
		input["Width"] = Math.Clamp( width, 0, 5 );

		return true;
	}

	public static void Link_Node( object idx, Entity ent, Vec3 pos )
	{
		if ( !CurLink.TryGetValue( idx, out var link ) ) return;
		if ( !IsValid( link["Dst"] as Entity ) ) return;
		if ( !IsValid( ent ) ) return; // its the world, give up

		((List<object?>)link["Path"]!).Add( new Dictionary<string, object?> { ["Entity"] = ent, ["Pos"] = pos } );
		Paths.Add( (Dictionary<string, object?>)((Dictionary<string, object?>)((Entity)link["Dst"]!)["Inputs"]!)[(string)link["DstId"]!]! );
	}

	public static void Link_End( object idx, Entity ent, Vec3 pos, string oname, Entity? pl = null )
	{
		if ( !CurLink.TryGetValue( idx, out var link ) ) return;

		var dst = link["Dst"] as Entity;
		if ( !IsValid( dst ) ) return;
		if ( !HasPorts( dst! ) ) return;

		if ( !IsValid( ent ) ) return;
		if ( !HasPorts( ent ) ) return;
		if ( !(ent["Outputs"] is Dictionary<string, object?> outputs) ) return;

		if ( dst!.GetClass() == "gmod_wire_sensor" && ent.GetClass() != "gmod_wire_target_finder" )
		{
			MsgN( "Wire_link: Beacon Sensor can only be wired to a Target Finder!" );
			if ( pl != null )
			{
				AddNotify( pl, "Beacon Sensor can only be wired to a Target Finder!", NOTIFY_GENERIC, 7 );
			}
			Link_Cancel( idx );
			return;
		}

		var input = (Dictionary<string, object?>)((Dictionary<string, object?>)dst["Inputs"]!)[(string)link["DstId"]!]!;
		outputs.TryGetValue( oname, out var outputO );
		var output = outputO as Dictionary<string, object?>;
		if ( output == null )
		{
			//output = { Type = "NORMAL" }
			var text = "Selected output not found or no output present.";
			MsgN( text );
			if ( pl != null ) AddNotify( pl, text, NOTIFY_GENERIC, 7 );
			Link_Cancel( idx );
			return;
		}
		//Msg("input type= " .. input.Type .. "  output type= " .. (output.Type or "NIL") .. "\n")	-- I bet that was getting anoying (TAD2020)
		var itype = (string)input["Type"]!; var otype = (string)output["Type"]!;
		if ( itype != otype && itype != "ANY" && otype != "ANY" )
		{
			var text = "Data Type Mismatch! Input takes " + itype + " and Output gives " + otype;
			MsgN( text );
			if ( pl != null ) AddNotify( pl, text, NOTIFY_GENERIC, 7 );
			Link_Cancel( idx );
			return;
		}

		var path = (List<object?>)link["Path"]!;
		path.Add( new Dictionary<string, object?> { ["Entity"] = ent, ["Pos"] = pos } );
		Wire_Link( dst, (string)link["DstId"]!, ent, oname, path );

		if ( DT[itype].BiDir )
		{
			Wire_Link( ent, oname, dst, (string)link["DstId"]!, new List<object?>() );
		}

		CurLink.Remove( idx );
	}

	public static void Link_Cancel( object idx )
	{
		if ( !CurLink.TryGetValue( idx, out var link ) ) return;
		if ( !IsValid( link["Dst"] as Entity ) ) return;

		if ( Lua.Truthy( link.GetValueOrDefault( "input" ) ) )
		{
			link["Path"] = ((Dictionary<string, object?>)link["input"]!)["Path"];
		}
		else
		{
			Paths.Add( new Dictionary<string, object?> { ["Entity"] = link["Dst"], ["Name"] = link["DstId"], ["Width"] = 0.0 } );
		}
		CurLink.Remove( idx );
	}

	public static bool? WireAll( Entity ply, Entity ient, Entity oent, Vec3 ipos, Vec3 opos, string? material = null, WireColor? color = null, double? width = null )
	{
		if ( !IsValid( ient ) || !IsValid( oent ) || !(ient["Inputs"] is Dictionary<string, object?> inputs) || !(oent["Outputs"] is Dictionary<string, object?> outputs) ) return false;

		foreach ( var iname in inputs.Keys.ToArray() )
		{
			if ( Lua.Truthy( outputs.GetValueOrDefault( iname ) ) )
			{
				Link_Start( ply.UniqueID(), ient, ipos, iname, material ?? "arrowire/arrowire2", color ?? new WireColor( 255, 255, 255, 255 ), width ?? 0 );
				Link_End( ply.UniqueID(), oent, opos, iname, ply );
			}
		}
		return null; // the Lua function returns nothing after the loop; false on the early return
	}

	// do -- class OutputIterator
	/// <summary>local OutputIterator = {} of wirelib.lua. The C# name carries "Lua" because Wire.OutputIterator is still the iterator of the typed
	/// WireNode layer (WireLib.cs) until the families are migrated; the fields and methods are the Lua ones.</summary>
	public sealed class LuaOutputIterator
	{
		public int first = 1, last = 0;
		public bool? Processing;
		readonly Dictionary<int, (Entity Entity, string IName, object? Value)> t = new();

		public void Add( Entity ent, string iname, object? value )
		{
			var last = this.last + 1;

			this.last = last;
			t[last] = (ent, iname, value);
		}

		public void Process()
		{
			if ( Processing == true ) return; // should not occur
			Processing = true;

			while ( first <= last )
			{
				var first = this.first;
				var nextelement = t[first];

				t.Remove( first );
				this.first = first + 1;

				TriggerInput( nextelement.Entity, nextelement.IName, nextelement.Value, this );
			}

			first = 1;
			last = 0;

			Processing = null;
		}
	}

	public static LuaOutputIterator CreateOutputIterator()
	{
		return new LuaOutputIterator { first = 1, last = 0 };
	}
	// end -- class OutputIterator

	/// <summary>used for welding wired stuff, if trace is world, the ent is not welded and is frozen instead</summary>
	public static Constraint? Weld( Entity? ent, Entity? traceEntity, int tracePhysicsBone, bool DOR, bool collision, bool AllowWorldWeld = false )
	{
		if ( ent == null || traceEntity == null || traceEntity.IsNPC() || traceEntity.IsPlayer() ) return null;
		var phys = ent.GetPhysicsObject();
		if ( traceEntity.IsValid() || (traceEntity.IsWorld() && AllowWorldWeld) )
		{
			var @const = constraint.Weld( ent, traceEntity, 0, tracePhysicsBone, 0, !collision, DOR );
			// Don't disable collision if it's not attached to anything
			if ( !collision )
			{
				if ( phys != null && phys.IsValid() ) phys.EnableCollisions( false );
				ent["nocollide"] = true;
			}
			return @const;
		}
		else
		{
			if ( phys != null && phys.IsValid() ) ent.GetPhysicsObject()!.EnableMotion( false );
			return null;
		}
	}

	/// <summary>
	/// WireLib.WireMapInterfaceLookup (wire_map_interface.lua, not translated yet): getBySpawnIDDuped / getBySpawnID.
	/// GAP: nil until that file is ported, indexing it errors as in Lua.
	/// </summary>
	public sealed class WireMapInterfaceLookupTable
	{
		public Func<object?, Entity?> getBySpawnIDDuped = _ => null;
		public Func<object?, Entity?> getBySpawnID = _ => null;
	}

	public static WireMapInterfaceLookupTable? WireMapInterfaceLookup { get => GmodWorld.Current.WireMapInterfaceLookup; set => GmodWorld.Current.WireMapInterfaceLookup = value; }

	/// <summary>WireLib.CreateWirelinkOutput(ply, ent, data) / CreateEntityOutput(ply, ent, data) are defined by stools/wire_adv.lua (not translated yet): nil until then.</summary>
	public static Action<Entity?, Entity, object?>? CreateWirelinkOutput, CreateEntityOutput;

	/// <summary>An entity field the way Lua reads it: the entity table, then the ENT table of its class (the metatable __index).</summary>
	static object? EntField( Entity ent, string key )
	{
		var v = ent[key];
		if ( v != null ) return v;
		return scripted_ents.GetStored( ent.GetClass() )?.t.GetValueOrDefault( key );
	}

	static Entity? LookupEntityByIdOrWmiId( object? entIdx, object? spawnId, Func<object?, Entity?> GetEntByID )
	{
		var ent = GetEntByID( entIdx );

		if ( IsValid( ent ) )
		{
			return ent;
		}

		// Used for the Wire Map Interface.
		// Linked entities might be part of the map but not of the dupe/save file ("createdEntities"),
		// because the linked entity might be not duplicatable, but still belongs to the contraption.
		// In this case lookup the entity in an additional list aswell. This fixes wire entities not connecting to Wire Map Interface entities on paste/startup.

		if ( !Lua.Truthy( spawnId ) )
		{
			return null;
		}

		var lookup = WireMapInterfaceLookup ?? throw new LuaError( "attempt to index field 'WireMapInterfaceLookup' (a nil value)" );
		ent = lookup.getBySpawnIDDuped( spawnId );
		if ( ent != null )
		{
			// The spawnId is a custom id similar to ent:MapCreationID(), but it mostly survives duping.
			return ent;
		}

		ent = lookup.getBySpawnID( spawnId );
		if ( ent != null )
		{
			return ent;
		}

		return null;
	}

	public static Dictionary<string, object?> BuildDupeInfo( Entity Ent )
	{
		if ( !(Ent["Inputs"] is Dictionary<string, object?> inputs) ) return new Dictionary<string, object?>();

		var wires = new Dictionary<string, object?>();
		var info = new Dictionary<string, object?> { ["Wires"] = wires };
		foreach ( var (portname, inputO) in inputs )
		{
			var input = (Dictionary<string, object?>)inputO!;
			var SrcEntity = input.GetValueOrDefault( "Src" ) as Entity;

			if ( IsValid( SrcEntity ) )
			{
				var w = new Dictionary<string, object?>
				{
					["StartPos"] = input.GetValueOrDefault( "StartPos" ),
					["Material"] = input.GetValueOrDefault( "Material" ),
					["Color"] = input.GetValueOrDefault( "Color" ),
					["Width"] = input.GetValueOrDefault( "Width" ),
					["Src"] = (double)SrcEntity!.EntIndex(),
					["SrcWmiSpawnId"] = Lua.Truthy( SrcEntity["_IsWireMapInterfaceSubEntity"] ) ? SrcEntity.Call( "_WMI_GetSpawnId" ) : null,
					["SrcId"] = input.GetValueOrDefault( "SrcId" ),
					["SrcPos"] = new Vec3( 0, 0, 0 ),
				};
				wires[portname] = w;

				if ( Lua.Truthy( input.GetValueOrDefault( "Path" ) ) )
				{
					var path = new List<object?>();
					w["Path"] = path;

					foreach ( var vO in (List<object?>)input["Path"]! )
					{
						var v = (Dictionary<string, object?>)vO!;
						var vEntity = v["Entity"] as Entity;

						if ( IsValid( vEntity ) )
						{
							path.Add( new Dictionary<string, object?>
							{
								["Entity"] = (double)vEntity!.EntIndex(),
								["EntityWmiSpawnId"] = Lua.Truthy( vEntity["_IsWireMapInterfaceSubEntity"] ) ? vEntity.Call( "_WMI_GetSpawnId" ) : null,
								["Pos"] = v["Pos"],
							} );
						}
					}

					var n = path.Count;
					if ( n > 0 && Lua.RawEq( ((Dictionary<string, object?>)path[n - 1]!)["Entity"], w["Src"] ) )
					{
						w["SrcPos"] = ((Dictionary<string, object?>)path[n - 1]!)["Pos"];
						path.RemoveAt( n - 1 );
					}
				}
			}
		}

		return info;
	}

	/// <summary>The file level of wirelib.lua that is not a function definition (hook.Add "Wire_ApplyDupeInfo").</summary>
	public static void LoadWirelib()
	{
		duplicator.RegisterEntityModifier( "WireDupeInfo", ( ply, Ent, DupeInfo ) =>
		{
			// this does nothing for now, we need the blank function to get the duplicator to copy the WireDupeInfo into the pasted ent
		} );

		hook.Add( "Wire_ApplyDupeInfo", "Wire_AddWirelink", a =>
		{
			var ply = a[0] as Entity; var inputEnt = (Entity)a[1]!; var outputEnt = (Entity)a[2]!; var inputData = (Dictionary<string, object?>)a[3]!;
			// Wirelink and entity outputs

			// These are required if whichever duplicator you're using does not do entity modifiers before it runs PostEntityPaste
			// because if so, the wirelink and entity outputs may not have been created yet

			var srcid = inputData.GetValueOrDefault( "SrcId" );
			if ( Equals( srcid, "link" ) || Equals( srcid, "wirelink" ) ) // If the target entity has no wirelink output, create one (& more old dupe compatibility)
			{
				inputData["SrcId"] = "wirelink";
				if ( !Lua.Truthy( outputEnt["extended"] ) )
				{
					(CreateWirelinkOutput ?? throw new LuaError( "attempt to call field 'CreateWirelinkOutput' (a nil value)" ))( ply, outputEnt, new List<object?> { true } );
				}
			}
			else if ( Equals( srcid, "entity" ) && ((outputEnt["Outputs"] is Dictionary<string, object?> o && !Lua.Truthy( o.GetValueOrDefault( "entity" ) )) || outputEnt["Outputs"] == null) ) // if the input name is 'entity', and the target entity doesn't have that output...
			{
				(CreateEntityOutput ?? throw new LuaError( "attempt to call field 'CreateEntityOutput' (a nil value)" ))( ply, outputEnt, new List<object?> { true } );
			}
			return null;
		} );


		concommand.Add( "wireversion", ( ply, cmd, args ) =>
		{
			var text = "Wiremod version: " + GetVersion().version_string;
			if ( IsValid( ply ) )
			{
				ply.ChatPrint( text );
			}
			else
			{
				print( text );
			}
		} ); // "Prints the server's Wiremod version"

		// if not WireLib.PatchedDuplicator then (the file level after WireLib.SetColor)
		var w = GmodWorld.Current;
		if ( !w.WireLibPatchedDuplicator )
		{
			w.WireLibPatchedDuplicator = true;

			object? localPos = null;

			var oldSetLocalPos = w.DuplicatorSetLocalPos;
			w.DuplicatorSetLocalPos = ( pos, rest ) =>
			{
				localPos = pos;
				oldSetLocalPos?.Invoke( pos, rest );
			};

			var oldPaste = w.DuplicatorPaste;
			w.DuplicatorPaste = ( player, entityList, constraintList, rest ) =>
			{
				var result = oldPaste?.Invoke( player, entityList, constraintList, rest ) ?? new object?[] { null, null };
				object? createdEntities = result.Length > 0 ? result[0] : null, createdConstraints = result.Length > 1 ? result[1] : null;
				var data = new Dictionary<string, object?>
				{
					["EntityList"] = entityList, ["ConstraintList"] = constraintList,
					["CreatedEntities"] = createdEntities, ["CreatedConstraints"] = createdConstraints,
					["Player"] = player, ["HitPos"] = localPos,
				};
				hook.Run( "AdvDupe_FinishPasting", new List<object?> { data }, 1.0 );
				return result;
			};
		}
	}

	public static void ApplyDupeInfo( Entity? ply, Entity inputEnt, Dictionary<string, object?> info, Func<object?, Entity?> GetEntByID )
	{
		if ( Lua.Truthy( info.GetValueOrDefault( "extended" ) ) && !Lua.Truthy( inputEnt["extended"] ) )
		{
			(CreateWirelinkOutput ?? throw new LuaError( "attempt to call field 'CreateWirelinkOutput' (a nil value)" ))( ply, inputEnt, new List<object?> { true } ); // old dupe compatibility; use the new function
		}

		if ( !istable( info.GetValueOrDefault( "Wires" ) ) )
		{
			return;
		}

		object idx = 0.0;
		if ( IsValid( ply ) )
		{
			// Map Save loading does not have a ply
			idx = ply!.UniqueID();
		}

		foreach ( var (k0, inputDataO) in ((Dictionary<string, object?>)info["Wires"]!).ToArray() )
		{
			var k = k0; // k = tostring(k) -- For some reason duplicator will parse strings containing numbers as numbers?
			var inputData = (Dictionary<string, object?>)inputDataO!;
			var outputEnt = LookupEntityByIdOrWmiId( inputData.GetValueOrDefault( "Src" ), inputData.GetValueOrDefault( "SrcWmiSpawnId" ), GetEntByID );

			// Input alias
			if ( inputEnt["Inputs"] is Dictionary<string, object?> inps && !Lua.Truthy( inps.GetValueOrDefault( k ) ) ) // if the entity has any inputs and the input 'k' is not one of them...
			{
				if ( EntField( inputEnt, "InputAliases" ) is Dictionary<string, object?> ia && Lua.Truthy( ia.GetValueOrDefault( k ) ) )
				{
					k = (string)ia[k]!;
				}
				else
				{
					Msg( "ApplyDupeInfo: Error, Could not find input '" + k + "' on entity type: '" + inputEnt.GetClass() + "'\n" );
					continue;
				}
			}

			if ( IsValid( outputEnt ) )
			{
				// Sometimes you have to prepair the connection entities, before actually linking them during duplication.
				// Such cases are the Wire Map Interface and Wirelink support.
				hook.Run( "Wire_ApplyDupeInfo", ply, inputEnt, outputEnt, inputData );

				// Output alias
				if ( outputEnt!["Outputs"] is Dictionary<string, object?> outs && !Lua.Truthy( outs.GetValueOrDefault( Lua.ToStr( inputData.GetValueOrDefault( "SrcId" ) ) ) ) ) // if the target entity has any outputs and the output 'inputData.SrcId' is not one of them...
				{
					if ( EntField( outputEnt, "OutputAliases" ) is Dictionary<string, object?> oa && Lua.Truthy( oa.GetValueOrDefault( Lua.ToStr( inputData.GetValueOrDefault( "SrcId" ) ) ) ) )
					{
						inputData["SrcId"] = oa[Lua.ToStr( inputData["SrcId"] )];
					}
					else
					{
						Msg( "ApplyDupeInfo: Error, Could not find output '" + Lua.ToStr( inputData.GetValueOrDefault( "SrcId" ) ) + "' on entity type: '" + outputEnt.GetClass() + "'\n" );
						continue;
					}
				}
			}

			Link_Start( idx, inputEnt, (Vec3)inputData.GetValueOrDefault( "StartPos" )!, k, (string)inputData.GetValueOrDefault( "Material" )!, (WireColor)inputData.GetValueOrDefault( "Color" )!, Convert.ToDouble( inputData.GetValueOrDefault( "Width" ) ) );

			if ( Lua.Truthy( inputData.GetValueOrDefault( "Path" ) ) )
			{
				foreach ( var vO in (List<object?>)inputData["Path"]! )
				{
					var v = (Dictionary<string, object?>)vO!;
					var pathEnt = LookupEntityByIdOrWmiId( v.GetValueOrDefault( "Entity" ), v.GetValueOrDefault( "EntityWmiSpawnId" ), GetEntByID );
					if ( IsValid( pathEnt ) )
					{
						Link_Node( idx, pathEnt!, (Vec3)v["Pos"]! );
					}
					else
					{
						Msg( "ApplyDupeInfo: Error, Could not find the entity for wire path\n" );
					}
				}
			}

			if ( IsValid( outputEnt ) )
			{
				Link_End( idx, outputEnt!, (Vec3)inputData.GetValueOrDefault( "SrcPos" )!, (string)inputData["SrcId"]! );
			}
			else
			{
				Msg( "ApplyDupeInfo: Error, Could not find the output entity\n" );
			}
		}
	}

	public static void RefreshSpecialOutputs( Entity ent )
	{
		var names = new List<string>();
		var types = new List<string?>();
		var descs = new List<string?>();

		if ( ent["Outputs"] is Dictionary<string, object?> outputs )
		{
			foreach ( var (_, outputO) in outputs )
			{
				var output = (Dictionary<string, object?>)outputO!;
				var index = Convert.ToInt32( output["Num"] );
				SetAt( names, index, (string)output["Name"]! );
				SetAt( types, index, (string?)output["Type"] );
				SetAt( descs, index, (string?)output.GetValueOrDefault( "Desc" ) );
			}

			ent["Outputs"] = AdjustSpecialOutputs( ent, names, types, descs );
		}
		else
		{
			ent["Outputs"] = CreateSpecialOutputs( ent, names, types, descs );
		}

		TriggerOutput( ent, "link", ent );
	}

	public static Dictionary<string, object?> CreateInputs( Entity ent, IEnumerable<string> names, IList<string?>? descs = null )
	{
		return CreateSpecialInputs( ent, names.ToList(), new List<string?>(), descs );
	}


	public static Dictionary<string, object?> CreateOutputs( Entity ent, IEnumerable<string> names, IList<string?>? descs = null )
	{
		return CreateSpecialOutputs( ent, names.ToList(), new List<string?>(), descs );
	}


	public static Dictionary<string, object?> AdjustInputs( Entity ent, IEnumerable<string> names, IList<string?>? descs = null )
	{
		return AdjustSpecialInputs( ent, names.ToList(), new List<string?>(), descs );
	}


	public static Dictionary<string, object?> AdjustOutputs( Entity ent, IEnumerable<string> names, IList<string?>? descs = null )
	{
		return AdjustSpecialOutputs( ent, names.ToList(), new List<string?>(), descs );
	}

	// Backwards compatibility: the Wire_* globals are in Gmod (Gmod/ShimWirelib.cs), each the WireLib function of the same row.

	public static int? NumModelSkins( string model )
	{
		if ( GmodWorld.Current.NumModelSkins is { } NumModelSkins_ )
		{
			return NumModelSkins_( model );
		}
		var info = util.GetModelInfo( model );
		return info?.SkinCount;
	}

	/// <returns>Whether the given player can spawn an object with the given model and skin</returns>
	public static bool CanModel( Entity? ply, string model, object? skin = null )
	{
		if ( !util.IsValidModel( model ) ) return false;
		if ( IsValid( ply ) && ply!.IsPlayer() && !Lua.Truthy( hook.Run( "PlayerSpawnObject", ply, model, skin ?? 0.0 ) ) ) return false;

		return true;
	}

	public static object MakeWireEnt( Entity? pl, Dictionary<string, object?> Data, params object?[] args )
	{
		Data["Class"] = (scripted_ents.Get( (string)Data["Class"]! ) ?? throw new LuaError( "attempt to index a nil value" ))["ClassName"];
		if ( IsValid( pl ) && !pl!.CheckLimit( Lua.Sub( (string)Data["Class"]!, 6 ) + "s" ) ) return false;
		if ( Lua.Truthy( Data.GetValueOrDefault( "Model" ) ) && !CanModel( pl, (string)Data["Model"]!, Data.GetValueOrDefault( "Skin" ) ) ) return false;

		var ent = ents.Create( (string)Data["Class"]! );
		if ( !IsValid( ent ) ) return false;

		duplicator.DoGeneric( ent!, Data );
		ent!.Spawn();
		ent.Activate();
		duplicator.DoGenericPhysics( ent, pl, Data ); // Is deprecated, but is the only way to access duplicator.EntityPhysics.Load (its local)

		ent.SetPlayer( pl! );
		if ( ent.Has( "Setup" ) ) ent.Call( "Setup", args );

		if ( IsValid( pl ) ) pl!.AddCount( Lua.Sub( (string)Data["Class"]!, 6 ) + "s", ent );

		var phys = ent.GetPhysicsObject();
		if ( phys?.IsValid() ?? false )
		{
			if ( Lua.Truthy( Data.GetValueOrDefault( "frozen" ) ) ) phys!.EnableMotion( false );
			if ( Lua.Truthy( Data.GetValueOrDefault( "nocollide" ) ) ) phys!.EnableCollisions( false );
		}

		return ent;
	}

	static double effectiveMass( object? ent )
	{
		if ( ent is not Entity e ) return 1;
		if ( e.IsWorld() ) return 99999;
		if ( !IsValid( e ) || !(e.GetPhysicsObject()?.IsValid() ?? false) ) return 1;
		return e.GetPhysicsObject()!.GetMass();
	}

	public static (double, double) CalcElasticConsts( object? Ent1, object? Ent2 )
	{
		var minMass = Math.Min( effectiveMass( Ent1 ), effectiveMass( Ent2 ) );
		var @const = minMass * 100;
		var damp = minMass * 20;

		return (@const, damp);
	}

	/// <summary>Adds an input alias so that we can rename inputs on entities without breaking old dupes (AddInputAlias( old, new ), ( class, old, new ) or ( entity, old, new ).)</summary>
	public static void AddInputAlias( object? @class, string old, string? @new = null ) => AddAlias( "InputAliases", @class, old, @new );

	/// <summary>Adds an output alias so that we can rename outputs on entities without breaking old dupes.</summary>
	public static void AddOutputAlias( object? @class, string old, string? @new = null ) => AddAlias( "OutputAliases", @class, old, @new );

	static void AddAlias( string field, object? @class, string old, string? @new )
	{
		if ( @new == null )
		{
			@new = old;
			old = (string)@class!;
			@class = null;
		}

		Dictionary<string, object?>? ENT_table;

		if ( !Lua.Truthy( @class ) && GmodWorld.Current.ENT != null )
		{
			ENT_table = GmodWorld.Current.ENT;
		}
		else if ( isstring( @class ) )
		{
			ENT_table = scripted_ents.GetStored( (string)@class! )?.t;
		}
		else if ( @class is Entity e && IsValid( e ) )
		{
			ENT_table = e.Tbl;
		}
		else
		{
			error( "Invalid class or entity specified" );
			return;
		}

		if ( ENT_table == null ) throw new LuaError( "attempt to index a nil value" );
		if ( !(ENT_table.GetValueOrDefault( field ) is Dictionary<string, object?> aliases) ) { aliases = new Dictionary<string, object?>(); ENT_table[field] = aliases; }
		aliases[old] = @new;
	}

	/// <summary>Returns the current Wiremod version: the version as a number formatted YYMMDD, and a verbose version for printing</summary>
	public static (double version, string version_string) GetVersion()
	{
		var w = GmodWorld.Current;
		// If we've already found our version just return that again
		if ( w.WireLibVersion != null ) return w.WireLibVersion.Value;

		double? version = null;
		string? version_string = null;

		var wirefolder = "addons/wire";
		// Brute force find the wire folder if it's not named wire
		if ( !gmfile.Exists( wirefolder, "GAME" ) )
		{
			foreach ( var folder in gmfile.Find( "addons/*", "GAME" ).Directories )
			{
				if ( LuaPattern.Find( folder, "wire" ) != null && LuaPattern.Find( folder, "extra" ) == null )
				{
					wirefolder = "addons/" + folder;
					break;
				}
			}
		}

		if ( gmfile.Exists( wirefolder, "GAME" ) )
		{
			wirefolder = wirefolder + "/.git";
			if ( gmfile.Exists( wirefolder, "GAME" ) )
			{
				// Find where git HEAD is
				var head = gmfile.OpenLines( wirefolder + "/HEAD", "r", "GAME" );
				if ( head != null )
				{
					string? @ref = null;
					foreach ( var line in head )
					{
						if ( line.StartsWith( "ref: ", StringComparison.Ordinal ) )
						{
							@ref = Lua.Sub( line, 6, -2 );
						}
					}
					if ( @ref != null )
					{
						// Generate version string
						var path = wirefolder + "/" + @ref;
						var name = @ref.StartsWith( "refs/heads/", StringComparison.Ordinal ) ? Lua.Sub( @ref, 12 ) : @ref;
						double time = -1;
						var time_str = "Unknown";
						var hash = "";
						if ( gmfile.Exists( path, "GAME" ) )
						{
							var t = DateTimeOffset.FromUnixTimeSeconds( (long)gmfile.Time( path, "GAME" ) ).LocalDateTime;
							time = double.Parse( t.ToString( "yyMMdd" ) );
							time_str = t.ToString( "yyyy.MM.dd" );
							hash = Lua.Sub( gmfile.Read( path, "GAME" ) ?? "", 1, 7 );
						}

						version_string = $"Local {time_str} ({name}:{hash})";
						version = time;
					}
				}
			}
		}

		if ( version == null )
		{
			version = -1;
			version_string = "Unknown";
		}

		w.WireLibVersion = (version.Value, version_string!);
		return w.WireLibVersion.Value;
	}

	static readonly HashSet<string> material_blacklist = new()
	{
		"pp/copy",
		"engine/writez",
		"debug/debugluxels", // Crashes linux client
		"effects/ar2_altfire1",
	};

	public static string IsValidMaterial( string material )
	{
		material = Lua.Sub( material, 1, 260 );
		var path = gmstring.StripExtension( gmstring.GetNormalizedFilepath( material.ToLowerInvariant() ) );
		if ( material_blacklist.Contains( path ) ) return "";
		return material;
	}

	// local ENTITY = FindMetaTable("Entity")
	// GAP: the shim has no CPPI (no prop protection addon), so every `if CPPI and ENTITY.CPPI... then` takes its else branch, as GMod without one.

	static readonly Vec3 zero = new Vec3( 0, 0, 0 );
	static readonly Vec3 norm = new Vec3( 1, 0, 0 );

	static readonly Dictionary<string, object?> tr = new() // TraceResult
	{
		["Hit"] = true, ["HitNonWorld"] = true, ["HitNoDraw"] = false, ["HitSky"] = false, ["AllSolid"] = true,
		["HitNormal"] = zero, ["Normal"] = norm,

		["Fraction"] = 1.0, ["FractionLeftSolid"] = 0.0,
		["HitBox"] = 0.0, ["HitGroup"] = 0.0, ["HitTexture"] = "**studio**",
		["MatType"] = 0.0, ["PhysicsBone"] = 0.0, ["SurfaceProps"] = 0.0, ["DispFlags"] = 0.0, ["Contents"] = 0.0,

		["Entity"] = null, ["HitPos"] = zero, ["StartPos"] = zero,
	};

	/// <summary>Returns if given player can tool the given entity.</summary>
	public static bool CanTool( Entity? player, Entity entity, string toolname )
	{
		var pos = entity.GetPos();
		tr["Entity"] = entity; tr["HitPos"] = pos; tr["StartPos"] = pos;
		return !Equals( hook.Run( "CanTool", player, tr, toolname ), false );
	}

	/// <summary>Returns if given player can physgun the given entity.</summary>
	public static bool CanPhysgun( Entity? player, Entity target )
	{
		return !Equals( hook.Run( "PhysgunPickup", player, target ), false );
	}

	/// <summary>Returns if given player can pickup the given entity.</summary>
	public static bool CanPickup( Entity? player, Entity target )
	{
		return !Equals( hook.Run( "GravGunPickupAllowed", player, target ), false );
	}

	/// <summary>Returns if given player can punt the given entity.</summary>
	public static bool CanPunt( Entity? player, Entity target )
	{
		return !Equals( hook.Run( "GravGunPunt", player, target ), false );
	}

	/// <summary>Returns if given player can use the given entity.</summary>
	public static bool CanUse( Entity? player, Entity target )
	{
		return !Equals( hook.Run( "PlayerUse", player, target ), false );
	}

	/// <summary>Returns if given player can damage the given entity. Uses PlayerShouldTakeDamage for players, CanTool for entities.</summary>
	public static bool CanDamage( Entity? player, Entity target )
	{
		if ( target.IsPlayer() )
		{
			return !Equals( hook.Run( "PlayerShouldTakeDamage", target, player ), false );
		}
		else
		{
			return CanTool( player, target, "" );
		}
	}

	/// <summary>Returns if given player can prop drive the given entity.</summary>
	public static bool CanDrive( Entity? player, Entity target )
	{
		return !Equals( hook.Run( "CanDrive", player, target ), false );
	}

	/// <summary>Returns if the player can apply the given property to the target.</summary>
	public static bool CanProperty( Entity? player, Entity target, string property )
	{
		return !Equals( hook.Run( "CanProperty", player, property, target ), false );
	}

	/// <summary>Returns if the player can modify the target's editable values. (CPPI.CPPICanEditVariable is not present: the hook form.)</summary>
	public static bool CanEditVariable( Entity self, Entity ply, string key, string val, object? editor )
	{
		return !Equals( hook.Run( "CanEditVariable", self, ply, key, val, editor ), false );
	}

	public static void SetColor( Entity ent, ref WireColor color )
	{
		var r = Math.Clamp( color.R, 0, 255 );
		var g = Math.Clamp( color.G, 0, 255 );
		var b = Math.Clamp( color.B, 0, 255 );
		var a = ent.IsPlayer() ? ent.GetColor().A : Math.Clamp( color.A, 0, 255 );
		color = new WireColor( r, g, b, a );

		int? rendermode = ent.GetRenderMode();
		if ( rendermode == RENDERMODE_NORMAL || rendermode == RENDERMODE_TRANSALPHA )
		{
			rendermode = color.A == 255 ? RENDERMODE_NORMAL : RENDERMODE_TRANSALPHA;
			ent.SetRenderMode( rendermode.Value );
		}
		else
		{
			rendermode = null; // Don't modify the current stored modifier
		}

		ent.SetColor( color );
		duplicator.StoreEntityModifier( ent, "colour", new Dictionary<string, object?> { ["Color"] = color, ["RenderMode"] = rendermode } );
	}

	static ConVar maxUniqueSounds => CreateConVar( "wire_sounds_unique_max", "200", FCVAR_ARCHIVE );
	static ConVar maxSoundLevel => CreateConVar( "wire_sound_max_level", "255", FCVAR_ARCHIVE );

	static Dictionary<object, object?> UniqueTbl( Dictionary<string, Dictionary<object, object?>> t, string k )
	{
		if ( !t.TryGetValue( k, out var r ) ) t[k] = r = new Dictionary<object, object?> { [1.0] = 0.0 };
		return r;
	}

	public static double ClampSoundLevel( double level )
	{
		var max_level = maxSoundLevel.GetInt();

		if ( max_level > 0 )
		{
			return level <= 0 ? max_level : Math.Min( level, max_level );
		}
		else
		{
			return level;
		}
	}

	public static string? SoundExists( string path, Entity? ply = null )
	{
		// Limit length and remove invalid chars
		path = gmstring.GetNormalizedFilepath( LuaPattern.Gsub( Lua.Sub( path, 1, 260 ), "[\"?']", "" ).Result );

		// Extract sound flags. See https://developer.valvesoftware.com/wiki/Soundscripts#Sound_characters
		var m = LuaPattern.Match( path, "^([^%w_/%.]*)(.*)" )!;
		string flags = (string)m[0], checkpath = (string)m[1];

		if ( flags.Length > 2 || LuaPattern.Match( flags, "[^#@<>%^%)}]" ) != null )
		{
			path = checkpath;
		}

		// Disallow too loud sounds
		var max_level = maxSoundLevel.GetInt();

		if ( max_level > 0 )
		{
			var sound_data = sound.GetProperties( checkpath );

			if ( sound_data != null )
			{
				var sound_level = Convert.ToDouble( sound_data["level"] );

				// We can't clamp soundlevel of soundscript, take it's sound directly
				if ( sound_level <= 0 || sound_level > max_level )
				{
					var sounds = sound_data["sound"];
					path = istable( sounds ) ? (string)((IList<object?>)sounds!)[Random.Shared.Next( ((IList<object?>)sounds).Count )]! : (string)sounds!;
				}
			}
		}

		if ( ply != null )
		{
			// A player can only use a certain number of unique sound paths
			var playerSounds = UniqueTbl( GmodWorld.Current.WireLibUniqueSounds, ply.SteamID() );

			if ( !Lua.Truthy( playerSounds.GetValueOrDefault( checkpath ) ) )
			{
				if ( (double)playerSounds[1.0]! >= maxUniqueSounds.GetInt() )
				{
					return null;
				}

				playerSounds[checkpath] = true;
				playerSounds[1.0] = (double)playerSounds[1.0]! + 1;
			}
		}
		else if ( sound.GetProperties( checkpath ) == null && !gmfile.Exists( "sound/" + checkpath, "GAME" ) )
		{
			return null;
		}

		return path;
	}

	static ConVar maxUniqueFonts => CreateConVar( "wire_fonts_unique_max", "50", FCVAR_ARCHIVE );

	public static string? CheckFont( string font, Entity? ply = null )
	{
		if ( ply != null )
		{
			// A player can only create a certain number of fonts
			var playerFonts = UniqueTbl( GmodWorld.Current.WireLibUniqueFonts, ply.SteamID() );

			if ( !Lua.Truthy( playerFonts.GetValueOrDefault( font ) ) )
			{
				if ( (double)playerFonts[1.0]! >= maxUniqueFonts.GetInt() )
				{
					return null;
				}

				playerFonts[font] = true;
				playerFonts[1.0] = (double)playerFonts[1.0]! + 1;
			}
		}

		return font;
	}

	// Notify --

	/// <summary>
	/// Sends a colored message to the player's chat.
	/// When used serverside, setting the player as nil will only inform the server.
	/// ply is a Player, a table of players or nil.
	/// </summary>
	public static void Notify( object? ply, string msg, int? severity = null, bool? chatprint = null, WireColor? color = null )
	{
		var sev = severity ?? 1;
		var chat_ = chatprint ?? sev < 2;

		if ( ply == null || sev > 2 )
		{
			if ( game.SinglePlayer() )
			{
				ply = GmodGlobals.Entity( 1 );
			}
			else
			{
				var arg = new List<object?>( NotifyBuilder( msg, sev, color ) );
				if ( ply is Entity )
				{
					arg.Insert( 1, ": " );
					arg.Insert( 1, ply );
				}
				MsgC( arg.ToArray() );
			}
		}
		if ( ply != null )
		{
			Net.Trivial.Start( "notify" );
			net.WriteUInt( sev, 4 );
			net.WriteBool( color != null );
			if ( color != null ) net.WriteColor( color.Value, false );
			var data = util.Compress( Lua.Sub( msg, 1, 2048 ) )!;
			var datal = data.Length;
			net.WriteUInt( datal, 11 );
			net.WriteData( data, datal );
			net.WriteBool( chat_ );
			if ( ply is Entity pe ) net.Send( pe ); else net.Send( (IEnumerable<Entity>)ply );
		}
	}

	/// <summary>Sends a colored message to all players in a usergroup.</summary>
	public static void NotifyGroup( object group, string msg, int? severity = null, bool? chatprint = null, WireColor? color = null )
	{
		var plys = new List<Entity>();

		if ( isstring( group ) )
		{
			foreach ( var p in player.Iterator() )
			{
				if ( p.GetUserGroup() == (string)group )
				{
					plys.Add( p );
				}
			}
		}
		else
		{
			foreach ( var p in player.Iterator() )
			{
				if ( table.HasValue( group, p.GetUserGroup() ) )
				{
					plys.Add( p );
				}
			}
		}

		Notify( plys, msg, severity, chatprint, color );
	}

	/// <summary>Sends a colored message to all players' chats. Equivalent to the first argument of WireLib.Notify being nil</summary>
	public static void NotifyAll( string msg, int? severity = null, bool? chatprint = null, WireColor? color = null )
	{
		Notify( player.GetAll(), msg, severity, chatprint, color );
	}

	/// <summary>function WireLib.GetOwner(ent): `return E2Lib.getOwner({}, ent)`.</summary>
	public static Entity? GetOwner( Entity ent )
	{
		// GAP: E2Lib.getOwner of e2lib.lua is not translated yet; GmodWorld.E2LibGetOwner is what it will be.
		return GmodWorld.Current.E2LibGetOwner?.Invoke( ent );
	}
}
