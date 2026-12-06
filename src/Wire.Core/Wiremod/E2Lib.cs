using System;
using System.Collections.Generic;
using System.Linq;
using Wire.E2;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire;

// sources/wiremod_wire lua/entities/gmod_wire_expression2/core/e2lib.lua, the parts that run on the shim Entity.
//
// What is where (the file is 1472 lines, the rest of it lives in the typed E2 layer by decision, see docs/wiremod-parity.md):
//  - E2Lib.Keyword/Grammar/Operator tables, optable_inv, printops: E2/Lexicon.cs (tokenizer and parser tables, proven equal by tools/e2diff).
//  - E2Lib.errorHandler, limitString, Debug.Error: E2/Debug.cs. Lambda (Function): E2/E2Runtime.cs E2Lambda. raiseException / unpackException:
//    E2/E2Runtime.cs E2RuntimeException. RuntimeContext and its builder: E2/E2Runtime.cs E2Context. compileScript: E2/E2Frontend.cs.
//  - E2Lib.getOwner / isFriend / isOwner / canModifyPlayer / validPhysics / replace_function / the CPPI replacement and getHash / typeName /
//    splitType / generate_signature / filterList / fixDefault / the extension list: this file, on the shim.
// GAPs (Lua calls the shim has no engine for): net.Start / net.Receive / concommand.Add of the extension commands, wire_expression2_reload.
public static class E2Lib
{
	/// <summary>The fields of a RuntimeContext (the `self` of E2 functions) that e2lib.lua reads: self.entity, self.player, self.prf.</summary>
	public sealed class Self
	{
		public Entity? entity;
		public Entity? player;
		public double prf;
	}

	/// <summary>The file locals of e2lib.lua of one world.</summary>
	public sealed class State
	{
		public bool getOwnerEnabled;
		public Func<Self, Entity?, Entity?> getOwner = null!;
		public Func<Entity?, Entity?, bool> isFriend = null!;
		public Func<Self, Entity?, bool> isOwner = null!;
		public Func<Entity?, bool> validPhysics = null!;
		/// <summary>The _G.validPhysics / getOwner / isOwner globals ("makeglobal").</summary>
		public readonly Dictionary<string, Delegate> Globals = new();
		public Func<Entity?, bool> IsValidFn = Wire.Gmod.Gmod.IsValid;
		// extensions = { status = {}, list = {}, prettyList = {}, documentation = {}, save }
		public Dictionary<string, bool> status = new();
		public List<string> list = new();
		public List<string> prettyList = new();
		public Dictionary<string, (string? Description, string? Warning)> documentation = new();
		public bool save;
		public string? currentextension;
		public readonly Dictionary<string, Action<Delegate, Delegate>> ReplaceCallbacks = new();
		public readonly List<Action<string, Delegate, Delegate>> ReplaceHooks = new();
	}

	static State S => GmodWorld.Current.E2LibState ??= Create();

	static State Create()
	{
		var st = new State();
		// local getOwnerEnabled = CreateConVar("wire_expression2_getowner", "1", FCVAR_ARCHIVE, "Whether or not to use :GetOwner() get the owner of an entity."):GetBool()
		st.getOwnerEnabled = CreateConVar( "wire_expression2_getowner", "1" ).GetBool();
		cvars.AddChangeCallback( "wire_expression2_getowner", ( _, _, @new ) => st.getOwnerEnabled = tobool( @new ) );
		st.getOwner = GetOwnerOriginal;
		st.isFriend = ( owner, player ) => owner == player;
		st.isOwner = game.SinglePlayer() ? ( self, entity ) => true : IsOwnerOriginal;
		st.validPhysics = ValidPhysicsOriginal;
		// Some functions need to be global for backwards-compatibility.
		st.Globals["validPhysics"] = st.validPhysics;
		st.Globals["getOwner"] = st.getOwner;
		st.Globals["isOwner"] = st.isOwner;
		// the shim's WireLib.GetOwner stands on E2Lib.getOwner({}, ent)
		GmodWorld.Current.E2LibGetOwner = ent => st.getOwner( new Self(), ent );
		// hook.Add("Expression2Reloaded", "wire_expression2_e2lib", e2libDelayedSetup); hook.Add("InitPostEntity", ...)
		hook.Add( "Expression2Reloaded", "wire_expression2_e2lib", _ => { E2LibDelayedSetup(); return null; } );
		hook.Add( "InitPostEntity", "wire_expression2_e2lib", _ => { E2LibDelayedSetup(); return null; } );
		return st;
	}

