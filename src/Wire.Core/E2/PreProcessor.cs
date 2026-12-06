using System;
using System.Collections.Generic;
using System.Text;

namespace Wire.E2;

/// <summary>
/// An I/O directive table (IODirective in preprocessor.lua): [1] names, [2] types, [3] name -> type,
/// [4] descriptions, [5] name -> trace. Types are type ids ("n", "v"...); null where upstream leaves nil
/// after an unknown type (which always comes with an error).
/// </summary>
public sealed class IODirective
{
	/// <summary>[1]</summary>
	public List<string> Names { get; } = new();
	/// <summary>[2]</summary>
	public List<string?> Types { get; } = new();
	/// <summary>[3]</summary>
	public Dictionary<string, string> Lookup { get; } = new();
	/// <summary>[4] while preprocessing: name -> description (null for persist, which has no [4]).</summary>
	public Dictionary<string, string>? DescriptionLookup { get; internal set; }
	/// <summary>[4] after ConvertDescriptions: description per port index (null entries for none). Null for persist.</summary>
	public List<string?>? Descriptions { get; internal set; }
	/// <summary>[5]</summary>
	public Dictionary<string, Trace> Traces { get; } = new();

	internal IODirective( bool descriptions ) { if ( descriptions ) DescriptionLookup = new(); }
}

/// <summary>PPDirectives</summary>
public sealed class PPDirectives
{
	public string? Name { get; internal set; }
	public string? Model { get; internal set; }
	public IODirective Inputs { get; } = new( true );
	public IODirective Outputs { get; } = new( true );
	public IODirective Persist { get; } = new( false );
	/// <summary>trigger[1]: true = all, false = none or only the listed ones; null until set (then true at the end).</summary>
	public bool? TriggerAll { get; internal set; }
	/// <summary>trigger[2]</summary>
	public HashSet<string> TriggerNames { get; } = new();
	public bool Strict { get; internal set; }
	public bool Autoupdate { get; internal set; }

	internal IODirective Get( string name ) => name switch
	{
		"inputs" => Inputs,
		"outputs" => Outputs,
		_ => Persist,
	};
}

/// <summary>
/// base/preprocessor.lua: strips comments, handles #ifdef/#ifndef/#else/#endif/#error/#warning and the
/// @ directives, and returns the code with the same line count for the tokenizer. Server-side behaviour
/// (the CLIENT-only quick fixes and the @autoupdate argument warning are editor features).
/// </summary>
public sealed class PreProcessor
{
	readonly IE2Registry registry;
	bool blockcomment, multilinestring, incode, ignorestuff;
	int readline;
	PPDirectives directives = null!;
	readonly List<bool> ifdefStack = new();
	Comment? descriptionCache;

	public List<E2Warning> Warnings { get; } = new();
	public List<E2Error> Errors { get; } = new();

	public PreProcessor( IE2Registry registry ) => this.registry = registry;

	/// <summary>
	/// PreProcessor.Execute(buffer, directives): ok, the directives (with <see cref="Errors"/> when not ok) and
	/// the processed code. Passing directives (as for #include files) makes @name/@model/@autoupdate
	/// repeats silent, like upstream's ignorestuff.
	/// </summary>
	public static (bool Ok, PPDirectives Directives, string Code, PreProcessor Self) Execute( string buffer, IE2Registry registry, PPDirectives? directives = null )
	{
		var pp = new PreProcessor( registry );
		var (dirs, code) = pp.Process( buffer, directives );
		return (pp.Errors.Count == 0, dirs, code, pp);
	}

	void Error( string message, Trace? trace = null, IReadOnlyList<QuickFix>? quickFix = null )
		=> Errors.Add( new E2Error( message, trace ?? new Trace( readline, 1, readline, 1 ), quickFix ) );

	void Warning( string message, Trace? trace = null, IReadOnlyList<QuickFix>? quickFix = null )
		=> Warnings.Add( new E2Warning( message, trace ?? new Trace( readline, 1, readline, 1 ), quickFix ) );

