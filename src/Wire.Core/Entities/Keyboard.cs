using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>
/// gmod_wire_keyboard: a player "uses" it (or sits in the linked pod) and their keys become ascii codes, a buffer and a string.
/// The keyboard layouts of remap.lua: American and British are ported; any other layout name falls back to American
/// (the real table only has an entry per layout name, which the player picks in a client convar).
/// </summary>
public class WireKeyboard : WireDevice
{
	public override string ClassName => "gmod_wire_keyboard";
	public override string PrintName => "Wired Keyboard";
	public override string WireDebugName => "Wired Keyboard";

	// KEY_* enums
	const int KEY_LSHIFT = 79, KEY_RSHIFT = 80, KEY_LALT = 81, KEY_LCONTROL = 83, KEY_LAST = 106;

	public bool AutoBuffer, Synchronous, EnterKeyAscii;
	public IGamePlayer? Ply { get; private set; }
	public IGameEntity? Pod { get; private set; }
	public bool Locked;
	public string OutputString { get; private set; } = "";
	readonly Dictionary<int, bool> activeKeys = new();
	readonly List<int> buffer = new();
	Dictionary<int, List<int>> bufferLookup = new();

	public WireKeyboard( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Kick (Kicks the player currently using the keyboard out)", "Reset Output String" } );
		WireLib.CreateOutputs( this, new[]
		{
			"Memory (Outputs the last pressed key's ascii value.\nNote that this may skip keypresses due to being unable to update fast enough.\nEither use the 'Output' string or 'ActiveKeys' array outputs, or use\nE2/zCPU with hi-speed/wirelink to be able to catch all keypresses.)",
			"Output [STRING]",
			"OutputChar (Outputs the last pressed key.\nNote that this may skip keypresses due to being unable to update fast enough.) [STRING]",
			"ActiveKeys (Outputs an array of currently held key ascii values.) [ARRAY]",
			"User [ENTITY]",
			"InUse",
		} );
		TriggerOutputs();
		Pods( w ); // registers the vehicle hooks once per world
	}

	public override bool WantsThink => true;

	// ---- world-global state (Lua: ply.WireKeyboard, pod.WireKeyboard, the All_Enums table) ----
	static readonly object HookKey = new();
	static Dictionary<IGamePlayer, WireKeyboard> PlayerKb( WireWorld w ) => (Dictionary<IGamePlayer, WireKeyboard>)w.Globals.GetValueOrDefault( "keyboard_players" )!;
	static Dictionary<IGameEntity, WireKeyboard> Pods( WireWorld w )
	{
		if ( !w.Globals.ContainsKey( "keyboard_pods" ) )
		{
			w.Globals["keyboard_pods"] = new Dictionary<IGameEntity, WireKeyboard>();
			w.Globals["keyboard_players"] = new Dictionary<IGamePlayer, WireKeyboard>();
			var enums = new Dictionary<int, int>();
			for ( int i = 0; i < 10; i++ ) enums[48 + i] = 1 + i;
			for ( int i = 0; i < 26; i++ ) { enums[65 + i] = 11 + i; enums[97 + i] = 11 + i; }
			w.Globals["keyboard_enums"] = enums;
			w.Hooks.OnEnterVehicle( HookKey, ( ply, pod ) =>
			{
				if ( PodsOf( w ).TryGetValue( pod, out var kb ) && kb.IsValid ) kb.PlayerAttach( ply );
			} );
			w.Hooks.OnLeaveVehicle( HookKey, ( ply, pod ) =>
			{
				if ( PodsOf( w ).TryGetValue( pod, out var kb ) && kb.IsValid && ReferenceEquals( kb.Ply, ply ) ) kb.PlayerDetach();
			} );
		}
		return PodsOf( w );
	}
	static Dictionary<IGameEntity, WireKeyboard> PodsOf( WireWorld w ) => (Dictionary<IGameEntity, WireKeyboard>)w.Globals["keyboard_pods"];
	Dictionary<int, int> AllEnums => (Dictionary<int, int>)World.Globals["keyboard_enums"];

	// ---- layouts ----

