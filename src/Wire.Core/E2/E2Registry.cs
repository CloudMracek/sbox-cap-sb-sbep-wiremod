using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Wire.E2;

/// <summary>Function attributes (fn.attributes upstream).</summary>
public sealed class E2Attrs
{
	public bool Legacy;
	public bool Nodiscard;
	public bool Noreturn;
	/// <summary>null, true, or the (lowercased, as extpp does) deprecation message.</summary>
	public object? Deprecated;

	public static E2Attrs LegacyAttrs() => new() { Legacy = true };
}

/// <summary>An entry of wire_expression2_funcs: { signature, rets, func, cost, argnames, attributes }.</summary>
public sealed class E2Function
{
	public string Signature { get; init; } = "";
	public string Name { get; init; } = "";
	/// <summary>The parameter part of the signature, e.g. "s:n" or "nn...".</summary>
	public string Params { get; init; } = "";
	/// <summary>Return type id; "" for void.</summary>
	public string Ret { get; init; } = "";
	public E2Fn? Op { get; init; }
	public E2LazyFn? Lazy { get; init; }
	/// <summary>fn[4]; null for an operator registered without a cost.</summary>
	public double? Cost { get; set; }
	public E2Attrs Attrs { get; init; } = new();
	public string[]? ArgNames { get; init; }
	/// <summary>The e2function header this was declared with (extpp), whitespace collapsed; null for plain registrations.</summary>
	public string? Header { get; init; }
	/// <summary>The extension that was being registered when this was declared (E2Lib.currentextension), what the E2Helper's From column shows.</summary>
	public string? Extension { get; init; }
}

/// <summary>An entry of wire_expression_types: name (upper), id, default and the optional hooks.</summary>
public sealed class E2Type
{
	public string Name { get; init; } = "";
	public string Id { get; init; } = "";
	/// <summary>E2Lib.fixDefault(def): a fresh copy per call. Returns null for nil-default types.</summary>
	public Func<object?> Default { get; init; } = () => null;
	/// <summary>The input serializer ([3]), or null.</summary>
	public Func<E2Context?, object?, object?>? InputSerialize { get; init; }
	/// <summary>The output serializer ([4]), or null.</summary>
	public Func<E2Context?, object?, object?>? OutputSerialize { get; init; }
	/// <summary>type_check: true when the value is NOT of this type.</summary>
	public Func<object?, bool>? TypeCheck { get; init; }
}

public sealed record E2EventArg( string Placeholder, string Type );

public sealed class E2Event
{
	public string Name { get; init; } = "";
	public List<E2EventArg> Args { get; init; } = new();
	public Action<E2Context>? Constructor { get; init; }
	public Action<E2Context>? Destructor { get; init; }
	/// <summary>Chips currently listening (E2Lib.Env.Events[name].listening).</summary>
	public List<E2Chip> Listening { get; } = new();
}

public sealed record E2Constant( object Value, string Type )
{
	/// <summary>A constant the game decides (E2Lib.registerConstant at server start in GMod): resolved at compile time against the chip's game.</summary>
	public Func<IGameWorld, object>? Dynamic { get; init; }
	public object Resolve( IGameWorld game ) => Dynamic != null ? Dynamic( game ) : Value;
}

/// <summary>
/// The extension environment (core/init.lua + core/extpp.lua): types, functions, operators, constants, events
/// and hooks. Libraries register through <see cref="Def"/> with the e2function header verbatim, so the
/// signature, return type, cost (the current <see cref="SetCost"/>) and attributes come out as extpp makes them.
/// </summary>
public sealed class E2Registry : IE2Registry
{
	readonly Dictionary<string, E2Type> typesByName = new();
	readonly Dictionary<string, E2Type> typesById = new();
	public Dictionary<string, E2Function> Funcs { get; } = new();
	public Dictionary<string, E2Constant> Constants { get; } = new();
	public Dictionary<string, E2Event> Events { get; } = new();
	public Dictionary<string, List<Func<E2Context, object?>>> Hooks { get; } = new()
	{
		["construct"] = new(), ["destruct"] = new(), ["preexecute"] = new(), ["postexecute"] = new(),
	};

	double? tempcost;

	public IEnumerable<E2Type> Types => typesByName.Values;

