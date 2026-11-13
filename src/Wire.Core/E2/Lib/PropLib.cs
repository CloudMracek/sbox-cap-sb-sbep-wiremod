using System;
using System.Collections.Generic;
using Wire.Gates;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// custom/prop.lua (PropCore): spawning and manipulating props. The convars take their defaults through
/// IGameWorld.GetCvarNumber (sbox_E2_maxProps -1, sbox_E2_maxPropsPerSecond 4, sbox_E2_PropCore 2,
/// sbox_E2_canMakeStatue 1, wire_expression2_propcore_canMakeUnbreakable 1). Undo and cleanup lists have no
/// counterpart here; what a chip spawned is remembered in its context.
/// </summary>
public static class PropLib
{
	const string Key = "propcore";

	internal sealed class WorldState
	{
		/// <summary>E2totalspawnedprops.</summary>
		public int TotalSpawned;
		/// <summary>ply.E2tempSpawnedProps and ply.E2tempSpawnedPropsTime.</summary>
		public readonly Dictionary<object, (double Time, int Count)> Temp = new();
		/// <summary>entity["e2_propcore_last_action"] (bones keyed by index): command to CurTime.</summary>
		public readonly Dictionary<(IGameEntity Ent, int Bone), Dictionary<string, double>> LastAction = new();
		/// <summary>ent.wire_unbreakable.</summary>
		public readonly HashSet<IGameEntity> Unbreakable = new();
		/// <summary>ent.propStaticE2: the motion state before it was made static.</summary>
		public readonly Dictionary<IGameEntity, bool> Static = new();
		/// <summary>ent.StatueInfo and the "IsStatue" networked bool.</summary>
		public readonly Dictionary<IGameEntity, List<IGameConstraint>> Statue = new();
	}

	internal sealed class ChipState
	{
		public bool SpawnEffect = true, SpawnUndo = true;
		/// <summary>self.data.spawnedProps: entity to its undo flag.</summary>
		public readonly Dictionary<IGameEntity, bool> Spawned = new();
	}

	internal static WorldState St( E2Context s )
	{
		var w = World( s );
		if ( !w.Globals.TryGetValue( Key, out var st ) ) w.Globals[Key] = st = new WorldState();
		return (WorldState)st;
	}

	internal static ChipState Chip( E2Context s )
	{
		if ( !s.Data.TryGetValue( Key, out var st ) ) s.Data[Key] = st = new ChipState();
		return (ChipState)st!;
	}

	/// <summary>Whether the entity is flagged wire_unbreakable (the EntityTakeDamage hook returns true for it).</summary>
	public static bool IsUnbreakable( WireWorld w, IGameEntity ent )
		=> w.Globals.TryGetValue( Key, out var st ) && ((WorldState)st).Unbreakable.Contains( ent );

	internal static double N( object? v ) => (double)v!;
	static Vec3 V( object? v ) => (Vec3)v!;
	static Ang A( object? v ) => (Ang)v!;
	static string S( object? v ) => (string)v!;
	static bool NaN( Vec3 v ) => double.IsNaN( v.X ) || double.IsNaN( v.Y ) || double.IsNaN( v.Z );
	static bool NaN( Ang v ) => double.IsNaN( v.P ) || double.IsNaN( v.Y ) || double.IsNaN( v.R );
	static double Cl( double x ) => G.Clamp( x, -16384, 16384 );
	/// <summary>WireLib.clampPos(pos).</summary>
	static Vec3 ClampPos( Vec3 v ) => new( Cl( v.X ), Cl( v.Y ), Cl( v.Z ) );

	// ---- limits and validation ----

	/// <summary>PropCore.WithinPropcoreLimits(ply).</summary>
	internal static bool WithinLimits( E2Context s )
	{
		var w = World( s );
		var st = St( s );
		object key = (object?)Player( s ) ?? throw new E2InternalException( "attempt to index local 'ply' (a nil value)" );
		st.Temp.TryGetValue( key, out var t );
		if ( w.CurTime >= t.Time ) t = (w.CurTime + 1, 0);
		st.Temp[key] = t;
		var g = Game( s );
		double max = g.GetCvarNumber( "sbox_E2_maxProps", -1 );
		return (Lua.ToInt( max ) <= 0 || st.TotalSpawned < Lua.ToInt( max )) && t.Count < Lua.ToInt( g.GetCvarNumber( "sbox_E2_maxPropsPerSecond", 4 ) );
	}

