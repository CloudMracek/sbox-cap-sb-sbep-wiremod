using System.Collections.Generic;
using Wire.Gmod;

namespace Wire;

// sources/wiremod_wire lua/wire/server/wire_map_interface.lua, whole, in the order of the Lua file.
// Serverside functionalities of Wire Map Interface

public static partial class WireLib
{
	static bool validateId( object? id )
	{
		double? n = id switch { double d => d, int i => i, string s => Lua.ToNumber( s ), _ => null }; // id = tonumber(id)
		return n != null && n >= -1 && n <= 0xFFFF;
	}

	/// <summary>WireLib.WireMapInterfaceValidateId</summary>
	public static bool WireMapInterfaceValidateId( object? id ) => validateId( id );

	/// <summary>WireLib.WireMapInterfaceLookup. Keys are Lua values (numbers as double).</summary>
	public sealed class WireMapInterfaceLookupTable
	{
		public readonly Dictionary<object, Entity> entsBySpawnID = new();
		public readonly Dictionary<object, Entity> entsBySpawnIDDuped = new();
		public readonly Dictionary<object, Entity> entsByMapID = new();

		static object Key( object k ) => k switch { int i => (double)i, double d when d == 0 => 0.0, _ => k };

		/// <summary>t[k] = nil; a nil key is the Lua error.</summary>
		static void Clear( Dictionary<object, Entity> t, object? k )
		{
			if ( k == null ) throw new LuaError( "table index is nil" );
			t.Remove( Key( k ) );
		}

		public void add( object? wireEntSpawnId, object? wireEntSpawnIdDuped, object? wireEntMapId, Entity wireEnt )
		{
			if ( !Lua.Truthy( wireEntSpawnId ) )
			{
				// Never add entities without spawn id, e.g. when not assignable.
				return;
			}

			entsBySpawnID[Key( wireEntSpawnId! )] = wireEnt;

			if ( Lua.Truthy( wireEntSpawnIdDuped ) )
			{
				entsBySpawnIDDuped[Key( wireEntSpawnIdDuped! )] = wireEnt;
			}

			if ( validateId( wireEntMapId ) )
			{
				entsByMapID[Key( wireEntMapId! )] = wireEnt;
			}

			wireEnt.CallOnRemove( "WireMapInterfaceLookupRemove", _ =>
			{
				remove( wireEntSpawnId, wireEntSpawnIdDuped, wireEntMapId, wireEnt );
			} );
		}

		public void remove( object? wireEntSpawnId, object? wireEntSpawnIdDuped, object? wireEntMapId, Entity wireEnt )
		{
			if ( !Lua.Truthy( wireEntSpawnId ) )
			{
				Clear( entsBySpawnID, wireEntSpawnId );
			}

			if ( Lua.Truthy( wireEntSpawnIdDuped ) )
			{
				Clear( entsBySpawnIDDuped, wireEntSpawnIdDuped );
			}

			if ( validateId( wireEntMapId ) )
			{
				Clear( entsByMapID, wireEntMapId );
			}

			wireEnt.RemoveCallOnRemove( "WireMapInterfaceLookupRemove" );
		}

		public Entity? getBySpawnID( object? wireEntSpawnId )
		{
			return wireEntSpawnId != null && entsBySpawnID.TryGetValue( Key( wireEntSpawnId ), out var e ) ? e : null;
		}

		public Entity? getBySpawnIDDuped( object? wireEntSpawnIdDuped )
		{
			return wireEntSpawnIdDuped != null && entsBySpawnIDDuped.TryGetValue( Key( wireEntSpawnIdDuped ), out var e ) ? e : null;
		}

		public Entity? getByMapID( object? wireEntMapId )
		{
			return wireEntMapId != null && entsByMapID.TryGetValue( Key( wireEntMapId ), out var e ) ? e : null;
		}
	}

	public static WireMapInterfaceLookupTable? WireMapInterfaceLookup { get => GmodWorld.Current.WireMapInterfaceLookup; set => GmodWorld.Current.WireMapInterfaceLookup = value; }

	/// <summary>The file level of wire_map_interface.lua.</summary>
	public static void LoadWireMapInterface()
	{
		WireMapInterfaceLookup = new WireMapInterfaceLookupTable();
	}
}