	// ---- IE2Registry (preprocessor) ----
	public string? TypeId( string upperName ) => typesByName.TryGetValue( upperName, out var t ) ? t.Id : null;
	public bool HasFunction( string signature ) => Funcs.ContainsKey( signature );
	public bool IsValidModel( string model ) => true;

	public E2Type? TypeByName( string upperName ) => typesByName.TryGetValue( upperName, out var t ) ? t : null;
	public E2Type? TypeById( string id ) => typesById.TryGetValue( id, out var t ) ? t : null;

	/// <summary>fixDefault(wire_expression_types2[id][2])</summary>
	public object? DefaultFor( string id ) => typesById.TryGetValue( id, out var t ) ? t.Default() : throw new E2InternalException( "attempt to index a nil value" );

	public E2Function? GetFunction( string signature ) => Funcs.TryGetValue( signature, out var f ) ? f : null;

	/// <summary>registerType(name, id, def, input_serialize, output_serialize, type_check, is_invalid)</summary>
	public void RegisterType( string name, string id, Func<object?> def, Func<E2Context?, object?, object?>? inputSerialize = null, Func<E2Context?, object?, object?>? outputSerialize = null, Func<object?, bool>? typeCheck = null )
	{
		if ( id.Length != (id[0] == 'x' ? 3 : 1) ) throw new ArgumentException( $"malformed type ID '{id}' - type IDs must be one character long, or three characters long starting with an x" );
		var t = new E2Type { Name = name.ToUpperInvariant(), Id = id, Default = def, InputSerialize = inputSerialize, OutputSerialize = outputSerialize, TypeCheck = typeCheck };
		typesByName[t.Name] = t;
		typesById[id] = t;
	}

	/// <summary>__e2setcost(cost)</summary>
	public void SetCost( double? cost ) => tempcost = cost;

	/// <summary>registerOperator(name, pars, rets, func, cost, argnames, attributes); legacy unless attributes say otherwise.</summary>
	public E2Function RegisterOperator( string name, string pars, string rets, E2Fn? fn, double? cost = null, E2Attrs? attrs = null, E2LazyFn? lazy = null, string? header = null, string[]? argNames = null )
	{
		attrs ??= E2Attrs.LegacyAttrs();
		if ( name == "is" && rets != "n" ) throw new ArgumentException( "Registering invalid operator '" + name + "' (must return type n)" );
		var sig = "op:" + name + "(" + pars + ")";
		var f = new E2Function { Signature = sig, Name = name, Params = pars, Ret = rets, Op = fn, Lazy = lazy, Cost = cost ?? tempcost, Attrs = attrs, ArgNames = argNames, Header = header, Extension = null /* registerOperator sets no extension */ };
		Funcs[sig] = f;
		return f;
	}

	/// <summary>registerFunction(name, pars, rets, func, cost, argnames, attributes); legacy unless attributes say otherwise.</summary>
	public E2Function RegisterFunction( string name, string pars, string rets, E2Fn? fn, double? cost = null, string[]? argNames = null, E2Attrs? attrs = null, E2LazyFn? lazy = null, string? header = null )
	{
		attrs ??= E2Attrs.LegacyAttrs();
		var sig = name + "(" + pars + ")";
		var f = new E2Function
		{
			Signature = sig, Name = name, Params = pars, Ret = rets, Op = fn, Lazy = lazy,
			Cost = (cost ?? tempcost ?? 15) + (attrs.Legacy ? 10 : 0), Attrs = attrs, ArgNames = argNames, Header = header, Extension = CurrentExtension,
		};
		Funcs[sig] = f;
		return f;
	}

	/// <summary>registerConstant for a value the game provides; <paramref name="sample"/> only gives the type.</summary>
	public void RegisterConstant( string name, object sample, Func<IGameWorld, object> dynamic )
	{
		if ( !name.StartsWith( '_' ) ) name = "_" + name;
		var ty = sample switch { double => "n", string => "s", Vec3 => "v", Ang => "a", WireEntityRef => "e", _ => "r" };
		Constants[name] = new E2Constant( sample, ty ) { Dynamic = dynamic };
	}

