using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_target_finder: scans a sphere for matching entities and offers the nearest as numbered targets.</summary>
public class WireTargetFinder : WireDevice, IBeacon
{
	public override string ClassName => "gmod_wire_target_finder";
	public override string PrintName => "Wire Target Finder";
	public override string WireDebugName => "Target Finder";

	public double MaxRange = 10, MinRange = 1;
	public bool TargetPlayer, NoTargetOwner, NoTargetOwnersStuff, TargetNPC, TargetBeacon, TargetHoverballs, TargetThrusters, TargetProps, TargetVehicles;
	public bool ColorCheck, ColorTarget, CaseSen, TargetRPGs, CheckBuddyList, OnBuddyList, PaintTarget;
	public string? NPCName, PropModel, PlayerName, EntFil;
	public string SteamName = "";
	public double PcolR, PcolG, PcolB, PcolA;
	public int MaxTargets = 1, MaxBogeys = 1;
	double? maxtargetsSetting, maxbogeysSetting;

	readonly Dictionary<int, IGameEntity?> selected = new();
	readonly Dictionary<int, int> selectedSel = new();
	List<IGameEntity> bogeys = new();
	Dictionary<int, bool> inRange = new();
	HashSet<int>? ignored;
	/// <summary>self.WireTargetOldColor: one slot for all channels, as in the Lua.</summary>
	WireColor? oldColor;

	public IReadOnlyList<IGameEntity?> SelectedTargets => Enumerable.Range( 1, MaxTargets ).Select( i => selected.TryGetValue( i, out var e ) ? e : null ).ToList();

	public WireTargetFinder( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Hold", "Ignore [ARRAY]" } );
		WireLib.CreateOutputs( this, new[] { "Out [ENTITY]" } );
	}

	static string? Str( IReadOnlyDictionary<string, object> s, string k ) => s.TryGetValue( k, out var v ) ? v as string : null;

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
	{
		SteamName = Str( s, "steamname" ) ?? "";
		Setup( s.ContainsKey( "range" ) ? Num( s, "range", 10 ) : null, Flag( s, "players", false ), Flag( s, "npcs", false ), Str( s, "npcname" ),
			Flag( s, "beacons", false ), Flag( s, "hoverballs", false ), Flag( s, "thrusters", false ), Flag( s, "props", false ), Str( s, "propmodel" ),
			Flag( s, "vehicles", false ), Str( s, "playername" ), Flag( s, "casesen", false ), Flag( s, "rpgs", false ), Flag( s, "painttarget", false ),
			s.ContainsKey( "minrange" ) ? Num( s, "minrange", 1 ) : null, s.ContainsKey( "maxtargets" ) ? Num( s, "maxtargets", 1 ) : null,
			s.ContainsKey( "maxbogeys" ) ? Num( s, "maxbogeys", 1 ) : null, Flag( s, "notargetowner", false ), Str( s, "entity" ),
			Flag( s, "notownersstuff", false ), SteamName, Flag( s, "colorcheck", false ), Flag( s, "colortarget", false ),
			Num( s, "pcolR", 0 ), Num( s, "pcolG", 0 ), Num( s, "pcolB", 0 ), Num( s, "pcolA", 0 ), Flag( s, "checkbuddylist", false ), Flag( s, "onbuddylist", false ) );
	}

	public override Dictionary<string, object> Settings
	{
		get
		{
			var d = new Dictionary<string, object>
			{
				["range"] = MaxRange, ["players"] = TargetPlayer, ["npcs"] = TargetNPC, ["beacons"] = TargetBeacon, ["hoverballs"] = TargetHoverballs,
				["thrusters"] = TargetThrusters, ["props"] = TargetProps, ["vehicles"] = TargetVehicles, ["casesen"] = CaseSen, ["rpgs"] = TargetRPGs,
				["painttarget"] = PaintTarget, ["minrange"] = MinRange, ["maxtargets"] = MaxTargets, ["maxbogeys"] = MaxBogeys, ["notargetowner"] = NoTargetOwner,
				["notownersstuff"] = NoTargetOwnersStuff, ["steamname"] = SteamName, ["colorcheck"] = ColorCheck, ["colortarget"] = ColorTarget,
				["pcolR"] = PcolR, ["pcolG"] = PcolG, ["pcolB"] = PcolB, ["pcolA"] = PcolA, ["checkbuddylist"] = CheckBuddyList, ["onbuddylist"] = OnBuddyList,
			};
			if ( NPCName != null ) d["npcname"] = NPCName;
			if ( PropModel != null ) d["propmodel"] = PropModel;
			if ( PlayerName != null ) d["playername"] = PlayerName;
			if ( EntFil != null ) d["entity"] = EntFil;
			return d;
		}
	}

