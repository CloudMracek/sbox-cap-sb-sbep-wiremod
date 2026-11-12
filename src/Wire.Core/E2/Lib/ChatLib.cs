using System.Collections.Generic;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// core/chat.lua: what players said (lastSaid, lastSpoke, ...), the "chat" event, runOnChat, and hideChat /
/// modifyChat, which let the chip owned by the speaker swallow or rewrite the message being processed. The GMod hook
/// PlayerSay is the public static entry point <see cref="PlayerSay"/>; it returns what the engine should do with the
/// message: null to leave it, the replacement text, or "" to hide it.
/// </summary>
public static class ChatLib
{
	sealed class Entry
	{
		public string Text = "";
		public double Time;
		public IGameEntity? Ply;
		public bool Team;
	}

	sealed class Store
	{
		public readonly Dictionary<int, Entry> TextList = new();
		public Entry Last = new();
		public readonly List<E2Chip> ChatAlert = new();
		public IGameEntity? Author;
		public bool Hide;
		public string? Replacement;
	}

	const string RunByChat = "runByChat";

	static Store StoreOf( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( "chat", out var st ) ) w.Globals["chat"] = st = new Store();
		return (Store)st;
	}

	/// <summary>hook "EntityRemoved" (Exp2ChatPlayerDisconnect): forgets what the entity said.</summary>
	public static void EntityRemoved( WireWorld w, IGameEntity ent ) => StoreOf( w ).TextList.Remove( ent.EntIndex );

	/// <summary>
	/// hook "PlayerSay"(ply, text, teamchat): records the message, fires the "chat" event, runs the runOnChat chips,
	/// and returns "" if a chip hid the message, the replacement if one modified it, otherwise null.
	/// </summary>
	public static string? PlayerSay( WireWorld w, IGamePlayer ply, string text, bool teamChat )
	{
		var st = StoreOf( w );
		st.Hide = false; st.Replacement = null;

		var entry = new Entry { Text = text, Time = w.CurTime, Ply = ply, Team = teamChat };
		st.TextList[ply.EntIndex] = entry;
		st.Last = entry;

		st.Author = ply;
		TriggerEvent( w, "chat", new object?[] { ply, text, teamChat ? 1.0 : 0.0 } );

		foreach ( var chip in st.ChatAlert.ToArray() )
		{
			if ( !st.ChatAlert.Contains( chip ) ) continue;
			if ( !chip.IsValid ) { st.ChatAlert.Remove( chip ); continue; }
			if ( chip.Context == null ) continue;
			chip.Context.Data[RunByChat] = entry;
			chip.Execute();
			chip.Context.Data.Remove( RunByChat );
		}

		bool hide = st.Hide;
		string? repl = st.Replacement;
		st.Hide = false; st.Replacement = null;

		if ( hide ) return "";
		return repl;
	}

	static double N( object? v ) => (double)v!;

	const string Dep = "deprecated = \"Use the chat event instead\"";

	static object? Player( E2Context s, object? v, string def, bool number, out IGameEntity? ply )
	{
		ply = Resolve( v );
		if ( !Valid( ply ) ) return s.Throw<object?>( "Invalid entity!", number ? 0.0 : def );
		if ( !ply!.IsPlayer() ) return s.Throw<object?>( "Not a player", number ? 0.0 : def );
		return null;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterCallback( "destruct", s =>
		{
			if ( s.Entity != null ) StoreOf( s.Entity.World ).ChatAlert.Remove( s.Entity );
			return null;
		} );

		r.SetCost( 3 );

		r.Def( "void runOnChat(activate)", ( s, a, t ) =>
		{
			var alert = StoreOf( s.Entity!.World ).ChatAlert;
			if ( N( a[0] ) != 0 ) { if ( !alert.Contains( s.Entity ) ) alert.Add( s.Entity ); }
			else alert.Remove( s.Entity );
			return null;
		}, "[" + Dep + "]" );

		r.Def( "number chatClk()", ( s, a, t ) => s.Data.ContainsKey( RunByChat ) ? 1.0 : 0.0, "[nodiscard, " + Dep + "]" );

		r.Def( "number chatClk(entity ply)", ( s, a, t ) =>
		{
			var ply = Resolve( a[0] );
			if ( !Valid( ply ) ) return s.Throw( "Invalid player!", 0.0 );
			return s.Data.TryGetValue( RunByChat, out var cause ) && ReferenceEquals( ((Entry)cause!).Ply, ply ) ? 1.0 : 0.0;
		}, "[nodiscard, " + Dep + "]" );

		r.Def( "void hideChat(hide)", ( s, a, t ) =>
		{
			var st = StoreOf( s.Entity!.World );
			if ( s.Player != null && ReferenceEquals( s.Player, st.Author ) ) st.Hide = N( a[0] ) != 0;
			return null;
		} );

		r.Def( "void modifyChat(string new)", ( s, a, t ) =>
		{
			var st = StoreOf( s.Entity!.World );
			if ( s.Player != null && ReferenceEquals( s.Player, st.Author ) ) st.Replacement = (string)a[0]!;
			return null;
		} );

		r.Def( "entity lastSpoke()", ( s, a, t ) => Ref( s, StoreOf( s.Entity!.World ).Last.Ply ), "[nodiscard, " + Dep + "]" );
		r.Def( "string lastSaid()", ( s, a, t ) => StoreOf( s.Entity!.World ).Last.Text, "[nodiscard, " + Dep + "]" );
		r.Def( "number lastSaidWhen()", ( s, a, t ) => StoreOf( s.Entity!.World ).Last.Time );
		r.Def( "number lastSaidTeam()", ( s, a, t ) => StoreOf( s.Entity!.World ).Last.Team ? 1.0 : 0.0, "[nodiscard, " + Dep + "]" );

		r.Def( "string entity:lastSaid()", ( s, a, t ) =>
		{
			var bad = Player( s, a[0], "", false, out var ply );
			if ( ply == null || !Valid( ply ) || !ply.IsPlayer() ) return bad;
			return StoreOf( s.Entity!.World ).TextList.TryGetValue( ply.EntIndex, out var e ) ? e.Text : "";
		}, "[nodiscard, " + Dep + "]" );

		r.Def( "number entity:lastSaidWhen()", ( s, a, t ) =>
		{
			var bad = Player( s, a[0], "", true, out var ply );
			if ( ply == null || !Valid( ply ) || !ply.IsPlayer() ) return bad;
			return StoreOf( s.Entity!.World ).TextList.TryGetValue( ply.EntIndex, out var e ) ? e.Time : 0.0;
		} );

		r.Def( "number entity:lastSaidTeam()", ( s, a, t ) =>
		{
			var bad = Player( s, a[0], "", true, out var ply );
			if ( ply == null || !Valid( ply ) || !ply.IsPlayer() ) return bad;
			return StoreOf( s.Entity!.World ).TextList.TryGetValue( ply.EntIndex, out var e ) && e.Team ? 1.0 : 0.0;
		}, "[nodiscard, " + Dep + "]" );

		r.RegisterEvent( "chat", new[] { ("Player", "e"), ("Message", "s"), ("Team", "n") } );
	}
}