	/// <summary>Runs the file level of e2lib.lua for the current world (creates the convar, the globals and the hooks).</summary>
	public static void Load() { _ = S; }

	// -------------------------- Helper functions -----------------------------

	/// <summary>local function e2TypeNameToLuaTypeID(TypeName): the TYPE_* id a E2 type name casts to; TYPE_TABLE for the others.</summary>
	public static int e2TypeNameToLuaTypeID( string TypeName ) => TypeName.ToLowerInvariant() switch
	{
		"none" or "void" or "" => TYPE_NONE,
		"number" or "n" => TYPE_NUMBER,
		"string" or "s" => TYPE_STRING,
		"entity" or "e" => TYPE_ENTITY,
		"vector" or "v" => TYPE_VECTOR,
		"angle" or "a" => TYPE_ANGLE,
		"effect" or "xef" => TYPE_EFFECTDATA,
		_ => TYPE_TABLE,
	};

	/// <summary>E2Lib.fixDefault(var): a copy of a table, Vector or Angle, anything else as it is.</summary>
	public static object? fixDefault( object? var ) => var switch
	{
		Vec3 v => new Vec3( v.X, v.Y, v.Z ),
		Ang a => new Ang( a.P, a.Y, a.R ),
		System.Collections.IDictionary or System.Collections.IList => table.Copy( var ),
		_ => var,
	};

	/// <summary>E2Lib.getHash(self, data): `if self then self.prf = self.prf + #data / 10 end; return tonumber(util_CRC(data)) or -1`.</summary>
	public static double getHash( Self? self, string data )
	{
		if ( self != null ) self.prf = self.prf + data.Length / 10.0;
		return tonumber( util.CRC( data ) ) ?? -1;
	}

	// -------------------------- signature generation -----------------------------

	/// <summary>E2Lib.typeName(typeid): "" is void, "n" is number, else the lowercase name in wire_expression_types2 (error "Type ID '..' not found").</summary>
	public static string typeName( string typeid )
	{
		if ( typeid == "" ) return "void";
		if ( typeid == "n" ) return "number";
		var tp = E2Registry.Standard.TypeById( typeid );
		if ( tp == null ) throw new InvalidOperationException( "Type ID '" + typeid + "' not found" );
		return tp.Name.ToLowerInvariant();
	}

	/// <summary>E2Lib.splitType(args): (thistype, the type names of the arguments).</summary>
	public static (string? thistype, List<string> ret) splitType( string args )
	{
		var ret = new List<string>();
		string? thistype = null;
		int i = 1;
		while ( i <= args.Length )
		{
			var letter = args.Substring( i - 1, 1 );
			if ( letter == ":" )
			{
				if ( ret.Count != 1 ) throw new InvalidOperationException( "Misplaced ':' in args" );
				thistype = ret[0];
				ret = new List<string>();
			}
			else if ( letter == "." )
			{
				var slice = args.Substring( i - 1 );
				if ( slice != "..." && slice != "..r" && slice != "..t" ) throw new InvalidOperationException( "Misplaced '.' in args" );
				ret.Add( slice );
				i = i + 2;
			}
			else if ( letter == "=" )
			{
				if ( ret.Count != 1 ) throw new InvalidOperationException( "Misplaced '=' in args" );
				ret = new List<string>();
			}
			else
			{
				var typeid = letter;
				if ( letter == "x" )
				{
					typeid = args.Substring( i - 1, Math.Min( 3, args.Length - (i - 1) ) );
					i = i + 2;
				}
				ret.Add( typeName( typeid ) );
			}
			i = i + 1;
		}
		return (thistype, ret);
	}

	/// <summary>E2Lib.generate_signature(signature, rets, argnames): "setNumber(xwl:sn)" becomes "wirelink:setNumber(string,number)"; rets prefixes "type=".</summary>
	public static string generate_signature( string signature, string? rets = null, string?[]? argnames = null )
	{
		var m = System.Text.RegularExpressions.Regex.Match( signature, @"([^(]+)\(([^)]*)\)" );
		if ( !m.Success ) throw new InvalidOperationException( "malformed signature" );
		var funcname = m.Groups[1].Value;
		var (thistype, args) = splitType( m.Groups[2].Value );
		if ( argnames != null )
			for ( int i = 1; i <= args.Count; i++ )
				if ( i <= argnames.Length && argnames[i - 1] != null ) args[i - 1] = args[i - 1] + " " + argnames[i - 1];
		var new_signature = string.Format( "{0}({1})", funcname, string.Join( ",", args ) );
		if ( thistype != null ) new_signature = thistype + ":" + new_signature;
		return string.IsNullOrEmpty( rets ) ? new_signature : typeName( rets ) + "=" + new_signature;
	}

