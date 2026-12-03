using System;
using System.Collections.Generic;
using System.Globalization;

namespace Wire.Gmod;

// The engine side of a map's entities, which GMod Lua only sees through ents.FindByClass / FindByName and Entity:GetKeyValues / GetName /
// GetPos / GetAngles. Translated from the Source SDK 2013 server (no Lua or C++ for this is in sources/):
//   mapentities_shared.cpp MapEntity_ParseToken   - the lump tokenizer
//   baseentity_shared.cpp CBaseEntity::KeyValue   - the keys the base handles itself (rendercolor, renderamt, angle(s), origin, targetname)
//   then the datadesc keyfields, most derived class first (baseentity.cpp, logicentities.cpp CLogicCase, sun.cpp CSun)
//   lights.cpp CLight::Spawn / world.cpp CDecal::Activate - the map entities that remove themselves when they spawn
// GAP: only the datadesc tables of CBaseEntity, CLogicCase and CSun are written down; any other class answers GetKeyValues with the
// CBaseEntity keyfields only. GAP: Entity:GetKeyValues is GMod C++ that is not in any source we have; it is taken to walk the same datadesc
// keyfields, FIELD_COLOR32 given as a Color.

/// <summary>One entity block of the lump: its key/value pairs in file order.</summary>
public sealed class MapEntityData
{
	public readonly List<KeyValuePair<string, string>> Pairs = new();

	/// <summary>
	/// The last value of a key ("" when the block has none; the engine's KeyValue runs per pair, so a later pair wins). Case-sensitive, as
	/// FStrEq in CBaseEntity::KeyValue and strcmp in MapEntity_ExtractValue (only the datadesc loop compares with Q_stricmp).
	/// </summary>
	public string Get( string key )
	{
		var v = "";
		foreach ( var kv in Pairs ) if ( kv.Key == key ) v = kv.Value;
		return v;
	}

	public bool Has( string key )
	{
		foreach ( var kv in Pairs ) if ( kv.Key == key ) return true;
		return false;
	}

	public string ClassName => Get( "classname" );
	/// <summary>m_iName: CBaseEntity::KeyValue "targetname".</summary>
	public string TargetName => Get( "targetname" );

	/// <summary>SetAbsOrigin from "origin" (UTIL_StringToVector).</summary>
	public Vec3 Origin
	{
		get { var v = MapEntities.StringToVector( Get( "origin" ) ); return new Vec3( v[0], v[1], v[2] ); }
	}

	/// <summary>SetAbsAngles: the last of "angles" and "angle" (the single yaw form, -1 straight up, -2 straight down).</summary>
	public Ang Angles
	{
		get
		{
			var a = Ang.Zero;
			foreach ( var kv in Pairs )
			{
				var k = kv.Key; var hash = k.IndexOf( '#' ); if ( hash >= 0 ) k = k[..hash];
				if ( k == "angles" ) { var v = MapEntities.StringToVector( kv.Value ); a = new Ang( v[0], v[1], v[2] ); }
				else if ( k == "angle" )
				{
					// baseentity_shared.cpp: "Fix up single angles", then KeyValue again as "angles"
					var y = MapEntities.Atof( kv.Value );
					if ( y >= 0 ) a = new Ang( a.P, y, a.R );
					else if ( (int)y == -1 ) a = new Ang( -90, 0, 0 );
					else a = new Ang( 90, 0, 0 );
				}
			}
			return a;
		}
	}
}

public static class MapEntities
{
	const int MAPKEY_MAXLENGTH = 2048;
	const string s_BraceChars = "{}()'";