	/// <summary>E2Lib.registerConstant(name, value)</summary>
	public void RegisterConstant( string name, object value )
	{
		if ( !name.StartsWith( '_' ) ) name = "_" + name;
		var ty = value switch { double => "n", string => "s", Vec3 => "v", Ang => "a", WireEntityRef => "e", _ => "r" };
		Constants[name] = new E2Constant( value, ty );
	}

	/// <summary>E2Lib.registerEvent(name, args, constructor, destructor)</summary>
	public void RegisterEvent( string name, IEnumerable<(string Name, string Type)>? args = null, Action<E2Context>? constructor = null, Action<E2Context>? destructor = null )
	{
		var list = new List<E2EventArg>();
		if ( args != null ) foreach ( var (n, t) in args ) list.Add( new E2EventArg( n, t ) );
		Events[name] = new E2Event { Name = name, Args = list, Constructor = constructor, Destructor = destructor };
	}

	/// <summary>E2Lib.GetExtensions(): extension names in registration order (sorted once every extension has loaded).</summary>
	public List<string> Extensions { get; } = new();
	/// <summary>extensions.status: enabled flags by lowercased name.</summary>
	public Dictionary<string, bool> ExtensionStatus { get; } = new();

	/// <summary>E2Lib.RegisterExtension(name, default): there is no saved status, so the default applies.</summary>
	public void RegisterExtension( string name, bool enabledByDefault )
	{
		name = Lua.Lower( E2Debug.Trim( name ) );
		if ( !ExtensionStatus.ContainsKey( name ) ) ExtensionStatus[name] = enabledByDefault;
		Extensions.Add( name );
		CurrentExtension = name;
	}

	/// <summary>The extension registered last: functions declared after it belong to it.</summary>
	public string CurrentExtension { get; set; } = "core";

	/// <summary>E2Lib.GetExtensionStatus(name): null (nil) for an unknown extension.</summary>
	public bool? GetExtensionStatus( string name )
		=> ExtensionStatus.TryGetValue( Lua.Lower( E2Debug.Trim( name ) ), out var v ) ? v : null;

	/// <summary>registerCallback(event, callback)</summary>
	public void RegisterCallback( string hook, Func<E2Context, object?> callback )
	{
		if ( !Hooks.TryGetValue( hook, out var list ) ) Hooks[hook] = list = new();
		list.Add( callback );
	}

	/// <summary>
	/// wire_expression2_CallHook(hookname, ctx): runs every callback; an error "cancelhook" stops the rest, other
	/// errors are collected and raised together afterwards.
	/// </summary>
	public void CallHook( string hook, E2Context ctx )
	{
		if ( !Hooks.TryGetValue( hook, out var list ) ) return;
		List<string>? errors = null;
		foreach ( var cb in list.ToArray() )
		{
			try { cb( ctx ); }
			catch ( Exception ex )
			{
				var (_, msg, _) = E2RuntimeException.Unpack( ex );
				if ( msg == "cancelhook" ) break;
				(errors ??= new()).Add( "\n" + msg );
			}
		}
		if ( errors != null ) throw E2RuntimeException.Str( "Error(s) occured while executing '" + hook + "' hook:" + string.Concat( errors ) );
	}

	// ---- extpp ----

	static readonly Regex CommentRx = new( @"^(.*?\))\s*--.*$", RegexOptions.CultureInvariant );
	static readonly Regex InlineBodyRx = new( @"^(.*?\))\s+return\b.*\bend$", RegexOptions.CultureInvariant );
	static readonly Regex AliasRx = new( @"^(.*?\))\s*=\s*e2function\s+.*$", RegexOptions.CultureInvariant );
	static readonly Regex HeaderRx = new( @"^([a-z][a-z0-9]*)\s+([a-z0-9]*?)\s*(:?)\s*([-+*%/^=!><&|$\[\]A-Za-z0-9_]*)\((.*)\)$", RegexOptions.CultureInvariant );
	static readonly Regex VarTblRx = new( @"^\s*\.\.\.([A-Za-z0-9]+)\s*$", RegexOptions.CultureInvariant );
	static readonly Regex VarArgRx = new( @"^\s*\.\.\.\s*$", RegexOptions.CultureInvariant );
	static readonly Regex TypedRx = new( @"^\s*([a-z][a-z0-9]*)\s+([A-Za-z][A-Za-z0-9_]*)\s*$", RegexOptions.CultureInvariant );
	static readonly Regex ImplicitRx = new( @"^\s*([A-Za-z][A-Za-z0-9_]*)\s*$", RegexOptions.CultureInvariant );

