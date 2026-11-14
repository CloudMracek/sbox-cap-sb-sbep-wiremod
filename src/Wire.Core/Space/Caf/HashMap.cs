using System;
using System.Collections;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

//=============================================================================--
// 			Addon: CAF
// 			Author: SnakeSVx
//			Version: 0.1
//
//  A really simple module to allow the creation of Java like HashMaps
//
//=============================================================================--

/// <summary>lua/includes/modules/hashmap.lua (module "HashMap").</summary>
public static class HashMap
{
	/// <summary>The HashMap object (the `list` table of the module; the objects are its instances).</summary>
	public sealed class list
	{
		// the fields the Lua object keeps in itself
		public bool hasKeyType, customKeyCheck, hasValueType, customValueCheck;
		public string? keytype, valuetype;
		/// <summary>self.func: where SetCheckType stores a custom key check (CheckKeyType reads self.keyfunc, which nothing ever sets).</summary>
		public Func<object?, object?>? func, keyfunc, valuefunc;
		public Dictionary<object, object?> table = new();

		/// <summary>The keys of a table argument are numbers 1.. for an array and as they are for a hash.</summary>
		static object K( object? k ) => k is int i ? (double)i : k is long l ? (double)l : k!;

		/*
			Possible Types to check
				- All default checktypes (number, string, vector, table, colour, nil, angle)
				- ent (Entities, includes players, vehicles, weapons, NPC's)
				- entonly (players, vehicles, weapons and npc's not allowed)
				- npc (NPC's)
				- player (players)
				- vehicle (vehicles)
				- weapon (weapons)
		*/

		/*
			Create ( type , isfunc)
				type is optional, if a type is given this will be checked against the item before adding it to the internal Table
				isfunc is option,  needs to be true if type is custom function

				This will set up the new ArrayList
		*/
		public void Create( object? thetype, bool isfunc, object? thetype2, bool isfunc2 )
		{
			SetCheckType( thetype, isfunc, thetype2, isfunc2 );
			table = new();
		}

		/*
			SetCheckType( type, isfunc, type2, isfunc2)
				type is optional, if no type is given, the checking will be disabled
				isfunc is option,  needs to be true if thetype is custom function

				Sets the type to check the item for (won't check the old values in the table !!!)
		*/
		public void SetCheckType( object? thetype, bool isfunc, object? thetype2, bool isfunc2 )
		{
			if ( thetype != null && isfunc )
			{
				hasKeyType = true;
				keytype = null;
				customKeyCheck = true;
				func = (Func<object?, object?>?)thetype;
			}
			else if ( thetype != null && Wire.Gmod.Gmod.type( thetype ) == "string" )
			{
				hasKeyType = true;
				keytype = (string)thetype;
			}
			else
			{
				hasKeyType = false;
				keytype = null;
			}

			if ( thetype2 != null && isfunc ) // the Lua tests isfunc here, not isfunc2
			{
				hasValueType = true;
				valuetype = null;
				customValueCheck = true;
				valuefunc = (Func<object?, object?>?)thetype2;
			}
			else if ( thetype2 != null && Wire.Gmod.Gmod.type( thetype2 ) == "string" )
			{
				hasValueType = true;
				valuetype = (string)thetype2;
			}
			else
			{
				hasValueType = false;
				valuetype = null;
			}
		}

		/// <summary>The type tests of CheckKeyType / CheckValueType (the same chain of ifs in both).</summary>
		static object? CheckChain( string? checktype, object? item )
		{
			if ( Wire.Gmod.Gmod.type( item ) == checktype )
			{
				return true;
			}
			else
			{
				if ( checktype == "ent" )
				{
					return IsValidEnt( item );
				}
				else if ( checktype == "player" )
				{
					return IsValidEnt( item ) && item is Entity p && p.IsPlayer();
				}
				else if ( checktype == "vehicle" )
				{
					return IsValidEnt( item ) && item is Entity v && v.IsVehicle();
				}
				else if ( checktype == "npc" )
				{
					return IsValidEnt( item ) && item is Entity n && n.IsNPC();
				}
				else if ( checktype == "weapon" )
				{
					return IsValidEnt( item ) && item is Entity w && w.IsWeapon();
				}
				else if ( checktype == "entonly" )
				{
					return IsValidEnt( item ) && item is Entity e && !e.IsPlayer() && !e.IsVehicle() && !e.IsNPC() && !e.IsWeapon();
				}
			}
			return false;
		}

		/*
			CheckType (  item )
				item is required,, this is the item you want to check

				This function will return true if this item is allowed into the ArrayList, false otherwise
		*/
		// Lua returns `false, err` when the custom check fails and the result of the check when it does not.
		public object? CheckKeyType( object? item )
		{
			if ( hasKeyType )
			{
				if ( customKeyCheck )
				{
					object? err;
					try { err = keyfunc!( item ); } // pcall(self.keyfunc, item): keyfunc is nil, the call fails
					catch ( Exception ) { return false; }
					return err;
				}
				return CheckChain( keytype, item );
			}
			return true;
		}