	public void Setup( double? maxrange, bool players, bool npcs, string? npcname, bool beacons, bool hoverballs, bool thrusters, bool props, string? propmodel,
		bool vehicles, string? playername, bool casesen, bool rpgs, bool painttarget, double? minrange, double? maxtargets, double? maxbogeys, bool notargetowner,
		string? entity, bool notownersstuff, string steamidfilter, bool colorcheck, bool colortarget, double pcolR, double pcolG, double pcolB, double pcolA,
		bool checkbuddylist, bool onbuddylist )
	{
		MaxRange = maxrange ?? 10;
		MinRange = minrange ?? 1;
		TargetPlayer = players; NoTargetOwner = notargetowner; NoTargetOwnersStuff = notownersstuff; TargetNPC = npcs; NPCName = npcname;
		TargetBeacon = beacons; TargetHoverballs = hoverballs; TargetThrusters = thrusters; TargetProps = props; PropModel = propmodel;
		TargetVehicles = vehicles; PlayerName = playername; SteamName = steamidfilter; ColorCheck = colorcheck; ColorTarget = colortarget;
		PcolR = pcolR; PcolG = pcolG; PcolB = pcolB; PcolA = pcolA; CaseSen = casesen; TargetRPGs = rpgs; EntFil = entity;
		CheckBuddyList = checkbuddylist; OnBuddyList = onbuddylist; PaintTarget = painttarget;
		maxtargetsSetting = maxtargets; maxbogeysSetting = maxbogeys;

		var game = World.Game;
		MaxTargets = (int)Math.Floor( Math.Clamp( maxtargets ?? 1, 1, game?.GetCvarNumber( "wire_target_finders_maxtargets", 10 ) ?? 10 ) );
		MaxBogeys = (int)Math.Floor( Math.Clamp( maxbogeys ?? 1, MaxTargets, Math.Max( MaxTargets, game?.GetCvarNumber( "wire_target_finders_maxbogeys", 30 ) ?? 30 ) ) );

		foreach ( var e in selected.Values.ToList() ) Paint( e, false ); // unpaint before clearing
		selected.Clear();
		selectedSel.Clear();

		var outs = new List<string>();
		for ( int i = 1; i <= MaxTargets; i++ ) { outs.Add( i.ToString() ); outs.Add( i + "_Ent [ENTITY]" ); }
		WireLib.AdjustOutputs( this, outs );

		var ins = new List<string>();
		for ( int i = 1; i <= MaxTargets; i++ ) { ins.Add( i + "-NextTarget" ); ins.Add( i + "-HoldTarget" ); }
		ins.Add( "Hold" );
		ins.Add( "Ignore [ARRAY]" );
		WireLib.AdjustInputs( this, ins );
		UpdateOverlay();
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		if ( name == "Ignore" )
		{
			ignored = new HashSet<int>();
			foreach ( var o in (List<object>)value )
				if ( (o as WireEntityRef)?.Target is IGameEntity e ) ignored.Add( e.EntIndex );
			return;
		}
		if ( name == "Hold" ) { UpdateOverlay(); return; }
		if ( name.EndsWith( "-NextTarget" ) && int.TryParse( name.AsSpan( 0, name.Length - "-NextTarget".Length ), out var ch ) && ch >= 1 && ch <= MaxTargets && (double)value > 0 )
			SelectorNext( ch );
	}

	int? SrcChannel( Gmod.Entity? sensor )
	{
		int? ch = 1;
		if ( sensor?.Inputs?.GetValueOrDefault( "Target" ) is Dictionary<string, object?> t && t.GetValueOrDefault( "SrcId" ) is { } srcId )
		{
			var n = Lua.ToNumber( srcId );
			ch = n != null && n == Math.Floor( n.Value ) ? (int)n.Value : null;
		}
		return ch;
	}

	Vec3 BeaconLookup( Gmod.Entity? sensor, Func<IGameEntity, Vec3> of, Func<Gmod.Entity?, Vec3> fallback )
	{
		var me = sensor;
		if ( SrcChannel( sensor ) is int ch && selected.TryGetValue( ch, out var sel ) && sel != null )
		{
			if ( !sel.IsValid )
			{
				selected.Remove( ch );
				Out( ch.ToString(), 0.0 );
				return fallback( me );
			}
			return of( sel );
		}
		return fallback( me );
	}