	static readonly HashSet<string> CanHaveInvalidPhysics = new()
	{
		"delete", "parent", "deparent", "solid", "shadow", "draw", "use", "pos", "ang", "manipulate", "noDupe", "dissolve",
	};

	/// <summary>PropCore.ValidAction(self, entity, cmd, bone).</summary>
	public static bool ValidAction( E2Context s, IGameEntity? entity, string? cmd, int? bone = null )
	{
		if ( cmd == "spawn" || cmd == "Tdelete" ) return true;
		if ( !Valid( entity ) ) return s.Throw( "Invalid entity!", false );
		if ( !IsOwner( s, entity ) ) return s.Throw( "You do not own this entity!", false );
		if ( entity!.IsPlayer() ) return s.Throw( "You cannot modify players", false );

		if ( cmd != null )
		{
			if ( !CanHaveInvalidPhysics.Contains( cmd ) && !ValidPhysics( entity ) ) return s.Throw( "Invalid physics object!", false );
			var actions = St( s ).LastAction;
			var key = (entity, bone ?? -1);
			if ( !actions.TryGetValue( key, out var last ) ) actions[key] = last = new();
			double now = World( s ).CurTime;
			if ( last.TryGetValue( cmd, out var at ) && at == now ) return s.Throw( "You can only perform one type of action per tick!", false );
			last[cmd] = now;
		}

		var mode = Lua.ToInt( Game( s ).GetCvarNumber( "sbox_E2_PropCore", 2 ) );
		return mode == 2 || (mode == 1 && Player( s ) is { } p && p.IsAdmin());
	}

	/// <summary>ValidAction on a physics object (a bone passed where an entity is expected, as bone:setAngVelocityInstant does).</summary>
	static bool ValidActionOnBone( E2Context s )
	{
		if ( Game( s ).MaxPlayers() == 1 ) throw new E2InternalException( "attempt to call method 'IsPlayer' (a nil value)" );
		return s.Throw( "You do not own this entity!", false );
	}

	/// <summary>boneVerify(self, bone): the bone's entity and physics index, or null after the "Invalid bone!" error.</summary>
	static (IGameEntity Ent, int Index)? BoneVerify( E2Context s, object? bone )
	{
		var ent = BoneLib.ValidBone( bone );
		if ( ent == null ) return s.Throw<(IGameEntity, int)?>( "Invalid bone!", null );
		return (ent, ((IGamePhysics)bone!).GetIndex());
	}

	/// <summary>PropCore.PhysManipulate(this, pos, rot, freeze, gravity, notsolid).</summary>
	public static void PhysManipulate( IGameEntity ent, Vec3? pos, Ang? rot, double? freeze, double? gravity, double? notsolid )
	{
		var phys = ent.GetPhysicsObject();
		bool valid = phys is { IsValid: true };
		if ( pos is { } p && !NaN( p ) ) { if ( valid ) phys!.SetPos( ClampPos( p ) ); else ent.SetPos( ClampPos( p ) ); }
		if ( rot is { } r && !NaN( r ) ) { if ( valid ) phys!.SetAngles( r ); else ent.SetAngles( r ); }

		if ( valid )
		{
			if ( freeze != null && !ent.GetUnFreezable() ) phys!.EnableMotion( freeze == 0 );
			if ( gravity != null ) phys!.EnableGravity( gravity != 0 );
			if ( notsolid != null ) ent.SetSolid( notsolid != 0 ? 0 : 6 );
			phys!.Wake();
		}
	}

	// ---- spawning ----

	static WireEntityRef Null => WireEntityRef.Null;

	/// <summary>PropCore.CreateProp(self, model, pos, angles, freeze).</summary>
	internal static object? CreateProp( E2Context s, string model, Vec3 pos, Ang angles, double freeze, string? vehicleType = null )
	{
		if ( !WithinLimits( s ) ) return s.Throw( "Prop limit reached! (cooldown or max)", Null );
		var g = Game( s );
		var ply = Player( s );
		if ( !g.CanModel( ply, model, 0 ) ) return Null;
		if ( vehicleType != null && !g.CanSpawnVehicle( ply, model, vehicleType ) ) return Null;