	static QuickFix[] Fix( Trace at, string replace ) => new[] { new QuickFix( replace, at ) };

	static readonly Dictionary<string, string> TypeMap = new()
	{
		["v4"] = "xv4", ["v2"] = "xv2", ["m4"] = "xm4", ["m2"] = "xm2", ["rd"] = "xrd", ["wl"] = "xwl", ["number"] = "n",
	};

	/// <summary>PreProcessor:GetType(tp, trace)</summary>
	string GetType( string tp, Trace trace )
	{
		tp = Lua.Lower( E2Debug.Trim( tp ) );
		if ( tp == "normal" ) Warning( "Use of deprecated type [normal]", trace, Fix( trace, "number" ) );
		if ( TypeMap.TryGetValue( tp, out var mapped ) ) return mapped;
		return registry.TypeId( Lua.Upper( tp ) ) ?? tp;
	}

	void HandlePPCommand( string comment, int col )
	{
		int sp = comment.IndexOf( ' ' );
		var command = sp < 0 ? comment : comment.Substring( 0, sp );
		var args = sp < 0 ? "" : comment.Substring( sp + 1 );
		var trace = new Trace( readline, col, readline, col + 1 + command.Length );
		switch ( command )
		{
			case "ifdef": PP_ifdef( args, trace ); break;
			case "ifndef": PP_ifndef( args, trace ); break;
			case "else": PP_else( args, trace ); break;
			case "endif": PP_endif( args, trace ); break;
			case "error": PP_error( args, trace ); break;
			case "warning": PP_warning( args, trace ); break;
		}
	}

	enum CommentType { Inputs, Outputs, String, End, Start, Normal }

	sealed class Comment
	{
		public CommentType Type;
		public int Pos;
		public string Name = "";
		public List<string> BlockComment = new();
		public string DirectiveName => Type == CommentType.Inputs ? "inputs" : "outputs";
	}

	List<Comment> FindComments( string line )
	{
		bool isinput = !blockcomment && !multilinestring && line.StartsWith( "@inputs", StringComparison.Ordinal );
		bool isoutput = !blockcomment && !multilinestring && line.StartsWith( "@outputs", StringComparison.Ordinal );
		var ret = new List<Comment>();
		int len = line.Length, i = 1;
		while ( i <= len )
		{
			int b = line[i - 1];
			if ( (isinput || isoutput) && b >= 65 && b <= 90 )
			{
				int start = i;
				i++;
				while ( i <= len )
				{
					int c = line[i - 1];
					if ( (c >= 65 && c <= 90) || (c >= 97 && c <= 122) || (c >= 48 && c <= 57) || c == 95 ) i++;
					else break;
				}
				ret.Add( new Comment { Type = isinput ? CommentType.Inputs : CommentType.Outputs, Name = line.Substring( start - 1, i - start ), Pos = start } );
			}
			else if ( b == 92 ) i += 2;
			else if ( b == 34 ) { ret.Add( new Comment { Type = CommentType.String, Pos = i } ); i++; }
			else if ( b == 35 )
			{
				if ( i > 1 && line[i - 2] == 93 ) { ret.Add( new Comment { Type = CommentType.End, Pos = i - 1 } ); i++; }
				else if ( i < len && line[i] == 91 ) { ret.Add( new Comment { Type = CommentType.Start, Pos = i } ); i += 2; }
				else { ret.Add( new Comment { Type = CommentType.Normal, Pos = i } ); i++; }
			}
			else i++;
		}
		return ret;
	}