	public Vec3 GetBeaconPos( Gmod.Entity? sensor ) => BeaconLookup( sensor, e => e.GetPos(), e => e?.GetPos() ?? default );
	public Vec3 GetBeaconVelocity( Gmod.Entity? sensor ) => BeaconLookup( sensor, e => e.GetVelocity(), e => e?.GetVelocity() ?? default );

	void SelectorNext( int ch )
	{
		if ( bogeys.Count == 0 ) return;
		if ( !selectedSel.TryGetValue( ch, out var sel ) ) sel = 1;
		if ( sel > bogeys.Count ) sel = 1;
		selected.TryGetValue( ch, out var target );
		if ( target is { IsValid: true } )
		{
			if ( PaintTarget ) Paint( target, false );
			bogeys.Add( target ); // put the old target back
			var next = bogeys[sel - 1];
			bogeys.RemoveAt( sel - 1 );
			selected[ch] = next;
			if ( PaintTarget ) Paint( next, true );
		}
		else
		{
			var next = bogeys[sel - 1];
			bogeys.RemoveAt( sel - 1 );
			selected[ch] = next;
			if ( PaintTarget ) Paint( next, true );
		}
		selectedSel[ch] = sel + 1;
		Inputs![ch + "-HoldTarget"].Value = 1.0; // hold the channel so the next scan keeps it
		Out( ch.ToString(), 1.0 );
		Out( ch + "_Ent", WireEntityRef.Of( selected[ch] ) );
		UpdateOverlay();
	}

	bool FindColor( IGameEntity contact )
	{
		if ( !ColorCheck ) return true;
		var c = contact.GetColor();
		return c.R == PcolR && c.G == PcolG && c.B == PcolB && c.A == PcolA ? ColorTarget : !ColorTarget;
	}

	bool CheckTheBuddyList( IGameEntity ply )
	{
		if ( !CheckBuddyList ) return true;
		var owner = Ply;
		if ( owner is not { IsValid: true } ) return false;
		var friends = owner.CPPIGetFriends();
		if ( friends == null ) return true; // no prop protection (CPPI) on the host: the Lua returns true without it
		return friends.Any( f => f.EntIndex == ply.EntIndex ) ? OnBuddyList : !OnBuddyList;
	}

	/// <summary>isOneOf: a comma / space separated list of values; "" matches anything, a missing list nothing.</summary>
	static bool IsOneOf( string? value, string? values, bool caseSensitive )
	{
		if ( value == null || values == null ) return false;
		if ( values == "" ) return true;
		if ( !caseSensitive ) { value = Lua.Lower( value ); values = Lua.Lower( values ); }
		foreach ( var possible in values.Split( new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries ) )
			if ( possible == value ) return true;
		return false;
	}

	bool CheckPlayers( IGameEntity contact )
	{
		if ( NoTargetOwner && Ply?.EntIndex == contact.EntIndex ) return false;
		var name = contact is IGamePlayer p ? p.Nick() : contact.GetName();
		if ( !IsOneOf( name, PlayerName, CaseSen ) ) return false;
		if ( SteamName.Trim() != "" && contact is IGamePlayer pl )
			if ( !(IsOneOf( pl.SteamID(), SteamName, CaseSen ) || IsOneOf( pl.SteamID64(), SteamName, CaseSen )) ) return false;
		return FindColor( contact ) && CheckTheBuddyList( contact );
	}

