using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/console.lua: running concommands and reading convars as the chip's owner, gated by the owner's
/// wire_expression2_concmd / wire_expression2_convar settings and whitelists, plus maxOfType and playerDamage.
/// <para>
/// A convar name with no [%w_]+ in it is nil upstream, which makes the later string concatenation a Lua error; here it
/// is treated as an empty name.
/// </para>
/// </summary>
public static class ConsoleLib
{
	static bool IsAlnum( char c ) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

	/// <summary>tokenizeAndGetCommands: the first token and every token after a ";".</summary>
	static List<string> Commands( string concmd )
	{
		var tokens = new List<string>();
		var cur = new System.Text.StringBuilder();
		bool escaped = false;
		foreach ( char c in concmd )
		{
			if ( (escaped && c != '"') || IsAlnum( c ) || c == '+' || c == '-' ) cur.Append( c );
			else
			{
				if ( cur.Length > 0 ) { tokens.Add( cur.ToString() ); cur.Clear(); }
				if ( c == '"' ) escaped = !escaped;
				else if ( c != ' ' ) tokens.Add( c.ToString() );
			}
		}
		if ( cur.Length > 0 ) tokens.Add( cur.ToString() );

		var commands = new List<string> { tokens.Count > 0 ? tokens[0] : "" };
		for ( int i = 0; i < tokens.Count; i++ )
			if ( tokens[i] == ";" && i + 1 < tokens.Count ) commands.Add( tokens[i + 1] );
		return commands;
	}

	static HashSet<string> Whitelist( IGamePlayer ply, string cvar )
	{
		var set = new HashSet<string>();
		foreach ( var v in E2Debug.Trim( ply.GetInfo( cvar ) ?? "" ).Split( ',' ) )
			if (v != "") set.Add( v );
		return set;
	}

	static bool CheckConCmd( E2Context s, string cmd )
	{
		if ( s.Player is not IGamePlayer { IsValid: true } ply ) return s.Throw( "Invalid chip owner to run console command", false );
		if ( cmd.Length >= 512 ) return s.Throw( "Concmd is too long!", false );
		if ( ply.GetInfoNum( "wire_expression2_concmd", 0 ) == 0 ) return s.Throw( "Concmd is disabled through wire_expression2_concmd", false );
		var game = Game( s );
		if ( game.IsConCommandBlocked( cmd ) ) return s.Throw( "This concmd is blacklisted by gmod, see https://wiki.facepunch.com/gmod/Blocked_ConCommands", false );
		if ( !game.CanConCmd( ply, cmd ) ) return s.Throw( "Command '" + cmd + "' was blocked by the server. ", false );

		var whitelist = Whitelist( ply, "wire_expression2_concmd_whitelist" );
		if ( whitelist.Count == 0 ) return true;
		foreach ( var command in Commands( cmd ) )
			if ( !whitelist.Contains( command ) )
				return s.Throw( "Command '" + command + "' is not whitelisted in wire_expression2_concmd_whitelist", false );
		return true;
	}

	static bool CheckConVar( E2Context s, string var )
	{
		if ( s.Player is not IGamePlayer { IsValid: true } ply ) return s.Throw( "Invalid chip owner to check convar", false );
		if ( var.Length >= 512 ) return s.Throw( "Convar is too long!", false );
		if ( ply.GetInfoNum( "wire_expression2_convar", 0 ) == 0 ) return s.Throw( "Convar is disabled through wire_expression2_convar", false );
		var m = LuaPattern.Match( var, "%s*([%w_]+)%s*" );
		var name = m != null ? (string)m[0] : "";
		var game = Game( s );
		if ( !game.CanConVar( ply, name ) ) return s.Throw( "Convar '" + name + "' was blocked by the server. ", false );

		var whitelist = Whitelist( ply, "wire_expression2_convar_whitelist" );
		if ( whitelist.Count == 0 ) return true;
		if ( !whitelist.Contains( name ) ) return s.Throw( "Convar '" + name + "' is not whitelisted in wire_expression2_convar_whitelist ", false );
		return true;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "console", true );
		r.SetCost( 5 );

		r.Def( "number concmd(string command)", ( s, a, t ) =>
		{
			var cmd = (string)a[0]!;
			if ( !CheckConCmd( s, cmd ) ) return 0.0;
			((IGamePlayer)s.Player!).ConCommand( cmd.Replace( "%", "%%" ) );
			return 1.0;
		} );

		r.Def( "string convar(string cvar)", ( s, a, t ) =>
		{
			var cvar = (string)a[0]!;
			if ( !CheckConVar( s, cvar ) ) return "";
			return ((IGamePlayer)s.Player!).GetInfo( cvar ) ?? "";
		} );

		r.Def( "number convarnum(string cvar)", ( s, a, t ) =>
		{
			var cvar = (string)a[0]!;
			if ( !CheckConVar( s, cvar ) ) return 0.0;
			return ((IGamePlayer)s.Player!).GetInfoNum( cvar, 0 );
		} );

		r.Def( "number maxOfType(string typename)", ( s, a, t ) =>
		{
			var name = (string)a[0]!;
			if ( name == "wire_holograms" ) return Game( s ).GetCvarNumber( "wire_holograms_max", 0 );
			return Game( s ).GetCvarNumber( "sbox_max" + name, 0 );
		} );

		r.Def( "number playerDamage()", ( s, a, t ) => Game( s ).GetCvarBool( "sbox_playershurtplayers" ) ? 1.0 : 0.0 );
	}
}
