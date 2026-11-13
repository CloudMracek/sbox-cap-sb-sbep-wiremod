using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Cap.Stargate;

/// <summary>What a DHD button press did (the menu is opened by the client that pressed).</summary>
public enum DhdResult { None, Ok, Menu }

/// <summary>
/// DHD (lua/entities/dhd_base/init.lua): the buttons build the address (Entity:PressButton / AddChevron / RemoveChevron), the chevrons of the gate
/// follow them (Sequence:OnButtonChevron), the origin button locks the called gate, the central button dials, closes or (with nothing entered) opens the menu.
/// While a gate dials by other means the DHD shows its chevrons (DHDSetChevron).
/// </summary>
public sealed class SgDhd
{
	public SgGate? Gate;
	public Vec3 Pos;
	public string ClassName = "dhd_sg1";

	// wire inputs (TriggerInput)
	public bool Disabled, ButtonsMode, DisableBtns, DisableMainBut, NoSound, DisMenu, DisRingRotate, HideLetters;

	readonly List<string> addr = new();            // DialledAddress: symbols, "#" and "DIAL"
	double busyUntil = -1, shutdownAt = -1, abortAt = -1;
	bool dialled;
	/// <summary>The click sounds the DHD plays ("press", "lock"); the engine layer plays them where the DHD is.</summary>
	public Action<string>? OnSound;

	public SgDhd( SgGate? gate, Vec3 pos ) { Gate = gate; Pos = pos; }

	double Now => Gate?.Net.Now ?? 0;
	public bool InRange => Gate != null && (Gate.Pos - Pos).Length <= Gate.Net.Cfg.DhdRange;
	public bool Busy { get { Tick(); return Now < busyUntil; } }
	void SetBusy( double d ) => busyUntil = Now + d;
	void Shutdown( double d ) => shutdownAt = Now + d;

	bool IsSg1Dhd => ClassName is "dhd_sg1" or "dhd_infinity" or "dhd_concept" or "dhd_base";

	/// <summary>Timers of the Lua entity (Shutdown, the 20 s without a dial that abort the gate), run lazily.</summary>
	void Tick()
	{
		double now = Now;
		if ( shutdownAt >= 0 && now >= shutdownAt ) { shutdownAt = -1; addr.Clear(); dialled = false; abortAt = -1; }
		if ( abortAt >= 0 && now >= abortAt )
		{
			abortAt = -1;
			if ( Gate is { ButtonMode: true } g ) { g.ButtonUnlock(); g.Abort(); }
			addr.Clear();
		}
	}

	/// <summary>True while the gate dials without the buttons: the address shows what the gate has done (DHDSetChevron).</summary>
	bool Mirroring => Gate is { Active: true, ButtonMode: false, Phase: not 7 } && addr.Count == 0 || Gate is { Active: true, ButtonMode: false, Phase: not 7 } && dialled;

	/// <summary>The ADDRESS string table: pressed buttons, or the chevrons of a running dial ("" for symbols the DHD does not know, inbound).</summary>
	public IReadOnlyList<string> Address
	{
		get
		{
			Tick();
			if ( !Mirroring ) return addr;
			var g = Gate!;
			var l = new List<string>();
			if ( g.Inbound ) { for ( int i = 0; i < g.Chevrons; i++ ) l.Add( "" ); }
			else foreach ( var c in g.Dialled ) l.Add( c.ToString() );
			if ( g.IsOpen ) l.Add( "DIAL" );
			return l;
		}
	}

	/// <summary>Buttons that are lit (skin 1): every named entry of the address.</summary>
	public IEnumerable<string> Lit => Address.Where( a => a.Length > 0 );

	/// <summary>The "Pressed Buttons" output and NWString ADDRESS: Implode(",", DialledAddress).</summary>
	public string AddressText => string.Join( ",", Address );

	/// <summary>Typed symbols without the DIAL button: what the menu and the old API call the entered address.</summary>
	public string Entered => string.Concat( Address.Where( a => a.Length == 1 ) );

	public bool Has( string b ) => Address.Contains( b );

	// ---- AddChevron / RemoveChevron ----

	void AddChevron( string btn, bool nosound, bool lightup, SgGate? gate, bool fail )
	{
		if ( addr.Contains( btn ) ) return;
		abortAt = Now + 20;
		addr.Add( btn );
		if ( lightup && gate != null && btn != "DIAL" ) gate.ButtonChevron( true, addr.Count, btn, fail, DisRingRotate );
		if ( (!fail || btn == "#" || addr.Count == 9 && !addr.Contains( "DIAL" )) && !nosound )
		{
			if ( btn == "DIAL" ) { if ( !fail ) OnSound?.Invoke( "lock" ); }
			else if ( !(ClassName is "dhd_atlantis" or "dhd_city") || !DisRingRotate ) OnSound?.Invoke( "press" );
		}
	}