	string RemoveComments( string line )
	{
		var comments = FindComments( line );
		if ( comments.Count == 0 && blockcomment )
		{
			descriptionCache?.BlockComment.Add( line );
			return "";
		}
		if ( !blockcomment ) descriptionCache = null;

		bool prevDisabled = Disabled();
		var ret = new StringBuilder();
		int lastpos = 1;
		foreach ( var c in comments )
		{
			if ( c.Type == CommentType.String && !blockcomment ) multilinestring = !multilinestring;
			else if ( !multilinestring )
			{
				if ( blockcomment )
				{
					if ( c.Type == CommentType.End )
					{
						int pos = c.Pos;
						var commentStr = Lua.Sub( line, lastpos, pos - 1 );
						ret.Append( ' ', Math.Max( 0, pos - lastpos + 4 ) );
						lastpos = pos + 2;
						blockcomment = false;
						if ( descriptionCache != null )
						{
							descriptionCache.BlockComment.Add( commentStr );
							directives.Get( descriptionCache.DirectiveName ).DescriptionLookup![descriptionCache.Name] = string.Join( "\n", descriptionCache.BlockComment );
							descriptionCache = null;
						}
					}
				}
				else if ( c.Type == CommentType.Inputs || c.Type == CommentType.Outputs ) descriptionCache = c;
				else if ( c.Type == CommentType.Start )
				{
					ret.Append( Lua.Sub( line, lastpos, c.Pos - 1 ) );
					lastpos = c.Pos + 2;
					blockcomment = true;
				}
				else if ( c.Type == CommentType.Normal )
				{
					int pos = c.Pos;
					if ( Lua.Sub( line, pos + 1, pos + 7 ) == "include" ) ret.Append( Lua.Sub( line, lastpos ) );
					else
					{
						ret.Append( Lua.Sub( line, lastpos, pos - 1 ) );
						HandlePPCommand( Lua.Sub( line, pos + 1 ), pos );
					}
					if ( descriptionCache != null )
					{
						directives.Get( descriptionCache.DirectiveName ).DescriptionLookup![descriptionCache.Name] = Lua.Sub( line, pos + 1 );
						descriptionCache = null;
					}
					lastpos = -1;
					break;
				}
			}
		}

		if ( prevDisabled ) return "";
		if ( lastpos != -1 && !blockcomment ) return ret.Append( Lua.Sub( line, lastpos ) ).ToString();
		if ( lastpos != -1 && blockcomment ) descriptionCache?.BlockComment.Add( Lua.Sub( line, lastpos ) );
		return ret.ToString();
	}

	void HandleIO( string name, string value )
	{
		var ports = directives.Get( name );
		var (names, types, columns, lines) = ParsePorts( value, name.Length + 2 );
		for ( int i = 0; i < names.Count; i++ )
		{
			var key = names[i];
			string? type = i < types.Count ? types[i] : null;
			var tr = i < lines.Count && i < columns.Count ? new Trace( lines[i], columns[i], lines[i], columns[i] ) : Trace.NilFields();
			if ( ports.Lookup.TryGetValue( key, out var existing ) )
			{
				if ( existing != type ) Error( "Directive (@" + name + ") contains multiple definitions of the same variable with differing types", tr );
				else Warning( "Directive (@" + name + ") contains multiple definitions of the same variable", tr );
			}
			else
			{
				ports.Names.Add( key );
				ports.Types.Add( type );
				if ( type != null ) ports.Lookup[key] = type;
				ports.Traces[key] = tr;
			}
		}
	}

	// columns[i] / lines[i]; nil (0 here) for names whose type failed, which only happens alongside an error.

