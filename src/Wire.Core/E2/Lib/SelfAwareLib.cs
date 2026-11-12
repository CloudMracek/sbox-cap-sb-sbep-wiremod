using System;
using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/selfaware.lua: the chip's own entity and owner, self destruction, its wire ports, names, the extension list,
/// changed() and the code hashes.
/// <para>
/// A chipless context (E2Lib.compileScript, the test corpus) has game.GetWorld() as both self.entity and
/// self.player upstream: entity() and owner() return the world entity, and the functions that index chip fields
/// fail with the Lua error the world entity gives.
/// </para>
/// </summary>
public static class SelfAwareLib
{
	const string File = "entities/gmod_wire_expression2/core/selfaware.lua:";

	/// <summary>WireLib.GetVersion(): -1, "Unknown" without the addon's git folder (no file access here).</summary>
	public static double WireVersion = -1;
	public static string WireVersionString = "Unknown";

	static Exception LuaErr( int line, string msg ) => new E2InternalException( File + line + ": " + msg );
	static string S( object? v ) => (string)v!;
	static double B( bool b ) => b ? 1.0 : 0.0;

	/// <summary>self.entity as an ENTITY value: the chip, or the world entity for a chipless context.</summary>
	static WireEntityRef Self( E2Context s ) => s.Entity != null ? WireEntityRef.Of( s.Entity ) : Ref( s, WorldEntity( Game( s ) ) );

	/// <summary>
	/// ent:Remove(): GMod deletes the entity at the end of the frame, so the rest of the script still runs; here a
	/// timer.Simple(0) removes the engine entity and its wire node.
	/// </summary>
	static void RemoveLater( E2Context s, IGameEntity? ent, WireNode? node )
	{
		World( s ).Timers.Simple( 0, () =>
		{
			if ( ent != null && ent.IsValid ) ent.Remove();
			node?.Remove();
		} );
	}

	// ---- setName ----

	/// <summary>self.data.SetName: { [this] = true, _n, _chars }.</summary>
	sealed class SetNameData
	{
		public readonly HashSet<object> Done = new();
		public double N, Chars;
	}

	static SetNameData? NameData( E2Context s ) => s.Data.TryGetValue( "SetName", out var d ) ? d as SetNameData : null;

	/// <summary>
	/// doSetName(self, this, name). <paramref name="key"/> stands for `this` (the chip's node, or the engine entity),
	/// <paramref name="chip"/> is set when it is an E2 (GetClass() == "gmod_wire_expression2").
	/// </summary>
	static void DoSetName( E2Context s, object key, E2Chip? chip, IGameEntity? ent, WireNode? node, string name )
	{
		var data = NameData( s );
		if ( data == null ) s.Data["SetName"] = data = new SetNameData();
		double totalRuns = data.N, totalChars = data.Chars;
		if ( totalRuns >= 5 ) { s.Throw<object?>( "You are calling setName too many times!", null ); return; }
		if ( data.Done.Contains( key ) ) { s.Throw<object?>( "You are using setName too fast!", null ); return; }
		data.Done.Add( key );

		totalChars += Math.Min( name.Length, 200 );
		if ( totalChars >= 512 ) { s.Throw<object?>( "You are sending too much data with setName!", null ); return; }
		data.Chars = totalChars;

		var w = World( s );
		w.Timers.Create( "wire_doSetName_Cleanup" + (s.Entity?.EntIndex ?? 0), 1 - w.TickInterval, 1, () => s.Data.Remove( "SetName" ) );

		if ( chip != null )
		{
			if ( chip.Name == name ) return;
			if ( name == "generic" || name == "" )
			{
				name = "generic";
				chip.SetName( name, "Expression 2" );
			}
			else chip.SetName( name, "E2 - " + name );
			// this:SetInstanceName(name) only feeds the client's chip list; there is no such list here.
			chip.SetOverlayText( name );
		}
		else
		{
			if ( name.Length > 200 ) name = name.Substring( 0, 200 );
			if ( name.IndexOfAny( new[] { '\n', '\r', '"' } ) >= 0 ) { s.Throw<object?>( "setName name contains illegal characters!", null ); return; }
			if ( GetWireName( ent, node ) == name ) return;
			SetWireName( ent, node, name );
			// duplicator.StoreEntityModifier(this, "WireName", ...): there is no duplicator to store it for.
		}

		data.N = totalRuns + 1;
		s.Prf += Math.Pow( totalRuns - 1, 2 ) * totalChars;
	}

	/// <summary>this:GetNW2String("WireName") (GMod's fallback ""): a wire node keeps it as its WireName.</summary>
	static string GetWireName( IGameEntity? ent, WireNode? node ) => (node != null ? node.WireName : ent?.GetNW2String( "WireName" )) ?? "";