		var chip = Chip( s );
		IGameEntity? prop;
		if ( vehicleType != null )
		{
			if ( !g.IsSeatVehicleType( vehicleType ) ) return s.Throw( "Seat type '" + vehicleType + "' is invalid", Null );
			prop = g.SpawnVehicle( ply, ClampPos( pos ), angles, model, vehicleType, chip.SpawnEffect );
		}
		else prop = g.SpawnProp( ply, ClampPos( pos ), angles, model, chip.SpawnEffect );
		if ( !Valid( prop ) ) return Null;

		var phys = prop!.GetPhysicsObject();
		if ( phys is { IsValid: true } )
		{
			if ( !NaN( angles ) ) phys.SetAngles( angles );
			phys.Wake();
			if ( freeze > 0 ) phys.EnableMotion( false );
		}

		var w = World( s );
		var st = St( s );
		CallOnRemove( w, prop, "wire_expression2_propcore_remove", e =>
		{
			chip.Spawned.Remove( e );
			st.TotalSpawned--;
		} );

		chip.Spawned[prop] = chip.SpawnUndo;
		st.TotalSpawned++;
		var key = (object)ply!;
		st.Temp[key] = (st.Temp[key].Time, st.Temp[key].Count + 1);
		return Ref( s, prop );
	}

	static Vec3 Above( E2Context s )
	{
		var chip = ChipEntity( s )!;
		return chip.GetPos() + chip.GetUp() * 25;
	}

	static Ang ChipAng( E2Context s ) => ChipEntity( s )!.GetAngles();

	static E2Fn Spawn( bool template, bool pos, bool rot ) => ( s, a, t ) =>
	{
		if ( !ValidAction( s, null, "spawn" ) ) return Null;
		int i = 1;
		string model;
		if ( template )
		{
			var tpl = Resolve( a[0] );
			if ( !Valid( tpl ) ) return Null;
			model = tpl!.GetModel() ?? "";
		}
		else model = S( a[0] );
		var p = pos ? V( a[i++] ) : Above( s );
		var r = rot ? A( a[i++] ) : ChipAng( s );
		return CreateProp( s, model, p, r, N( a[i] ) );
	};

	// ---- registration ----

	/// <summary>Removes every valid entity of <paramref name="items"/> the chip's owner owns (removeAllIn).</summary>
	static int RemoveAllIn( E2Context s, IEnumerable<object?> items )
	{
		int count = 0;
		foreach ( var v in items )
		{
			var e = Resolve( v );
			if ( Valid( e ) && IsOwner( s, e ) && !e!.IsPlayer() )
			{
				count++;
				e.Remove();
			}
		}
		return count;
	}

	static bool CanMakeUnbreakable( E2Context s ) => Game( s ).GetCvarNumber( "wire_expression2_propcore_canMakeUnbreakable", 1 ) != 0;

	static E2Fn OnPhys( string cmd, Action<E2Context, IGameEntity, IGamePhysics, object?[]> body ) => ( s, a, t ) =>
	{
		var e = Resolve( a[0] );
		if ( !ValidAction( s, e, cmd ) ) return null;
		if ( e!.GetPhysicsObject() is { IsValid: true } p ) body( s, e, p, a );
		return null;
	};

	static E2Fn OnEnt( string cmd, Action<E2Context, IGameEntity, object?[]> body ) => ( s, a, t ) =>
	{
		var e = Resolve( a[0] );
		if ( !ValidAction( s, e, cmd ) ) return null;
		body( s, e!, a );
		return null;
	};

	static E2Fn OnBone( string cmd, bool wake, Action<E2Context, IGamePhysics, object?[]> body ) => ( s, a, t ) =>
	{
		if ( BoneVerify( s, a[0] ) is not { } v ) return null;
		if ( cmd != "" && !ValidAction( s, v.Ent, cmd, v.Index ) ) return null;
		var p = (IGamePhysics)a[0]!;
		body( s, p, a );
		if ( wake ) v.Ent.PhysWake();
		return null;
	};