	static readonly Dictionary<string, string> Operators = new()
	{
		["operator+"] = "add", ["operator-"] = "sub", ["operator*"] = "mul", ["operator/"] = "div",
		["operator%"] = "mod", ["operator^"] = "exp", ["operator=="] = "eq", ["operator>"] = "gth",
		["operator>="] = "geq", ["operator<"] = "lth", ["operator<="] = "leq", ["operator_neg"] = "neg",
		["operator_band"] = "band", ["operator_bor"] = "bor", ["operator_bxor"] = "bxor", ["operator_bshl"] = "bshl",
		["operator_bshr"] = "bshr", ["operator_is"] = "is",
	};

	/// <summary>getTypeId(ty) in extpp: registered name, the NUMBER alias, or a raw type id.</summary>
	string? GetTypeId( string ty )
	{
		var upper = ty.ToUpperInvariant();
		if ( typesByName.TryGetValue( upper, out var t ) ) return t.Id;
		if ( upper == "NUMBER" ) return "n";
		if ( Regex.IsMatch( ty, "^[a-wy-zA-WY-Z]$" ) || Regex.IsMatch( ty, "^[xX][a-wy-zA-WY-Z0-9][a-wy-zA-WY-Z0-9]$" ) ) return ty;
		return null;
	}

	/// <summary>parseAttributes: "[nodiscard, deprecated = \"Msg\"]" (lowercased, as extpp does).</summary>
	static E2Attrs ParseAttributes( string? attributes )
	{
		var attrs = new E2Attrs { Legacy = false };
		if ( string.IsNullOrEmpty( attributes ) ) return attrs;
		if ( !attributes.StartsWith( '[' ) || !attributes.EndsWith( ']' ) ) throw new ArgumentException( "bad attributes " + attributes );
		foreach ( var tag in attributes.Substring( 1, attributes.Length - 2 ).Split( ',' ) )
		{
			var k = E2Debug.Trim( Lua.Lower( tag ) );
			if ( k.Contains( '=' ) )
			{
				var parts = k.Split( '=' );
				var key = E2Debug.Trim( parts[0] );
				var value = E2Debug.Trim( parts[1] );
				// The value is pasted into Lua code: a quoted string literal or `true`.
				object v = value == "true" ? true : value.Length >= 2 && value[0] == '"' && value[^1] == '"' ? value.Substring( 1, value.Length - 2 ) : throw new ArgumentException( "unsupported attribute value " + value );
				Set( attrs, key, v );
			}
			else if ( k is "deprecated" or "nodiscard" or "noreturn" ) Set( attrs, k, true );
			else throw new ArgumentException( "Invalid attribute fed to ExtPP: " + k );
		}
		return attrs;
	}

	static void Set( E2Attrs a, string key, object v )
	{
		switch ( key )
		{
			case "deprecated": a.Deprecated = v; break;
			case "nodiscard": a.Nodiscard = v is true; break;
			case "noreturn": a.Noreturn = v is true; break;
			default: throw new ArgumentException( "unsupported attribute " + key );
		}
	}

	/// <summary>
	/// An extpp e2function: <paramref name="header"/> is the declaration after "e2function " (for example
	/// "number min(number a, number b)" or "string string:sub(start)"), <paramref name="attributes"/> the optional
	/// "[...]" line before it. Registers with the current cost and legacy = false.
	/// </summary>
	public E2Function Def( string header, E2Fn fn, string? attributes = null ) => DefCore( header, fn, null, attributes );