	// ------------------------ various entity checkers ----------------------------

	/// <summary>E2Lib.replace_function(funcname, func): replaces isFriend / getOwner / isOwner / validPhysics and notifies plugins (wire_expression2_CallHook("e2lib_replace_function")).</summary>
	public static void replace_function( string funcname, Delegate func )
	{
		var st = S;
		Delegate? oldfunc = funcname switch
		{
			"isFriend" => st.isFriend,
			"getOwner" => st.getOwner,
			"isOwner" => st.isOwner,
			"validPhysics" => st.validPhysics,
			_ => null,
		};
		if ( oldfunc == null ) throw new InvalidOperationException( "No E2Lib function by the name " + funcname + " found." );
		switch ( funcname )
		{
			case "isFriend": st.isFriend = (Func<Entity?, Entity?, bool>)func; break;
			case "getOwner": st.getOwner = (Func<Self, Entity?, Entity?>)func; break;
			case "isOwner": st.isOwner = (Func<Self, Entity?, bool>)func; break;
			case "validPhysics": st.validPhysics = (Func<Entity?, bool>)func; break;
		}
		foreach ( var cb in st.ReplaceHooks.ToArray() ) cb( funcname, func, oldfunc ); // wire_expression2_CallHook("e2lib_replace_function", funcname, func, oldfunc)
	}

	public static bool validPhysics( Entity? entity ) => S.validPhysics( entity );
	public static Entity? getOwner( Self self, Entity? entity ) => S.getOwner( self, entity );
	public static bool isFriend( Entity? owner, Entity? player ) => S.isFriend( owner, player );
	public static bool isOwner( Self self, Entity? entity ) => S.isOwner( self, entity );

	static bool ValidPhysicsOriginal( Entity? entity )
	{
		if ( IsValid( entity ) )
		{
			if ( entity!.IsWorld() ) return false;
			if ( entity.GetMoveType() != GmodConst.MOVETYPE_VPHYSICS ) return false;
			return entity.GetPhysicsObject() is { } phys && phys.IsValid();
		}
		return false;
	}

	// This function gets wrapped when CPPI is detected, see very end of this file
	static Entity? GetOwnerOriginal( Self self, Entity? entity )
	{
		if ( entity == null ) return null;
		if ( entity == self.entity || entity == self.player ) return self.player;
		// if entity.GetPlayer then local ply = entity:GetPlayer() ...; Entity.GetPlayer is base_gmodentity's, nil for a plain entity
		{
			var ply = entity.GetPlayer();
			if ( IsValid( ply ) ) return ply;
		}

		// local OnDieFunctions = entity.OnDieFunctions
		var getCountUpdate = entity.OnDieFunctionArgs( "GetCountUpdate" );
		if ( getCountUpdate != null && getCountUpdate.Length > 0 && getCountUpdate[0] != null ) return getCountUpdate[0] as Entity;
		var undo1 = entity.OnDieFunctionArgs( "undo1" );
		if ( undo1 != null && undo1.Length > 1 && undo1[1] != null ) return undo1[1] as Entity;

		if ( S.getOwnerEnabled )
		{
			var ply = entity.GetOwner();
			if ( IsValid( ply ) ) return ply;
		}

		return null;
	}

	static bool IsOwnerOriginal( Self self, Entity? entity )
	{
		var owner = S.getOwner( self, entity );
		if ( !IsValid( owner ) ) return false;

		return S.isFriend( owner, self.player );
	}

	/// <summary>E2Lib.canModifyPlayer(self, ply): the chip's owner, or a player in a vehicle the chip's owner owns. Assumes that ply is really a player.</summary>
	public static bool canModifyPlayer( Self self, Entity? ply )
	{
		if ( ply == self.player ) return true;

		if ( !IsValid( ply ) ) return false;
		if ( !ply!.IsPlayer() ) return false;

		var vehicle = ply.GetVehicle();
		if ( !IsValid( vehicle ) ) return false;
		return S.isOwner( self, vehicle ); // local isOwner = E2Lib.isOwner, kept in step by the e2lib_replace_function callback
	}