	static bool IsZero( Vec3 v ) => v.X == 0 && v.Y == 0 && v.Z == 0;

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "propcore", false );
		r.RegisterCallback( "construct", s => { s.Data[Key] = new ChipState(); return null; } );
		r.RegisterCallback( "destruct", s =>
		{
			if ( !s.Data.TryGetValue( Key, out var st ) ) return null;
			foreach ( var (ent, undo) in new List<KeyValuePair<IGameEntity, bool>>( ((ChipState)st!).Spawned ) )
				if ( !undo && Valid( ent ) ) ent.Remove();
			return null;
		} );

		r.RegisterConstant( "ENTITY_DISSOLVE_NORMAL", 0.0 );
		r.RegisterConstant( "ENTITY_DISSOLVE_ELECTRICAL", 1.0 );
		r.RegisterConstant( "ENTITY_DISSOLVE_ELECTRICAL_LIGHT", 2.0 );
		r.RegisterConstant( "ENTITY_DISSOLVE_CORE", 3.0 );

		r.SetCost( 40 );
		r.Def( "entity propSpawn(string model, number frozen)", Spawn( false, false, false ) );
		r.Def( "entity propSpawn(entity template, number frozen)", Spawn( true, false, false ) );
		r.Def( "entity propSpawn(string model, vector pos, number frozen)", Spawn( false, true, false ) );
		r.Def( "entity propSpawn(entity template, vector pos, number frozen)", Spawn( true, true, false ) );
		r.Def( "entity propSpawn(string model, angle rot, number frozen)", Spawn( false, false, true ) );
		r.Def( "entity propSpawn(entity template, angle rot, number frozen)", Spawn( true, false, true ) );
		r.Def( "entity propSpawn(string model, vector pos, angle rot, number frozen)", Spawn( false, true, true ) );
		r.Def( "entity propSpawn(entity template, vector pos, angle rot, number frozen)", Spawn( true, true, true ) );

		r.SetCost( 10 );

		r.Def( "void entity:propDelete()", OnEnt( "delete", ( s, e, a ) => e.Remove() ) );
		r.Def( "void entity:propBreak()", OnEnt( "break", ( s, e, a ) => e.Fire( "break", "1", 0 ) ) );

		r.Def( "number entity:canMakeUnbreakable()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			if ( !CanMakeUnbreakable( s ) ) return 0.0;
			return e!.ClassName == "prop_physics" ? 1.0 : 0.0;
		}, "[nodiscard]" );

		r.Def( "void entity:propMakeBreakable(number breakable)", ( s, a, t ) =>
		{
			if ( !CanMakeUnbreakable( s ) ) return s.Throw<object?>( "Making unbreakable is disabled by server! (wire_expression2_propcore_canMakeUnbreakable)", null );
			var e = Resolve( a[0] );
			if ( !ValidAction( s, e, "makeUnbreakable" ) ) return null;
			if ( e!.ClassName != "prop_physics" ) return s.Throw<object?>( "This entity can not be made unbreakable!", null );

			bool unbreakable = e.Health() > 0 && N( a[1] ) == 0;
			var st = St( s );
			if ( st.Unbreakable.Contains( e ) == unbreakable ) return null;
			var w = World( s );
			var chip = ChipEntity( s );
			string name = "wire_expression2_propcore_propMakeBreakable-" + e.EntIndex;
			if ( unbreakable )
			{
				st.Unbreakable.Add( e );
				if ( chip != null ) CallOnRemove( w, chip, name, x => st.Unbreakable.Remove( e ) );
			}
			else
			{
				st.Unbreakable.Remove( e );
				if ( chip != null ) RemoveCallOnRemove( w, chip, name );
			}
			return null;
		} );

		r.Def( "number entity:propIsBreakable()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			return e!.Health() > 0 ? 1.0 : 0.0;
		}, "[nodiscard]" );

		r.Def( "void entity:propDissolve()", OnEnt( "dissolve", ( s, e, a ) => e.Dissolve( 0, 0 ) ) );
		r.Def( "void entity:propDissolve(number dissolvetype)", OnEnt( "dissolve", ( s, e, a ) => e.Dissolve( Lua.ToInt( N( a[1] ) ), 0 ) ) );
		r.Def( "void entity:propDissolve(number dissolvetype, number magnitude)", OnEnt( "dissolve", ( s, e, a ) => e.Dissolve( Lua.ToInt( N( a[1] ) ), N( a[2] ) ) ) );

		r.Def( "void entity:use()", OnEnt( "use", ( s, e, a ) =>
		{
			var ply = Player( s );
			if ( !Valid( ply ) ) return;
			var g = Game( s );
			if ( !g.CanUse( ply!, e ) ) return;
			var chip = ChipEntity( s );
			if ( chip != null && !g.WireUseAllowed( ply!, e, chip ) ) return;
			e.Use( ply, chip );
		} ) );

		r.SetCost( 30 );

		r.Def( "number table:propDelete()", ( s, a, t ) =>
		{
			if ( !ValidAction( s, null, "Tdelete" ) ) return 0.0;
			var tbl = (E2Table)a[0]!;
			int count = RemoveAllIn( s, tbl.S.Values );
			count += RemoveAllIn( s, tbl.N.Values );
			s.Prf += count;
			return (double)count;
		} );

		r.Def( "number array:propDelete()", ( s, a, t ) =>
		{
			if ( !ValidAction( s, null, "Tdelete" ) ) return 0.0;
			int count = RemoveAllIn( s, (List<object?>)a[0]! );
			s.Prf += count;
			return (double)count;
		} );

		r.Def( "void propDeleteAll()", ( s, a, t ) =>
		{
			var chip = Chip( s );
			foreach ( var ent in new List<IGameEntity>( chip.Spawned.Keys ) )
				if ( Valid( ent ) ) ent.Remove();
			chip.Spawned.Clear();
			return null;
		} );

		r.SetCost( 10 );

		r.Def( "void entity:propManipulate(vector pos, angle rot, number freeze, number gravity, number notsolid)", OnEnt( "manipulate",
			( s, e, a ) => PhysManipulate( e, V( a[1] ), A( a[2] ), N( a[3] ), N( a[4] ), N( a[5] ) ) ) );
		r.Def( "void entity:propFreeze(number freeze)", OnEnt( "freeze", ( s, e, a ) => PhysManipulate( e, null, null, N( a[1] ), null, null ) ) );
		r.Def( "void entity:propNotSolid(number notsolid)", OnEnt( "solid", ( s, e, a ) => PhysManipulate( e, null, null, null, null, N( a[1] ) ) ) );
		r.Def( "void entity:propDraw(number drawEnable)", OnEnt( "draw", ( s, e, a ) => e.SetNoDraw( N( a[1] ) == 0 ) ) );
		r.Def( "void entity:propShadow(number shadowEnable)", OnEnt( "shadow", ( s, e, a ) => e.DrawShadow( N( a[1] ) != 0 ) ) );
		r.Def( "void entity:propSleep(number sleep)", OnPhys( "sleep", ( s, e, p, a ) =>
		{
			if ( N( a[1] ) != 0 ) p.Sleep(); else p.Wake();
		} ) );

		r.Def( "void entity:propGravity(number gravity)", OnEnt( "gravity", ( s, e, a ) =>
		{
			int count = e.GetPhysicsObjectCount();
			if ( count > 1 )
			{
				for ( int id = 0; id < count; id++ )
					if ( e.GetPhysicsObjectNum( id ) is { IsValid: true } p ) p.EnableGravity( N( a[1] ) != 0 );
			}
			else PhysManipulate( e, null, null, null, N( a[1] ), null );
		} ) );

		r.Def( "void entity:propDrag( number drag )", OnPhys( "drag", ( s, e, p, a ) => p.EnableDrag( N( a[1] ) != 0 ) ) );
		r.Def( "void entity:propInertia( vector inertia )", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !ValidAction( s, e, "inertia" ) ) return null;
			if ( IsZero( V( a[1] ) ) ) return null;
			if ( e!.GetPhysicsObject() is { IsValid: true } p ) p.SetInertia( V( a[1] ) );
			return null;
		} );
		r.Def( "void entity:propSetBuoyancy(number buoyancy)", OnPhys( "buoyancy", ( s, e, p, a ) => p.SetBuoyancyRatio( G.Clamp( N( a[1] ), 0, 1 ) ) ) );
		r.Def( "void entity:propSetFriction(number friction)", OnEnt( "friction", ( s, e, a ) => e.SetFriction( G.Clamp( N( a[1] ), -1000, 1000 ) ) ) );
		r.Def( "number entity:propGetFriction()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			return Valid( e ) ? e!.GetFriction() : s.Throw( "Invalid entity!", 0.0 );
		} );
		r.Def( "void entity:propSetElasticity(number elasticity)", OnEnt( "elasticity", ( s, e, a ) => e.SetElasticity( G.Clamp( N( a[1] ), -1000, 1000 ) ) ) );
		r.Def( "number entity:propGetElasticity()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			return ValidAction( s, e, "elasticity" ) ? e!.GetElasticity() : 0.0;
		} );

		r.Def( "void entity:propMakePersistent(number persistent)", OnEnt( "persist", ( s, e, a ) =>
		{
			var g = Game( s );
			if ( !g.GetCvarBool( "sbox_persist" ) ) return;
			if ( !CanProperty( s, e, "persist" ) ) return;
			e.SetPersistent( N( a[1] ) != 0 );
		} ) );

		r.Def( "void entity:propPhysicalMaterial(string physprop)", OnEnt( "physprop", ( s, e, a ) =>
		{
			if ( e.GetPhysicsObjectNum( 0 ) is { IsValid: true } p ) p.SetMaterial( S( a[1] ) );
		} ) );
		r.Def( "string entity:propPhysicalMaterial()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", "" );
			return e!.GetPhysicsObject() is { IsValid: true } p ? p.GetMaterial() : "";
		} );

		r.Def( "void entity:propSetVelocity(vector velocity)", OnPhys( "velocitynxt", ( s, e, p, a ) => p.SetVelocity( V( a[1] ) ) ) );
		r.Def( "void entity:propSetVelocityInstant(vector velocity)", OnPhys( "velocityins", ( s, e, p, a ) => p.SetVelocityInstantaneous( V( a[1] ) ) ) );
		r.Def( "void entity:propSetAngVelocity(vector velocity)", OnPhys( "angvel", ( s, e, p, a ) => p.SetAngleVelocity( V( a[1] ) ) ) );
		r.Def( "void entity:propSetAngVelocityInstant(vector velocity)", OnPhys( "angvelinst", ( s, e, p, a ) => p.SetAngleVelocityInstantaneous( V( a[1] ) ) ) );

		r.Def( "void entity:propStatic(number static)", OnEnt( "static", ( s, e, a ) =>
		{
			var st = St( s );
			bool isStatic = st.Static.TryGetValue( e, out var was );
			if ( N( a[1] ) != 0 && !isStatic )
			{
				var phys = e.GetPhysicsObject()!;
				st.Static[e] = phys.IsMotionEnabled();
				e.SetPhysgunDisabled( true );
				e.SetUnFreezable( true );
				phys.EnableMotion( false );
			}
			else if ( N( a[1] ) == 0 && isStatic )
			{
				e.SetPhysgunDisabled( false );
				e.SetUnFreezable( false );
				if ( was )
				{
					var phys = e.GetPhysicsObject()!;
					phys.Wake();
					phys.EnableMotion( true );
				}
				st.Static.Remove( e );
			}
		} ) );

		// Bones

		r.Def( "void bone:boneManipulate(vector pos, angle rot, isFrozen, gravity, collision)", ( s, a, t ) =>
		{
			if ( BoneVerify( s, a[0] ) is not { } v ) return null;
			if ( !ValidAction( s, v.Ent, "manipulate", v.Index ) ) return null;
			var p = (IGamePhysics)a[0]!;
			if ( !NaN( V( a[1] ) ) ) p.SetPos( ClampPos( V( a[1] ) ) );
			if ( !NaN( A( a[2] ) ) ) p.SetAngles( A( a[2] ) );
			p.EnableMotion( N( a[3] ) == 0 );
			p.EnableGravity( N( a[4] ) != 0 );
			p.EnableCollisions( N( a[5] ) != 0 );
			v.Ent.PhysWake();
			return null;
		} );

		r.Def( "void bone:boneFreeze(isFrozen)", OnBone( "", false, ( s, p, a ) => { p.EnableMotion( N( a[1] ) == 0 ); p.Wake(); } ) );

		r.SetCost( 30 );

		r.Def( "void bone:setCollisions(enable)", OnBone( "", false, ( s, p, a ) => { p.EnableCollisions( N( a[1] ) != 0 ); p.Wake(); } ) );
		r.Def( "void bone:setDrag( number drag )", OnBone( "", false, ( s, p, a ) => p.EnableDrag( N( a[1] ) != 0 ) ) );
		r.Def( "void bone:setInertia( vector inertia )", OnBone( "", false, ( s, p, a ) => { if ( !IsZero( V( a[1] ) ) ) p.SetInertia( V( a[1] ) ); } ) );
		r.Def( "void bone:setBuoyancy(number buoyancy)", OnBone( "", false, ( s, p, a ) => p.SetBuoyancyRatio( G.Clamp( N( a[1] ), 0, 1 ) ) ) );
		r.Def( "void bone:setPhysicalMaterial(string material)", ( s, a, t ) =>
		{
			if ( BoneVerify( s, a[0] ) == null ) return null;
			if ( !ValidActionOnBone( s ) ) return null;
			return null;
		} );
		r.Def( "void bone:setVelocity(vector velocity)", OnBone( "velocitynxt", true, ( s, p, a ) => p.SetVelocity( V( a[1] ) ) ) );
		r.Def( "void bone:setVelocityInstant(vector velocity)", OnBone( "velocityins", true, ( s, p, a ) => p.SetVelocityInstantaneous( V( a[1] ) ) ) );
		r.Def( "void bone:setAngVelocity(vector velocity)", OnBone( "angvelnxt", true, ( s, p, a ) => p.SetAngleVelocity( V( a[1] ) ) ) );
		r.Def( "void bone:setAngVelocityInstant(vector velocity)", ( s, a, t ) =>
		{
			if ( BoneVerify( s, a[0] ) == null ) return null;
			ValidActionOnBone( s );
			return null;
		} );

		r.SetCost( 5000 );

		r.Def( "void entity:makeStatue(enable)", ( s, a, t ) =>
		{
			if ( Lua.ToInt( Game( s ).GetCvarNumber( "sbox_E2_canMakeStatue", 1 ) ) == 0 ) return null;
			var e = Resolve( a[0] );
			if ( !ValidAction( s, e, "statue" ) ) return null;
			var st = St( s );
			bool enable = N( a[1] ) != 0;
			if ( enable == st.Statue.ContainsKey( e! ) ) return null;

			int bones = e!.GetPhysicsObjectCount();
			if ( bones < 2 ) return s.Throw<object?>( "You can only makeStatue on ragdolls!", null );

			if ( enable )
			{
				var info = new List<IGameConstraint>();
				for ( int bone = 1; bone < bones; bone++ )
					if ( Game( s ).CreateWeld( e, e, 0, bone, 0 ) is { } c ) info.Add( c );
				st.Statue[e] = info;
			}
			else
			{
				foreach ( var c in st.Statue[e] ) c.Remove();
				st.Statue.Remove( e );
			}
			return null;
		} );

		r.SetCost( 20 );

		r.Def( "void entity:setPos(vector pos)", OnEnt( "pos", ( s, e, a ) => { if ( !NaN( V( a[1] ) ) ) e.SetPos( ClampPos( V( a[1] ) ) ); } ) );
		r.Def( "void entity:setLocalPos(vector pos)", OnEnt( "pos", ( s, e, a ) => { if ( !NaN( V( a[1] ) ) ) e.SetLocalPos( ClampPos( V( a[1] ) ) ); } ) );
		r.Def( "void entity:reposition(vector pos) = e2function void entity:setPos(vector pos)",
			OnEnt( "pos", ( s, e, a ) => { if ( !NaN( V( a[1] ) ) ) e.SetPos( ClampPos( V( a[1] ) ) ); } ), "[deprecated = \"Use setPos instead\"]" );
		r.Def( "void entity:setAng(angle rot)", OnEnt( "ang", ( s, e, a ) => { if ( !NaN( A( a[1] ) ) ) e.SetAngles( A( a[1] ) ); } ) );
		r.Def( "void entity:setLocalAng(angle rot)", OnEnt( "ang", ( s, e, a ) => { if ( !NaN( A( a[1] ) ) ) e.SetLocalAngles( A( a[1] ) ); } ) );
		r.Def( "void entity:rerotate(angle rot) = e2function void entity:setAng(angle rot)",
			OnEnt( "ang", ( s, e, a ) => { if ( !NaN( A( a[1] ) ) ) e.SetAngles( A( a[1] ) ); } ), "[deprecated = \"Use setAng instead\"]" );

		r.Def( "void bone:setPos(vector pos)", OnBone( "pos", true, ( s, p, a ) => { if ( !NaN( V( a[1] ) ) ) p.SetPos( ClampPos( V( a[1] ) ) ); } ) );
		r.Def( "void bone:setAng(angle rot)", OnBone( "ang", true, ( s, p, a ) => { if ( !NaN( A( a[1] ) ) ) p.SetAngles( A( a[1] ) ); } ) );

		r.SetCost( 1 );

		r.Def( "void propSpawnEffect(number on)", ( s, a, t ) => { Chip( s ).SpawnEffect = N( a[0] ) != 0; return null; } );
		r.Def( "void propSpawnUndo(number on)", ( s, a, t ) => { Chip( s ).SpawnUndo = N( a[0] ) != 0; return null; } );
		r.Def( "number propCanCreate()", ( s, a, t ) => WithinLimits( s ) ? 1.0 : 0.0 );
	}
}