	public override bool WantsThink => true;
	public override bool Think()
	{
		var self = GameEntity;
		if ( self != null && !(Inputs!.TryGetValue( "Hold", out var hold ) && (double)hold.Value > 0) )
		{
			var found = new Dictionary<double, IGameEntity>();
			var dists = new List<double>();
			var pos = self.GetPos();
			var owner = Ply;
			foreach ( var contact in World.Game!.FindInSphere( pos, MaxRange ) )
			{
				var cls = contact.ClassName;
				if ( ignored != null && ignored.Contains( contact.EntIndex ) ) continue;
				bool ownerOk = !NoTargetOwnersStuff || cls == "player" || !SameOwner( contact.GetPlayer(), owner );
				if ( !ownerOk ) continue;
				bool match =
					(TargetNPC && contact.IsNPC() && IsOneOf( cls, NPCName, false ))
					|| (TargetPlayer && cls == "player" && CheckPlayers( contact ))
					|| (TargetBeacon && cls == "gmod_wire_locator")
					|| (TargetRPGs && cls == "rpg_missile")
					|| (TargetHoverballs && (cls == "gmod_hoverball" || cls == "gmod_wire_hoverball"))
					|| (TargetThrusters && (cls == "gmod_thruster" || cls == "gmod_wire_thruster" || cls == "gmod_wire_vectorthruster"))
					|| (TargetProps && cls == "prop_physics" && IsOneOf( contact.GetModel(), PropModel, false ))
					|| (TargetVehicles && contact.IsVehicle())
					|| (EntFil != "" && IsOneOf( cls, EntFil, false ));
				if ( !match ) continue;
				double dist = SourceMath.Distance( contact.GetPos(), pos );
				if ( dist >= MinRange )
				{
					found[dist] = contact; // keyed by distance: equal distances overwrite each other
					dists.Add( dist );
				}
			}
			bogeys = new List<IGameEntity>();
			inRange = new Dictionary<int, bool>();
			dists.Sort();
			int k = 1;
			for ( int i = 0; i < dists.Count; i++ )
			{
				if ( !IsTargeted( found[dists[i]], i + 1 ) )
				{
					bogeys.Add( found[dists[i]] );
					k++;
					if ( k > MaxBogeys ) break;
				}
			}
			for ( int i = 1; i <= MaxTargets; i++ )
			{
				if ( IsOnHold( i ) ) inRange[i] = true;
				selected.TryGetValue( i, out var cur );
				if ( !(inRange.TryGetValue( i, out var r ) && r) || cur == null || !cur.IsValid )
				{
					if ( PaintTarget ) Paint( cur, false );
					if ( bogeys.Count > 0 )
					{
						var next = bogeys[0];
						bogeys.RemoveAt( 0 );
						selected[i] = next;
						if ( PaintTarget ) Paint( next, true );
						Out( i.ToString(), 1.0 );
						Out( i + "_Ent", WireEntityRef.Of( next ) );
					}
					else
					{
						selected.Remove( i );
						Out( i.ToString(), 0.0 );
						Out( i + "_Ent", WireEntityRef.Null );
					}
				}
			}
			UpdateOverlay();
		}
		NextThink( World.CurTime + 1 );
		return true;
	}

	static bool SameOwner( IGamePlayer? a, IGamePlayer? b ) => a == null || b == null ? a == null && b == null : a.EntIndex == b.EntIndex;

	bool IsTargeted( IGameEntity bogey, int bogeyNum )
	{
		for ( int i = 1; i <= MaxTargets; i++ )
		{
			if ( !selected.TryGetValue( i, out var target ) || target == null || target.EntIndex != bogey.EntIndex ) continue;
			if ( Inputs!.TryGetValue( i + "-HoldTarget", out var h ) && (double)h.Value > 0 )
			{
				inRange[i] = true;
				return true;
			}
			if ( bogeyNum > MaxTargets )
			{
				selected.Remove( i );
				if ( PaintTarget ) Paint( bogey, false );
				return false;
			}
			inRange[i] = true;
			return true;
		}
		return false;
	}

	bool IsOnHold( int ch ) => Inputs!.TryGetValue( ch + "-HoldTarget", out var h ) && (double)h.Value > 0;

	void Paint( IGameEntity? tt, bool targeted )
	{
		var ply = Ply;
		if ( tt is not { IsValid: true } || ply is not { IsValid: true } || !World.Game!.CanTool( ply, tt, "colour" ) ) return;
		if ( targeted )
		{
			oldColor = tt.GetColor();
			tt.SetColor( new WireColor( 255, 0, 0 ) );
		}
		else
		{
			var color = tt.GetColor();
			// do not change the colour back if the target's colour changed in the meantime
			if ( color.R != 255 || color.G != 0 || color.B != 0 || color.A != 255 ) oldColor = color;
			oldColor ??= new WireColor( 255, 255, 255 );
			tt.SetColor( oldColor.Value );
		}
	}

	/// <summary>ENT:PrepareOverlayData; refreshed on every change here, as the host has no overlay request hook.</summary>
	void UpdateOverlay()
	{
		var txt = selected.TryGetValue( 1, out var s1 ) && s1 != null ? "Target Acquired" : "No Target";
		if ( Inputs != null && Inputs.TryGetValue( "Hold", out var h ) && (double)h.Value > 0 ) txt += " - Locked";
		SetOverlayText( txt );
	}

	protected override void OnRemove()
	{
		if ( PaintTarget ) foreach ( var e in selected.Values.ToList() ) Paint( e, false );
	}
}