	// ------------------------ list filtering -------------------------------------------------

	/// <summary>E2Lib.filterList(list, criterion): removes what fails the criterion by moving the last element into its place (the order changes).</summary>
	public static List<T> filterList<T>( List<T> list, Func<T, bool> criterion )
	{
		int index = 1;
		while ( index <= list.Count )
		{
			if ( !criterion( list[index - 1] ) )
			{
				list[index - 1] = list[list.Count - 1];
				list.RemoveAt( list.Count - 1 );
			}
			else index = index + 1;
		}
		return list;
	}

	// ------------------------------- extensions ----------------------------------

	public static List<string> GetExtensions() => S.list;

	public static bool? GetExtensionStatus( string name )
	{
		name = E2Debug.Trim( name ).ToLowerInvariant();
		return S.status.TryGetValue( name, out var b ) ? b : null;
	}

	public static (string? Description, string? Warning)? GetExtensionDocumentation( string name ) => S.documentation.TryGetValue( name, out var d ) ? d : null;

	/// <summary>function wire_expression2_PreLoadExtensions(): the status rows come back from the wire_expression2_extensions table.</summary>
	public static void wire_expression2_PreLoadExtensions()
	{
		var st = S;
		hook.Call( "Expression2_PreLoadExtensions" );
		st.status = new(); st.list = new(); st.prettyList = new(); st.documentation = new();
		var list = sql.Query( "SELECT * FROM wire_expression2_extensions" );
		if ( list != null )
		{
			foreach ( var row in list ) SetExtensionStatus( row["name"], row["enabled"] );
		}
		else
		{
			sql.Query( "CREATE TABLE wire_expression2_extensions ( name VARCHAR(32) PRIMARY KEY, enabled BOOLEAN )" );
		}
		st.save = true;
	}

	/// <summary>E2Lib.RegisterExtension(name, default, description, warning): asserts that the extension is enabled (the "EXTENSION_DISABLED" the extension loader catches).</summary>
	public static void RegisterExtension( string name, bool @default, string? description = null, string? warning = null )
	{
		var st = S;
		name = E2Debug.Trim( name ).ToLowerInvariant();
		st.currentextension = name;

		if ( !st.status.ContainsKey( name ) ) SetExtensionStatus( name, @default );
		st.list.Add( name );

		if ( description != null || warning != null ) st.documentation[name] = (description, warning);

		// This line shouldn't be modified because it tells the parser that this extension is disabled,
		// thus making its functions not available in the E2 Editor (see function e2_include_pass2 in extloader.lua).
		if ( !st.status[name] ) throw new InvalidOperationException( "EXTENSION_DISABLED" );
	}

	/// <summary>E2Lib.SetExtensionStatus(name, status): status goes through tobool (the sql rows hold "0" / "1").</summary>
	public static void SetExtensionStatus( string name, object? status )
	{
		var st = S;
		name = E2Debug.Trim( name ).ToLowerInvariant();
		var b = tobool( status );
		st.status[name] = b;
		if ( st.save )
			sql.Query( "REPLACE INTO wire_expression2_extensions ( name, enabled ) VALUES ( " + sql.SQLStr( name ) + ", " + ( b ? 1 : 0 ) + " )" );
	}

	/// <summary>local function buildPrettyList(): the table of enabled and disabled extensions printed by printExtensions.</summary>
	static void buildPrettyList()
	{
		var st = S;
		static string padLeft( string str, int len ) => new string( ' ', Math.Max( 0, len - str.Length ) ) + str;
		static string padRight( string str, int len ) => str + new string( ' ', Math.Max( 0, len - str.Length ) );
		static string padCenter( string str, int len ) => padRight( padLeft( str, (int)Math.Floor( (len + str.Length) / 2.0 ) ), len );
		static string rep( string s, int n ) => string.Concat( Enumerable.Repeat( s, Math.Max( 0, n ) ) );

		var list = st.list; var column1 = new List<string>(); var column2 = new List<string>(); int columnsWidth = 0;
		foreach ( var name in list )
		{
			if ( name.Length > columnsWidth ) columnsWidth = name.Length;
			if ( st.status[name] ) column1.Add( name ); else column2.Add( name );
		}
		string mainTitle = "E2 EXTENSIONS", column1Title = "ENABLED", column2Title = "DISABLED";
		int maxWidth = Math.Max( Math.Max( columnsWidth * 2, column1Title.Length + column2Title.Length ), mainTitle.Length - 3 ), maxRows = Math.Max( column1.Count, column2.Count );
		if ( maxWidth % 2 != 0 ) maxWidth = maxWidth + 1;
		columnsWidth = maxWidth / 2;
		maxWidth = maxWidth + 3;
		var delimiter = " +-" + rep( "-", columnsWidth ) + "-+-" + rep( "-", columnsWidth ) + "-+";

		var lines = new List<string>
		{
			" +-" + rep( "-", maxWidth ) + "-+",
			" | " + padCenter( mainTitle, maxWidth ) + " |",
			delimiter,
			" | " + padCenter( column1Title, columnsWidth ) + " | " + padCenter( column2Title, columnsWidth ) + " |",
			delimiter,
		};
		for ( int i = 1; i <= maxRows; i++ )
			lines.Add( " | " + padRight( i <= column1.Count ? column1[i - 1] : "", columnsWidth ) + " | " + padRight( i <= column2.Count ? column2[i - 1] : "", columnsWidth ) + " |" );
		lines.Add( delimiter );

		st.prettyList = lines;
	}