	E2Function DefCore( string header, E2Fn? fn, E2LazyFn? lazy, string? attributes )
	{
		var (isOperator, name, pars, retId, names, aliasOf) = ParseHeader( header );
		var attrs = ParseAttributes( attributes );

		// extpp: the cost of a function is the tempcost when its body is defined (tempcosts[mangled]); an alias "A = e2function B" registers A with the
		// cost B had where B was defined. A nil cost is read again by the footer, where tempcost is the last __e2setcost of the file.
		var key = (isOperator ? "op:" : "") + name + "(" + pars + ")";
		double? cost = tempcost;
		bool alias = aliasOf != null;
		if ( alias ) defCosts.TryGetValue( aliasOf!, out cost );
		else defCosts[key] = cost;

		var f = isOperator
			? RegisterOperator( name, pars, retId, fn, cost, attrs, lazy, header, names.ToArray() )
			: RegisterFunction( name, pars, retId, fn, cost, names, attrs, lazy, header );
		if ( cost == null ) pendingCost.Add( f );
		return f;
	}

	readonly Dictionary<string, double?> defCosts = new();
	readonly List<E2Function> pendingCost = new();

	/// <summary>
	/// The start of an extension file of extloader.lua: E2Lib.currentextension is its name and tempcost is reset (e2_include_pass2 calls
	/// __e2setcost(nil) after every file).
	/// </summary>
	public void BeginFile( string extension )
	{
		CurrentExtension = extension;
		tempcost = null;
		defCosts.Clear();
	}

	/// <summary>
	/// The footer of an extpp file runs after the whole file: every function declared with the cost nil registers with the tempcost the
	/// file ended with (registerFunction: cost or tempcost or 15, plus 10 when legacy; registerOperator: cost or tempcost).
	/// </summary>
	public void EndFile()
	{
		foreach ( var f in pendingCost )
			f.Cost = f.Signature.StartsWith( "op:" ) ? tempcost : (tempcost ?? 15) + (f.Attrs.Legacy ? 10 : 0);
		pendingCost.Clear();
		tempcost = null;
	}

	(bool IsOperator, string Name, string Pars, string RetId, string[] Names, string? AliasOf) ParseHeader( string header )
	{
		// extpp alias "e2function A = e2function B": A is registered with B's body (fn here); the header keeps both.
		// a trailing Lua comment on the header line ("e2function ... -- note") is not part of it
		var comment = CommentRx.Match( header );
		var bare = comment.Success ? comment.Groups[1].Value : header;
		// one-line bodies ("e2function string f( x ) return g( x ) end") carry their body on the header line
		var inline = InlineBodyRx.Match( bare );
		if ( inline.Success ) bare = inline.Groups[1].Value;
		var alias = AliasRx.Match( bare );
		var m = HeaderRx.Match( alias.Success ? alias.Groups[1].Value : bare );
		if ( !m.Success ) throw new ArgumentException( "PP syntax error: bad e2function header " + header );
		string ret = m.Groups[1].Value, thistype = m.Groups[2].Value, colon = m.Groups[3].Value, name = m.Groups[4].Value, args = m.Groups[5].Value;
		if ( thistype != "" && colon == "" ) throw new ArgumentException( "PP syntax error: Function names may not start with a number. " + header );
		if ( thistype == "" && colon != "" ) throw new ArgumentException( "PP syntax error: No type for 'this' given." + header );

		bool isOperator = Operators.TryGetValue( name, out var opName );
		if ( isOperator ) name = opName!;
		else if ( !Regex.IsMatch( name, "^[a-z][A-Za-z0-9_]*$" ) ) throw new ArgumentException( "PP syntax error: Invalid function name format '" + name + "' " + header );

		var sig = new System.Text.StringBuilder();
		var names = new List<string>();
		if ( thistype != "" )
		{
			var tid = GetTypeId( thistype ) ?? throw new ArgumentException( "PP syntax error: Invalid type for 'this': '" + thistype + "'" );
			sig.Append( tid ).Append( isOperator ? "" : ":" );
		}

		bool vararg = false;
		if ( Regex.IsMatch( args, @"\S" ) )
		{
			var split = args.Split( ',' );
			for ( int k = 0; k < split.Length; k++ )
			{
				var raw = split[k];
				if ( VarTblRx.IsMatch( raw ) || VarArgRx.IsMatch( raw ) )
				{
					if ( k != split.Length - 1 ) throw new ArgumentException( "PP syntax error: Ellipses must be the last argument." );
					vararg = true;
					break;
				}
				string typename, argname;
				var tm = TypedRx.Match( raw );
				if ( tm.Success ) { typename = tm.Groups[1].Value; argname = tm.Groups[2].Value; }
				else
				{
					var im = ImplicitRx.Match( raw );
					if ( !im.Success ) throw new ArgumentException( "PP syntax error: Invalid function parameter syntax. " + header );
					typename = "number"; argname = im.Groups[1].Value;
				}
				sig.Append( GetTypeId( typename ) ?? throw new ArgumentException( "PP syntax error: Invalid parameter type '" + typename + "' for argument '" + argname + "'." ) );
				names.Add( argname );
			}
		}

		string retId = ret == "void" ? "" : GetTypeId( ret ) ?? throw new ArgumentException( "PP syntax error: Invalid return type: '" + ret + "' " + header );
		var pars = sig + (vararg ? "..." : "");
		string? aliasOf = null;
		if ( alias.Success )
		{
			var rhs = Regex.Replace( bare.Substring( alias.Groups[1].Length ), @"^\s*=\s*e2function\s+", "" );
			var (rOp, rName, rPars, _, rNames, _) = ParseHeader( rhs );
			aliasOf = (rOp ? "op:" : "") + rName + "(" + rPars + ")";
			names = rNames.ToList(); // extpp registers the alias with the argument names of the function it aliases
		}
		return (isOperator, name, pars, retId, names.ToArray(), aliasOf);
	}

