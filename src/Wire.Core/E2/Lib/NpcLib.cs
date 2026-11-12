using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>core/npc.lua: ordering NPCs around (schedules, targets, relationships).</summary>
public static class NpcLib
{
	static double N( object? v ) => (double)v!;
	static string S( object? v ) => (string)v!;

	const string NotNpc = "Entity e: is not a valid NPC!", NotOwn = "You do not own this NPC!";

	static bool ValidNpc( IGameEntity? e ) => Valid( e ) && e!.IsNPC();

	/// <summary>The two checks every function opens with; false once one has thrown (the throw result is the default).</summary>
	static bool Check( E2Context s, object? v, object? def, out IGameEntity npc )
	{
		npc = null!;
		var e = Resolve( v );
		if ( !ValidNpc( e ) ) { s.Throw( NotNpc, def ); return false; }
		if ( !IsOwner( s, e ) ) { s.Throw( NotOwn, def ); return false; }
		npc = e!;
		return true;
	}

	/// <summary>NPC_DISP_NUM[name]: 1 hate, 2 fear, 3 like, 4 neutral, else 0.</summary>
	static int DispNum( string name ) => name switch { "hate" => 1, "fear" => 2, "like" => 3, "neutral" => 4, _ => 0 };
	/// <summary>NPC_DISP_STR[name]: the D_* constant name, "D_ER" for anything else.</summary>
	static string DispStr( string name ) => name switch { "hate" => "D_HT", "fear" => "D_FR", "like" => "D_LI", "neutral" => "D_NU", _ => "D_ER" };

	static object? Go( E2Context s, object?[] a, bool run )
	{
		if ( !Check( s, a[0], null, out var npc ) ) return null;
		var v = (Vec3)a[1]!;
		npc.SetLastPosition( new Vec3( v.X, v.Y, v.Z ) );
		npc.SetSchedule( run ? "SCHED_FORCED_GO_RUN" : "SCHED_FORCED_GO" );
		return null;
	}

	static object? Schedule( E2Context s, object? self, string sched )
	{
		if ( !Check( s, self, null, out var npc ) ) return null;
		npc.SetSchedule( sched );
		return null;
	}

	static object? GiveWeapon( E2Context s, object? self, string name )
	{
		if ( !Check( s, self, null, out var npc ) ) return null;
		var weapon = npc.GetActiveWeapon();
		if ( Valid( weapon ) )
		{
			if ( weapon!.ClassName == "weapon_" + name ) return null;
			weapon.Remove();
		}
		npc.NpcGive( "ai_weapon_" + name );
		return null;
	}

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "npc", true );
		r.SetCost( 5 ); // temporary

		r.Def( "void entity:npcGoWalk(vector rv2)", ( s, a, t ) => Go( s, a, false ) );
		r.Def( "void entity:npcGoRun(vector rv2)", ( s, a, t ) => Go( s, a, true ) );
		r.Def( "void entity:npcAttack()", ( s, a, t ) => Schedule( s, a[0], "SCHED_MELEE_ATTACK1" ) );
		r.Def( "void entity:npcShoot()", ( s, a, t ) => Schedule( s, a[0], "SCHED_RANGE_ATTACK1" ) );

		r.Def( "void entity:npcFace(vector rv2)", ( s, a, t ) =>
		{
			if ( !Check( s, a[0], null, out var npc ) ) return null;
			var vec = (Vec3)a[1]! - (ChipEntity( s )?.GetPos() ?? Vec3.Zero);
			var ang = SourceMath.VectorAngles( vec );
			npc.SetAngles( new Ang( 0, ang.Y, 0 ) );
			return null;
		} );

		r.Def( "void entity:npcGiveWeapon()", ( s, a, t ) => GiveWeapon( s, a[0], "smg1" ) );
		r.Def( "void entity:npcGiveWeapon(string rv2)", ( s, a, t ) => GiveWeapon( s, a[0], S( a[1] ) ) );
		r.Def( "void entity:npcStop()", ( s, a, t ) => Schedule( s, a[0], "SCHED_NONE" ) );

		r.Def( "entity entity:npcGetTarget()", ( s, a, t ) =>
		{
			if ( !Check( s, a[0], WireEntityRef.Null, out var npc ) ) return WireEntityRef.Null;
			return Ref( s, npc.GetEnemy() );
		} );

		r.Def( "void entity:npcSetTarget(entity ent)", ( s, a, t ) =>
		{
			var ent = Resolve( a[1] );
			var self = Resolve( a[0] );
			if ( !(Valid( ent ) && (ent!.IsNPC() || ent.IsPlayer())) || !ValidNpc( self ) || !IsOwner( s, self ) ) return null;
			self!.SetEnemy( ent );
			return null;
		} );

		r.Def( "void entity:npcRelationship(entity rv2, string rv3, rv4)", ( s, a, t ) =>
		{
			if ( !Check( s, a[0], 0.0, out var npc ) ) return null;
			var target = Resolve( a[1] );
			if ( !Valid( target ) ) return s.Throw<object?>( "Invalid entity (arg 1)!", 0.0 );
			int disp = DispNum( S( a[2] ) );
			if ( disp == 0 ) return null;
			npc.AddEntityRelationship( target!, disp, N( a[3] ) );
			return null;
		} );

		r.Def( "void entity:npcRelationship(string rv2, string rv3, rv4)", ( s, a, t ) =>
		{
			if ( !Check( s, a[0], null, out var npc ) ) return null;
			string disp = DispStr( S( a[2] ) );
			double prior = System.Math.Floor( N( a[3] ) / 10 );
			string input = S( a[1] ) + " " + disp + " " + Lua.Num( prior );
			if ( disp == "D_ER" ) return null;
			npc.AddRelationship( input );
			return null;
		} );

		r.Def( "number entity:npcRelationshipByOwner(entity rv2, string rv3, rv4)", ( s, a, t ) =>
		{
			if ( !Check( s, a[0], 0.0, out var npc ) ) return 0.0;
			if ( !Valid( Resolve( a[1] ) ) ) return s.Throw( "Invalid entity!", 0.0 );
			int disp = DispNum( S( a[2] ) );
			if ( disp == 0 ) return 0.0;
			var npcs = Game( s ).FindByClass( "npc_*" );
			foreach ( var v in npcs )
				if ( IsOwner( s, v ) ) npc.AddEntityRelationship( v, disp, N( a[3] ) );
			return (double)npcs.Count;
		} );

		r.Def( "string entity:npcDisp(entity rv2)", ( s, a, t ) =>
		{
			if ( !Check( s, a[0], "", out var npc ) ) return "";
			var target = Resolve( a[1] );
			if ( !Valid( target ) ) return s.Throw( "Invalid entity!", "" );
			return npc.Disposition( target! ) switch { 1 => "hate", 2 => "fear", 3 => "like", 4 => "neutral", _ => "" };
		} );
	}
}