	static void SetWireName( IGameEntity? ent, WireNode? node, string name )
	{
		if ( node != null ) node.WireName = name;
		else ent?.SetNW2String( "WireName", name );
	}

	/// <summary>canSetName(self, this, str); a null <paramref name="str"/> is the nil the one-argument form passes.</summary>
	static bool CanSetName( E2Context s, object key, string? str )
	{
		var data = NameData( s );
		if ( data == null ) return true;
		if ( data.Done.Contains( key ) || data.N >= 5 ) return false;
		if ( str == null ) throw LuaErr( 189, "attempt to get length of local 'str' (a nil value)" );
		return !(data.Chars + str.Length >= 512);
	}

	/// <summary>The setName key of self.entity: the chip, or the world entity.</summary>
	static object SelfKey( E2Context s ) => (object?)s.Entity ?? WorldEntity( Game( s ) );

	/// <summary>The setName key of an entity: its wire node when it carries one, so it matches <see cref="SelfKey"/>.</summary>
	static object EntityKey( E2Context s, IGameEntity e ) => (object?)Game( s ).NodeOf( e ) ?? e;

	// ---- changed ----

	/// <summary>self.data.changed: values by the call's arg_types table (one per call site, compared by reference).</summary>
	static Dictionary<string[], object?> Changed( E2Context s ) => (Dictionary<string[], object?>)s.Data["changed"]!;

	/// <summary>Lua ==: numbers by value (NaN never equal), strings by value, everything else by identity.</summary>
	static bool LuaEq( object? a, object? b ) => a switch
	{
		null => b == null,
		double x => b is double y && x == y,
		string x => b is string y && x == y,
		_ => ReferenceEquals( a, b ) || a.Equals( b ),
	};

	/// <summary>e2_changed_n: `value == chg[typeids]`.</summary>
	static object? ChangedN( E2Context s, object?[] a, string[] t )
	{
		var chg = Changed( s );
		chg.TryGetValue( t, out var old );
		if ( LuaEq( a[0], old ) ) return 0.0;
		chg[t] = a[0];
		return 1.0;
	}

	/// <summary>e2_changed_v (vectors and angles): Vector/Angle __eq compares the components exactly.</summary>
	static object? ChangedV( E2Context s, object?[] a, string[] t )
	{
		var chg = Changed( s );
		chg.TryGetValue( t, out var old );
		bool same = (old, a[0]) switch
		{
			(Vec3 x, Vec3 y) => x.X == y.X && x.Y == y.Y && x.Z == y.Z,
			(Ang x, Ang y) => x.P == y.P && x.Y == y.Y && x.R == y.R,
			_ => false,
		};
		if ( same ) return 0.0;
		chg[t] = a[0];
		return 1.0;
	}

	/// <summary>
	/// e2_changed_xv4, the prototype for table-like values: changed when nothing was stored, or when some element of
	/// the new value differs from the stored one at the same index. Number arrays compare element-wise. Other values
	/// (rangers, lambdas, gtables, ...) count as unchanged only when they are the same object: pairs() over two
	/// distinct Lua tables with equal fields is not reproduced.
	/// </summary>
	static object? ChangedXv4( E2Context s, object?[] a, string[] t )
	{
		var chg = Changed( s );
		chg.TryGetValue( t, out var old );
		var value = a[0];
		if ( old == null )
		{
			chg[t] = value;
			return 1.0;
		}
		if ( value == null ) throw LuaErr( 295, "bad argument #1 to 'pairs' (table expected, got nil)" );
		bool changed;
		if ( value is double[] v )
		{
			changed = false;
			var o = old as double[];
			for ( int i = 0; i < v.Length; i++ )
				if ( o == null || i >= o.Length || v[i] != o[i] ) { changed = true; break; }
		}
		else changed = !ReferenceEquals( value, old );
		if ( !changed ) return 0.0;
		chg[t] = value;
		return 1.0;
	}

	// ---- hash ----

	/// <summary>E2Lib.getHash(self, data); nil data fails on #data.</summary>
	static double Hash( E2Context s, string? data )
	{
		if ( data == null ) throw new E2InternalException( "entities/gmod_wire_expression2/core/e2lib.lua:347: attempt to get length of local 'data' (a nil value)" );
		return DataSignalLib.GetHash( s, data );
	}

	// ---- registration ----