	void HandleDirective( string name, string value, Trace trace )
	{
		switch ( name )
		{
			case "name":
				if ( !ignorestuff )
				{
					if ( directives.Name == null ) directives.Name = value;
					else Error( "Directive (@name) must not be specified twice" );
				}
				break;
			case "model":
				if ( !ignorestuff )
				{
					if ( directives.Model == null )
					{
						if ( !registry.IsValidModel( value ) ) Warning( "Directive (@model) has an invalid model: " + value );
						directives.Model = value;
					}
					else Error( "Directive (@model) must not be specified twice" );
				}
				break;
			case "inputs":
			case "outputs":
			case "persist":
				HandleIO( name, value );
				break;
			case "trigger":
			{
				var trimmed = E2Debug.Trim( value );
				if ( trimmed == "all" )
				{
					if ( directives.TriggerAll != null ) Error( "Directive (@trigger) conflicts with previous directives", trace );
					directives.TriggerAll = true;
				}
				else if ( trimmed == "none" )
				{
					if ( directives.TriggerAll != null ) Error( "Directive (@trigger) conflicts with previous directives", trace );
					directives.TriggerAll = false;
				}
				else if ( trimmed != "" )
				{
					// Upstream also tests #trigger[2] == 0, which is always true for a string-keyed table.
					if ( directives.TriggerAll != null ) Error( "Directive (@trigger) conflicts with previous directives", trace );
					directives.TriggerAll = false;
					var (names, _, columns, lines) = ParsePorts( value, 9 );
					for ( int i = 0; i < names.Count; i++ )
					{
						if ( !directives.TriggerNames.Add( names[i] ) )
							Error( "Directive (@trigger) contains multiple definitions of the same variable", (i < lines.Count && i < columns.Count ? new Trace( lines[i], columns[i], lines[i], columns[i] ) : Trace.NilFields()) );
					}
				}
				break;
			}
			case "autoupdate":
				// Server side: the first one only matters to a duped chip with a file path (no entity here).
				if ( !directives.Autoupdate ) directives.Autoupdate = true;
				else if ( !ignorestuff ) Error( "Directive (@autoupdate) cannot be defined twice", trace );
				break;
			case "strict":
				directives.Strict = true;
				break;
			default:
				Error( "Unknown directive found (@" + E2Debug.LimitString( name, 10 ) + ")", trace );
				break;
		}
	}

	string ParseDirectives( string line )
	{
		if ( multilinestring ) return line;
		if ( line.Length == 0 || line[0] != '@' )
		{
			if ( E2Debug.Trim( line ) != "" ) incode = true;
			return line;
		}
		int sp = line.IndexOf( ' ' );
		var directive = sp < 0 ? line.Substring( 1 ) : line.Substring( 1, sp - 1 );
		var value = sp < 0 ? "" : line.Substring( sp + 1 );

		if ( Lua.Lower( directive ) != directive )
		{
			var tr0 = new Trace( readline, 2, readline, 2 + directive.Length );
			Error( "Directive (@" + E2Debug.LimitString( directive, 10 ) + ") must be lowercase", tr0, Fix( tr0, Lua.Lower( directive ) ) );
		}
		var tr = new Trace( readline, 1, readline, directive.Length + 1 );
		if ( incode ) Error( "Directive (@" + E2Debug.LimitString( directive, 10 ) + ") must appear before code", tr );
		HandleDirective( directive, value, tr );
		return "";
	}

	/// <summary>PreProcessor:Process(buffer, directives)</summary>
	public (PPDirectives Directives, string Code) Process( string buffer, PPDirectives? existing = null )
	{
		ifdefStack.Clear();
		Warnings.Clear(); Errors.Clear();
		if ( existing == null ) directives = new PPDirectives();
		else { directives = existing; ignorestuff = true; }

		string[] lines;
		if ( buffer.Length > 5000000 )
		{
			// readline is still nil here upstream; 0 stands in for it.
			Error( "Code is too big (5mb max)" );
			lines = Array.Empty<string>();
		}
		else
		{
			// Upstream also gives up with "Preprocessing took too long" after 0.5 s of wall time; not reproduced.
			lines = buffer.Split( '\n' );
			for ( int i = 0; i < lines.Length; i++ )
			{
				readline = i + 1;
				var line = E2Debug.TrimRight( lines[i] );
				line = RemoveComments( line );
				line = ParseDirectives( line );
				lines[i] = line;
			}
		}

		ConvertDescriptions( directives.Inputs );
		ConvertDescriptions( directives.Outputs );
		directives.TriggerAll ??= true;
		directives.Name ??= "";
		return (directives, string.Join( "\n", lines ));
	}

	static bool IsSpace( char c ) => c == ' ' || (c >= '\t' && c <= '\r');
	static bool IsUpper( char c ) => c >= 'A' && c <= 'Z';
	static bool IsWord( char c ) => IsUpper( c ) || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';

