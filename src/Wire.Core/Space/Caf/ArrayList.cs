using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Space.Caf;

//=============================================================================--
// 			Addon: CAF
// 			Author: SnakeSVx
//			Version: 0.1
//
//  A really simple module to allow the creation of Java like ArrayLists
//
//=============================================================================--

/// <summary>lua/includes/modules/arraylist.lua (module "ArrayList").</summary>
public static class ArrayList
{
	/// <summary>The ArrayList object (the `list` table of the module; the objects are its instances).</summary>
	public sealed class list
	{
		// the fields the Lua object keeps in itself
		public bool hasType, customCheck;
		public string? type;
		public Func<object?, object?>? func;
		public List<object?> table = new();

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
		public void Create( object? thetype, bool isfunc = false )
		{
			SetCheckType( thetype, isfunc );
			table = new();
		}

		/*
			CheckType (  item )
				item is required,, this is the item you want to check

				This function will return true if this item is allowed into the ArrayList, false otherwise
		*/
		// Lua returns `false, err` when the custom check fails and the result of the check (any value) when it does not; the second value is not used by any caller.
		public object? CheckType( object? item )
		{
			if ( hasType )
			{
				if ( customCheck )
				{
					object? err;
					try { err = func!( item ); }
					catch ( Exception e ) { return false; /* return false, err (e.Message) */ }
					return err;
				}
				else if ( Wire.Gmod.Gmod.type( item ) == type )
				{
					return true;
				}
				else
				{
					if ( type == "ent" )
					{
						return IsValidEnt( item );
					}
					else if ( type == "player" )
					{
						return IsValidEnt( item ) && item is Entity p && p.IsPlayer();
					}
					else if ( type == "vehicle" )
					{
						return IsValidEnt( item ) && item is Entity v && v.IsVehicle();
					}
					else if ( type == "npc" )
					{
						return IsValidEnt( item ) && item is Entity n && n.IsNPC();
					}
					else if ( type == "weapon" )
					{
						return IsValidEnt( item ) && item is Entity w && w.IsWeapon();
					}
					else if ( type == "entonly" )
					{
						return IsValidEnt( item ) && item is Entity e && !e.IsPlayer() && !e.IsVehicle() && !e.IsNPC() && !e.IsWeapon();
					}
				}
				return false;
			}
			return true;
		}

		/*
			Add ( item, index )
				item is required, the item you want to add (will be checked using CheckType)
				index is optional, if no index (or the index is out of the current range = more then 1 then the current last index)  is given it will automaticaly be put at the end of the of the current table

				This functions will try to add the given item to the ArrayList, returns true if succesfull

				/*local tmptable = {}
					if not self:IsEmpty() then
						for k, v in pairs(self.table) do
							if k == index then
								table.insert(tmptable, item)
							end
							table.insert(tmptable, v)
						end
					end
					self.table = tmptable* /
		*/
		public object? Add( object? item, double? index = null )
		{
			var ok = CheckType( item );
			if ( Truthy( ok ) )
			{
				if ( index != null && index <= Size() ) //Check if there is an index and if the index falls in the current range of keys
				{
					Wire.Gmod.table.insert( table, index.Value, item ); // Should be the valid way of doing it
				}
				else //Add the value at the end of the table
				{
					Wire.Gmod.table.insert( table, item );
				}
			}
			return ok;
		}

		/*
			Add ( items, index )
				items is required, the items (table of items) you want to add (will be checked using CheckType)
				index is optional, if no index (or the index is out of the current range = more then 1 then the current last index)  is given it will automaticaly be put at the end of the of the current table

				This functions will try to add the given items to the ArrayList, returns true if succesfull
		*/
		public (bool, string) AddAll( System.Collections.IEnumerable items, double? index = null )
		{
			var ok = true;
			var amount = 0;
			foreach ( var v in table_values( items ) )
			{
				if ( !Truthy( Add( v, index ) ) )
				{
					ok = false;
					amount = amount + 1;
				}
				if ( index == null ) throw new InvalidOperationException( "attempt to perform arithmetic on local 'index' (a nil value)" );
				index = index + 1;
			}
			return (ok, Lua.Num( amount ) + "was the wrong type");
		}

		static IEnumerable<object?> table_values( System.Collections.IEnumerable items ) => Wire.Gmod.table.Values( items );

		/*
			Clear()

				This will clear the inner table
		*/
		public void Clear()
		{
			table = new();
		}

		/*
			SetCheckType( type, isfunc)
				type is optional, if no type is given, the checking will be disabled
				isfunc is option,  needs to be true if thetype is custom function

				Sets the type to check the item for (won't check the old values in the table !!!)
		*/
		public void SetCheckType( object? thetype, bool isfunc = false )
		{
			if ( thetype != null && isfunc )
			{
				hasType = true;
				type = null;
				customCheck = true;
				func = (Func<object?, object?>?)thetype;
			}
			else if ( thetype != null && Wire.Gmod.Gmod.type( thetype ) == "string" )
			{
				hasType = true;
				type = (string)thetype;
			}
			else
			{
				hasType = false;
				type = null;
			}
		}