	void RemoveChevron( string btn, bool lightup, SgGate? gate )
	{
		addr.Remove( btn );
		abortAt = addr.Count > 0 ? Now + 20 : -1;
		gate?.ButtonUnlockIfLocked();
		if ( gate != null && lightup && btn != "DIAL" ) gate.ButtonChevron( false, addr.Count, btn, false, DisRingRotate );
	}

	// ---- buttons mode (the DHD as a plain keyboard, ENT:ButtonMode) ----

	public bool ButtonMode( string btn )
	{
		if ( Busy || !ButtonsMode ) return false;
		if ( Has( btn ) ) RemoveChevron( btn, false, null ); else AddChevron( btn, NoSound, false, null, false );
		return true;
	}

	// ---- PressButton ----

	/// <summary>Entity:PressButton(btn, nolightup, no_menu).</summary>
	public DhdResult PressButton( string btn, bool nolightup = false, bool noMenu = false )
	{
		var e = Gate;
		if ( Busy || Disabled || e == null || !InRange ) return DhdResult.None;
		var cfg = e.Net.Cfg;
		if ( !cfg.DhdCloseIncoming && e.IsOpen && e.Inbound ) return DhdResult.None;
		if ( e.Active && !e.IsOpen && !e.ButtonMode && !e.Locking || e.Status is SgStatus.Opening or SgStatus.Closing ) return DhdResult.None;
		if ( e.Locking ) return DhdResult.None;
		int num = Address.Count;
		if ( (num == 0 || btn != "DIAL") && e.IsOpen ) return DhdResult.None;
		bool nosound = NoSound && noMenu;

		if ( btn == "DIAL" )
		{
			if ( e.IsOpen )
			{
				if ( e.Inbound ) e.Partner?.Abort(); else e.Abort();
				addr.Clear(); dialled = false; SetBusy( 3.0 ); Shutdown( 3.0 );
				return DhdResult.Ok;
			}
			if ( num == 0 )
			{
				if ( !noMenu && !DisMenu && cfg.DhdMenu ) { SetBusy( 0.2 ); return DhdResult.Menu; }
				return DhdResult.None;
			}
		}

		int allowed = !cfg.CanDialGroupsDhd || e.Local ? 6 : 9;
		bool lightup = !nolightup, fail = false, remove = false;
		bool hasHash = addr.Contains( "#" ), inList = addr.Contains( btn );
		bool ok = ((num < allowed || allowed == 6 && num == 6 && btn == "#") && (!hasHash || btn == "#") && (btn != "#" || num >= 6 && num <= 8)) || btn == "DIAL"
			|| inList && (!hasHash || btn == "#");
		if ( !ok ) return DhdResult.None;

		if ( !addr.Contains( "DIAL" ) )
		{
			if ( inList ) { RemoveChevron( btn, lightup, e ); remove = true; }
			else
			{
				if ( btn == "#" || num == 8 || btn == "DIAL" )
				{
					// OnButtCheckStargate with the address as it will be: lock the called gate when it exists and is free
					var symbols = string.Concat( addr.Where( a => a.Length == 1 && a != "#" ) ) + (btn.Length == 1 && btn != "#" ? btn : "");
					bool lockOk = e.ButtonLock( symbols + "#", symbols.Length + 2 );
					if ( btn == "DIAL" ) lockOk = e.Target != null;
					if ( !lockOk ) { fail = true; if ( btn == "DIAL" ) lightup = false; }
				}
				AddChevron( btn, nosound, lightup, e, fail );
			}
		}

		bool ring = !remove && (btn == "#" || num == 8) && !DisRingRotate && cfg.DhdRing && IsSg1Gate( e );
		if ( ring ) SetBusy( 1.5 );
		else if ( btn == "#" || num == 9 ) SetBusy( 1.5 );
		else SetBusy( 0.55 );

		if ( btn == "DIAL" )
		{
			abortAt = -1;
			int count = addr.Count;
			if ( e.ButtonMode && count >= 8 && count <= 10 )
			{
				var typed = string.Concat( addr.Where( a => a.Length == 1 ) );
				if ( e.ButtonOpen( typed ) ) { dialled = true; addr.Clear(); SetBusy( 2.5 ); }
				else { addr.Clear(); SetBusy( 1.5 ); Shutdown( 1.5 ); }
			}
			else
			{
				e.ButtonFail();
				SetBusy( 1.5 ); Shutdown( 1.5 );
			}
		}
		return DhdResult.Ok;
	}

	static bool IsSg1Gate( SgGate g ) => g.Kind is GateKind.Sg1 or GateKind.Infinity or GateKind.Movie;

	// ---- the older single-key API (wire Press Button, the host, tests) ----

	/// <summary>A glyph or the origin button: PressButton. False when nothing happened.</summary>
	public bool Press( char symbol ) => PressButton( symbol.ToString(), false, true ) != DhdResult.None;

	/// <summary>The central button (Enter / +use / the red button of the menu).</summary>
	public bool Dial( bool noMenu = true ) => PressButton( "DIAL", false, noMenu ) != DhdResult.None;
}
