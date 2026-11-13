using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>gmod_wire_textreceiver: outputs what players say, and flags when it matches given texts or Lua patterns.</summary>
public class WireTextReceiver : WireDevice
{
	public override string ClassName => "gmod_wire_textreceiver";
	public override string PrintName => "Wire Text Receiver";
	public override string WireDebugName => "Text Receiver";

	const string ClkDesc = "Clk (Will output 1 for a single tick after both 'Message' and 'Player' have been updated.)";

	public bool UseLuaPatterns, CaseInsensitive = true;
	public IReadOnlyList<string> Matches { get; private set; } = Array.Empty<string>();
	string patternError = "";

	public WireTextReceiver( WireWorld w ) : base( w )
	{
		World.Hooks.OnPlayerSay( this, ( ply, txt ) => { if ( IsValid ) PlayerSpoke( ply, txt ); } );
		WireLib.CreateOutputs( this, new[] { "Message [STRING]", "Player [ENTITY]", ClkDesc } );
	}

	public void Setup( bool useLuaPatterns, IReadOnlyList<string> matches, bool caseInsensitive )
	{
		var outputs = new List<string> { "Message", "Player", ClkDesc };
		var types = new List<string> { "STRING", "ENTITY", "NORMAL" };

		if ( useLuaPatterns )
		{
			outputs.Add( "PatternError (If there are any errors in your Lua patterns, this string will contain a list of each error message.)" );
			types.Add( "STRING" );
		}

		if ( matches.Count > 0 )
		{
			var txt = "Matches:";
			for ( int i = 1; i <= matches.Count; i++ )
			{
				outputs.Add( "Match " + i );
				types.Add( "NORMAL" );
				txt += "\n" + matches[i - 1];
				if ( useLuaPatterns )
				{
					outputs.Add( "Matches " + i );
					types.Add( "ARRAY" );
				}
			}
			SetOverlayText( txt );
		}
		WireLib.AdjustOutputs( this, outputs, types );

		PlayerSpoke( null, "" ); // Reset outputs

		UseLuaPatterns = useLuaPatterns;
		Matches = matches;
		CaseInsensitive = caseInsensitive;
	}

	protected override void OnRemove() => World.Hooks.RemoveSay( this );

	bool PcallFind( string text, string match )
	{
		if ( UseLuaPatterns )
		{
			try { E2.Lib.StringLib.CheckRegex( text, match ); }
			catch ( WireException e ) { patternError = e.Message; return false; }
		}

		try
		{
			if ( UseLuaPatterns ) return LuaPattern.Find( text, match ) != null;
			return LuaPattern.FindPlain( text, match ) != null;
		}
		catch ( WireException ) { return false; }
	}

	void AddError( string err, int idx ) => patternError += err + " at match nr " + idx + "\n";

	List<object?> PcallMatch( string text, string match, int idx )
	{
		try { E2.Lib.StringLib.CheckRegex( text, match ); }
		catch ( WireException e ) { AddError( e.Message, idx ); return new(); }

		try { return (LuaPattern.Match( text, match ) ?? Array.Empty<object>()).Select( o => (object?)o ).ToList(); }
		catch ( WireException e ) { AddError( e.Message, idx ); return new(); }
	}

	/// <summary>ENT:PlayerSpoke(ply, text): a chat line (null player / "" resets the outputs).</summary>
	public void PlayerSpoke( IGamePlayer? ply, string text )
	{
		Out( "Message", text );
		Out( "Player", ply == null ? WireEntityRef.Null : WireEntityRef.Of( ply ) );

		Out( "Clk", 1.0 );
		World.Timers.Simple( 0, () => { if ( IsValid ) Out( "Clk", 0.0 ); } );

		if ( CaseInsensitive ) text = Lua.Lower( text );

		if ( UseLuaPatterns )
		{
			patternError = "";
			Out( "PatternError", patternError );
		}

		for ( int i = 1; i <= Matches.Count; i++ )
		{
			var match = Matches[i - 1];
			if ( CaseInsensitive ) match = Lua.Lower( match );
			Out( "Match " + i, PcallFind( text, match ) ? 1.0 : 0.0 );

			if ( UseLuaPatterns ) Out( "Matches " + i, PcallMatch( text, match, i ) );
		}

		if ( UseLuaPatterns ) Out( "PatternError", patternError.Length > 0 ? patternError.Substring( 0, patternError.Length - 1 ) : "" );
	}

	public override Dictionary<string, object> Settings => new()
	{
		["UseLuaPatterns"] = UseLuaPatterns, ["Matches"] = string.Join( "\n", Matches ), ["CaseInsensitive"] = CaseInsensitive,
	};
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		var m = Str( s, "Matches", "" );
		Setup( Flag( s, "UseLuaPatterns", false ), m.Length == 0 ? Array.Empty<string>() : m.Split( '\n' ), Flag( s, "CaseInsensitive", true ) );
	}
}

/// <summary>gmod_wire_textentry: opens a text prompt on a player's screen and outputs what they enter.</summary>
public class WireTextEntry : WireDevice
{
	public override string ClassName => "gmod_wire_textentry";
	public override string PrintName => "Text Entry (Wire)";
	public override string WireDebugName => "Text Entry";

