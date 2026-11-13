using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/hologram.lua: non-solid "gmod_wire_hologram" entities owned by a chip. The repository (E2HoloRepo), the
/// per-player counts and the block list are kept per world in <see cref="WireWorld.Globals"/>; a chip's own holograms
/// (self.data.holos) and spawn limiter (self.data.holo) are in its <see cref="E2Context.Data"/>.
/// <para>
/// The client effects (scale, bone scale, clips, per-player visibility, player colour) are net messages in GMod,
/// collected in queues and sent 0.1s after the chip ran. Here there is no client: each change that the queue would
/// have recorded is handed to the entity (<see cref="IGameEntity.HoloSetScale"/> and friends) at once, so the queue,
/// its flush timer and the PlayerInitialSpawn resend have no counterpart.
/// </para>
/// </summary>
public static class HologramLib
{
	// ---- the wire_holograms_* convars ----
	public static int MaxHolos = 250, SpawnAmount = 15, BurstAmount = 80, BurstDelay = 10, MaxClips = 5, ModelAny = 0, SizeMax = 50;

	const int EF_BONEMERGE = 1, EF_BONEMERGE_FASTCULL = 128;

	// Insertion order stands in for Lua's unspecified pairs() order (holoModelList).
	static readonly (string Key, string Value)[] ModelEntries =
	{
		("cone","cone"),("cplane","cplane"),("cube","cube"),("cylinder","cylinder"),("hq_cone","hq_cone"),
		("hq_cylinder","hq_cylinder"),("hq_dome","hq_dome"),("hq_hdome","hq_hdome"),("hq_hdome_thick","hq_hdome_thick"),
		("hq_hdome_thin","hq_hdome_thin"),("hq_icosphere","hq_icosphere"),("hq_sphere","hq_sphere"),("hq_torus","hq_torus"),
		("hq_torus_thick","hq_torus_thick"),("hq_torus_thin","hq_torus_thin"),("hq_torus_oldsize","hq_torus_oldsize"),
		("hq_tube","hq_tube"),("hq_tube_thick","hq_tube_thick"),("hq_tube_thin","hq_tube_thin"),("hq_stube","hq_stube"),
		("hq_stube_thick","hq_stube_thick"),("hq_stube_thin","hq_stube_thin"),("icosphere","icosphere"),
		("icosphere2","icosphere2"),("icosphere3","icosphere3"),("plane","plane"),("prism","prism"),("pyramid","pyramid"),
		("sphere","sphere"),("sphere2","sphere2"),("sphere3","sphere3"),("tetra","tetra"),("torus","torus"),
		("torus2","torus2"),("torus3","torus3"),
		("rcube","rcube"),("rcube_thick","rcube_thick"),("rcube_thin","rcube_thin"),("hq_rcube","hq_rcube"),
		("hq_rcube_thick","hq_rcube_thick"),("hq_rcube_thin","hq_rcube_thin"),("rcylinder","rcylinder"),
		("rcylinder_thick","rcylinder_thick"),("rcylinder_thin","rcylinder_thin"),("hq_rcylinder","hq_rcylinder"),
		("hq_rcylinder_thick","hq_rcylinder_thick"),("hq_rcylinder_thin","hq_rcylinder_thin"),("hq_cubinder","hq_cubinder"),
		("hexagon","hexagon"),("octagon","octagon"),("right_prism","right_prism"),
		// Removed models with their replacements
		("dome","hq_dome"),("dome2","hq_hdome"),("hqcone","hq_cone"),("hqcylinder","hq_cylinder"),("hqcylinder2","hq_cylinder"),
		("hqicosphere","hq_icosphere"),("hqicosphere2","hq_icosphere"),("hqsphere","hq_sphere"),("hqsphere2","hq_sphere"),
		("hqtorus","hq_torus_oldsize"),("hqtorus2","hq_torus_oldsize"),
		// HQ models with their short names
		("hqhdome","hq_hdome"),("hqhdome2","hq_hdome_thin"),("hqhdome3","hq_hdome_thick"),("hqtorus3","hq_torus_thick"),
		("hqtube","hq_tube"),("hqtube2","hq_tube_thin"),("hqtube3","hq_tube_thick"),("hqstube","hq_stube"),
		("hqstube2","hq_stube_thin"),("hqstube3","hq_stube_thick"),("hqrcube","hq_rcube"),("hqrcube2","hq_rcube_thick"),
		("hqrcube3","hq_rcube_thin"),("hqrcylinder","hq_rcylinder"),("hqrcylinder2","hq_rcylinder_thin"),
		("hqrcylinder3","hq_rcylinder_thick"),("hqcubinder","hq_cubinder"),
	};

	static readonly Dictionary<string, string> ModelList = BuildModelList();
	static readonly HashSet<string> PathLookup = BuildPathLookup();

	static Dictionary<string, string> BuildModelList()
	{
		var d = new Dictionary<string, string>();
		foreach ( var (k, v) in ModelEntries ) d[k] = v;
		return d;
	}

	static string ModelPath( string name ) => "models/holograms/" + name + ".mdl";

	static HashSet<string> BuildPathLookup()
	{
		var h = new HashSet<string>();
		foreach ( var (_, v) in ModelEntries ) h.Add( ModelPath( v ) );
		return h;
	}

	// ---- state ----

	sealed class Clip { public bool Enabled; public Vec3 Origin, Normal; public int LocalEnt; }

	sealed class Holo
	{
		public IGameEntity? Ent;
		public E2Context? Owner;
		public Vec3? Scale;
		public Dictionary<int, Vec3>? BoneScale;
		public Dictionary<double, Clip>? Clips;
		public Dictionary<IGamePlayer, bool>? Visible;
	}

	/// <summary>E2HoloRepo[uid]: the global holos by positive key, and the chips' local holos.</summary>
	sealed class Rep
	{
		public Dictionary<long, Holo> Global = new();
		public List<Holo> Local = new();
	}

	sealed class Store
	{
		public Dictionary<string, Rep> Repo = new();
		public Dictionary<string, int> Amount = new();
		public HashSet<string> Block = new();
	}

	sealed class SpawnState { public double NextSpawn, NextBurst; public int Remaining; }