	/// <summary>function wire_expression2_PostLoadExtensions().</summary>
	public static void wire_expression2_PostLoadExtensions()
	{
		var st = S;
		st.list.Sort( string.CompareOrdinal );
		// E2Lib.UpdateClientsideExtensionsList(): net.Start("wire_expression2_server_send_extensions_list") net.WriteTable(extensions) net.Broadcast()  -- GAP: no net table transport for it
		buildPrettyList();
		// if not wire_expression2_is_reload then printExtensions() end -- print() of prettyList
		hook.Call( "Expression2_PostLoadExtensions" );
	}

	public static IReadOnlyList<string> PrettyList => S.prettyList;

	// ------------------------------ compatibility --------------------------------

	/// <summary>local function e2libDelayedSetup(): the callback that keeps the globals in step, then the CPPI replacements.</summary>
	static void E2LibDelayedSetup()
	{
		var st = S;
		// If changed, put them into the global scope again.
		if ( st.ReplaceHooks.Count == 0 )
			st.ReplaceHooks.Add( ( funcname, func, oldfunc ) =>
			{
				if ( funcname is "validPhysics" or "getOwner" or "isOwner" ) st.Globals[funcname] = func;
			} );

		// check for a CPPI compliant plugin
		if ( Wire.Gmod.Gmod.CPPI )
		{
			// if FindMetaTable("Player").CPPIGetFriends then (the shim's Entity.CPPIGetFriends answers null without a provider)
			replace_function( "isFriend", (Func<Entity?, Entity?, bool>)( ( owner, player ) =>
			{
				if ( owner == null ) return false;
				if ( owner == player ) return true;
				if ( !owner.IsPlayer() )
				{
					return player?.GetOwner() == owner;
				}

				var friends = owner.CPPIGetFriends();
				if ( friends == null ) return false; // the Lua returns nil (falsy) when it is not a table

				foreach ( var friend in friends )
				{
					if ( player == friend ) return true;
				}

				return false;
			} ) );

			// if FindMetaTable("Entity").CPPIGetOwner then
			var _getOwner = st.getOwner;
			replace_function( "getOwner", (Func<Self, Entity?, Entity?>)( ( self, entity ) =>
			{
				if ( !IsValid( entity ) ) return null;
				if ( entity == self.entity || entity == self.player ) return self.player;

				var owner = entity!.CPPIGetOwner();
				if ( IsValid( owner ) ) return owner;

				return _getOwner( self, entity );
			} ) );
		}
	}

	/// <summary>The file extensions garrysmod can write to (the table above E2Lib.isValidFileWritePath).</summary>
	static readonly HashSet<string> file_extensions = new()
	{
		"txt", "dat", "json", "xml", "csv", "dem", "vcd", "gma", "mdl", "phy", "vvd", "vtx", "ani", "vtf", "vmt", "png", "jpg", "jpeg", "mp3", "wav", "ogg",
	};

	/// <summary>E2Lib.isValidFileWritePath(path): `local ext = string.GetExtensionFromFilename(path); if ext then return file_extensions[string.lower(ext)] end`.</summary>
	public static bool isValidFileWritePath( string path )
	{
		var ext = System.Text.RegularExpressions.Regex.Match( path, @"\.([^.]+)\z" ) is { Success: true } m ? m.Groups[1].Value : null;
		return ext != null && file_extensions.Contains( ext.ToLowerInvariant() );
	}
}