	public double Hold;
	public bool DisableUse;
	public bool BlockInput { get; private set; }
	public IGamePlayer? User { get; private set; }
	public IGameEntity? Vehicle { get; private set; }
	double nextPrompt;
	/// <summary>The prompt shown to / hidden from players, for the host to deliver (wire_textentry_show / wire_textentry_kick).</summary>
	public event Action<IGamePlayer>? PromptShown, PromptKicked;

	public WireTextEntry( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[]
		{
			"Block Input (When set to a non-zero value, blocks any further inputs.)",
			"Prompt (When set to a non-zero value, opens the prompt popup for the driver of the linked vehicle.\nIf no vehicle is linked, opens the prompt for the owner of this entity instead.)",
		} );
		WireLib.CreateOutputs( this, new[] { "In Use", "Text [STRING]", "User [ENTITY]", "Entered (Set to 1 for a bit when text is successfully entered)" } );
		World.Hooks.OnLeaveVehicle( this, ( ply, veh ) =>
		{
			if ( IsValid && Vehicle == veh && User is { IsValid: true } && User == ply ) Unprompt( true );
		} );
		UpdateOverlay();
	}

	double HoldClamped => Lua.Max( Hold, 0 );
	string HoldTimerName => "wire_textentry_" + (GameEntity?.EntIndex ?? 0);

	void UpdateOverlay()
	{
		var hold = Math.Floor( HoldClamped * 10 + 0.5 ) / 10;
		var txt = "Hold Length: " + (hold > 0 ? T( hold ) : "Forever");

		if ( BlockInput ) txt += "\nBlocking Input";
		else if ( User is { IsValid: true } ) txt += "\nIn use by: " + User.Nick();

		if ( DisableUse ) txt += "\nUse disabled";

		SetOverlayText( txt );
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( name == "Block Input" )
		{
			BlockInput = v != 0;
			UpdateOverlay();
			if ( User is { IsValid: true } ) Unprompt( true );
		}
		else if ( name == "Prompt" )
		{
			if ( v != 0 ) Prompt();
		}
	}

	public (bool Ok, string? Error) UnlinkEnt( IGameEntity? ent )
	{
		if ( ent is not { IsValid: true } ) return (false, "Invalid entity specified");
		Vehicle = null;
		return (true, null);
	}

	public (bool Ok, string? Error) LinkEnt( IGameEntity? ent )
	{
		if ( ent is not { IsValid: true } ) return (false, "Invalid entity specified");
		if ( !ent.IsVehicle() ) return (false, "Entity must be a vehicle");
		Vehicle = ent;
		return (true, null);
	}

	public void ClearEntities() => UnlinkEnt( Vehicle );

	protected override void OnRemove()
	{
		World.Hooks.RemoveLeave( this );
		World.Timers.Remove( HoldTimerName );
		Unprompt( true );
	}

	/// <summary>The "wire_textentry_action" net message: the player confirmed (<paramref name="ok"/>) or cancelled the prompt.</summary>
	public void Action( IGamePlayer ply, bool ok, string text )
	{
		if ( !IsValid || ply is not { IsValid: true } || ply != User ) return;

		Unprompt(); // in all cases, make text entry available for use again

		if ( ok && !BlockInput ) OnTextEntered( text );

		UpdateOverlay();
	}

	void OnTextEntered( string text )
	{
		Out( "Text", text );
		Out( "Entered", 1.0 );
		Out( "Entered", 0.0 );

		var name = HoldTimerName;
		World.Timers.Remove( name );
		if ( HoldClamped > 0 )
		{
			World.Timers.Create( name, HoldClamped, 1, () =>
			{
				if ( !IsValid ) return;
				Out( "User", WireEntityRef.Null );
				Out( "Text", "" );
			} );
		}
	}

	/// <summary>ENT:Prompt(ply): for the driver of the linked vehicle, else the owner when no player is given.</summary>
	public void Prompt( IGamePlayer? ply = null )
	{
		if ( ply != null )
		{
			if ( World.CurTime < nextPrompt ) return; // anti spam
			nextPrompt = World.CurTime + 0.1;

			if ( BlockInput || User is { IsValid: true } )
			{
				ply.AddNotify( "That text entry is not accepting input right now!", 1, 5 );
				return;
			}

			User = ply;

			Out( "User", WireEntityRef.Of( ply ) );
			Out( "In Use", 1.0 );

			World.Timers.Remove( HoldTimerName );

			PromptShown?.Invoke( ply );

			UpdateOverlay();
		}
		else if ( Vehicle is { IsValid: true } && Vehicle.GetDriver() is { IsValid: true } driver ) Prompt( driver as IGamePlayer );
		else Prompt( GetPlayer() );
	}

	public void Unprompt( bool kickUser = false )
	{
		if ( User is { IsValid: true } u && kickUser ) PromptKicked?.Invoke( u );

		World.Timers.Remove( HoldTimerName );

		User = null;
		Out( "In Use", 0.0 );
		UpdateOverlay();
	}

	public override void Use( IGamePlayer? ply, IGameEntity? caller )
	{
		if ( DisableUse || ply is not { IsValid: true } ) return;
		Prompt( ply );
	}

	public void Setup( double? hold, bool? disableUse )
	{
		if ( hold != null ) Hold = Lua.Max( hold.Value, 0 );
		if ( disableUse != null ) DisableUse = disableUse.Value;
		UpdateOverlay();
	}

	public override Dictionary<string, object> Settings => new() { ["hold"] = Hold, ["disableuse"] = DisableUse };
	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "hold", 0 ), Flag( s, "disableuse", false ) );
}
