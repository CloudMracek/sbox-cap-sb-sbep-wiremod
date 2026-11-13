using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Entities;

/// <summary>One umsg the HUD indicator sends (HUDIndicatorRegister, ...Factor, ...): the host delivers it to the player.</summary>
public sealed record HudMessage( string Kind, IGamePlayer? Player, object[] Args );

/// <summary>
/// gmod_wire_hudindicator, the server logic: the A input becomes a 0..1 factor between A and B, tints the entity and is
/// reported to the registered players' HUDs (messages are queued in <see cref="Messages"/>; drawing is the client's).
/// </summary>
public class WireHudIndicator : WireDevice
{
	public override string ClassName => "gmod_wire_hudindicator";
	public override string PrintName => "Wire HUD Indicator";
	public override string WireDebugName => "HUD Indicator";
	public override bool WantsThink => true;

	sealed class Registered
	{
		public IGamePlayer Ply = null!;
		public bool HookHideHud, PodOnly;
	}

	public double A, AR, AG, AB, AA, B, BR, BG, BB, BA;
	public string Material = "";
	public bool ShowInHud, HudAddName, AllowHook;
	public string HudDesc = "";
	public double HudShowValue, HudStyle, FullCircleAngle;
	public string PrefixText = "(Hud) Color = ";
	/// <summary>The entity colour (SetColor) the factor produced.</summary>
	public WireColor Color { get; private set; } = new( 255, 255, 255 );
	public IGameEntity? Pod { get; private set; }
	public IGamePlayer? PodPly { get; private set; }
	public readonly List<HudMessage> Messages = new();

	// RegisteredPlayers is keyed by ply:UniqueID(); the session-unique UserID stands in for it.
	readonly Dictionary<int, Registered> registered = new();
	double? prevOutput;
	bool prevHideHud, hasBeenSetup;

	public IEnumerable<IGamePlayer> RegisteredPlayers => registered.Values.Select( r => r.Ply );