	public static void Register( E2Registry r )
	{
		r.RegisterConstant( "WIREVERSION", WireVersion );
		r.RegisterConstant( "WIREVERSION_STR", WireVersionString );

		r.SetCost( 1 );
		r.Def( "entity entity()", ( s, a, t ) => Self( s ), "[nodiscard]" );
		r.Def( "entity owner()", ( s, a, t ) => s.Player switch
		{
			IGameEntity p => Ref( s, p ),
			null when s.Entity == null => Ref( s, WorldEntity( Game( s ) ) ),
			_ => WireEntityRef.Null,
		}, "[nodiscard]" );

		r.SetCost( null );
		r.Def( "void selfDestruct()", ( s, a, t ) =>
		{
			// The world entity of a chipless context cannot be removed.
			if ( s.Entity != null ) RemoveLater( s, ChipEntity( s ), s.Entity );
			return null;
		} );

		r.Def( "void selfDestructAll()", ( s, a, t ) =>
		{
			if ( s.Entity == null ) throw LuaErr( 32, "bad argument #1 to 'pairs' (table expected, got no value)" );
			var game = Game( s );
			var self = ChipEntity( s );
			if ( self != null )
			{
				var all = game.GetAllConstrainedEntities( self ) ?? throw LuaErr( 32, "bad argument #1 to 'pairs' (table expected, got no value)" );
				foreach ( var v in all )
					if ( ReferenceEquals( GetOwner( s, v ), s.Player ) ) RemoveLater( s, v, game.NodeOf( v ) );
			}
			RemoveLater( s, self, s.Entity );
			return null;
		} );

		// ---- i/o ----

		r.SetCost( 10 );
		r.Def( "array ioOutputEntities( string output )", ( s, a, t ) =>
		{
			var outputs = s.Entity?.Outputs ?? throw LuaErr( 50, "attempt to index field 'Outputs' (a nil value)" );
			var ret = new List<object?>();
			if ( outputs.TryGetValue( S( a[0] ), out var o ) )
			{
				foreach ( var (ent, _) in o.Connected ) if ( ent.IsValid ) ret.Add( WireEntityRef.Of( ent ) );
				s.Prf += ret.Count;
			}
			return ret;
		}, "[nodiscard]" );

		r.Def( "entity ioInputEntity(string input)", ( s, a, t ) =>
		{
			var inputs = s.Entity?.Inputs ?? throw LuaErr( 61, "attempt to index field 'Inputs' (a nil value)" );
			return inputs.TryGetValue( S( a[0] ), out var i ) && i.Src != null && i.Src.IsValid ? WireEntityRef.Of( i.Src ) : WireEntityRef.Null;
		}, "[nodiscard]" );

		r.SetCost( 5 );

		// ---- names ----

		r.SetCost( 100 );
		r.Def( "void setName( string name )", ( s, a, t ) =>
		{
			if ( s.Entity != null ) DoSetName( s, s.Entity, s.Entity, ChipEntity( s ), null, S( a[0] ) );
			else DoSetName( s, SelfKey( s ), null, WorldEntity( Game( s ) ), null, S( a[0] ) );
			return null;
		} );

		r.Def( "void entity:setName( string name )", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this entity!", null );
			var node = Game( s ).NodeOf( e! );
			DoSetName( s, EntityKey( s, e! ), node as E2Chip, e, node, S( a[1] ) );
			return null;
		} );

		r.SetCost( 25 );
		r.Def( "void setOverlayText(string text)", ( s, a, t ) =>
		{
			var text = S( a[0] );
			var chip = s.Entity ?? throw LuaErr( 171, "attempt to call method 'SetOverlayText' (a nil value)" );
			if ( chip.Name == text ) return null;
			if ( text == "" ) text = "generic";
			chip.SetName( text );
			chip.SetOverlayText( text );
			return null;
		} );