	static readonly Dictionary<int, object> Normal = BuildNormal();
	static readonly Dictionary<int, object> ShiftDefault = BuildShift();
	static readonly Dictionary<int, object> AmericanNormal = Merge( Normal, new()
	{
		[53] = "[", [54] = "]", [55] = ";", [56] = "'", [57] = "`", [58] = ",", [59] = ".", [60] = "/", [61] = "\\", [62] = "-", [63] = "=",
	} );
	static readonly Dictionary<int, object> AmericanShift = Merge( ShiftDefault, new()
	{
		[1] = ")", [2] = "!", [3] = "@", [4] = "#", [5] = "$", [6] = "%", [7] = "^", [8] = "&", [9] = "*", [10] = "(",
		[53] = "{", [54] = "}", [55] = ":", [56] = "\"", [58] = "<", [59] = ">", [60] = "?", [61] = "|", [62] = "_", [63] = "+",
	} );
	static readonly Dictionary<int, object> BritishNormal = Merge( AmericanNormal, new() { [57] = "`", [61] = "#" } );
	static readonly Dictionary<int, object> BritishShift = Merge( AmericanShift, new() { [3] = "\"", [4] = "£", [56] = "@", [57] = "¬", [61] = "~" } );
	static readonly Dictionary<int, object> BritishCtrl = new() { [5] = "€", [11] = "á", [15] = "é", [19] = "í", [25] = "ó", [31] = "ú" };

	static Dictionary<int, object> Merge( Dictionary<int, object> a, Dictionary<int, object> b )
	{
		var r = new Dictionary<int, object>( a );
		foreach ( var kv in b ) r[kv.Key] = kv.Value;
		return r;
	}

	static Dictionary<int, object> BuildNormal()
	{
		var r = new Dictionary<int, object> { [0] = "" };
		for ( int i = 0; i < 10; i++ ) r[1 + i] = ((char)('0' + i)).ToString();
		for ( int i = 0; i < 26; i++ ) r[11 + i] = ((char)('a' + i)).ToString();
		for ( int i = 0; i < 10; i++ ) r[37 + i] = 128 + i;
		for ( int i = 0; i < 6; i++ ) r[47 + i] = 138 + i;
		r[64] = 10; r[65] = " "; r[66] = 127; r[67] = 9;
		int[] seq = { 144, 145, 0, 146, 147, 148, 149, 150, 151, 152, 153, 154, 155, 156, 157, 158, 159, 160, 161, 162 }; // 68 .. 87, ESCAPE (70) unmapped
		for ( int i = 0; i < seq.Length; i++ ) if ( seq[i] != 0 ) r[68 + i] = seq[i];
		r[88] = 17; r[89] = 19; r[90] = 18; r[91] = 20;
		for ( int i = 0; i < 12; i++ ) r[92 + i] = 163 + i;
		r[104] = 175; r[105] = 176; r[106] = 177;
		return r;
	}

	static Dictionary<int, object> BuildShift()
	{
		var r = new Dictionary<int, object>();
		for ( int i = 0; i < 26; i++ ) r[11 + i] = ((char)('A' + i)).ToString();
		return r;
	}

	static (Dictionary<int, object> Normal, Dictionary<int, Dictionary<int, object>> Mods) Layout( string name )
	{
		if ( name == "British" )
			return (BritishNormal, new() { [KEY_LSHIFT] = BritishShift, [KEY_RSHIFT] = BritishShift, [KEY_LCONTROL] = BritishCtrl });
		return (AmericanNormal, new() { [KEY_LSHIFT] = AmericanShift, [KEY_RSHIFT] = AmericanShift });
	}

	static string Utf8Bytes( int cp ) => WireText.Utf8Char( cp );