	/// <summary>MapEntity_ParseToken: -> the position after the token, or -1 at the end of the data.</summary>
	public static int MapEntity_ParseToken( string data, int pos, out string newToken )
	{
		newToken = "";
		if ( pos < 0 ) return -1;
		int c;
	// skip whitespace
	skipwhite:
		while ( (c = pos < data.Length ? data[pos] : 0) <= ' ' )
		{
			if ( c == 0 ) return -1; // end of file;
			pos++;
		}
		// skip // comments
		if ( c == '/' && pos + 1 < data.Length && data[pos + 1] == '/' )
		{
			while ( pos < data.Length && data[pos] != '\n' ) pos++;
			goto skipwhite;
		}
		var sb = new System.Text.StringBuilder();
		// handle quoted strings specially
		if ( c == '"' )
		{
			pos++;
			while ( true )
			{
				c = pos < data.Length ? data[pos++] : 0;
				if ( c == '"' || c == 0 )
				{
					newToken = sb.Length >= MAPKEY_MAXLENGTH ? sb.ToString( 0, MAPKEY_MAXLENGTH - 1 ) : sb.ToString();
					return pos;
				}
				sb.Append( (char)c );
			}
		}
		// parse single characters
		if ( s_BraceChars.IndexOf( (char)c ) >= 0 )
		{
			newToken = ((char)c).ToString();
			return pos + 1;
		}
		// parse a regular word
		do
		{
			sb.Append( (char)c );
			pos++;
			c = pos < data.Length ? data[pos] : 0;
			if ( s_BraceChars.IndexOf( (char)c ) >= 0 ) break;
		} while ( c > 32 );
		newToken = sb.Length >= MAPKEY_MAXLENGTH ? sb.ToString( 0, MAPKEY_MAXLENGTH - 1 ) : sb.ToString();
		return pos;
	}

	/// <summary>MapEntity_ParseAllEntities: every "{ key value ... }" block of the entity lump, in file order.</summary>
	public static List<MapEntityData> Parse( string lump )
	{
		var list = new List<MapEntityData>();
		var pos = 0;
		while ( true )
		{
			pos = MapEntity_ParseToken( lump, pos, out var token );
			if ( pos < 0 ) break;
			if ( token != "{" ) throw new FormatException( "MapEntity_ParseAllEntities: found " + token + " when expecting {" );
			var ent = new MapEntityData();
			while ( true )
			{
				pos = MapEntity_ParseToken( lump, pos, out var key );
				if ( pos < 0 ) throw new FormatException( "MapEntity_ParseEntity: EOF without closing brace" );
				if ( key == "}" ) break;
				pos = MapEntity_ParseToken( lump, pos, out var value );
				if ( pos < 0 ) throw new FormatException( "MapEntity_ParseEntity: EOF without closing brace" );
				if ( value == "}" ) throw new FormatException( "MapEntity_ParseEntity: closing brace without data" );
				ent.Pairs.Add( new( key, value ) );
			}
			list.Add( ent );
		}
		return list;
	}

	/// <summary>
	/// Whether the entity is gone once the map has spawned. CLight::Spawn (light, light_spot, light_glspot, light_environment):
	/// `if (!GetEntityName()) UTIL_Remove( this );`. CDecal::Activate (infodecal): an unnamed one does StaticDecal(), which ends in
	/// SUB_Remove(). worldspawn is the world (ents.GetWorld / game.GetWorld), not a spawned entity.
	/// </summary>
	public static bool RemovedOnSpawn( MapEntityData e )
	{
		switch ( e.ClassName )
		{
			case "light": case "light_spot": case "light_glspot": case "light_environment": case "infodecal":
				return e.TargetName.Length == 0;
			case "worldspawn":
				return true;
		}
		return false;
	}

	/// <summary>
	/// GetClass() once the entity has spawned. props.cpp CDynamicProp::Spawn: "Now condense all classnames to one", dynamic_prop and
	/// prop_dynamic_override become prop_dynamic.
	/// </summary>
	public static string SpawnedClassName( MapEntityData e )
		=> e.ClassName is "dynamic_prop" or "prop_dynamic_override" ? "prop_dynamic" : e.ClassName;

	enum F { String, Integer, Float, Character, Short, Tick, Color32, Vector, ModelName }

	// DEFINE_KEYFIELD / DEFINE_GLOBAL_KEYFIELD of BEGIN_DATADESC_NO_BASE( CBaseEntity ), in declaration order
	static readonly (string Name, F Type)[] CBaseEntity =
	{
		("classname", F.String), ("globalname", F.String), ("parentname", F.String), ("hammerid", F.Integer), ("speed", F.Float),
		("renderfx", F.Character), ("rendermode", F.Character), ("vscripts", F.String), ("thinkfunction", F.String), ("nextthink", F.Tick),
		("effects", F.Integer), ("rendercolor", F.Color32), ("modelindex", F.Short), ("ResponseContext", F.String), ("max_health", F.Integer),
		("health", F.Integer), ("target", F.String), ("damagefilter", F.String), ("MoveType", F.Character), ("CollisionGroup", F.Integer),
		("shadowcastdist", F.Float), ("teamnumber", F.Integer), ("model", F.ModelName), ("basevelocity", F.Vector), ("avelocity", F.Vector),
		("waterlevel", F.Character), ("gravity", F.Float), ("friction", F.Float), ("ltime", F.Float), ("velocity", F.Vector),
		("texframeindex", F.Character), ("spawnflags", F.Integer), ("view_ofs", F.Vector),
	};