	/// <summary>PreProcessor:ParsePorts(ports, startoffset): names, types, columns and lines (lists indexed alike).</summary>
	(List<string> Names, List<string?> Types, List<int> Columns, List<int> Lines) ParsePorts( string ports, int startoffset )
	{
		var names = new List<string>();
		var types = new List<string?>();
		var columns = new List<int>();
		var lines = new List<int>();

		// gsub("%[.-%]", spaces -> commas): [Foo Bar]:entity becomes [Foo,Bar]:entity
		{
			var b = new StringBuilder( ports.Length );
			int s = 0;
			while ( s < ports.Length )
			{
				int close = ports[s] == '[' ? ports.IndexOf( ']', s + 1 ) : -1;
				if ( close < 0 ) { b.Append( ports[s++] ); continue; }
				b.Append( ports, s, close - s + 1 ).Replace( ' ', ',', b.Length - (close - s + 1), close - s + 1 );
				s = close + 1;
			}
			ports = b.ToString();
		}

		int p = 0;
		while ( true )
		{
			// gmatch("()(%S+)")
			while ( p < ports.Length && IsSpace( ports[p] ) ) p++;
			if ( p >= ports.Length ) break;
			int kstart = p;
			while ( p < ports.Length && !IsSpace( ports[p] ) ) p++;
			var key = ports.Substring( kstart, p - kstart );
			int column = startoffset + kstart + 1;
			var tr = new Trace( readline, column, readline, column + key.Length );

			// variable names
			int i; // 1-based end of the name part of key
			if ( IsUpper( key[0] ) )
			{
				i = 1;
				while ( i < key.Length && IsWord( key[i] ) ) i++;
				names.Add( key.Substring( 0, i ) );
			}
			else
			{
				int close = key[0] == '[' ? key.IndexOf( ']', 1 ) : -1;
				if ( close <= 1 )
				{
					Error( "Variable name (" + E2Debug.LimitString( key, 10 ) + ") must start with an uppercase letter", tr, Fix( tr, Lua.Upper( key.Substring( 0, 1 ) ) + key.Substring( 1 ) ) );
					continue;
				}
				i = close + 1;
				var namestring = key.Substring( 1, close - 1 );
				bool bad = false;
				int q = 0;
				while ( q < namestring.Length )
				{
					// gmatch("()([^,]+)")
					if ( namestring[q] == ',' ) { q++; continue; }
					int vstart = q;
					while ( q < namestring.Length && namestring[q] != ',' ) q++;
					var var = namestring.Substring( vstart, q - vstart );
					int column2 = column + vstart + 1;
					var tr2 = new Trace( readline, column2, readline, column2 + var.Length );
					var = E2Debug.Trim( var );
					if ( var == "" ) continue;
					if ( !IsUpper( var[0] ) )
					{
						Error( "Variable name (" + E2Debug.LimitString( var, 10 ) + ") must start with an uppercase letter", tr2, Fix( tr2, Lua.Upper( var.Substring( 0, 1 ) ) + var.Substring( 1 ) ) );
						bad = true;
						break;
					}
					int errcol = -1;
					for ( int k = 0; k < var.Length; k++ ) if ( !IsWord( var[k] ) ) { errcol = k + 1; break; }
					if ( errcol != -1 )
					{
						Error( "Variable declaration (" + E2Debug.LimitString( var, 10 ) + ") contains invalid characters", new Trace( readline, column2 + errcol - 1, readline, column2 + errcol - 1 ) );
						bad = true;
						break;
					}
					names.Add( var );
				}
				if ( bad ) continue;
			}

			// variable types
			string vtype;
			if ( i < key.Length && key[i] == ':' )
			{
				vtype = key.Substring( i + 1 );
				var trt = new Trace( readline, column + i + 1, readline, column + i + 1 + vtype.Length );
				if ( vtype != Lua.Lower( vtype ) )
				{
					Error( "Variable type [" + E2Debug.LimitString( vtype, 10 ) + "] must be lowercase", trt, Fix( trt, Lua.Lower( vtype ) ) );
					continue;
				}
				else if ( vtype == "number" ) vtype = "normal";
				else if ( vtype == "normal" ) Warning( "Variable type [normal] is deprecated", trt, Fix( trt, "number" ) );
			}
			else if ( i >= key.Length ) vtype = "normal";
			else
			{
				Error( "Variable declaration (" + E2Debug.LimitString( key, 10 ) + ") contains invalid characters", tr );
				continue;
			}

			// fill in the missing types
			for ( int n = types.Count + 1; n <= names.Count; n++ )
			{
				var ty = registry.TypeId( Lua.Upper( vtype ) );
				if ( ty != null )
				{
					types.Add( ty );
					columns.Add( column );
					lines.Add( readline );
				}
				else
					Error( "Unknown variable type [" + E2Debug.LimitString( vtype, 10 ) + "]", new Trace( readline, column + n + 1, readline, column + n + 1 + vtype.Length ) );
			}
		}

		return (names, types, columns, lines);
	}

