using System;
using System.Collections.Generic;

namespace Wire.Entities;

/// <summary>gmod_wire_keypad: a code lock; a player types a number with the 1..9 keys and OK (11) or ABORT (10).</summary>
public class WireKeypad : WireDevice
{
	public override string ClassName => "gmod_wire_keypad";
	public override string PrintName => "Wire Keypad";

	/// <summary>The util.CRC of the code (a decimal string); null while never set up (key presses are ignored).</summary>
	public string? Password;
	public bool Secure;
	/// <summary>The "DisplayText" network var: "y" granted, "n" denied, else the typed digits (or stars).</summary>
	public string DisplayText { get; private set; } = "";
	/// <summary>CurrentNum: the typed number, -1 while the verdict is shown.</summary>
	public double CurrentNum { get; private set; }

	public WireKeypad( WireWorld w ) : base( w ) => WireLib.CreateOutputs( this, new[] { "Valid", "Invalid" } );

	public void Setup( string password, bool secure ) { Password = password; Secure = secure; }

	/// <summary>The "wire_keypad" net message handler: <paramref name="ply"/> pressed <paramref name="key"/> (0..15).</summary>
	public void Press( IGamePlayer ply, int key )
	{
		if ( Password == null || !IsValid ) return;
		if ( CurrentNum == -1 ) return; // Display still shows ACCESS from a past success
		var ent = GameEntity;
		if ( ent != null && (ply.GetShootPos() - ent.GetPos()).Length > 64 ) return;

		if ( key == 10 )
		{
			DisplayText = "";
			Sound( "buttons/button14.wav" );
			CurrentNum = 0;
		}
		else if ( key == 11 || CurrentNum > 999 )
		{
			bool access = Password == E2.Lib.Hashes.Crc( T( CurrentNum ) );
			if ( access )
			{
				Out( "Valid", 1.0 );
				DisplayText = "y";
				Sound( "buttons/button9.wav" );
			}
			else
			{
				Out( "Invalid", 1.0 );
				DisplayText = "n";
				Sound( "buttons/button8.wav" );
			}

			CurrentNum = -1;

			World.Timers.Simple( 2, () =>
			{
				if ( !IsValid ) return;
				DisplayText = "";
				CurrentNum = 0;
				Out( access ? "Valid" : "Invalid", 0.0 );
			} );
		}
		else
		{
			CurrentNum = CurrentNum * 10 + key;
			DisplayText = Secure ? new string( '*', T( CurrentNum ).Length ) : T( CurrentNum );
			Sound( "buttons/button15.wav" );
		}
	}

	void Sound( string path ) => GameEntity?.EmitSound( path, 75, null, null );

	public override Dictionary<string, object> Settings => new() { ["Password"] = Password ?? "", ["Secure"] = Secure };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		var p = Str( s, "Password", "" );
		Setup( p, Flag( s, "Secure", false ) );
		if ( p == "" ) Password = null;
	}
}