	// logicentities.cpp BEGIN_DATADESC( CLogicCase ): DEFINE_KEYFIELD(m_nCase[0..15], FIELD_STRING, "Case01".."Case16")
	static readonly (string Name, F Type)[] CLogicCase =
	{
		("Case01", F.String), ("Case02", F.String), ("Case03", F.String), ("Case04", F.String), ("Case05", F.String), ("Case06", F.String),
		("Case07", F.String), ("Case08", F.String), ("Case09", F.String), ("Case10", F.String), ("Case11", F.String), ("Case12", F.String),
		("Case13", F.String), ("Case14", F.String), ("Case15", F.String), ("Case16", F.String),
	};

	// sun.cpp BEGIN_DATADESC( CSun )
	static readonly (string Name, F Type)[] CSun =
	{
		("use_angles", F.Integer), ("pitch", F.Float), ("angle", F.Float), ("size", F.Integer), ("overlaycolor", F.Color32),
		("overlaysize", F.Integer), ("material", F.String), ("overlaymaterial", F.String), ("HDRColorScale", F.Float),
	};

	/// <summary>The datadesc chain of a class, most derived first (GetDataDescMap(), then baseMap).</summary>
	static IEnumerable<(string Name, F Type)[]> DataDesc( string cls )
	{
		if ( cls == "logic_case" ) yield return CLogicCase; // CLogicCase : CLogicalEntity : CServerOnlyEntity : CBaseEntity
		if ( cls == "env_sun" ) yield return CSun; // CSun : CBaseEntity
		yield return CBaseEntity;
	}

	/// <summary>
	/// Entity:GetKeyValues() of a map entity: every keyfield of its datadesc with the value the lump gave it, or the value the constructor
	/// left (CBaseEntity::CBaseEntity: SetRenderColor( 255, 255, 255, 255 ), SetFriction( 1.0f ); everything else zero / NULL_STRING).
	/// The keys CBaseEntity::KeyValue handles itself never reach the datadesc: "angle" on env_sun is the entity's yaw, not CSun's m_flYaw;
	/// rendercolor keeps the alpha of renderamt.
	/// </summary>
	public static List<KeyValuePair<string, object>> GetKeyValues( MapEntityData e )
	{
		// what CBaseEntity::KeyValue takes before the datadesc loop
		var handled = new HashSet<string>( StringComparer.Ordinal ) { "rendercolor", "rendercolor32", "renderamt", "disableshadows", "mins", "maxs",
			"disablereceiveshadows", "nodamageforces", "angle", "angles", "origin", "targetname" };
		var values = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
		foreach ( var kv in e.Pairs )
		{
			var k = kv.Key; var hash = k.IndexOf( '#' ); if ( hash >= 0 ) k = k[..hash];
			if ( !handled.Contains( k ) ) values[k] = kv.Value;
		}
		var list = new List<KeyValuePair<string, object>>();
		foreach ( var map in DataDesc( e.ClassName ) )
			foreach ( var (name, type) in map )
			{
				object v;
				if ( name == "rendercolor" )
				{
					var c = e.Has( "rendercolor" ) ? StringToColor32( e.Get( "rendercolor" ) ) : new[] { 255, 255, 255, 255 };
					v = new WireColor( c[0], c[1], c[2], e.Has( "renderamt" ) ? (byte)Atoi( e.Get( "renderamt" ) ) : 255 );
				}
				else if ( name == "classname" ) v = SpawnedClassName( e );
				else if ( name == "friction" && !values.ContainsKey( name ) ) v = 1.0;
				else
				{
					values.TryGetValue( name, out var s ); s ??= "";
					v = type switch
					{
						F.String or F.ModelName => s,
						F.Float => Atof( s ),
						F.Integer or F.Tick => (double)Atoi( s ),
						F.Short => (double)(short)Atoi( s ),
						F.Character => (double)(sbyte)Atoi( s ),
						F.Color32 => ToColor( StringToColor32( s ) ),
						_ => ToVec( StringToVector( s ) ),
					};
				}
				list.Add( new( name, v ) );
			}
		return list;
	}