	// ---- the stock environment ----

	static E2Registry? standard;

	/// <summary>The registry with every ported extension (core, number, string) loaded.</summary>
	public static E2Registry Standard => standard ??= CreateStandard();

	public static E2Registry CreateStandard() => CreateStandard( Lib.PlayerLib.CppiFriends );

	/// <param name="cppiFriends">Whether a CPPI prop protection is installed (player.lua's friends() / trusts()).</param>
	public static E2Registry CreateStandard( bool cppiFriends )
	{
		var r = new E2Registry();
		Lib.E2Types.Register( r );
		r.BeginFile( "core" ); Lib.CoreLib.Register( r ); r.EndFile();
		r.BeginFile( "number" ); Lib.NumberLib.Register( r ); r.EndFile();
		r.BeginFile( "string" ); Lib.StringLib.Register( r ); r.EndFile();
		r.BeginFile( "bitwise" ); Lib.BitwiseLib.Register( r ); r.EndFile();
		r.BeginFile( "vector" ); Lib.VectorLib.Register( r ); r.EndFile();
		r.BeginFile( "angle" ); Lib.AngleLib.Register( r ); r.EndFile();
		r.BeginFile( "vector2" ); Lib.Vector2Lib.Register( r ); r.EndFile();
		r.BeginFile( "array" ); Lib.ArrayLib.Register( r ); r.EndFile();
		r.BeginFile( "table" ); Lib.TableLib.Register( r ); r.EndFile();
		r.BeginFile( "color" ); Lib.ColorLib.Register( r ); r.EndFile();
		r.BeginFile( "easings" ); Lib.EasingsLib.Register( r ); r.EndFile(); r.BeginFile( "unitconv" ); Lib.UnitConvLib.Register( r ); r.EndFile();
		r.BeginFile( "complex" ); Lib.ComplexLib.Register( r ); r.EndFile();
		r.BeginFile( "matrix" ); Lib.MatrixLib.Register( r ); r.EndFile();
		r.BeginFile( "quaternion" ); Lib.QuaternionLib.Register( r ); r.EndFile();
		r.BeginFile( "globalvars" ); Lib.GlobalVarsLib.Register( r ); r.EndFile();
		r.BeginFile( "steamidconv" ); Lib.SteamIdConvLib.Register( r ); r.EndFile();
		r.BeginFile( "functions" ); Lib.FunctionsLib.Register( r ); r.EndFile();
		r.BeginFile( "debug" ); Lib.DebugLib.Register( r ); r.EndFile();
		r.BeginFile( "serialization" ); Lib.SerializationLib.Register( r ); r.EndFile();
		r.BeginFile( "timer" ); Lib.TimerLib.Register( r ); r.EndFile();
		r.BeginFile( "signal" ); Lib.SignalLib.Register( r ); r.EndFile();
		r.BeginFile( "datasignal" ); Lib.DataSignalLib.Register( r ); r.EndFile();
		r.BeginFile( "gametick" ); Lib.GameTickLib.Register( r ); r.EndFile();
		r.BeginFile( "entity" ); Lib.EntityLib.Register( r ); r.EndFile();
		r.BeginFile( "selfaware" ); Lib.SelfAwareLib.Register( r ); r.EndFile();
		r.BeginFile( "player" ); Lib.PlayerLib.Register( r, cppiFriends ); r.EndFile();
		r.BeginFile( "weapon" ); Lib.WeaponLib.Register( r ); r.EndFile();
		r.BeginFile( "stargate" ); Lib.StargateLib.Register( r ); r.EndFile();
		r.BeginFile( "npc" ); Lib.NpcLib.Register( r ); r.EndFile();
		r.BeginFile( "serverinfo" ); Lib.ServerInfoLib.Register( r ); r.EndFile();
		r.BeginFile( "find" ); Lib.FindLib.Register( r ); r.EndFile();
		r.BeginFile( "ranger" ); Lib.RangerLib.Register( r ); r.EndFile();
		r.BeginFile( "bone" ); Lib.BoneLib.Register( r ); r.EndFile();
		r.BeginFile( "prop" ); Lib.PropLib.Register( r ); Lib.PropExtraLib.Register( r ); r.EndFile();
		r.BeginFile( "constraintcore" ); Lib.ConstraintCoreLib.Register( r ); r.EndFile();
		r.BeginFile( "wiring" ); Lib.WiringLib.Register( r ); r.EndFile();
		r.BeginFile( "remoteupload" ); Lib.RemoteUploadLib.Register( r ); r.EndFile();
		r.BeginFile( "effects" ); Lib.EffectsLib.Register( r ); r.EndFile();
		r.BeginFile( "constraint" ); Lib.ConstraintLib.Register( r ); r.EndFile();
		r.BeginFile( "damage" ); Lib.DamageLib.Register( r ); r.EndFile();
		r.BeginFile( "chat" ); Lib.ChatLib.Register( r ); r.EndFile();
		r.BeginFile( "console" ); Lib.ConsoleLib.Register( r ); r.EndFile();
		r.BeginFile( "wirelink" ); Lib.WirelinkLib.Register( r ); r.EndFile();
		r.BeginFile( "compat" ); Lib.CompatLib.Register( r ); r.EndFile();
		r.BeginFile( "sound" ); Lib.SoundLib.Register( r ); r.EndFile();
		r.BeginFile( "remote" ); Lib.RemoteLib.Register( r ); r.EndFile();
		r.BeginFile( "http" ); Lib.HttpLib.Register( r ); r.EndFile();
		r.BeginFile( "files" ); Lib.FilesLib.Register( r ); r.EndFile();
		r.BeginFile( "hologram" ); Lib.HologramLib.Register( r ); r.EndFile();
		r.BeginFile( "egpobjects" ); Lib.EgpObjectLib.Register( r ); r.EndFile();
		r.BeginFile( "egpfunctions" ); Lib.EgpLib.Register( r ); r.EndFile();
		// "postinit" callbacks: loops over every registered type
		r.CurrentExtension = "array"; Lib.ArrayLib.PostInit( r );
		r.CurrentExtension = "table"; Lib.TableLib.PostInit( r );
		r.CurrentExtension = "core"; Lib.CoreLib.PostInit( r );
		r.CurrentExtension = "gtable"; Lib.GlobalVarsLib.PostInit( r );
		r.CurrentExtension = "datasignal"; Lib.DataSignalLib.PostInit( r );
		r.CurrentExtension = "entity"; Lib.EntityLib.PostInit( r );
		r.CurrentExtension = "selfaware"; Lib.SelfAwareLib.PostInit( r );
		r.CurrentExtension = "wirelink"; Lib.WirelinkLib.PostInit( r );
		r.CurrentExtension = "egpobjects"; Lib.EgpObjectLib.PostInit( r );
		// wire_expression2_PostLoadExtensions: table.sort(extensions.list)
		r.Extensions.Sort( string.CompareOrdinal );
		return r;
	}
}

/// <summary>A Lua runtime error inside the E2 implementation (indexing nil and the like): internal errors.</summary>
public sealed class E2InternalException : Exception
{
	public E2InternalException( string message ) : base( message ) { }
}