		/*
			GetCheckType()

				Returns the current type this Table checks for
		*/
		public (bool, object?) GetCheckType()
		{
			if ( customCheck )
			{
				return (true, func);
			}
			return (false, type);
		}

		/*
			ToTable()

				Returns a copy of the the inner table
		*/
		public List<object?> ToTable()
		{
			var tab = new List<object?>();
			if ( !IsEmpty() )
			{
				tab = (List<object?>)Wire.Gmod.table.Copy( table )!;
			}
			return tab;
		}

		/*
			SetTable( table)
				Table is a table and is required

				Sets the inner table (no items will be checked !!!)
		*/
		public void SetTable( List<object?>? items )
		{
			if ( items != null )
			{
				table = items;
			}
		}

		/*
			Clone()

				Returns a copy of the current ArrayList()
		*/
		public list Clone()
		{
			var tmp = new list(); // tmp = {} (a global in the Lua); setmetatable( tmp, list )
			ArrayList.tmp = tmp;
			tmp.Create( type );
			tmp.SetTable( ToTable() );
			return tmp;
		}

		/*
			Contains(item)
				Item is required

				Returns true/false
		*/
		public bool Contains( object? item )
		{
			return Wire.Gmod.table.HasValue( table, item );
		}

		/*
			Get( index)
				Index is a number and is required

				returns the Item at this index or nil
		*/
		public object? Get( double index )
		{
			return index >= 1 && index <= table.Count && index == Math.Floor( index ) ? table[(int)index - 1] : null;
		}

		/*
			IndexOf( item)
				Item is required

				Returns the index of the first occurence of this item
		*/
		public double IndexOf( object? item )
		{
			if ( !IsEmpty() )
			{
				for ( int k = 1; k <= table.Count; k++ ) // for k, v in pairs(self.table)
				{
					var v = table[k - 1];
					if ( v != null && Lua.RawEq( v, item ) )
					{
						return k;
					}
				}
			}
			return -1;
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
			LastIndexOf(  item)
				item is required

				Returns the index of the last occurence of this item
		*/
		public double LastIndexOf( object? item )
		{
			double last = -1;
			if ( !IsEmpty() )
			{
				for ( int k = 1; k <= table.Count; k++ ) // for k, v in pairs(self.table)
				{
					var v = table[k - 1];
					if ( v != null && Lua.RawEq( v, item ) )
					{
						last = k;
					}
				}
			}
			return last;
		}

		/*
			Remove(item)
				Item is required (can be either a index(number), if isindex = true, or an item)
				Isindex is optional, set this to true if you want to remove from a certain index

				Removes this item or the item at the specific index
		*/
		public void Remove( object? item, bool isindex = false )
		{
			if ( isindex )
			{
				Wire.Gmod.table.remove( table, (double)item! );
			}
			else
			{
				// for k, v in pairs(self.table): removing at k shifts the rest down, pairs goes on with k + 1 (the element that moved into k is skipped)
				for ( int k = 1; k <= table.Count; k++ )
				{
					var v = table[k - 1];
					if ( v != null && Lua.RawEq( v, item ) )
					{
						Wire.Gmod.table.remove( table, k );
					}
				}
			}
		}

		/*
			RemoveRange( start, end)
				Start is required and needs to be number
				End is optional and needs to be number, if not given remove from start index to the end of the ArrayList

				Removes all Items in the specific range
		*/
		public void RemoveRange( double start, double? tend = null )
		{
			if ( tend == null )
			{
				tend = Size();
			}
			if ( start == tend )
			{
				Remove( Get( start ) );
			}
			else
			{
				for ( double i = start; i <= tend; i++ )
				{
					Remove( Get( start ) ); //the size and index change, so the index stays the same!
				}
			}
		}

		/*
			Set( index, item)
				Index is required and needs to be a number
				Item is required

				Will replace the item at the given index with the new item, if index is out of bounds ( smaller then 1 and larger then the Size) then the item will be added to the end of the ArrayList
		*/
		public bool Set( double index, object? item )
		{
			if ( Size() < index || index <= 0 )
			{
				Wire.Gmod.table.insert( table, item );
			}
			else
			{
				table[(int)index - 1] = item;
			}
			return true;
		}

		/*
			Size()

				Returns the size of the ArrayList
		*/
		public double Size()
		{
			return Wire.Gmod.table.Count( table );
		}
	}

	/// <summary>The global `tmp` the module's Create and Clone assign (no `local` in the Lua).</summary>
	public static list? tmp;

	//---------------------------------------------------------

	/*
		ArrayList.Create(  type, isfunc)
			Call this to create a new ArrayList, type is optional
			isfunc is option,  needs to be true if type is custom function

			Returns the new ArrayList object
	*/
	public static list Create( object? thetype = null, bool isfunc = false )
	{
		tmp = new list();
		tmp.Create( thetype, isfunc );
		return tmp;
	}
}