		r.SetCost( 5 );
		r.Def( "string entity:getName()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", "" );
			var node = Game( s ).NodeOf( e! );
			// ENT:GetGateName() of an E2 is self.name.
			if ( node is E2Chip chip ) return chip.Name;
			return (node != null ? node.WireName : e!.GetNW2String( "WireName" )) ?? e!.GetPrintName() ?? "";
		}, "[nodiscard]" );

		r.Def( "number canSetName()", ( s, a, t ) => B( CanSetName( s, SelfKey( s ), null ) ), "[nodiscard]" );

		r.Def( "number entity:canSetName()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			return B( Valid( e ) && IsOwner( s, e ) && CanSetName( s, EntityKey( s, e! ), "" ) );
		}, "[nodiscard]" );

		// Upstream tests IsValid(this) where `this` is an undefined global (nil): always 0.
		r.Def( "number canSetName(string name)", ( s, a, t ) => 0.0, "[nodiscard]" );

		r.Def( "number entity:canSetName(string name)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			return B( Valid( e ) && IsOwner( s, e ) && CanSetName( s, EntityKey( s, e! ), S( a[1] ) ) );
		}, "[nodiscard]" );

		// ---- extensions ----

		r.SetCost( 30 );
		r.Def( "array getExtensions()", ( s, a, t ) =>
		{
			var ret = new List<object?>();
			foreach ( var e in r.Extensions ) ret.Add( e );
			return ret;
		}, "[nodiscard]" );

		r.SetCost( 60 );
		r.Def( "table getExtensionStatus()", ( s, a, t ) =>
		{
			var ret = new E2Table();
			var src = ExtensionsTable( r );
			ret.Size = src.Size;
			foreach ( var (k, v) in src.S )
			{
				ret.S[k] = v;
				ret.STypes[k] = "n";
			}
			return ret;
		}, "[nodiscard]" );

		r.SetCost( 5 );
		r.Def( "number getExtensionStatus(string extension)", ( s, a, t ) => B( r.GetExtensionStatus( S( a[0] ) ) == true ), "[nodiscard]" );

		// ---- changed ----

		r.RegisterCallback( "construct", s =>
		{
			s.Data["changed"] = new Dictionary<string[], object?>();
			return null;
		} );

		r.SetCost( 5 );
		r.Def( "number changed(value)", ChangedN, "[nodiscard]" );
		r.Def( "number changed(vector value)", ChangedV, "[nodiscard]" );
		r.Def( "number changed(vector4 value)", ChangedXv4, "[nodiscard]" );

		// ---- hash ----

		r.SetCost( 5 );
		r.Def( "number hash()", ( s, a, t ) => Hash( s, s.Entity?.Original ), "[nodiscard]" );
		r.Def( "number hashNoComments()", ( s, a, t ) => Hash( s, s.Entity?.Buffer ), "[nodiscard]" );
		r.Def( "number hash( string str )", ( s, a, t ) => Hash( s, S( a[0] ) ), "[nodiscard, deprecated]" );
	}

	/// <summary>e2ExtensionsTable, built in the postinit callback.</summary>
	static readonly System.Runtime.CompilerServices.ConditionalWeakTable<E2Registry, E2Table> extensionTables = new();

	static E2Table ExtensionsTable( E2Registry r ) => extensionTables.TryGetValue( r, out var t ) ? t : new E2Table();

	static readonly HashSet<string> ChangedExcluded = new() { "n", "v", "a", "xv4", "", "r", "t" };
	static readonly HashSet<string> Comparable = new() { "s", "e", "xwl", "b" };

	static string Upperfirst( string word ) => Lua.Upper( Lua.Sub( word, 1, 1 ) ) + Lua.Lower( Lua.Sub( word, 2 ) );

	/// <summary>The two "postinit" callbacks: ioSetOutput / ioGetInput* and changed() for every type, and e2ExtensionsTable.</summary>
	public static void PostInit( E2Registry r )
	{
		var noLegacy = new E2Attrs { Legacy = false };
		r.SetCost( 5 );
		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			var k = type.Name;
			if ( id == "xgt" ) continue;

			r.RegisterFunction( "ioSetOutput", "s" + id, "", ( s, a, t ) =>
			{
				var outputs = s.Entity?.Outputs ?? throw LuaErr( 83, "attempt to index field 'Outputs' (a nil value)" );
				var name = S( a[0] );
				if ( outputs.TryGetValue( name, out var o ) && o.Type == k )
				{
					s.GlobalScope.Set( name, a[1] );
					s.GlobalScope.Vclk.Add( name );
				}
				return null;
			}, 3, null, noLegacy );

			r.RegisterFunction( "ioGetInput" + Upperfirst( k == "NORMAL" ? "NUMBER" : k ), "s", id, ( s, a, t ) =>
			{
				var inputs = s.Entity?.Inputs ?? throw LuaErr( 91, "attempt to index field 'Inputs' (a nil value)" );
				var name = S( a[0] );
				var def = r.DefaultFor( id );
				if ( inputs.TryGetValue( name, out var i ) && i.Type == k ) return s.GlobalScope.Get( name ) ?? def;
				return def;
			}, 3, null, noLegacy );
		}

		r.SetCost( 1 );
		// Angle is the same as vector
		r.RegisterFunction( "changed", "a", "n", ChangedV, 5, null, noLegacy );
		foreach ( var type in new List<E2Type>( r.Types ) )
		{
			var id = type.Id;
			if ( ChangedExcluded.Contains( id ) ) continue;
			r.RegisterFunction( "changed", id, "n", Comparable.Contains( id ) ? ChangedN : ChangedXv4, 5, null, noLegacy );
		}

		var table = new E2Table();
		int size = 0;
		foreach ( var ext in r.Extensions )
		{
			table.S[ext] = r.GetExtensionStatus( ext ) == true ? 1.0 : 0.0;
			table.STypes[ext] = "n";
			size++;
		}
		table.Size = size;
		extensionTables.AddOrUpdate( r, table );
	}
}