	static readonly HashSet<int> Unprintable = BuildUnprintable();
	static HashSet<int> BuildUnprintable()
	{
		var h = new HashSet<int> { 0 };
		for ( int i = 17; i <= 20; i++ ) h.Add( i );
		for ( int i = 127; i <= 177; i++ ) h.Add( i );
		return h;
	}
	static readonly string?[] Convertable = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "/", "*", "-", "+", "\n", "." };

	static string PrintableChar( int key )
	{
		if ( key >= 128 && key <= 143 ) return Convertable[key - 128]!;
		if ( Unprintable.Contains( key ) ) return "";
		if ( key == 13 ) key = 10;
		return Utf8Bytes( key );
	}

	// ---- logic ----

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Kick" )
		{
			var v = (double)value;
			World.Timers.Simple( 0.1, () =>
			{
				if ( !IsValid ) return;
				Locked = v != 0;
				PlayerDetach();
			} );
		}
		else if ( name == "Reset Output String" )
		{
			OutputString = "";
			TriggerOutputs();
		}
	}

	void TriggerOutputs( double? key = null )
	{
		string str = "";
		if ( key != null )
		{
			Out( "Memory", key.Value );
			Out( "OutputChar", PrintableChar( (int)key.Value ) );
		}
		else Out( "OutputChar", "" );

		if ( Ply is { IsValid: true } p )
		{
			Out( "User", WireEntityRef.Of( p ) );
			Out( "InUse", 1.0 );
			str += "In use by: " + p.Nick() + "\n";
		}
		else
		{
			Out( "User", WireEntityRef.Null );
			Out( "InUse", 0.0 );
			str += "Not in use\n";
		}

		var list = new List<object>();
		foreach ( var k in activeKeys.Keys ) list.Add( (double)GetRemappedKey( k ) );
		Out( "ActiveKeys", list );
		Out( "Output", OutputString );

		str += "Lock player controls: " + (Synchronous ? "Yes" : "No") + "\n"
			+ "Automatic buffer clear: " + (AutoBuffer ? "Yes" : "No") + "\n"
			+ "Enter key ASCII output: " + (EnterKeyAscii ? "10 ('\\n')" : "13 ('\\r')");
		SetOverlayText( str );
	}

	public override bool HasReadCell => true;
	public override bool HasWriteCell => true;

	public override double? ReadCell( double address )
	{
		address = Math.Floor( address );
		if ( address >= 0 && address < 32 )
		{
			int a = (int)address;
			if ( a == 0 ) return buffer.Count;
			return a <= buffer.Count ? buffer[a - 1] : 0;
		}
		if ( address >= 32 && address < 256 ) return IsPressedAscii( (int)address - 32 ) ? 1 : 0;
		return 0;
	}

	public override bool WriteCell( double address, double value )
	{
		address = Math.Floor( address );
		if ( address == 0 ) RemoveFromBufferByPosition( 1 );
		else RemoveFromBufferByKey( value );
		return true;
	}

	public void PlayerAttach( IGamePlayer? ply )
	{
		if ( ply == null || !ply.IsValid || (Ply is { IsValid: true }) ) return;
		var byPly = PlayerKb( World );
		if ( byPly.TryGetValue( ply, out var other ) && other.IsValid )
		{
			if ( ReferenceEquals( other, this ) ) return;
			other.PlayerDetach();
		}
		if ( Locked ) return;

		Ply = ply;
		if ( Synchronous ) ply.WireNet( "wire_keyboard_blockinput", true );
		ply.WireNet( "wire_keyboard_activatemessage", true, Pod is { IsValid: true } );
		byPly[ply] = this;

		bufferLookup = new();
		activeKeys.Clear();
		buffer.Clear();
		TriggerOutputs();
	}

	public void PlayerDetach()
	{
		var ply = Ply;
		Ply = null;
		if ( Pod is { IsValid: true } && Pod.GetDriver() is { } drv && ReferenceEquals( drv, ply ) && ply != null )
			ply.ExitVehicle();
		if ( ply is { IsValid: true } )
		{
			ply.WireNet( "wire_keyboard_blockinput", false );
			ply.WireNet( "wire_keyboard_activatemessage", false );
			PlayerKb( World ).Remove( ply );
		}
		TriggerOutputs();
	}

	/// <summary>ENT:Use: only the release of the use key (USE_OFF) attaches; the host calls this once per use.</summary>
	public override void Use( IGamePlayer? activator, IGameEntity? caller )
	{
		if ( Pod is { IsValid: true } )
		{
			activator?.ChatPrint( "This keyboard is linked to a pod. Please use the pod instead." );
			return;
		}
		PlayerAttach( activator );
	}

	protected override void OnRemove()
	{
		UnlinkEnt();
		PlayerDetach();
		base.OnRemove();
	}

	/// <summary>ENT:LinkEnt(pod): must be a vehicle (WireLib.GetClosestRealVehicle is the host's concern).</summary>
	public (bool Ok, string? Error) LinkEnt( IGameEntity? pod )
	{
		if ( pod == null || !pod.IsValid || !pod.IsVehicle() ) return (false, "Must link to a vehicle");
		var pods = Pods( World );
		if ( Pod is { IsValid: true } old ) pods.Remove( old );
		pods[pod] = this;
		Pod = pod;
		return (true, null);
	}

	public bool UnlinkEnt()
	{
		if ( Pod is { IsValid: true } ) Pods( World ).Remove( Pod );
		Pod = null;
		return true;
	}

	void AppendOutputString( int key )
	{
		if ( key == 127 )
		{
			// string.match(s, "()" .. utf8.charpattern .. "$"): drops the last UTF-8 character (a lead byte plus continuation bytes).
			if ( OutputString.Length > 0 )
			{
				int i = OutputString.Length - 1;
				while ( i > 0 && (OutputString[i] & 0xC0) == 0x80 ) i--;
				OutputString = OutputString.Substring( 0, i );
			}
		}
		else OutputString += PrintableChar( key );
		TriggerOutputs();
	}

	int GetRemappedKey( int keyEnum )
	{
		var r = Remapped( keyEnum );
		return r ?? 0;
	}

	int? Remapped( int keyEnum )
	{
		if ( keyEnum == 0 || keyEnum > KEY_LAST ) return 0;
		string layout = Ply is { IsValid: true } p ? p.GetInfo( "wire_keyboard_layout" ) ?? "American" : "American";
		var (normal, mods) = Layout( layout );
		normal.TryGetValue( keyEnum, out var ret );
		foreach ( var kv in activeKeys.OrderBy( k => k.Key ) )
			if ( kv.Value && mods.TryGetValue( kv.Key, out var m ) && m.TryGetValue( keyEnum, out var o ) ) ret = o;
		int? n = null;
		if ( ret is string s ) n = s.Length == 0 ? 0 : Codepoint( s );
		else if ( ret is int i ) n = i;
		if ( !EnterKeyAscii && n == 10 ) n = 13;
		return n;
	}

	static int Codepoint( string s ) => char.IsHighSurrogate( s[0] ) && s.Length > 1 ? char.ConvertToUtf32( s[0], s[1] ) : s[0];

	void KeyPressed( int keyEnum )
	{
		var rk = Remapped( keyEnum );
		if ( rk == null || rk == 0 ) return;
		int key = rk.Value;
		if ( !AllEnums.ContainsKey( key ) ) AllEnums[key] = keyEnum;
		activeKeys[keyEnum] = true;
		PushBuffer( key, keyEnum );
		AppendOutputString( key );
		TriggerOutputs( key );
	}

	void KeyReleased( int keyEnum )
	{
		var rk = Remapped( keyEnum );
		if ( rk == null || rk == 0 ) return;
		activeKeys.Remove( keyEnum );
		if ( AutoBuffer ) RemoveFromBufferByKey( rk.Value );
		TriggerOutputs( 0 );
	}

	bool IsPressedEnum( int keyEnum ) => activeKeys.ContainsKey( keyEnum );
	bool IsPressedAscii( int key ) => AllEnums.TryGetValue( key, out var e ) && IsPressedEnum( e );

	void PushBuffer( int key, int keyEnum )
	{
		buffer.Add( key );
		if ( !bufferLookup.TryGetValue( keyEnum, out var pos ) ) bufferLookup[keyEnum] = pos = new List<int>();
		pos.Add( buffer.Count );
	}

	void RemoveFromBufferByPosition( int bufferpos )
	{
		if ( buffer.Count <= 0 ) return;
		if ( bufferpos >= 1 && bufferpos <= buffer.Count ) buffer.RemoveAt( bufferpos - 1 );
		foreach ( var positions in bufferLookup.Values )
			for ( int k = 0; k < positions.Count; k++ )
				if ( bufferpos < positions[k] ) positions[k]--;
	}

	void RemoveFromBufferByKey( double key )
	{
		if ( key != Math.Floor( key ) || !AllEnums.TryGetValue( (int)key, out var keyEnum ) ) return;
		if ( !bufferLookup.TryGetValue( keyEnum, out var positions ) || positions.Count == 0 ) return;
		int bufferpos = positions[0];
		positions.RemoveAt( 0 );
		RemoveFromBufferByPosition( bufferpos );
	}

	public override bool Think()
	{
		if ( Ply is not { IsValid: true } ply )
		{
			NextThink( World.CurTime + 0.3 );
			return true;
		}
		int leavekey = (int)ply.GetInfoNum( "wire_keyboard_leavekey", KEY_LALT );
		var state = ply.GetKeyState() ?? Array.Empty<int>();
		var stateSet = new HashSet<int>( state );

		foreach ( var k in activeKeys.Keys.ToArray() )
			if ( !stateSet.Contains( k ) ) KeyReleased( k );

		foreach ( var k in state.ToArray() )
		{
			if ( k == leavekey )
			{
				if ( leavekey != KEY_LALT || !IsPressedEnum( KEY_LCONTROL ) ) { PlayerDetach(); break; }
			}
			if ( !IsPressedEnum( k ) ) KeyPressed( k );
		}
		NextThink( World.CurTime );
		return true;
	}

	public void Setup( bool autobuffer, bool sync, bool enterkeyascii )
	{
		AutoBuffer = autobuffer; Synchronous = sync; EnterKeyAscii = enterkeyascii;
		TriggerOutputs();
	}

	public override Dictionary<string, object> Settings => new() { ["AutoBuffer"] = AutoBuffer, ["Synchronous"] = Synchronous, ["EnterKeyAscii"] = EnterKeyAscii };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "AutoBuffer", false ), Flag( s, "Synchronous", false ), Flag( s, "EnterKeyAscii", false ) );
}