	public WireHudIndicator( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "A", "HideHUD" } );
	}

	public void Setup( double a, double ar, double ag, double ab, double aa, double b, double br, double bg, double bb, double ba,
		string material, bool showInHud, string hudDesc, bool hudAddName, double hudShowValue, double hudStyle, bool allowHook, double fullCircleAngle )
	{
		A = a; AR = ar; AG = ag; AB = ab; AA = aa;
		B = b; BR = br; BG = bg; BB = bb; BA = ba;
		Material = material;
		GameEntity?.SetMaterial( material );
		HudSetup( showInHud, hudDesc, hudAddName, hudShowValue, hudStyle, allowHook, fullCircleAngle );
	}

	void HudSetup( bool showInHud, string hudDesc, bool hudAddName, double hudShowValue, double hudStyle, bool allowHook, double fullCircleAngle )
	{
		var ply = GetPlayer();
		if ( !showInHud && ShowInHud )
		{
			if ( ply != null ) UnRegisterPlayer( ply );
		}
		else if ( showInHud )
		{
			if ( hudStyle == 0 && hudShowValue == 0 ) hudShowValue = 1;
			// The settings are stored after the registration in Lua, so the first message carries the previous ones.
			if ( ply != null && !CheckRegister( ply ) ) RegisterPlayer( ply, true );

			if ( hudAddName ) WireName = hudDesc;
			else if ( WireName == hudDesc ) WireName = "";
		}

		ShowInHud = showInHud;
		HudDesc = hudDesc;
		HudAddName = hudAddName;
		HudShowValue = hudShowValue;
		HudStyle = hudStyle;
		AllowHook = allowHook;
		FullCircleAngle = fullCircleAngle;

		PrefixText = allowHook ? "(Hud) Color = " : "(Hud - Locked) Color = ";

		foreach ( var v in registered.Values.ToArray() ) RegisterPlayer( v.Ply, v.HookHideHud );

		if ( !hasBeenSetup )
		{
			TriggerInput( "A", A, null );
			TriggerInput( "HideHUD", 0.0, null );
			prevHideHud = false;
			hasBeenSetup = true;
		}
	}

	void SetupHudStyle( double style, IGamePlayer? rplayer )
	{
		var pl = rplayer ?? GetPlayer();
		if ( style == 2 )
			Messages.Add( new( "HUDIndicatorStylePercent", pl, new object[] { EntIndex, T( AR ) + "|" + T( AG ) + "|" + T( AB ), T( BR ) + "|" + T( BG ) + "|" + T( BB ) } ) );
		else if ( style == 3 )
			Messages.Add( new( "HUDIndicatorStyleFullCircle", pl, new object[] { EntIndex, FullCircleAngle } ) );
	}

	int EntIndex => GameEntity?.EntIndex ?? 0;

	public void RegisterPlayer( IGamePlayer ply, bool hookHideHud, bool podOnly = false )
	{
		var uid = ply.UserID();
		if ( !registered.ContainsKey( uid ) ) registered[uid] = new Registered { Ply = ply, HookHideHud = hookHideHud, PodOnly = podOnly };

		Messages.Add( new( "HUDIndicatorRegister", ply, new object[] { EntIndex, HudDesc, HudShowValue, HudStyle } ) );
		SetupHudStyle( HudStyle, ply );

		prevOutput = null;
		TriggerInput( "A", InN( "A" ), null );
		if ( hookHideHud ) TriggerInput( "HideHUD", InN( "HideHUD" ), null );
	}

	public void UnRegisterPlayer( IGamePlayer ply )
	{
		Messages.Add( new( "HUDIndicatorUnRegister", ply, new object[] { EntIndex } ) );
		registered.Remove( ply.UserID() );
	}

	public bool CheckRegister( IGamePlayer ply ) => registered.ContainsKey( ply.UserID() );

	bool CheckPodOnly( IGamePlayer? ply )
		=> ply is { IsValid: true } && registered.TryGetValue( ply.UserID(), out var r ) && r.PodOnly;

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( name == "A" )
		{
			var factor = Lua.Min( Lua.Max( (v - A) / (B - A), 0 ), 1 );
			ShowOutput( factor, v );

			double C( double x ) => Math.Floor( Lua.Min( Lua.Max( x, 0 ), 255 ) );
			var r = C( (BR - AR) * factor + AR );
			var g = C( (BG - AG) * factor + AG );
			var b = C( (BB - AB) * factor + AB );
			var a = C( (BA - AA) * factor + AA );
			Color = new WireColor( r, g, b, a );
			GameEntity?.SetColor( Color );
		}
		else if ( name == "HideHUD" )
		{
			if ( prevHideHud == (v > 0) ) return;
			prevHideHud = v > 0;
			SendHudInfo( prevHideHud );
		}
	}

	bool Receives( IGamePlayer p, IGamePlayer? owner ) => p != owner || ShowInHud || (PodPly != null && PodPly == owner);

	void ShowOutput( double factor, double value )
	{
		if ( prevOutput != null && factor == prevOutput ) return;
		SetOverlayText( PrefixText + CPrintf.F( factor * 100, 1 ) + "%" );
		prevOutput = factor;

		var pl = GetPlayer();
		foreach ( var (index, r) in registered.ToArray() )
		{
			if ( r.Ply is { IsValid: true } )
			{
				if ( Receives( r.Ply, pl ) )
					Messages.Add( new( "HUDIndicatorFactor", r.Ply, new object[] { EntIndex, factor, value } ) );
			}
			else registered.Remove( index );
		}
	}

	void SendHudInfo( bool hide )
	{
		var pl = GetPlayer();
		foreach ( var (index, r) in registered.ToArray() )
		{
			if ( r.Ply is { IsValid: true } )
			{
				if ( Receives( r.Ply, pl ) )
					Messages.Add( new( "HUDIndicatorHideHUD", r.Ply, new object[] { EntIndex, r.HookHideHud ? hide : false } ) );
			}
			else registered.Remove( index );
		}
	}

	IGamePlayer? DriverOf( IGameEntity pod )
		=> World.Game?.GetAllPlayers().FirstOrDefault( p => p.GetVehicle() == pod );

	/// <summary>ENT:LinkEnt(pod): only vehicles; false plus the reason otherwise.</summary>
	public (bool Ok, string? Error) LinkEnt( IGameEntity? pod )
	{
		if ( pod is not { IsValid: true } || !pod.IsVehicle() ) return (false, "Must link to a vehicle");
		var ply = DriverOf( pod );
		if ( ply != null && !CheckRegister( ply ) )
		{
			RegisterPlayer( ply, false, true );
			prevOutput = null;
			TriggerInput( "A", InN( "A" ), null );
		}
		Pod = pod;
		PodPly = ply;
		return (true, null);
	}

	public void UnlinkEnt()
	{
		var ply = PodPly;
		if ( ply != null && CheckPodOnly( ply ) ) UnRegisterPlayer( ply );
		Pod = null;
		PodPly = null;
	}

	public override bool Think()
	{
		if ( Pod is { IsValid: true } )
		{
			IGamePlayer? ply;
			if ( PodPly is not { IsValid: true } || PodPly.GetVehicle() != Pod ) ply = DriverOf( Pod );
			else ply = PodPly;

			if ( ply != PodPly )
			{
				if ( PodPly != null && CheckPodOnly( PodPly ) ) UnRegisterPlayer( PodPly );
				PodPly = ply;
				if ( PodPly != null && !CheckRegister( PodPly ) )
				{
					RegisterPlayer( PodPly, false, true );
					prevOutput = null;
					TriggerInput( "A", InN( "A" ), null );
				}
			}
		}
		else
		{
			if ( PodPly != null && CheckPodOnly( PodPly ) ) UnRegisterPlayer( PodPly );
			PodPly = null;
		}

		NextThink( World.CurTime + 0.1 );
		return true;
	}

	public override Dictionary<string, object> Settings => new()
	{
		["a"] = A, ["ar"] = AR, ["ag"] = AG, ["ab"] = AB, ["aa"] = AA, ["b"] = B, ["br"] = BR, ["bg"] = BG, ["bb"] = BB, ["ba"] = BA,
		["material"] = Material, ["showinhud"] = ShowInHud, ["huddesc"] = HudDesc, ["hudaddname"] = HudAddName,
		["hudshowvalue"] = HudShowValue, ["hudstyle"] = HudStyle, ["allowhook"] = AllowHook, ["fullcircleangle"] = FullCircleAngle,
	};

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "a", 0 ), Num( s, "ar", 255 ), Num( s, "ag", 0 ), Num( s, "ab", 0 ), Num( s, "aa", 255 ),
			Num( s, "b", 1 ), Num( s, "br", 0 ), Num( s, "bg", 255 ), Num( s, "bb", 0 ), Num( s, "ba", 255 ),
			Str( s, "material", "" ), Flag( s, "showinhud", false ), Str( s, "huddesc", "" ), Flag( s, "hudaddname", false ),
			Num( s, "hudshowvalue", 0 ), Num( s, "hudstyle", 0 ), Flag( s, "allowhook", true ), Num( s, "fullcircleangle", 0 ) );
}