	static Store St( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "hologram", out var o ) ) w.Globals["hologram"] = o = new Store();
		return (Store)o;
	}

	static Dictionary<long, Holo> Holos( E2Context s ) => (Dictionary<long, Holo>)s.Data["holos"]!;
	static SpawnState Spawn( E2Context s ) => (SpawnState)s.Data["holo"]!;
	static string Uid( E2Context s ) => GlobalVarsLib.Uid( s );
	static double N( object? v ) => (double)v!;
	static string Str( object? v ) => (string)v!;
	static Vec3 V( object? v ) => (Vec3)v!;
	static Ang A( object? v ) => (Ang)v!;
	static bool CheckOwner( E2Context s ) => Valid( Player( s ) );

	static Rep RepOf( WireWorld w, string uid )
	{
		var st = St( w );
		if ( !st.Repo.TryGetValue( uid, out var rep ) ) st.Repo[uid] = rep = new Rep();
		return rep;
	}

	// ---- WireLib.setPos and friends ----

	static double ClampP( double x ) => x < -16384 ? -16384 : x > 16384 ? 16384 : x;
	static void SetPos( IGameEntity e, Vec3 p ) { if ( double.IsNaN( p.X ) || double.IsNaN( p.Y ) || double.IsNaN( p.Z ) ) return; e.SetPos( new Vec3( ClampP( p.X ), ClampP( p.Y ), ClampP( p.Z ) ) ); }
	static void SetLocalPos( IGameEntity e, Vec3 p ) { if ( double.IsNaN( p.X ) || double.IsNaN( p.Y ) || double.IsNaN( p.Z ) ) return; e.SetLocalPos( new Vec3( ClampP( p.X ), ClampP( p.Y ), ClampP( p.Z ) ) ); }
	static bool NanAng( Ang a ) => double.IsNaN( a.P ) || double.IsNaN( a.Y ) || double.IsNaN( a.R );
	static void SetAng( IGameEntity e, Ang a ) { if ( !NanAng( a ) ) e.SetAngles( a ); }
	static void SetLocalAng( IGameEntity e, Ang a ) { if ( !NanAng( a ) ) e.SetLocalAngles( a ); }

	static WireColor Color( double r, double g, double b, double a ) => new( Lua.Min( r, 255 ), Lua.Min( g, 255 ), Lua.Min( b, 255 ), Lua.Min( a, 255 ) );

	// ---- GetModel ----

	/// <summary>GetModel(self, model, skin): the model path and skin to use, null (false) when the model is refused.</summary>
	static (string Model, double Skin)? GetModel( E2Context s, string model, double skin = 0 )
	{
		if ( ModelList.TryGetValue( model, out var short_ ) ) model = ModelPath( short_ );
		else if ( !PathLookup.Contains( model ) && ModelAny == 0 ) return null;

		if ( ModelAny != 2 && !Game( s ).CanModel( Player( s ), model, skin ) )
		{
			// Check if the model is at least valid
			if ( !Game( s ).CanModel( Player( s ), model, 0 ) ) return null;
			// The model was valid however the skin was not. Go to default skin
			skin = 0;
		}
		return (model, skin);
	}

	// ---- effects (the queues) ----

	static void Rescale( Holo h, Vec3? scale, bool boneGiven, int bidx, Vec3? bscale )
	{
		double max = SizeMax, min = -max;
		if ( scale is Vec3 sc )
		{
			var v = new Vec3( Lua.Min( Lua.Max( sc.X, min ), max ), Lua.Min( Lua.Max( sc.Y, min ), max ), Lua.Min( Lua.Max( sc.Z, min ), max ) );
			if ( h.Scale != v ) { h.Scale = v; h.Ent!.HoloSetScale( v ); }
		}

		if ( boneGiven )
		{
			h.BoneScale ??= new();
			if ( bscale is Vec3 b )
			{
				var v = new Vec3( Lua.Min( Lua.Max( b.X, min ), max ), Lua.Min( Lua.Max( b.Y, min ), max ), Lua.Min( Lua.Max( b.Z, min ), max ) );
				h.Ent!.HoloSetBoneScale( bidx, v );
				h.BoneScale[bidx] = v;
			}
			else
			{
				// reset holo bone scale
				h.Ent!.HoloSetBoneScale( -1, Vec3.Zero );
				h.BoneScale = new();
			}
		}
	}

	static Clip? CheckClip( Holo h, double idx )
	{
		h.Clips ??= new();
		if ( idx > 0 && idx <= MaxClips )
		{
			if ( !h.Clips.TryGetValue( idx, out var clip ) ) h.Clips[idx] = clip = new Clip();
			return clip;
		}
		return null;
	}

	static void EnableClip( Holo h, double idx, bool enabled )
	{
		var clip = CheckClip( h, idx );
		if ( clip != null && clip.Enabled != enabled )
		{
			clip.Enabled = enabled;
			h.Ent!.HoloClip( Lua.ToInt( idx ), enabled, Vec3.Zero, Vec3.Zero, 0 );
		}
	}

	static void SetClip( Holo h, double idx, Vec3 origin, Vec3 normal, int localent )
	{
		var clip = CheckClip( h, idx );
		if ( clip != null && (clip.Origin != origin || clip.Normal != normal || clip.LocalEnt != localent) )
		{
			clip.Origin = origin; clip.Normal = normal; clip.LocalEnt = localent;
			h.Ent!.HoloClip( Lua.ToInt( idx ), null, origin, normal, localent );
		}
	}

	static void SetVisible( Holo h, IEnumerable<IGamePlayer> players, bool visible )
	{
		h.Visible ??= new();
		foreach ( var ply in players )
		{
			if ( !ply.IsValid ) continue;
			if ( h.Visible.TryGetValue( ply, out var cur ) && cur == visible ) continue;
			h.Visible[ply] = visible;
			h.Ent!.HoloSetVisible( ply, visible );
		}
	}

	static void ResetClHolo( Holo h, Vec3? scale )
	{
		if ( h.Clips != null )
		{
			foreach ( var (cidx, clip) in h.Clips )
				if ( clip.Enabled ) h.Ent!.HoloClip( Lua.ToInt( cidx ), false, Vec3.Zero, Vec3.Zero, 0 );
			h.Clips = new();
		}
		Rescale( h, scale, true, 0, null );
		if ( h.Visible != null )
		{
			foreach ( var (ply, state) in h.Visible )
				if ( !state ) h.Ent!.HoloSetVisible( ply, true );
			h.Visible = new();
		}
	}

	// ---- repository ----

	static long ClampIndex( double index ) => (long)Math.Clamp( Math.Floor( index ), -2147483648.0, 2147483648.0 );

	/// <summary>CheckIndex(self, index, shouldbenil).</summary>
	static Holo? CheckIndex( E2Context s, double index, bool shouldBeNil = false )
	{
		if ( double.IsNaN( index ) ) return s.Throw<Holo?>( "holo index is NaN!", null );
		long i = ClampIndex( index );
		Holo? h;
		if ( i < 0 ) RepOf( World( s ), Uid( s ) ).Global.TryGetValue( -i, out h );
		else Holos( s ).TryGetValue( i, out h );
		if ( (h == null || !Valid( h.Ent )) && !shouldBeNil ) return s.Throw<Holo?>( "Holo at index " + Lua.Num( i ) + " does not exist!", null );
		return h;
	}

	static bool CheckBone( E2Context s, double index, double boneindex, Holo h )
	{
		var name = h.Ent!.GetBoneName( Lua.ToInt( boneindex ) );
		if ( name == null || name == "__INVALIDBONE__" )
			return s.Throw( "Holo at index " + Lua.Num( index ) + " does not have a bone " + Lua.Num( boneindex ) + "!", false );
		return true;
	}

	static void SetIndex( E2Context s, double index, Holo? h )
	{
		if ( double.IsNaN( index ) ) throw new E2InternalException( "entities/gmod_wire_expression2/core/hologram.lua:491: table index is NaN" );
		long i = ClampIndex( index );
		var rep = RepOf( World( s ), Uid( s ) );
		if ( i < 0 )
		{
			if ( h == null ) rep.Global.Remove( -i ); else rep.Global[-i] = h;
		}
		else
		{
			var holos = Holos( s );
			if ( holos.TryGetValue( i, out var old ) ) rep.Local.Remove( old );
			if ( h == null ) holos.Remove( i ); else holos[i] = h;
			if ( h != null ) rep.Local.Add( h );
		}
	}

	static Holo? Raw( E2Context s, double index )
	{
		long i = ClampIndex( index );
		Holo? h;
		if ( i < 0 ) RepOf( World( s ), Uid( s ) ).Global.TryGetValue( -i, out h );
		else Holos( s ).TryGetValue( i, out h );
		return h;
	}

	static WireEntityRef CreateHolo( E2Context s, double index, Vec3? pos, Vec3? scale, Ang? ang, double[]? color, string? model )
	{
		var chipEnt = ChipEntity( s );
		var p = pos ?? chipEnt?.GetPos() ?? Vec3.Zero;
		var sc = scale ?? new Vec3( 1, 1, 1 );
		var an = ang ?? chipEnt?.GetAngles() ?? new Ang( 0, 0, 0 );

		var m = GetModel( s, model ?? "cube" )?.Model ?? "models/holograms/cube.mdl";

		var h = CheckIndex( s, index, true );
		if ( h == null )
		{
			h = new Holo();
			SetIndex( s, index, h );
		}

		IGameEntity? prop;
		if ( Valid( h.Ent ) )
		{
			prop = h.Ent!;
			SetPos( prop, p );
			SetAng( prop, an );
			prop.SetModel( m );
		}
		else
		{
			// MakeHolo: WireLib.setPos / setAng before the entity is spawned (NaN leaves the origin).
			var sp = double.IsNaN( p.X ) || double.IsNaN( p.Y ) || double.IsNaN( p.Z ) ? Vec3.Zero : new Vec3( ClampP( p.X ), ClampP( p.Y ), ClampP( p.Z ) );
			prop = Game( s ).CreateHologram( Player( s )!, sp, NanAng( an ) ? new Ang( 0, 0, 0 ) : an, m );
			if ( prop == null ) return WireEntityRef.Null;
			var st = St( World( s ) );
			string uid = Uid( s );
			st.Amount[uid] = st.Amount.GetValueOrDefault( uid ) + 1;
			h.Ent = prop;
			h.Owner = s;

			var captured = s;
			CallOnRemove( World( s ), prop, "holo_cleanup", _ =>
			{
				// Give the player more holograms if we get removed. GMod runs this while the entity is still valid; the
				// engine layer reports a removal after the fact, so the repository is read without the validity check.
				var hh = Raw( captured, index );
				if ( hh == null ) return;
				var stt = St( World( captured ) );
				string u = Uid( captured );
				stt.Amount[u] = stt.Amount.GetValueOrDefault( u ) - 1;
				SetIndex( captured, index, null );
			} );
		}

		if ( color != null )
			ColorLib.SetColor( h.Ent!, Color( color[0], color[1], color[2], color.Length > 3 ? color[3] : 255 ) );

		ResetClHolo( h, sc ); // Reset scale, clips, and visible status

		return Ref( s, prop );
	}

	static bool CheckSpawnTimer( E2Context s, bool readOnly )
	{
		var holo = Spawn( s );
		double now = World( s ).CurTime;
		if ( now >= holo.NextSpawn )
		{
			holo.NextSpawn = now + 1;
			if ( now >= holo.NextBurst ) holo.Remaining = BurstAmount;
			else if ( holo.Remaining < SpawnAmount ) holo.Remaining = SpawnAmount;
		}

		if ( now >= holo.NextBurst ) holo.NextBurst = now + BurstDelay;

		if ( holo.Remaining > 0 )
		{
			if ( !readOnly ) holo.Remaining--;
			return true;
		}
		return false;
	}

	static void RemoveHolo( Holo h )
	{
		if ( Valid( h.Ent ) ) h.Ent!.Remove();
	}

	/// <summary>clearholos(self): the chip's local holos and the global ones it owns.</summary>
	static void ClearHolos( E2Context s )
	{
		foreach ( var h in new List<Holo>( Holos( s ).Values ) ) RemoveHolo( h );
		var st = St( World( s ) );
		if ( !st.Repo.TryGetValue( Uid( s ), out var rep ) ) return;
		foreach ( var h in new List<Holo>( rep.Global.Values ) ) if ( h.Owner == s ) RemoveHolo( h );
		foreach ( var h in new List<Holo>( rep.Local ) ) if ( h.Owner == s ) RemoveHolo( h );
	}

	/// <summary>clearholos_all(uid); null clears every player's.</summary>
	static void ClearHolosAll( WireWorld w, string? uid )
	{
		var st = St( w );
		if ( uid == null )
		{
			foreach ( var u in new List<string>( st.Repo.Keys ) ) ClearHolosAll( w, u );
			return;
		}
		if ( st.Repo.TryGetValue( uid, out var rep ) )
		{
			var all = new List<Holo>( rep.Global.Values );
			all.AddRange( rep.Local );
			foreach ( var h in all )
				if ( Valid( h.Ent ) )
				{
					RemoveCallOnRemove( w, h.Ent!, "holo_cleanup" );
					RemoveHolo( h );
				}
		}
		st.Repo[uid] = new Rep();
		st.Amount[uid] = 0;
	}

	/// <summary>checkHoloCount(self): true when the limit is hit (throwing in strict mode).</summary>
	static bool CheckHoloCount( E2Context s )
	{
		if ( St( World( s ) ).Amount.GetValueOrDefault( Uid( s ) ) >= MaxHolos )
		{
			s.Throw<object?>( "You've hit the maximum amount of holograms!", null );
			return true;
		}
		return false;
	}

	static bool Blocked( E2Context s ) => St( World( s ) ).Block.Contains( Player( s )!.SteamID() );

	/// <summary>The common head of every holoCreate overload; false means "return NULL".</summary>
	static bool CanSpawn( E2Context s, double index, bool throwOnCount )
	{
		if ( !CheckOwner( s ) ) return false;
		if ( Blocked( s ) || !CheckSpawnTimer( s, false ) ) return false;
		var h = CheckIndex( s, index, true );
		if ( h == null )
		{
			if ( throwOnCount ) { if ( CheckHoloCount( s ) ) return false; }
			else if ( St( World( s ) ).Amount.GetValueOrDefault( Uid( s ) ) >= MaxHolos ) return false;
		}
		return true;
	}

	static object? Make( E2Context s, double index, Vec3? pos, Vec3? scale, Ang? ang, double[]? color, string? model, bool throwOnCount = true )
		=> CanSpawn( s, index, throwOnCount ) ? CreateHolo( s, index, pos, scale, ang, color, model ) : WireEntityRef.Null;

	static double[] C3( object? v ) { var c = V( v ); return new[] { c.X, c.Y, c.Z }; }

	// ---- parenting ----

	static bool Same( IGameEntity? a, IGameEntity? b ) => a != null && b != null && (ReferenceEquals( a, b ) || a.EntIndex == b.EntIndex);

	static void ParentHologram( Holo h, IGameEntity ent, string? attachment, double? bone = null )
	{
		var par = ent.GetParent();
		if ( par != null && par.IsValid && Same( par, h.Ent ) ) return;

		if ( bone is double b && b >= 0 && b < ent.GetBoneCount() )
		{
			h.Ent!.FollowBone( ent, Lua.ToInt( b ) );
			return;
		}

		h.Ent!.SetParent( ent );
		if ( attachment != null ) h.Ent.SetParentAttachment( attachment );
	}

	/// <summary>Check_Parents: false when parenting child to parent would make a loop.</summary>
	static bool CheckParents( IGameEntity child, IGameEntity parent )
	{
		while ( Valid( parent.GetParent() ) )
		{
			parent = parent.GetParent()!;
			if ( Same( parent, child ) ) return false;
		}
		return true;
	}

	// ---- animation ----

	static void SetHoloAnim( Holo h, object animation, double frame, double rate )
	{
		// The entity layer turns on automatic frame advance (ent.Animated / AutomaticFrameAdvance) when it first animates.
		h.Ent!.ResetSequence( animation );
		h.Ent.SetCycle( Lua.Min( Lua.Max( frame, 0 ), 1 ) );
		h.Ent.SetPlaybackRate( Lua.Min( Lua.Max( rate, -12 ), 12 ) );
	}

	// ---- console commands (concommand.Add), called by the engine layer ----

	static void ConsoleMessage( IGamePlayer? ply, string text ) { if ( ply != null && ply.IsValid ) ply.PrintMessage( 2, text ); }

	static void Talk( WireWorld w, string text )
	{
		foreach ( var p in w.GameOrEmpty.GetAllPlayers() ) p.PrintMessage( 3, text );
	}

	static string? UidOf( IGamePlayer p ) => Hashes.Crc( "gm_" + p.SteamID() + "_gm" );

	static readonly Regex SteamIdPattern = new( "STEAM_[0-9]:[0-9]:[0-9]+" );

	/// <summary>
	/// wire_holograms_remove_all / _block / _unblock / _block_id / _unblock_id. <paramref name="caller"/> is null for the
	/// server console. A name is matched as a plain case-insensitive substring (the Lua uses string.match, a pattern).
	/// </summary>
	public static void ConCommand( WireWorld w, IGamePlayer? caller, string command, string[] args )
	{
		if ( caller != null && caller.IsValid && !caller.IsAdmin() ) return;
		var st = St( w );
		switch ( command )
		{
			case "wire_holograms_remove_all":
				ClearHolosAll( w, null );
				break;
			case "wire_holograms_block":
			case "wire_holograms_unblock":
			{
				bool block = command == "wire_holograms_block";
				if ( args.Length == 0 )
				{
					ConsoleMessage( caller, "Command requires a player's name (or part of their name)" );
					ConsoleMessage( caller, "Usage: " + command + " [name]" );
					return;
				}
				var name = args[0].ToLowerInvariant();
				var players = new List<IGamePlayer>();
				foreach ( var p in w.GameOrEmpty.GetAllPlayers() ) if ( p.Nick().ToLowerInvariant().Contains( name ) ) players.Add( p );
				if ( players.Count == 1 )
				{
					var v = players[0];
					bool listed = st.Block.Contains( v.SteamID() );
					if ( block )
					{
						if ( listed ) ConsoleMessage( caller, v.Nick() + " is already in the holograms blocklist!" );
						else
						{
							var uid = UidOf( v )!;
							if ( st.Repo.ContainsKey( uid ) ) ClearHolosAll( w, uid );
							st.Block.Add( v.SteamID() );
							Talk( w, "(ADMIN) " + v.Nick() + " added to holograms blocklist" );
						}
					}
					else if ( listed )
					{
						st.Block.Remove( v.SteamID() );
						Talk( w, "(ADMIN) " + v.Nick() + " removed from holograms blocklist" );
					}
					else ConsoleMessage( caller, v.Nick() + " is not in the holograms blocklist!" );
				}
				else if ( players.Count > 1 ) ConsoleMessage( caller, "More than one player matches that name!" );
				else ConsoleMessage( caller, "No player names found with " + args[0] );
				break;
			}
			case "wire_holograms_block_id":
			case "wire_holograms_unblock_id":
			{
				bool block = command == "wire_holograms_block_id";
				var steamId = string.Concat( args );
				if ( !SteamIdPattern.IsMatch( steamId ) )
				{
					ConsoleMessage( caller, "Invalid SteamID format" );
					ConsoleMessage( caller, "Usage: " + command + " STEAM_X:X:XXXXXX" );
					return;
				}
				if ( block )
				{
					if ( st.Block.Contains( steamId ) ) ConsoleMessage( caller, steamId + " is already in the holograms blocklist!" );
					else
					{
						st.Block.Add( steamId );
						Talk( w, "(ADMIN) " + steamId + " added to holograms blocklist" );
						foreach ( var v in w.GameOrEmpty.GetAllPlayers() )
							if ( v.SteamID() == steamId )
							{
								var uid = UidOf( v )!;
								if ( st.Repo.ContainsKey( uid ) ) { ClearHolosAll( w, uid ); return; }
							}
					}
				}
				else if ( st.Block.Remove( steamId ) ) Talk( w, "(ADMIN) " + steamId + " removed from holograms blocklist" );
				else ConsoleMessage( caller, steamId + " is not in the holograms blocklist!" );
				break;
			}
		}
	}

	// ---- registration ----

	static Holo? H( E2Context s, object? index ) => CheckIndex( s, N( index ) );

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "holo", true );

		r.RegisterCallback( "construct", s =>
		{
			var w = World( s );
			string uid = Uid( s );
			var st = St( w );
			if ( !st.Repo.ContainsKey( uid ) )
			{
				st.Repo[uid] = new Rep();
				st.Amount[uid] = 0;
			}
			s.Data["holos"] = new Dictionary<long, Holo>();
			s.Data["holo"] = new SpawnState { NextSpawn = w.CurTime + 1, NextBurst = w.CurTime + BurstDelay, Remaining = BurstAmount };
			return null;
		} );
		r.RegisterCallback( "destruct", s => { ClearHolos( s ); return null; } );

		r.SetCost( 30 ); // temporary

		r.Def( "entity holoCreate(index, vector position, vector scale, angle ang, vector color, string model)",
			( s, a, t ) => Make( s, N( a[0] ), V( a[1] ), V( a[2] ), A( a[3] ), C3( a[4] ), Str( a[5] ) ) );
		r.Def( "entity holoCreate(index, vector position, vector scale, angle ang, vector4 color, string model)",
			( s, a, t ) => Make( s, N( a[0] ), V( a[1] ), V( a[2] ), A( a[3] ), (double[])a[4]!, Str( a[5] ) ) );
		r.Def( "entity holoCreate(index, vector position, vector scale, angle ang, vector color)",
			( s, a, t ) => Make( s, N( a[0] ), V( a[1] ), V( a[2] ), A( a[3] ), C3( a[4] ), null ) );
		r.Def( "entity holoCreate(index, vector position, vector scale, angle ang, vector4 color)",
			( s, a, t ) => Make( s, N( a[0] ), V( a[1] ), V( a[2] ), A( a[3] ), (double[])a[4]!, null ) );
		r.Def( "entity holoCreate(index, vector position, vector scale, angle ang)",
			( s, a, t ) => Make( s, N( a[0] ), V( a[1] ), V( a[2] ), A( a[3] ), null, null ) );
		r.Def( "entity holoCreate(index, vector position, vector scale)",
			( s, a, t ) => Make( s, N( a[0] ), V( a[1] ), V( a[2] ), null, null, null ) );
		r.Def( "entity holoCreate(index, vector position)",
			( s, a, t ) => Make( s, N( a[0] ), V( a[1] ), null, null, null, null ) );
		r.Def( "entity holoCreate(index)",
			( s, a, t ) => Make( s, N( a[0] ), null, null, null, null, null, throwOnCount: false ) );

		r.SetCost( 20 );
		r.Def( "void holoDelete(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) RemoveHolo( h );
			return null;
		} );
		r.Def( "void holoDeleteAll()", ( s, a, t ) => { ClearHolos( s ); return null; } );
		r.Def( "void holoDeleteAll( all )", ( s, a, t ) =>
		{
			if ( N( a[0] ) > 0 ) ClearHolosAll( World( s ), Uid( s ) );
			else ClearHolos( s );
			return null;
		} );
		r.Def( "void holoReset(index, string model, vector scale, vector color, string material)", ( s, a, t ) =>
		{
			var m = GetModel( s, Str( a[1] ) );
			if ( m == null ) return null;
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var c = V( a[3] );
			h.Ent!.SetModel( m.Value.Model );
			ColorLib.SetColor( h.Ent, Color( c.X, c.Y, c.Z, 255 ) );
			SetMaterial( h.Ent, Str( a[4] ) );
			ResetClHolo( h, V( a[2] ) ); // Reset scale, clips, and visible status
			return null;
		} );

		r.SetCost( 2 );
		r.Def( "number holoCanCreate()", ( s, a, t ) =>
		{
			if ( !CheckOwner( s ) ) return 0.0;
			if ( !CheckSpawnTimer( s, true ) || St( World( s ) ).Amount.GetValueOrDefault( Uid( s ) ) >= MaxHolos ) return 0.0;
			return 1.0;
		} );
		r.Def( "number holoRemainingSpawns()", ( s, a, t ) => { CheckSpawnTimer( s, true ); return (double)Spawn( s ).Remaining; } );
		r.Def( "number holoAmount()", ( s, a, t ) => (double)St( World( s ) ).Amount.GetValueOrDefault( Uid( s ) ) );
		r.Def( "number holoMaxAmount()", ( s, a, t ) => (double)MaxHolos );

		// -----------------------------------------------------------------

		r.SetCost( 30 ); // temporary

		r.Def( "void holoScale(index, vector scale)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) Rescale( h, V( a[1] ), false, 0, null );
			return null;
		} );
		r.Def( "vector holoScale(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return Vec3.Zero;
			return h.Scale ?? Vec3.Zero; // TODO: maybe 1,1,1?
		} );
		r.Def( "void holoScaleUnits(index, vector size)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var size = V( a[1] );
			var prop = h.Ent!.OBBMaxs() - h.Ent.OBBMins();
			Rescale( h, new Vec3( size.X / prop.X, size.Y / prop.Y, size.Z / prop.Z ), false, 0, null );
			return null;
		} );
		r.Def( "vector holoScaleUnits(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return Vec3.Zero;
			var scale = h.Scale ?? Vec3.Zero;
			var prop = h.Ent!.OBBMaxs() - h.Ent.OBBMins();
			return new Vec3( scale.X * prop.X, scale.Y * prop.Y, scale.Z * prop.Z );
		} );

		// -----------------------------------------------------------------

		r.Def( "void holoBoneScale(index, boneindex, vector scale)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			if ( !CheckBone( s, N( a[0] ), N( a[1] ), h ) ) return null;
			Rescale( h, null, true, Lua.ToInt( N( a[1] ) ), V( a[2] ) );
			return null;
		} );
		r.Def( "void holoBoneScale(index, string bone, vector scale)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var bi = h.Ent!.LookupBone( Str( a[1] ) );
			if ( bi == null ) return s.Throw<object?>( "Holo at index " + Lua.Num( N( a[0] ) ) + " does not have a bone ['" + Str( a[1] ) + "']!", null );
			Rescale( h, null, true, bi.Value, V( a[2] ) );
			return null;
		} );
		r.Def( "vector holoBoneScale(index, boneindex)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return Vec3.Zero;
			if ( !CheckBone( s, N( a[0] ), N( a[1] ), h ) ) return Vec3.Zero;
			return h.BoneScale != null && h.BoneScale.TryGetValue( Lua.ToInt( N( a[1] ) ), out var v ) ? v : new Vec3( 1, 1, 1 );
		} );
		r.Def( "vector holoBoneScale(index, string bone)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return Vec3.Zero;
			var bi = h.Ent!.LookupBone( Str( a[1] ) );
			if ( bi == null ) return s.Throw( "Holo at index " + Lua.Num( N( a[0] ) ) + " does not have a bone ['" + Str( a[1] ) + "']!", Vec3.Zero );
			return h.BoneScale != null && h.BoneScale.TryGetValue( bi.Value, out var v ) ? v : new Vec3( 1, 1, 1 );
		} );

		r.Def( "vector holoBonePos(index, boneindex)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return Vec3.Zero;
			if ( !CheckBone( s, N( a[0] ), N( a[1] ), h ) ) return Vec3.Zero;
			return Matrix( h, Lua.ToInt( N( a[1] ) ) ).Pos;
		} );
		r.Def( "vector holoBonePos(index, string bone)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return s.Throw( "Holo at index " + Lua.Num( N( a[0] ) ) + " does not exist!", Vec3.Zero );
			var bi = h.Ent!.LookupBone( Str( a[1] ) );
			if ( bi == null ) return s.Throw( "Holo at index " + Lua.Num( N( a[0] ) ) + " does not have a bone ['" + Str( a[1] ) + "']!", Vec3.Zero );
			return Matrix( h, bi.Value ).Pos;
		} );
		r.Def( "angle holoBoneAng(index, boneindex)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return new Ang( 0, 0, 0 );
			if ( !CheckBone( s, N( a[0] ), N( a[1] ), h ) ) return new Ang( 0, 0, 0 );
			return Matrix( h, Lua.ToInt( N( a[1] ) ) ).Ang;
		} );
		r.Def( "angle holoBoneAng(index, string bone)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return s.Throw( "Holo at index " + Lua.Num( N( a[0] ) ) + " does not exist!", new Ang( 0, 0, 0 ) );
			var bi = h.Ent!.LookupBone( Str( a[1] ) );
			if ( bi == null ) return s.Throw( "Holo at index " + Lua.Num( N( a[0] ) ) + " does not have a bone ['" + Str( a[1] ) + "']!", new Ang( 0, 0, 0 ) );
			return Matrix( h, bi.Value ).Ang;
		} );

		// -----------------------------------------------------------------

		r.SetCost( 1 );
		r.Def( "number holoClipsAvailable()", ( s, a, t ) => (double)MaxClips );

		r.SetCost( 30 );
		r.Def( "void holoClipEnabled(index, enabled) -- Clip at first index", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			double e = N( a[1] );
			if ( e == 1 ) EnableClip( h, 1, true ); else if ( e == 0 ) EnableClip( h, 1, false );
			return null;
		} );
		r.Def( "void holoClipEnabled(index, clipidx, enabled)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			double e = N( a[2] );
			if ( e == 1 ) EnableClip( h, N( a[1] ), true ); else if ( e == 0 ) EnableClip( h, N( a[1] ), false );
			return null;
		} );
		r.Def( "void holoClip(index, vector origin, vector normal, isglobal) -- Clip at first index", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			SetClip( h, 1, V( a[1] ), V( a[2] ), N( a[3] ) != 0 ? 0 : h.Ent!.EntIndex );
			return null;
		} );
		r.Def( "void holoClip(index, clipidx, vector origin, vector normal, isglobal)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			SetClip( h, N( a[1] ), V( a[2] ), V( a[3] ), N( a[4] ) != 0 ? 0 : h.Ent!.EntIndex );
			return null;
		} );
		r.Def( "void holoClip(index, vector origin, vector normal, entity localent) -- Clip at first index", ( s, a, t ) =>
		{
			var le = Resolve( a[3] );
			if ( !Valid( le ) ) return s.Throw<object?>( "Invalid entity!", null );
			var h = H( s, a[0] );
			if ( h == null ) return null;
			SetClip( h, 1, V( a[1] ), V( a[2] ), le!.EntIndex );
			return null;
		} );
		r.Def( "void holoClip(index, clipidx, vector origin, vector normal, entity localent)", ( s, a, t ) =>
		{
			var le = Resolve( a[4] );
			if ( !Valid( le ) ) return s.Throw<object?>( "Invalid entity!", null );
			var h = H( s, a[0] );
			if ( h == null ) return null;
			SetClip( h, N( a[1] ), V( a[2] ), V( a[3] ), le!.EntIndex );
			return null;
		} );

		r.SetCost( 15 );

		r.Def( "void holoPos(index, vector position)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) SetPos( h.Ent!, V( a[1] ) );
			return null;
		} );
		r.Def( "void holoLocalPos(index, vector position)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) SetLocalPos( h.Ent!, V( a[1] ) );
			return null;
		} );
		r.Def( "vector holoPos(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			return h == null ? Vec3.Zero : h.Ent!.GetPos();
		}, "[nodiscard]" );
		r.Def( "void holoAng(index, angle ang)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) SetAng( h.Ent!, A( a[1] ) );
			return null;
		} );
		r.Def( "void holoLocalAng(index, angle ang)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) SetLocalAng( h.Ent!, A( a[1] ) );
			return null;
		} );
		r.Def( "angle holoAng(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			return h == null ? new Ang( 0, 0, 0 ) : h.Ent!.GetAngles();
		}, "[nodiscard]" );

		// -----------------------------------------------------------------

		r.Def( "void holoColor(index, vector color)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var c = V( a[1] );
			ColorLib.SetColor( h.Ent!, Color( c.X, c.Y, c.Z, h.Ent!.GetColor().A ) );
			return null;
		} );
		r.Def( "void holoColor(index, vector4 color)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var c = (double[])a[1]!;
			ColorLib.SetColor( h.Ent!, Color( c[0], c[1], c[2], c[3] ) );
			return null;
		} );
		r.Def( "void holoColor(index, vector color, alpha)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var c = V( a[1] );
			ColorLib.SetColor( h.Ent!, Color( c.X, c.Y, c.Z, N( a[2] ) ) );
			return null;
		} );
		r.Def( "void holoAlpha(index, alpha)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			ColorLib.SetColor( h.Ent!, h.Ent!.GetColor() with { A = N( a[1] ) } );
			return null;
		} );

		r.SetCost( 10 );
		r.Def( "void holoShadow(index, has_shadow)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) h.Ent!.DrawShadow( N( a[1] ) != 0 );
			return null;
		} );
		r.Def( "void holoDisableShading( index, disable )", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) h.Ent!.SetDisableShading( N( a[1] ) == 1 );
			return null;
		} );
		r.Def( "void holoInvertModel( index, enable )", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) h.Ent!.SetInvertModel( N( a[1] ) != 0 );
			return null;
		} );

		// -----------------------------------------------------------------

		r.Def( "array holoModelList()", ( s, a, t ) =>
		{
			var list = new List<object?>();
			foreach ( var k in ModelList.Keys ) list.Add( k );
			return list;
		} );

		r.SetCost( 1 );
		r.Def( "number holoModelAny()", ( s, a, t ) => (double)ModelAny );

		r.SetCost( 10 );
		r.Def( "void holoModel(index, string model)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var m = GetModel( s, Str( a[1] ) );
			if ( m == null ) return null;
			h.Ent!.SetModel( m.Value.Model );
			return null;
		} );
		r.Def( "void holoModel(index, string model, skin)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			double skin = N( a[2] );
			skin -= Lua.Mod( skin, 1 );
			var m = GetModel( s, Str( a[1] ), skin );
			if ( m == null ) return null;
			h.Ent!.SetModel( m.Value.Model );
			h.Ent.SetSkin( Lua.ToInt( m.Value.Skin ) );
			return null;
		} );
		r.Def( "void holoSkin(index, skin)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			double skin = N( a[1] );
			skin -= Lua.Mod( skin, 1 );
			var m = GetModel( s, h.Ent!.GetModel(), skin );
			if ( m == null ) throw new E2InternalException( "entities/gmod_wire_expression2/core/hologram.lua:1153: bad argument #1 to 'SetSkin' (number expected, got nil)" );
			h.Ent.SetSkin( Lua.ToInt( m.Value.Skin ) );
			return null;
		} );
		r.Def( "void holoMaterial(index, string material)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) SetMaterial( h.Ent!, Str( a[1] ) );
			return null;
		} );
		r.Def( "void holoPlayerColor(index, vector color)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var c = V( a[1] );
			h.Ent!.HoloSetPlayerColor( new Vec3( c.X / 255, c.Y / 255, c.Z / 255 ) );
			return null;
		} );
		r.Def( "void holoRenderFX(index, fx)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			double fx = Math.Floor( N( a[1] ) );
			if ( (fx < 0 || fx > 16) && fx != 24 ) return s.Throw<object?>( "Cannot use that RenderFX!", null );
			h.Ent!.SetRenderFX( (int)fx );
			return null;
		} );
		r.Def( "void holoBodygroup(index, bgrp_id, bgrp_subid)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) h.Ent!.SetBodygroup( Lua.ToInt( N( a[1] ) ), Lua.ToInt( N( a[2] ) ) );
			return null;
		} );
		r.Def( "number holoBodygroups(index, bgrp_id)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			return h == null ? 0.0 : (double)h.Ent!.GetBodygroupCount( Lua.ToInt( N( a[1] ) ) );
		} );

		// -----------------------------------------------------------------

		r.Def( "void holoVisible(index, entity ply, visible)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			var ply = Resolve( a[1] );
			if ( h == null || !Valid( ply ) || !ply!.IsPlayer() || ply is not IGamePlayer gp ) return null;
			SetVisible( h, new[] { gp }, N( a[2] ) == 1 );
			return null;
		} );
		r.Def( "void holoVisible(index, array players, visible)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var list = new List<IGamePlayer>();
			foreach ( var o in (List<object?>)a[1]! ) if ( Resolve( o ) is IGamePlayer p && p.IsValid && p.IsPlayer() ) list.Add( p );
			SetVisible( h, list, N( a[2] ) == 1 );
			return null;
		} );

		// -----------------------------------------------------------------

		r.SetCost( 40 );
		r.Def( "void holoParent(index, otherindex)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var h2 = H( s, a[1] );
			if ( h2 == null ) return null;
			if ( !CheckParents( h.Ent!, h2.Ent! ) ) return null;
			ParentHologram( h, h2.Ent!, null );
			return null;
		} );
		r.Def( "void holoParent(index, entity ent)", ( s, a, t ) =>
		{
			var ent = Resolve( a[1] );
			if ( !Valid( ent ) ) return null;
			var h = H( s, a[0] );
			if ( h == null ) return null;
			if ( !CheckParents( h.Ent!, ent! ) ) return null;
			ParentHologram( h, ent!, null );
			return null;
		} );
		r.Def( "void holoParentAttachment(index, entity ent, string attachmentName)", ( s, a, t ) =>
		{
			var ent = Resolve( a[1] );
			if ( !Valid( ent ) ) return null;
			var h = H( s, a[0] );
			if ( h == null ) return null;
			ParentHologram( h, ent!, Str( a[2] ) );
			return null;
		} );
		r.Def( "void holoParentAttachment(index, otherindex, string attachmentName)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var h2 = H( s, a[1] );
			if ( h2 == null ) return null;
			if ( !CheckParents( h.Ent!, h2.Ent! ) ) return null;
			ParentHologram( h, h2.Ent!, Str( a[2] ) );
			return null;
		} );
		r.Def( "void holoParentBone(index, entity ent, bone)", ( s, a, t ) =>
		{
			var ent = Resolve( a[1] );
			if ( !Valid( ent ) ) return null;
			var h = H( s, a[0] );
			if ( h == null ) return null;
			ParentHologram( h, ent!, null, N( a[2] ) );
			return null;
		} );
		r.Def( "void holoParentBone(index, otherindex, bone)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			var h2 = H( s, a[1] );
			if ( h2 == null ) return null;
			if ( !CheckParents( h.Ent!, h2.Ent! ) ) return null;
			ParentHologram( h, h2.Ent!, null, N( a[2] ) );
			return null;
		} );
		r.Def( "void holoUnparent(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return null;
			h.Ent!.RemoveEffects( EF_BONEMERGE | EF_BONEMERGE_FASTCULL );
			h.Ent.FollowBone( null, 0 );
			return null;
		} );

		r.SetCost( 10 );
		r.Def( "void holoBonemerge(index, state)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null || !Valid( h.Ent!.GetParent() ) ) return null;
			if ( N( a[1] ) != 0 ) h.Ent.AddEffects( EF_BONEMERGE | EF_BONEMERGE_FASTCULL );
			else h.Ent.RemoveEffects( EF_BONEMERGE | EF_BONEMERGE_FASTCULL );
			return null;
		} );

		// -----------------------------------------------------------------

		r.SetCost( 2 );
		r.Def( "entity holoEntity(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			return h?.Ent != null ? Ref( s, h.Ent ) : WireEntityRef.Null;
		} );

		r.SetCost( 30 );
		r.Def( "number holoIndex(entity ent)", ( s, a, t ) =>
		{
			var ent = Resolve( a[0] );
			if ( !Valid( ent ) ) return 0.0;
			if ( ent!.ClassName != "gmod_wire_hologram" ) return 0.0;

			// check local holos
			foreach ( var (k, h) in Holos( s ) ) if ( Same( ent, h.Ent ) ) return (double)k;
			// check global holos
			foreach ( var (k, h) in RepOf( World( s ), Uid( s ) ).Global ) if ( Same( ent, h.Ent ) ) return (double)-k;
			return 0.0;
		} );

		// -----------------------------------------------------------------

		r.SetCost( 15 );
		r.Def( "void holoAnim(index, string animation)", ( s, a, t ) => AnimByName( s, a, 0, 1 ) );
		r.Def( "void holoAnim(index, string animation, frame)", ( s, a, t ) => AnimByName( s, a, N( a[2] ), 1 ) );
		r.Def( "void holoAnim(index, string animation, frame, rate)", ( s, a, t ) => AnimByName( s, a, N( a[2] ), N( a[3] ) ) );
		r.Def( "void holoAnim(index, animation)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) SetHoloAnim( h, a[1]!, 0, 1 );
			return null;
		} );
		r.Def( "void holoAnim(index, animation, frame)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) SetHoloAnim( h, a[1]!, N( a[2] ), 1 );
			return null;
		} );
		r.Def( "number holoGetAnimFrame(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			return h == null ? 0.0 : h.Ent!.GetCycle();
		} );
		r.Def( "void holoAnim(index, animation, frame, rate)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) SetHoloAnim( h, a[1]!, N( a[2] ), N( a[3] ) );
			return null;
		} );
		r.Def( "array holoGetAnims(index)", ( s, a, t ) =>
		{
			var list = new List<object?>();
			var h = H( s, a[0] );
			if ( h == null ) return list;
			// GetSequenceList is 0-based; an E2 array here starts at 1, so sequence 0 is left out.
			var seqs = h.Ent!.GetSequenceList();
			for ( int i = 1; i < seqs.Count; i++ ) list.Add( seqs[i] );
			return list;
		} );
		r.Def( "number holoAnimLength(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			return h == null ? 0.0 : h.Ent!.SequenceDuration();
		} );
		r.Def( "number holoAnimNum(index, string animation)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			return h == null ? 0.0 : (double)h.Ent!.LookupSequence( Str( a[1] ) );
		} );
		r.Def( "number holoGetAnimGroundSpeed(index, string animation)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return 0.0;
			int anim = h.Ent!.LookupSequence( Str( a[1] ) );
			if ( anim == -1 ) return s.Throw( "'" + Str( a[1] ) + "' does not exist on this model!", 0.0 );
			return h.Ent.GetSequenceGroundSpeed( (double)anim );
		} );
		r.Def( "void holoSetAnimFrame(index, frame)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) h.Ent!.SetCycle( Lua.Min( Lua.Max( N( a[1] ), 0 ), 1 ) );
			return null;
		} );
		r.Def( "void holoSetAnimSpeed(index, rate)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) h.Ent!.SetPlaybackRate( Lua.Min( Lua.Max( N( a[1] ), -12 ), 12 ) );
			return null;
		} );
		r.Def( "number holoGetAnimGroundSpeed(index, animation)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			return h == null ? 0.0 : h.Ent!.GetSequenceGroundSpeed( a[1]! );
		} );
		r.Def( "void holoSetPose(index, string pose, value)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) h.Ent!.SetPoseParameter( Str( a[1] ), N( a[2] ) );
			return null;
		} );
		r.Def( "number holoGetPose(index, string pose)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return 0.0;
			int p = h.Ent!.LookupPoseParameter( Str( a[1] ) );
			if ( p == -1 ) return s.Throw( "'" + Str( a[1] ) + "' pose parameter does not exist on this model!", 0.0 );
			return h.Ent.GetPoseParameter( p );
		} );
		r.Def( "array holoGetPoses(index)", ( s, a, t ) =>
		{
			var list = new List<object?>();
			var h = H( s, a[0] );
			if ( h == null ) return list;
			for ( int i = 0; i < h.Ent!.GetNumPoseParameters(); i++ ) list.Add( h.Ent.GetPoseParameterName( i ) );
			return list;
		} );
		r.Def( "vector2 holoGetPoseRange(index, string pose)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h == null ) return new double[] { 0, 0 };
			int p = h.Ent!.LookupPoseParameter( Str( a[1] ) );
			if ( p == -1 ) return s.Throw( "'" + Str( a[1] ) + "' pose parameter doesn't exist on this model!", new double[] { 0, 0 } );
			var (min, max) = h.Ent.GetPoseParameterRange( p );
			return new[] { min, max };
		} );
		r.Def( "void holoClearPoses(index)", ( s, a, t ) =>
		{
			var h = H( s, a[0] );
			if ( h != null ) h.Ent!.ClearPoseParameters();
			return null;
		} );
	}

	/// <summary>holoAnim with a sequence name: errors when the model has no such sequence.</summary>
	static object? AnimByName( E2Context s, object?[] a, double frame, double rate )
	{
		var h = H( s, a[0] );
		if ( h == null ) return null;
		if ( h.Ent!.LookupSequence( Str( a[1] ) ) == -1 ) return s.Throw<object?>( "'" + Str( a[1] ) + "' does not exist on this model!", null );
		SetHoloAnim( h, Str( a[1] ), frame, rate );
		return null;
	}

	/// <summary>Entity:GetBoneMatrix(bone) (an error in GMod when there is none).</summary>
	static (Vec3 Pos, Ang Ang) Matrix( Holo h, int bone )
		=> h.Ent!.GetBoneMatrix( bone ) ?? throw new E2InternalException( "entities/gmod_wire_expression2/core/hologram.lua:754: attempt to index a nil value" );
}