	static WireColor ToColor( int[] c ) => new( c[0], c[1], c[2], c[3] );
	static Vec3 ToVec( double[] v ) => new( v[0], v[1], v[2] );

	/// <summary>UTIL_StringToVector: up to three numbers separated by spaces, missing ones 0.</summary>
	public static double[] StringToVector( string s )
	{
		var r = new double[3];
		var parts = s.Split( ' ', StringSplitOptions.RemoveEmptyEntries );
		for ( int i = 0; i < 3 && i < parts.Length; i++ ) r[i] = Atof( parts[i] );
		return r;
	}

	/// <summary>UTIL_StringToColor32: up to four integers, missing ones 0.</summary>
	public static int[] StringToColor32( string s )
	{
		var r = new int[4];
		var parts = s.Split( ' ', StringSplitOptions.RemoveEmptyEntries );
		for ( int i = 0; i < 4 && i < parts.Length; i++ ) r[i] = (byte)Atoi( parts[i] );
		return r;
	}

	/// <summary>C atof: the longest number at the start (after spaces), 0 for none.</summary>
	public static double Atof( string s )
	{
		int i = 0; while ( i < s.Length && char.IsWhiteSpace( s[i] ) ) i++;
		int start = i;
		if ( i < s.Length && (s[i] == '-' || s[i] == '+') ) i++;
		while ( i < s.Length && char.IsDigit( s[i] ) ) i++;
		if ( i < s.Length && s[i] == '.' ) { i++; while ( i < s.Length && char.IsDigit( s[i] ) ) i++; }
		if ( i < s.Length && (s[i] == 'e' || s[i] == 'E') )
		{
			int j = i + 1; if ( j < s.Length && (s[j] == '-' || s[j] == '+') ) j++;
			if ( j < s.Length && char.IsDigit( s[j] ) ) { i = j; while ( i < s.Length && char.IsDigit( s[i] ) ) i++; }
		}
		return double.TryParse( s.AsSpan( start, i - start ), NumberStyles.Float, CultureInfo.InvariantCulture, out var d ) ? d : 0;
	}

	/// <summary>C atoi: the longest integer at the start (after spaces), 0 for none.</summary>
	public static int Atoi( string s )
	{
		int i = 0; while ( i < s.Length && char.IsWhiteSpace( s[i] ) ) i++;
		int start = i;
		if ( i < s.Length && (s[i] == '-' || s[i] == '+') ) i++;
		while ( i < s.Length && char.IsDigit( s[i] ) ) i++;
		return long.TryParse( s.AsSpan( start, i - start ), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n ) ? unchecked((int)n) : 0;
	}

	/// <summary>One prop of the sprp game lump (tools/maps/ents.py writes them, tab separated).</summary>
	public sealed record StaticProp( string Model, Vec3 Origin, Ang Angles, int Skin, int Solid, int Flags );

	public static List<StaticProp> ParseStaticProps( string text )
	{
		var list = new List<StaticProp>();
		foreach ( var line in text.Split( '\n' ) )
		{
			if ( line.Length == 0 ) continue;
			var f = line.Split( '\t' );
			var o = StringToVector( f[1] ); var a = StringToVector( f[2] );
			list.Add( new StaticProp( f[0], ToVec( o ), new Ang( a[0], a[1], a[2] ), Atoi( f[3] ), Atoi( f[4] ), Atoi( f[5] ) ) );
		}
		return list;
	}

	/// <summary>One dmodel_t of the model lump (tools/maps/ents.py .models): line N is brush model "*N", bounds relative to its origin.</summary>
	public sealed record BrushModel( Vec3 Mins, Vec3 Maxs, Vec3 Origin );

	public static List<BrushModel> ParseBrushModels( string text )
	{
		var list = new List<BrushModel>();
		foreach ( var line in text.Split( '\n' ) )
		{
			if ( line.Length == 0 ) continue;
			var f = line.Split( '\t' );
			list.Add( new BrushModel( ToVec( StringToVector( f[0] ) ), ToVec( StringToVector( f[1] ) ), ToVec( StringToVector( f[2] ) ) ) );
		}
		return list;
	}
}