	static void ConvertDescriptions( IODirective ports )
	{
		var lookup = ports.DescriptionLookup;
		if ( lookup == null ) return;
		var list = new List<string?>( ports.Names.Count );
		foreach ( var port in ports.Names ) list.Add( lookup.TryGetValue( port, out var d ) ? d : null );
		ports.Descriptions = list;
	}

	bool Disabled() => ifdefStack.Count > 0 && !ifdefStack[^1];

	bool? Pop()
	{
		if ( ifdefStack.Count == 0 ) return null;
		var v = ifdefStack[^1];
		ifdefStack.RemoveAt( ifdefStack.Count - 1 );
		return v;
	}

	/// <summary>PreProcessor:GetFunction(args, type, trace): whether the function exists (null when malformed).</summary>
	bool? GetFunction( string args, string type, Trace trace )
	{
		var m = LuaPattern.Match( args, "([^:]-)(:?)([^:(]+)%(([^)]*)%)" );
		int col = trace.EndCol + 1, line = trace.EndLine;
		if ( m == null || ((string)m[0] != "") != ((string)m[1] != "") )
		{
			Error( "Malformed " + type + " argument " + args, trace );
			return null;
		}
		string thistype = (string)m[0], colon = (string)m[1], name = (string)m[2], argtypes = (string)m[3];

		int start = col;
		col += thistype.Length;
		thistype = GetType( thistype, new Trace( line, start, line, col ) );
		col += 1; // skip colon
		col += name.Length; // skip name and paren

		var tps = new StringBuilder( thistype + colon );
		var parts = argtypes.Split( ',' ); // string.Explode(",", argtypes)
		for ( int l = 0; l < parts.Length; l++ )
		{
			int s = col;
			col += parts[l].Length + (l != parts.Length - 1 ? 1 : 0);
			tps.Append( GetType( parts[l], new Trace( line, s, line, col ) ) );
		}
		return registry.HasFunction( name + "(" + tps + ")" );
	}

	void PP_ifdef( string args, Trace trace )
	{
		var func = GetFunction( args, "#ifdef", trace );
		ifdefStack.Add( !Disabled() && func == true );
	}

	void PP_ifndef( string args, Trace trace )
	{
		var func = GetFunction( args, "#ifndef", trace );
		ifdefStack.Add( !Disabled() && func != true );
	}

	void PP_else( string args, Trace trace )
	{
		var state = Pop();
		if ( state == null ) Error( "Found #else outside #ifdef/#ifndef block", trace );
		if ( E2Debug.Trim( args ) != "" ) Error( "Must not pass an argument to #else", trace );
		ifdefStack.Add( !Disabled() && state != true );
	}

	void PP_endif( string args, Trace trace )
	{
		var state = Pop();
		if ( state == null ) Error( "Found #endif outside #ifdef/#ifndef block", trace );
		if ( E2Debug.Trim( args ) != "" ) Error( "Must not pass an argument to #endif", trace );
	}

	void PP_error( string args, Trace trace )
	{
		if ( !Disabled() ) Error( args, trace );
	}

	void PP_warning( string args, Trace trace )
	{
		if ( !Disabled() ) Warning( args, trace );
	}
}