		public object? CheckValueType( object? item )
		{
			if ( hasValueType )
			{
				if ( customValueCheck )
				{
					object? err;
					try { err = valuefunc!( item ); }
					catch ( Exception ) { return false; }
					return err;
				}
				return CheckChain( valuetype, item );
			}
			return true;
		}

		/*
			Clear()

				This will clear the inner table
		*/
		public void Clear()
		{
			table = new();
		}

		/*
			ContainsValue(item)
				Item is required

				Returns true/false
		*/
		public bool ContainsValue( object? item )
		{
			return Wire.Gmod.table.HasValue( table, item );
		}

		/*
			ContainsKey(key)
				key is required

				Returns true/false
		*/
		public object? ContainsKey( object key )
		{
			return table.TryGetValue( K( key ), out var v ) ? v : null;
		}

		/*
			Get( index)
				Index is a number and is required

				returns the Item at this index or nil
		*/
		public object? Get( object index )
		{
			return table.TryGetValue( K( index ), out var v ) ? v : null;
		}

		/*
			IsEmpty()

				Returns true/false
		*/
		public bool IsEmpty()
		{
			return Wire.Gmod.table.Count( table ) == 0;
		}

		/*
			KeySet()

				Returns a table with all the keys in it
		*/
		public List<object?> KeySet()
		{
			var tmp = new List<object?>();
			if ( !IsEmpty() )
			{
				foreach ( var kv in table )
				{
					if ( kv.Value == null ) continue;
					Wire.Gmod.table.insert( tmp, kv.Key );
				}
			}
			return tmp;
		}

		/*
			Put( key, item )
				item is required, the item you want to add
				key is required

				This functions will try to add the given item to the HashMap, returns true if succesfull
		*/
		public bool Put( object key, object? item )
		{
			var ok = Truthy( CheckKeyType( key ) ) && Truthy( CheckValueType( item ) );
			if ( ok )
			{
				if ( item == null ) table.Remove( K( key ) ); else table[K( key )] = item;
			}
			return ok;
		}

		/*
			Putall(Table)
				Table is required

				This functions will try to add the given items to the ArrayList, returns true if succesfull
				Existing values will be overriden if a matching key is in the to add table
		*/
		public (bool, string) PutAll( object htable )
		{
			var ok = true;
			var amount = 0;
			if ( htable is IDictionary d )
			{
				foreach ( DictionaryEntry e in d )
				{
					if ( e.Value == null ) continue;
					if ( !Put( e.Key, e.Value ) )
					{
						ok = false;
						amount = amount + 1;
					}
				}
			}
			else if ( htable is IList l )
			{
				for ( int i = 0; i < l.Count; i++ )
				{
					if ( l[i] == null ) continue;
					if ( !Put( (double)(i + 1), l[i] ) )
					{
						ok = false;
						amount = amount + 1;
					}
				}
			}
			return (ok, Lua.Num( amount ) + "was the wrong type");
		}

		/*
			GetCheckType()

				Returns the current type this Table checks for
		*/
		public (bool, object?) GetKeyCheckType()
		{
			if ( customKeyCheck )
			{
				return (true, keyfunc);
			}
			return (false, keytype);
		}

		/*
			GetCheckType()

				Returns the current type this Table checks for
		*/
		public (bool, object?) GetValueCheckType()
		{
			if ( customValueCheck )
			{
				return (true, valuefunc);
			}
			return (false, valuetype);
		}

		/*
			Remove(key)
				The key of the to item to remove

				Removes the item at the specified key
		*/
		public void Remove( object key )
		{
			table.Remove( K( key ) );
		}

		/*
			Size()

				Returns the size of the ArrayList
		*/
		public double Size()
		{
			return Wire.Gmod.table.Count( table );
		}

		/*
			Values()

				Returns all of the values in a table
		*/
		public List<object?> Values()
		{
			var tmp = new List<object?>();
			if ( !IsEmpty() )
			{
				foreach ( var kv in table )
				{
					if ( kv.Value == null ) continue;
					Wire.Gmod.table.insert( tmp, kv.Value );
				}
			}
			return tmp;
		}

		/*
			ToTable()

				Returns a copy of the the inner table
		*/
		public Dictionary<object, object?> ToTable()
		{
			var tab = new Dictionary<object, object?>();
			if ( !IsEmpty() )
			{
				tab = (Dictionary<object, object?>)Wire.Gmod.table.Copy( table )!;
			}
			return tab;
		}
	}

	/// <summary>The global `tmp` the module's Create assigns (no `local` in the Lua).</summary>
	public static list? tmp;

	//---------------------------------------------------------

	/*
		HashMap.Create(  type, isfunc)
			Call this to create a new HashMap type(s) is optional
			isfunc is option,  needs to be true if type is custom function

			Returns the new HashMap object
	*/
	public static list Create( object? thetype = null, bool isfunc = false, object? thetype2 = null, bool isfunc2 = false )
	{
		tmp = new list();
		tmp.Create( thetype, isfunc, thetype2, isfunc2 );
		return tmp;
	}
}
