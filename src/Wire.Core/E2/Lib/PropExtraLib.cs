using System;
using System.Collections.Generic;
using Wire.Gates;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// The rest of custom/prop.lua (PropCore): sents, seats, custom props, the dupe flag, ragdolls, parenting, flexes and collision
/// tracking. Shares the state of <see cref="PropLib"/>. Lua quirks of the original are kept (sentGetData(class, key) indexes an
/// undefined global, customPropCanCreate / customPropIsEnabled read values nothing sets, sents never lower the spawn total).
/// </summary>
public static class PropExtraLib
{
	const string File = "entities/gmod_wire_expression2/core/custom/prop.lua:";
	const string CollKey = "propcore_collision";
	const string TrackedKey = "E2TrackedCollisions";
	const string QueuedKey = "E2QueuedCollisions";

	static Exception LuaErr( int line, string msg ) => new E2InternalException( File + line + ": " + msg );

	sealed class CollState
	{
		public bool ProcessNextTick;
		/// <summary>registered_chips: chip to its context.</summary>
		public readonly Dictionary<E2Chip, E2Context> Chips = new();
		/// <summary>child.E2_propcore_antispam.</summary>
		public readonly Dictionary<IGameEntity, double> Antispam = new();
	}

	sealed class Queued
	{
		public IGameEntity Us = null!;
		public GameCollision Xcd = null!;
		public E2Lambda? Cb;
	}

	static CollState Coll( WireWorld w )
	{
		if ( !w.Globals.TryGetValue( CollKey, out var st ) ) w.Globals[CollKey] = st = new CollState();
		return (CollState)st;
	}

	static Dictionary<int, int> Tracked( E2Context s ) => (Dictionary<int, int>)s.Data[TrackedKey]!;
	static List<Queued> Queue( E2Context s ) => (List<Queued>)s.Data[QueuedKey]!;

	static double N( object? v ) => (double)v!;
	static Vec3 V( object? v ) => (Vec3)v!;
	static Ang A( object? v ) => (Ang)v!;
	static string S( object? v ) => (string)v!;
	static WireEntityRef Null => WireEntityRef.Null;

	// ---- Lua value casts (E2Lib.castE2ValueToLuaValue) ----

	/// <summary>A Lua table as handed to a sent: numbers (double) and strings as keys.</summary>
	public static Dictionary<object, object?> ToLuaTable( E2Table t )
	{
		var res = new Dictionary<object, object?>();
		foreach ( var (i, value) in t.N ) res[i] = CastE2( t.NTypes.GetValueOrDefault( i, "" ), value );
		foreach ( var (k, value) in t.S ) res[k] = CastE2( t.STypes.GetValueOrDefault( k, "" ), value );
		return res;
	}

	/// <summary>An E2 value as the Lua value of its type id: tables unpack, entities resolve, the rest stays; types Lua has no value for are nil.</summary>
	static object? CastE2( string type, object? v ) => type switch
	{
		"n" or "s" or "v" or "a" => v,
		"e" => Resolve( v ),
		"t" => v is E2Table t ? ToLuaTable( t ) : null,
		"r" => v is List<object?> l ? ArrayToLua( l ) : null,
		_ => v is Vec3 or Ang or WireColor ? v : null,
	};

	static Dictionary<object, object?> ArrayToLua( List<object?> l )
	{
		var d = new Dictionary<object, object?>();
		for ( int i = 0; i < l.Count; i++ ) d[(double)(i + 1)] = l[i] is WireEntityRef r ? Resolve( r ) : l[i];
		return d;
	}

	static string LuaType( object? v ) => v switch
	{
		null => "nil",
		double => "number",
		string => "string",
		bool => "boolean",
		Vec3 => "vector",
		Ang => "angle",
		Dictionary<object, object?> => "table",
		IGameEntity => "entity",
		_ => "userdata",
	};

	static bool Num3( Dictionary<object, object?> t, out double a, out double b, out double c )
	{
		a = b = c = 0;
		return t.TryGetValue( 1.0, out var x ) && x is double xa && (a = xa) == a && t.TryGetValue( 2.0, out var y ) && y is double yb && (b = yb) == b
			&& t.TryGetValue( 3.0, out var z ) && z is double zc && (c = zc) == c || (t.TryGetValue( 1.0, out x ) && x is double && t.TryGetValue( 2.0, out y ) && y is double && t.TryGetValue( 3.0, out z ) && z is double);
	}

	/// <summary>castE2ValueToLuaValue(typeId, value) for a value that already is a Lua value; null when it cannot be cast.</summary>
	static object? CastToType( string typeId, object? v )
	{
		switch ( typeId )
		{
			case "boolean": return v is double d ? d > 0 : null;
			case "number":
				if ( v is double ) return v;
				return v is string str ? ParseNumber( str ) : null;
			case "string": return v is string ? v : v is double n ? Lua.Num( n ) : null;
			case "table": return v is Dictionary<object, object?> ? v : v is Vec3 vv ? Vec( vv.X, vv.Y, vv.Z ) : v is Ang aa ? Vec( aa.P, aa.Y, aa.R ) : v is WireColor c ? Vec( c.R, c.G, c.B, c.A ) : null;
			case "entity": return v is IGameEntity ? v : null;
			case "vector":
				if ( v is Vec3 ) return v;
				return v is Dictionary<object, object?> tv && NumAt( tv, 3 ) ? new Vec3( (double)tv[1.0]!, (double)tv[2.0]!, (double)tv[3.0]! ) : null;
			case "angle":
				if ( v is Ang ) return v;
				return v is Dictionary<object, object?> ta && NumAt( ta, 3 ) ? new Ang( (double)ta[1.0]!, (double)ta[2.0]!, (double)ta[3.0]! ) : null;
			case "color":
				if ( v is WireColor ) return v;
				if ( v is Vec3 cv ) return new WireColor( cv.X, cv.Y, cv.Z );
				return v is Dictionary<object, object?> tc && NumAt( tc, 3 ) ? new WireColor( (double)tc[1.0]!, (double)tc[2.0]!, (double)tc[3.0]!, tc.TryGetValue( 4.0, out var al ) && al is double ad ? ad : 255 ) : null;
			default: return null;
		}
	}

	static Dictionary<object, object?> Vec( params double[] v )
	{
		var d = new Dictionary<object, object?>();
		for ( int i = 0; i < v.Length; i++ ) d[(double)(i + 1)] = v[i];
		return d;
	}

	static bool NumAt( Dictionary<object, object?> t, int count )
	{
		for ( int i = 1; i <= count; i++ )
			if ( !t.TryGetValue( (double)i, out var x ) || x is not double ) return false;
		return true;
	}

	static object? ParseNumber( string s )
	{
		s = s.Trim();
		if ( s.StartsWith( "0x" ) || s.StartsWith( "0X" ) )
			return long.TryParse( s.Substring( 2 ), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out var h ) ? (double)h : null;
		return double.TryParse( s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d ) && !s.EndsWith( "." ) | s.Length > 1 ? d : null;
	}

	// ---- sents ----

	static string FormatDefault( object? val )
		=> val == null ? "<no default value>" : val is bool b ? (b ? "true (1)" : "false (0)") : val is double d ? Lua.Num( d ) : val is Vec3 or Ang ? val.ToString()! : Lua.ToStr( val );

	static GameSentClass? Registered( E2Context s, string cls )
	{
		foreach ( var c in Game( s ).SentRegistry() ) if ( c.Name == cls ) return c;
		return null;
	}

	static bool WhitelistOn( E2Context s ) => Game( s ).GetCvarNumber( "wire_expression2_propcore_sents_whitelist", 0 ) != 0;
	static bool SentsEnabled( E2Context s ) => Game( s ).GetCvarNumber( "wire_expression2_propcore_sents_enabled", 1 ) != 0;

	static E2Table SubTable( GameSentParam p )
	{
		var t = new E2Table();
		t.S["type"] = p.TypeId; t.STypes["type"] = "s";
		t.S["default_value"] = FormatDefault( p.Default ); t.STypes["default_value"] = "s";
		t.S["description"] = p.Description ?? "<no description>"; t.STypes["description"] = "s";
		t.Size = 3;
		return t;
	}

	/// <summary>PropCore.CreateSent(self, class, pos, angles, freeze, data).</summary>
	static object? CreateSent( E2Context s, string cls, Vec3 pos, Ang angles, double freeze, E2Table? dataTable )
	{
		var g = Game( s );
		var ply = Player( s );
		if ( !SentsEnabled( s ) ) return s.Throw( "Sent spawning is disabled by server! (wire_expression2_propcore_sents_enabled)", Null );
		if ( !g.CanSpawnSentHook( cls, s.Entity ) ) return s.Throw<object?>( "A hook prevented this sent to be spawned!", null );
		if ( !PropLib.WithinLimits( s ) ) return s.Throw( "Prop limit reached! (cooldown or max)", Null );
		if ( !g.CanSpawnSent( ply, cls ) ) return Null;

		pos = new Vec3( G.Clamp( pos.X, -16384, 16384 ), G.Clamp( pos.Y, -16384, 16384 ), G.Clamp( pos.Z, -16384, 16384 ) );

		IGameEntity? entity = null;
		var registered = Registered( s, cls);
		bool tab = g.IsSpawnableEntity( cls );
		if ( WhitelistOn( s ) && registered == null && tab )
			return s.Throw( "Spawning entity '" + cls + "' is not allowed! wire_expression2_propcore_sents_whitelist is enabled.", Null );
		if ( registered == null && !tab )
			return s.Throw( "Sent class '" + cls + "' is not registered nor in entity tab!", Null );

		var data = dataTable != null ? ToLuaTable( dataTable ) : new Dictionary<object, object?>();
		if ( registered != null )
		{
			if ( data.TryGetValue( "Model", out var mv ) && mv is string model )
			{
				if ( model.Length == 0 && registered.DefaultModel is { } dm ) { data["Model"] = model = dm; }
				if ( !g.IsValidProp( model ) ) return s.Throw( "'" + model + "' is not a valid model!", Null );
				if ( !g.CanModel( ply, model, 0 ) ) return s.Throw( "You are not allowed to spawn model '" + model + "'", Null );
			}

			foreach ( var k in data.Keys )
			{
				string name = k is string ks ? ks : Lua.Num( (double)k );
				bool known = registered.Params.Exists( p => p.Name == name )
					|| (name == "_preFactory" && registered.HasPreFactory) || (name == "_postFactory" && registered.HasPostFactory);
				if ( !known ) return s.Throw( "Invalid parameter name '" + name + "'. You can use sentGetData(\"" + cls + "\") to get list of valid parameters.", Null );
				if ( name == "_preFactory" || name == "_postFactory" ) return s.Throw( "'" + name + "' is reserved parameter name. You can't assign value to it!", Null );
			}

			var entityData = new Dictionary<string, object?>();
			foreach ( var p in registered.Params )
			{
				if ( data.TryGetValue( p.Name, out var value ) && value != null )
				{
					var res = CastToType( p.TypeId, value );
					if ( res == null )
						return s.Throw( "Incorrect parameter '" + p.Name + "' type during spawning '" + cls + "'. Expected '" + p.TypeId + "'. Received '" + LuaType( value ).ToLowerInvariant() + "'", Null );
					entityData[p.Name] = res;
				}
				else if ( p.Default != null ) entityData[p.Name] = p.Default;
				else s.Throw( "Missing parameter '" + p.Name + "' and no default value is registered.", Null );
			}

			var result = g.SpawnRegisteredSent( ply, registered, pos, angles, entityData );
			entity = result.Entity;
			if ( entity == null )
			{
				if ( result.FactoryError != null )
					return s.Throw( "Failed to spawn '" + cls + "'. " + result.FactoryError + " (Is your data valid?)", Null );
				return s.Throw( "Failed to spawn '" + cls + "'. (Internal error). Traceback: " + (result.InternalError ?? ""), Null );
			}
		}
		else
		{
			if ( g.SentAdminOnly( cls ) && !(ply?.IsAdmin() ?? false) )
				return s.Throw( "You do not have permission to spawn '" + cls + "' (admin-only)!", Null );
			entity = g.SpawnEntityTabSent( ply, cls, pos, angles );
		}

		if ( !Valid( entity ) ) return Null;

		var phys = entity!.GetPhysicsObject();
		if ( phys is { IsValid: true } )
		{
			if ( !(double.IsNaN( angles.P ) || double.IsNaN( angles.Y ) || double.IsNaN( angles.R )) ) phys.SetAngles( angles );
			phys.Wake();
			if ( freeze > 0 ) phys.EnableMotion( false );
		}

		var chip = PropLib.Chip( s );
		var st = PropLib.St( s );
		// The original lowers self.player.E2totalspawnedprops, a field nothing reads: the shared total only ever grows for sents.
		CallOnRemove( World( s ), entity, "wire_expression2_propcore_remove", e => chip.Spawned.Remove( e ) );
		chip.Spawned[entity] = chip.SpawnUndo;
		st.TotalSpawned++;
		var key = (object)ply!;
		st.Temp[key] = (st.Temp[key].Time, st.Temp[key].Count + 1);
		return Ref( s, entity );
	}

	static E2Fn SentSpawn( bool pos, bool rot, bool frozen, bool data ) => ( s, a, t ) =>
	{
		if ( !PropLib.ValidAction( s, null, "spawn" ) ) return Null;
		int i = 1;
		var chip = ChipEntity( s )!;
		Vec3 p = pos ? V( a[i++] ) : chip.GetPos() + chip.GetUp() * 25;
		Ang r = rot ? A( a[i++] ) : chip.GetAngles();
		double f = frozen ? N( a[i++] ) : 1;
		return CreateSent( s, S( a[0] ), p, r, f, data ? (E2Table)a[i]! : null );
	};

	static E2Fn SentNeed( Func<E2Context, GameSentClass, string, object?> body, object? onMissing )
		=> ( s, a, t ) =>
		{
			string cls = S( a[0] );
			var sent = Registered( s, cls );
			if ( sent == null ) { s.Throw( "No class '" + cls + "' found in sent registry", onMissing ); return onMissing is E2Table ? new E2Table() : onMissing; }
			return body( s, sent, cls );
		};

	static E2Fn SentKey( int line, Func<GameSentParam, object?> body, object? bad ) => ( s, a, t ) =>
	{
		string cls = S( a[0] ), key = S( a[1] );
		var sent = Registered( s, cls );
		if ( sent == null ) return s.Throw( "No class '" + cls + "' found in sent registry", bad );
		var p = sent.Params.Find( x => x.Name == key );
		if ( p == null ) return s.Throw( "Class '" + cls + "' does not have any value at key '" + key + "'", bad );
		if ( key == "_preFactory" || key == "_postFactory" ) return s.Throw( "Prohibited key '" + key + "'", bad );
		return body( p );
	};

	static E2Fn SentMap( Func<GameSentParam, object?> value, string type ) => SentNeed( ( s, sent, cls ) =>
	{
		var res = new E2Table();
		foreach ( var p in sent.Params ) { res.S[p.Name] = value( p )!; res.STypes[p.Name] = type; res.Size++; }
		return res;
	}, new E2Table() );

	// ---- the dupe flag ----

	static bool CanMarkDupeable( E2Context s, IGameEntity? ent )
	{
		var ply = Player( s );
		if ( !Game( s ).DuplicatorIsAllowed( ent?.ClassName ?? "NULL" ) ) return false;
		if ( ent?.GetMarkedNoDupeBy() is { } by && by == ply?.SteamID() ) return true;
		return ent?.GetDoNotDuplicate() != true;
	}

	// ---- ragdolls ----

	static List<IGamePhysics?> GetBones( IGameEntity ent )
	{
		var l = new List<IGamePhysics?>();
		int count = ent.GetPhysicsObjectCount();
		for ( int i = 0; i < count; i++ ) l.Add( ent.GetPhysicsObjectNum( i ) );
		return l;
	}

	static bool IsNaN( Vec3 v ) => double.IsNaN( v.X ) || double.IsNaN( v.Y ) || double.IsNaN( v.Z );
	static bool IsNaN( Ang v ) => double.IsNaN( v.P ) || double.IsNaN( v.Y ) || double.IsNaN( v.R );
	static Vec3 Clamp( Vec3 v ) => new( G.Clamp( v.X, -16384, 16384 ), G.Clamp( v.Y, -16384, 16384 ), G.Clamp( v.Z, -16384, 16384 ) );
	static void SetPos( IGamePhysics p, Vec3 v ) { if ( !IsNaN( v ) ) p.SetPos( Clamp( v ) ); }
	static void SetAng( IGamePhysics p, Ang v ) { if ( !IsNaN( v ) ) p.SetAngles( v ); }

	static IGamePhysics Bone( List<IGamePhysics?> bones, double k )
		=> k >= 0 && k < bones.Count && k == Math.Floor( k ) && bones[(int)k] is { } b ? b : throw new E2InternalException( "attempt to index a nil value" );

	static void ApplyPose( E2Context s, IGameEntity ent, E2Table pose, List<IGamePhysics?> bones, Vec3 originPos, Ang originAng )
	{
		s.Prf += pose.Size * 2;
		foreach ( var (k, v) in pose.N )
		{
			var sub = v as E2Table ?? throw new E2InternalException( "attempt to index local 'v' (a nil value)" );
			var (pos, ang) = SourceMath.LocalToWorld( (Vec3)sub.N[1.0], (Ang)sub.N[2.0], originPos, originAng );
			var b = Bone( bones, k );
			SetAng( b, ang );
			SetPos( b, pos );
		}
		ent.PhysWake();
	}

	// ---- parenting ----

	static int ChildLength( IGameEntity cur, int count )
	{
		int max = 0;
		foreach ( var c in cur.GetChildren() ) max = Math.Max( max, ChildLength( c, count + 1 ) );
		return Math.Max( max, count );
	}

	static bool ParentCheck( IGameEntity child, IGameEntity? parent )
	{
		int parents = 0;
		while ( parent is { IsValid: true } ) { parents++; parent = parent.GetParent(); }
		return parents + ChildLength( child, 1 ) <= 16;
	}

	static bool ParentAntispam( E2Context s, IGameEntity child )
	{
		var st = Coll( World( s ) );
		double now = World( s ).CurTime;
		if ( st.Antispam.TryGetValue( child, out var until ) && until > now ) return false;
		st.Antispam[child] = now + 0.06;
		return true;
	}

	/// <summary>The checks both parentTo overloads share; null when the parenting may go ahead.</summary>
	static bool ParentChecks( E2Context s, IGameEntity? ent, IGameEntity? target )
	{
		if ( !PropLib.ValidAction( s, ent, "parent" ) ) return s.Throw( "You do not have permission to parent to this prop!", false );
		if ( !Valid( target ) ) return s.Throw( "Target prop is invalid.", false );
		if ( !IsOwner( s, target ) ) return s.Throw( "You do not own the target prop!", false );
		if ( !ParentAntispam( s, ent! ) ) return s.Throw( "You are parenting too fast!", false );
		if ( ent == target ) return s.Throw( "You cannot parent a prop to itself", false );
		if ( !ParentCheck( ent!, target ) ) return s.Throw( "Parenting chain of entities can't exceed 16 or crash may occur", false );
		return true;
	}

	// ---- collision tracking ----

	static void CollisionHandler( WireWorld w )
	{
		var st = Coll( w );
		foreach ( var (chip, ctx) in new List<KeyValuePair<E2Chip, E2Context>>( st.Chips ) )
		{
			if ( !chip.IsValid ) continue;
			if ( !chip.HasError )
			{
				var queue = Queue( ctx );
				foreach ( var i in queue.ToArray() )
				{
					if ( !Tracked( ctx ).ContainsKey( i.Us.EntIndex ) ) continue;
					var args = new object?[] { Ref( w.GameOrEmpty, i.Us ), Ref( w.GameOrEmpty, i.Xcd.HitEntity ), i.Xcd };
					if ( i.Cb != null )
					{
						var cb = i.Cb;
						chip.RunProtected( () => cb.Fn( args ) );
						if ( chip.HasError ) break;
					}
					chip.ExecuteEvent( "entityCollision", args );
					if ( chip.HasError ) break;
				}
			}
			Data( ctx )[QueuedKey] = new List<Queued>();
		}
		st.ProcessNextTick = false;
	}

	static Dictionary<string, object?> Data( E2Context s ) => s.Data;

	static void StartTracking( E2Context s, IGameEntity ent, int entIndex, E2Lambda? lambda )
	{
		var w = World( s );
		var st = Coll( w );
		int id = ent.AddCollisionCallback( cd =>
		{
			Queue( s ).Add( new Queued { Us = ent, Xcd = cd, Cb = lambda } );
			if ( !st.ProcessNextTick )
			{
				st.ProcessNextTick = true;
				w.Timers.Simple( 0, () => CollisionHandler( w ) );
			}
		} );
		Tracked( s )[entIndex] = id;
		CallOnRemove( w, ent, "E2Chip_CCB" + id, e => Tracked( s ).Remove( entIndex ) );
	}

	static E2Fn Getter( Func<GameCollision, object?> get, object? bad ) => ( s, a, t )
		=> a[0] is GameCollision c ? get( c ) : s.Throw( "Invalid collision data!", bad );

	static E2Fn HitPos() => ( s, a, t ) => a[0] is GameCollision c ? c.HitPos : s.Throw( "Invalid collision data!", Vec3.Zero );

	public static void Register( E2Registry r )
	{
		r.RegisterCallback( "construct", s =>
		{
			s.Data[TrackedKey] = new Dictionary<int, int>();
			s.Data[QueuedKey] = new List<Queued>();
			return null;
		} );
		r.RegisterCallback( "destruct", s =>
		{
			if ( s.Data.TryGetValue( TrackedKey, out var tr ) && tr is Dictionary<int, int> tracked )
			{
				foreach ( var (k, v) in tracked )
				{
					var ent = Game( s ).GetEntity( k );
					if ( Valid( ent ) )
					{
						RemoveCallOnRemove( World( s ), ent!, "E2Chip_CCB" + v );
						ent!.RemoveCollisionCallback( v );
					}
				}
			}
			if ( s.Entity != null ) Coll( s.Entity.World ).Chips.Remove( s.Entity );
			return null;
		} );

		r.RegisterEvent( "entityCollision", new[] { ("Entity", "e"), ("HitEntity", "e"), ("CollisionData", "xcd") },
			ctx => { if ( ctx.Entity != null ) Coll( ctx.Entity.World ).Chips[ctx.Entity] = ctx; } );

		// ---- sents ----
		r.SetCost( 150 );
		r.Def( "entity sentSpawn(string class)", SentSpawn( false, false, false, false ) );
		r.Def( "entity sentSpawn(string class, vector pos)", SentSpawn( true, false, false, false ) );
		r.Def( "entity sentSpawn(string class, table data)", SentSpawn( false, false, false, true ) );
		r.Def( "entity sentSpawn(string class, vector pos, table data)", SentSpawn( true, false, false, true ) );
		r.Def( "entity sentSpawn(string class, vector pos, angle rot)", SentSpawn( true, true, false, false ) );
		r.Def( "entity sentSpawn(string class, vector pos, angle rot, table data)", SentSpawn( true, true, false, true ) );
		r.Def( "entity sentSpawn(string class, vector pos, angle rot, number frozen)", SentSpawn( true, true, true, false ) );
		r.Def( "entity sentSpawn(string class, vector pos, angle rot, number frozen, table data)", SentSpawn( true, true, true, true ) );

		r.SetCost( 25 );
		r.Def( "array sentGetWhitelisted()", ( s, a, t ) =>
		{
			var res = new List<object?>();
			foreach ( var c in Game( s ).SentRegistry() ) res.Add( c.Name );
			return res;
		}, "[nodiscard]" );

		r.SetCost( 30 );
		r.Def( "table sentGetData(string class)", SentNeed( ( s, sent, cls ) =>
		{
			var res = new E2Table();
			foreach ( var p in sent.Params ) { res.S[p.Name] = SubTable( p ); res.STypes[p.Name] = "t"; res.Size++; }
			return res;
		}, new E2Table() ), "[nodiscard]" );

		r.SetCost( 10 );
		r.Def( "table sentGetData(string class, string key)", ( s, a, t ) =>
		{
			string cls = S( a[0] ), key = S( a[1] );
			var sent = Registered( s, cls );
			if ( sent == null ) return s.Throw( "No class '" + cls + "' found in sent registry", new E2Table() );
			if ( !sent.Params.Exists( p => p.Name == key ) && !(key == "_preFactory" && sent.HasPreFactory) && !(key == "_postFactory" && sent.HasPostFactory) )
				return s.Throw( "Class '" + cls + "' does not have any value at key '" + key + "'", new E2Table() );
			if ( key == "_preFactory" || key == "_postFactory" ) return s.Throw( "Prohibited key '" + key + "'", new E2Table() );
			// The original goes on to index `tbl`, which is no variable of that function.
			throw LuaErr( 603, "attempt to index global 'tbl' (a nil value)" );
		}, "[nodiscard]" );

		r.SetCost( 25 );
		r.Def( "table sentGetDataTypes(string class)", SentMap( p => p.TypeId, "s" ), "[nodiscard]" );
		r.SetCost( 5 );
		r.Def( "string sentGetDataType(string class, string key)", SentKey( 633, p => p.TypeId, "" ), "[nodiscard]" );
		r.SetCost( 25 );
		r.Def( "table sentGetDataDefaultValues(string class)", SentMap( p => FormatDefault( p.Default ), "s" ), "[nodiscard]" );
		r.SetCost( 5 );
		r.Def( "string sentGetDataDefaultValue(string class, string key)", SentKey( 663, p => FormatDefault( p.Default ), "" ), "[nodiscard]" );
		r.SetCost( 25 );
		r.Def( "table sentGetDataDescriptions(string class)", SentMap( p => p.Description ?? "<no description>", "s" ), "[nodiscard]" );
		r.SetCost( 5 );
		r.Def( "string sentGetDataDescription(string class, string key)", SentKey( 693, p => p.Description ?? "<no description>", "" ), "[nodiscard]" );

		r.SetCost( 5 );
		r.Def( "number sentCanCreate()", ( s, a, t ) => PropLib.WithinLimits( s ) ? 1.0 : 0.0, "[nodiscard]" );
		r.Def( "number sentCanCreate(string class)", ( s, a, t ) =>
		{
			if ( !PropLib.WithinLimits( s ) ) return 0.0;
			string cls = S( a[0] );
			if ( Registered( s, cls ) != null ) return 1.0;
			if ( Game( s ).IsSpawnableEntity( cls ) && !WhitelistOn( s ) ) return 1.0;
			return 0.0;
		}, "[nodiscard]" );

		r.SetCost( 1 );
		r.Def( "number sentIsWhitelist()", ( s, a, t ) => WhitelistOn( s ) ? 1.0 : 0.0, "[nodiscard]" );
		r.SetCost( 1 );
		r.Def( "number sentIsEnabled()", ( s, a, t ) => SentsEnabled( s ) ? 1.0 : 0.0, "[nodiscard]" );

		// ---- seats ----
		r.SetCost( 50 );
		r.Def( "entity seatSpawn(string model, number frozen)", ( s, a, t ) =>
		{
			if ( !PropLib.ValidAction( s, null, "spawn" ) ) return Null;
			string model = S( a[0] ) == "" ? "models/nova/airboat_seat.mdl" : S( a[0] );
			var chip = ChipEntity( s )!;
			return PropLib.CreateProp( s, model, chip.LocalToWorld( new Vec3( 0, 0, 25 ) ), chip.GetAngles(), N( a[1] ), "Seat_Airboat" );
		} );
		r.Def( "entity seatSpawn(string model, vector pos, angle rot, number frozen)", ( s, a, t ) =>
		{
			if ( !PropLib.ValidAction( s, null, "spawn" ) ) return Null;
			string model = S( a[0] ) == "" ? "models/nova/airboat_seat.mdl" : S( a[0] );
			return PropLib.CreateProp( s, model, V( a[1] ), A( a[2] ), N( a[3] ), "Seat_Airboat" );
		} );
		r.Def( "entity seatSpawn(string model, vector pos, angle rot, number frozen, string vehicleType)", ( s, a, t ) =>
		{
			if ( !PropLib.ValidAction( s, null, "spawn" ) ) return Null;
			string model = S( a[0] ) == "" ? "models/nova/airboat_seat.mdl" : S( a[0] );
			string type = S( a[4] ) == "" ? "Seat_Airboat" : S( a[4] );
			return PropLib.CreateProp( s, model, V( a[1] ), A( a[2] ), N( a[3] ), type );
		} );

		// ---- custom props ----
		r.SetCost( 900 );
		r.Def( "entity customPropSpawn(table convexes)", ( s, a, t ) =>
		{
			var chip = ChipEntity( s )!;
			return CustomProp( s, (E2Table)a[0]!, chip.GetPos() + chip.GetUp() * 25, chip.GetAngles() );
		} );
		r.Def( "entity customPropSpawn(table convexes, vector pos)", ( s, a, t ) => CustomProp( s, (E2Table)a[0]!, V( a[1] ), ChipEntity( s )!.GetAngles() ) );
		r.Def( "entity customPropSpawn(table convexes, angle ang)", ( s, a, t ) =>
		{
			var chip = ChipEntity( s )!;
			return CustomProp( s, (E2Table)a[0]!, chip.GetPos() + chip.GetUp() * 25, A( a[1] ) );
		} );
		r.Def( "entity customPropSpawn(table convexes, vector pos, angle ang)", ( s, a, t ) => CustomProp( s, (E2Table)a[0]!, V( a[1] ), A( a[2] ) ) );
		r.Def( "entity customPropSpawn(table convexes, vector pos, angle ang, number frozen)", ( s, a, t ) => CustomProp( s, (E2Table)a[0]!, V( a[1] ), A( a[2] ) ) );

		r.SetCost( 1 );
		r.Def( "number customPropCanCreate()", ( s, a, t ) => throw LuaErr( 789, "attempt to compare nil with number" ), "[nodiscard]" );
		r.Def( "number customPropIsEnabled()", ( s, a, t ) => throw LuaErr( 794, "attempt to index global 'wire_expression2_propcore_customprops_enabled' (a nil value)" ), "[nodiscard]" );
		r.Def( "number customPropsLeft()", ( s, a, t ) => Math.Max( 0, Math.Floor( CustomMax( s ) ) ), "[nodiscard]" );
		r.Def( "number customPropsMax()", ( s, a, t ) => CustomMax( s ), "[nodiscard]" );
		r.Def( "number customPropConvexesMax()", ( s, a, t ) => Game( s ).GetCvarNumber( "wire_customprops_convexes_max", 12 ), "[nodiscard]" );
		r.Def( "number customPropVerticesMax()", ( s, a, t ) => Game( s ).GetCvarNumber( "wire_customprops_vertices_max", 64 ), "[nodiscard]" );
		r.Def( "number customPropMinVertexDistance()", ( s, a, t ) => Game( s ).GetCvarNumber( "wire_customprops_minvertexdistance", 0.2 ), "[nodiscard]" );
		r.Def( "number customPropHullSizeMax()", ( s, a, t ) => Game( s ).GetCvarNumber( "wire_customprops_hullsize_max", 2048 ), "[nodiscard]" );
		r.SetCost( 1 );
		// self.player.customPropsSpawned is never assigned by anything, so it reads nil and the function gives 0.
		r.Def( "number customPropsSpawned()", ( s, a, t ) => 0.0, "[nodiscard]" );

		// ---- dupe flag ----
		r.SetCost( 1 );
		r.Def( "number entity:propIsDupeable()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			return (e?.GetDoNotDuplicate() == true || !Game( s ).DuplicatorIsAllowed( e?.ClassName ?? "NULL" )) ? 0.0 : 1.0;
		}, "[nodiscard]" );
		r.Def( "number entity:propCanSetDupeable()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", 0.0 );
			return CanMarkDupeable( s, e ) ? 1.0 : 0.0;
		}, "[nodiscard]" );
		r.SetCost( 2 );
		r.Def( "void entity:propNoDupe(number noDupe)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, "noDupe" ) ) return null;
			bool noDupe = N( a[1] ) != 0;
			if ( !CanMarkDupeable( s, e ) ) return s.Throw<object?>( "Can't mark this entity as " + (noDupe ? "un" : "") + "dupeable!", null );
			e!.SetNoDupe( Player( s )!.SteamID(), noDupe );
			return null;
		} );

		// ---- ragdolls ----
		r.SetCost( 60 );
		r.Def( "void entity:ragdollFreeze(isFrozen)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, "freeze" ) ) return null;
			foreach ( var b in GetBones( e! ) ) if ( b != null ) { b.EnableMotion( N( a[1] ) == 0 ); b.Wake(); }
			return null;
		} );
		r.SetCost( 5 );
		r.Def( "angle entity:ragdollGetAng()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, null ) ) return Ang.Zero;
			var phys = e!.GetPhysicsObject();
			return phys is { IsValid: true } ? phys.GetAngles() : s.Throw( "Tried to use entity without physics", Ang.Zero );
		} );
		r.SetCost( 150 );
		r.Def( "void entity:ragdollSetPos(vector pos)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, "pos" ) ) return null;
			foreach ( var b in GetBones( e! ) ) if ( b != null ) SetPos( b, e!.WorldToLocal( b.GetPos() ) + V( a[1] ) );
			e!.PhysWake();
			return null;
		} );
		r.Def( "void entity:ragdollSetAng(angle rot)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, "rot" ) ) return null;
			var o = e!.GetPhysicsObject()!.GetAngles();
			foreach ( var b in GetBones( e ) ) if ( b != null ) SetAng( b, b.AlignAngles( o, A( a[1] ) ) );
			e.PhysWake();
			return null;
		} );
		r.Def( "table entity:ragdollGetPose()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw( "Invalid entity!", new E2Table() );
			var pose = new E2Table();
			var bones = GetBones( e! );
			var originPos = bones[0]!.GetPos();
			var originAng = bones[0]!.GetAngles();
			int size = 0;
			for ( int k = 0; k < bones.Count; k++ )
			{
				var value = new E2Table();
				var (pos, ang) = SourceMath.WorldToLocal( bones[k]!.GetPos(), bones[k]!.GetAngles(), originPos, originAng );
				value.N[1] = pos; value.N[2] = ang;
				value.NTypes[1] = "v"; value.NTypes[2] = "a";
				value.Size = 2;
				pose.N[k] = value;
				pose.NTypes[k] = "t";
				size++;
			}
			pose.STypes["_origina"] = "a";
			pose.S["_origina"] = bones[0]!.GetAngles();
			pose.Size = size + 1;
			return pose;
		} );
		r.Def( "void entity:ragdollSetPose(table pose, rotate)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, "pose" ) ) return null;
			var pose = (E2Table)a[1]!;
			if ( pose.Size == 0 ) return null;
			var bones = GetBones( e! );
			var originPos = bones[0]!.GetPos();
			Ang originAng = N( a[2] ) != 0 ? bones[0]!.GetAngles()
				: pose.STypes.TryGetValue( "_origina", out var st ) && st == "a" ? (Ang)pose.S["_origina"] : Ang.Zero;
			ApplyPose( s, e!, pose, bones, originPos, originAng );
			return null;
		} );
		r.Def( "void entity:ragdollSetPose(table pose)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, "pose" ) ) return null;
			var pose = (E2Table)a[1]!;
			if ( pose.Size == 0 ) return null;
			var bones = GetBones( e! );
			ApplyPose( s, e!, pose, bones, bones[0]!.GetPos(), bones[0]!.GetAngles() );
			return null;
		} );

		// ---- parenting ----
		r.SetCost( 20 );
		r.Def( "void entity:parentTo(entity target)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			var target = Resolve( a[1] );
			if ( !ParentChecks( s, e, target ) ) return null;
			e!.SetParent( target );
			return null;
		} );
		r.Def( "void entity:parentToAttachment(entity target, string attachmentName)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			var target = Resolve( a[1] );
			if ( !ParentChecks( s, e, target ) ) return null;
			e!.SetParent( target );
			e.Fire( "SetParentAttachmentMaintainOffset", S( a[2] ), 0 );
			return null;
		} );
		r.SetCost( 5 );
		E2Fn deparent = ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, "deparent" ) ) return null;
			e!.SetParent( null );
			return null;
		};
		r.Def( "void entity:deparent()", deparent );
		r.Def( "void entity:parentTo() = e2function void entity:deparent()", deparent );

		// ---- flexes ----
		r.SetCost( 10 );
		r.Def( "void entity:setEyeTarget(vector pos)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, null ) ) return null;
			e!.SetEyeTarget( V( a[1] ) );
			return null;
		} );
		r.Def( "void entity:setFlexWeight(number flex, number weight)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, null ) ) return null;
			e!.SetFlexWeight( Lua.ToInt( N( a[1] ) ), N( a[2] ) );
			return null;
		} );
		r.SetCost( 30 );
		r.Def( "void entity:setEyeTargetLocal(vector pos)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, null ) ) return null;
			var pos = V( a[1] );
			if ( !e!.IsRagdoll() && e.GetAttachment( e.LookupAttachment( "eyes" ) ) is { } att )
				pos = SourceMath.LocalToWorld( pos, Ang.Zero, att.Pos, att.Ang ).Pos;
			e.SetEyeTarget( pos );
			return null;
		} );
		r.Def( "void entity:setEyeTargetWorld(vector pos)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, null ) ) return null;
			var pos = V( a[1] );
			if ( e!.IsRagdoll() && e.GetAttachment( e.LookupAttachment( "eyes" ) ) is { } att )
				pos = SourceMath.WorldToLocal( pos, Ang.Zero, att.Pos, att.Ang ).Pos;
			e.SetEyeTarget( pos );
			return null;
		} );
		r.SetCost( 20 );
		r.Def( "void entity:setFlexWeight(string flex, number weight)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( e?.GetFlexIDByName( S( a[1] ) ) is not { } id ) return null;
			if ( !PropLib.ValidAction( s, e, null ) ) return null;
			e.SetFlexWeight( id, N( a[2] ) );
			return null;
		} );
		r.Def( "void entity:setFlexScale(number scale)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !PropLib.ValidAction( s, e, null ) ) return null;
			e!.SetFlexScale( N( a[1] ) );
			return null;
		} );

		// ---- collision data ----
		r.SetCost( 20 );
		r.Def( "table collision:toTable()", ( s, a, t ) =>
		{
			var res = new E2Table();
			if ( a[0] is not GameCollision c ) return res;
			void V3( string k, Vec3 v ) { res.S[k] = v; res.STypes[k] = "v"; }
			void Nm( string k, double v ) { res.S[k] = v; res.STypes[k] = "n"; }
			V3( "HitPos", c.HitPos ); V3( "HitNormal", c.HitNormal ); V3( "HitSpeed", c.HitSpeed );
			V3( "OurOldVelocity", c.OurOldVelocity ); V3( "TheirOldVelocity", c.TheirOldVelocity );
			V3( "OurNewVelocity", c.OurNewVelocity ); V3( "TheirNewVelocity", c.TheirNewVelocity );
			V3( "OurOldAngularVelocity", c.OurOldAngularVelocity ); V3( "TheirOldAngularVelocity", c.TheirOldAngularVelocity );
			Nm( "Speed", c.Speed ); Nm( "DeltaTime", c.DeltaTime ); Nm( "OurSurfaceProps", c.OurSurfaceProps ); Nm( "TheirSurfaceProps", c.TheirSurfaceProps );
			res.S["HitEntity"] = Ref( s, c.HitEntity ); res.STypes["HitEntity"] = "e";
			// The original never updates size on these tables.
			return res;
		} );

		r.SetCost( 5 );
		r.Def( "vector collision:hitPos()", HitPos() );
		r.Def( "vector collision:pos()", HitPos() );
		r.Def( "vector collision:position()", HitPos() );
		r.Def( "vector collision:ourOldVelocity()", Getter( c => c.OurOldVelocity, Vec3.Zero ) );
		r.Def( "vector collision:entityOldVelocity()", Getter( c => c.OurOldVelocity, Vec3.Zero ) );
		r.Def( "vector collision:theirOldVelocity()", Getter( c => c.TheirOldVelocity, Vec3.Zero ) );
		r.Def( "vector collision:hitEntityOldVelocity()", Getter( c => c.TheirOldVelocity, Vec3.Zero ) );
		r.Def( "vector collision:hitNormal()", Getter( c => c.HitNormal, Vec3.Zero ) );
		r.Def( "vector collision:hitSpeed()", Getter( c => c.HitSpeed, Vec3.Zero ) );
		r.Def( "vector collision:ourNewVelocity()", Getter( c => c.OurNewVelocity, Vec3.Zero ) );
		r.Def( "vector collision:entityNewVelocity()", Getter( c => c.OurNewVelocity, Vec3.Zero ) );
		r.Def( "vector collision:theirNewVelocity()", Getter( c => c.TheirNewVelocity, Vec3.Zero ) );
		r.Def( "vector collision:hitEntityNewVelocity()", Getter( c => c.TheirNewVelocity, Vec3.Zero ) );
		r.Def( "vector collision:ourOldAngularVelocity()", Getter( c => c.OurOldAngularVelocity, Vec3.Zero ) );
		r.Def( "vector collision:entityOldAngularVelocity()", Getter( c => c.OurOldAngularVelocity, Vec3.Zero ) );
		r.Def( "vector collision:theirOldAngularVelocity()", Getter( c => c.TheirOldAngularVelocity, Vec3.Zero ) );
		r.Def( "vector collision:hitEntityOldAngularVelocity()", Getter( c => c.TheirOldAngularVelocity, Vec3.Zero ) );

		r.SetCost( 2 );
		r.Def( "number collision:speed()", Getter( c => c.Speed, 0.0 ) );
		r.Def( "number collision:ourSurfaceProps()", Getter( c => c.OurSurfaceProps, 0.0 ) );
		r.Def( "number collision:entitySurfaceProps()", Getter( c => c.OurSurfaceProps, 0.0 ) );
		r.Def( "number collision:theirSurfaceProps()", Getter( c => c.TheirSurfaceProps, 0.0 ) );
		r.Def( "number collision:hitEntitySurfaceProps()", Getter( c => c.TheirSurfaceProps, 0.0 ) );
		r.Def( "number collision:deltaTime()", Getter( c => c.DeltaTime, 0.0 ) );
		r.Def( "entity collision:hitEntity()", ( s, a, t ) => a[0] is GameCollision c ? Ref( s, c.HitEntity ) : s.Throw( "Invalid collision data!", Null ) );

		// ---- collision tracking ----
		r.SetCost( 20 );
		r.Def( "number trackCollision( entity ent )", ( s, a, t ) =>
		{
			if ( s.Entity?.RegisteredEvents == null || !s.Entity.RegisteredEvents.ContainsKey( "entityCollision" ) )
				throw s.ForceThrow( "event entityCollision(eexcd) is needed to use trackCollision(e)!" );
			var ent = Resolve( a[0] );
			if ( Valid( ent ) )
			{
				if ( Tracked( s ).ContainsKey( ent!.EntIndex ) ) return s.Throw( "Attempting to track collisions for an already tracked entity", 0.0 );
				StartTracking( s, ent, ent.EntIndex, null );
				return 1.0;
			}
			return s.Throw( "Attempting to track collisions for an invalid entity", 0.0 );
		} );
		r.Def( "number trackCollision( entity ent, function cb )", ( s, a, t ) =>
		{
			var cb = (E2Lambda)a[1]!;
			var st = Coll( World( s ) );
			if ( s.Entity != null && !st.Chips.ContainsKey( s.Entity ) ) st.Chips[s.Entity] = s;
			var ent = Resolve( a[0] );
			if ( Valid( ent ) )
			{
				if ( Tracked( s ).ContainsKey( ent!.EntIndex ) ) return s.Throw( "Attempting to track collisions for an already tracked entity", 0.0 );
				if ( cb.ArgSig != "eexcd" )
					throw s.ForceThrow( "Collision callback expecting arguments (eexcd), got " + (cb.ArgSig.Length > 0 ? "(" + cb.ArgSig + ")" : "(void)") );
				StartTracking( s, ent, ent.EntIndex, cb );
				return 1.0;
			}
			return s.Throw( "Attempting to track collisions for an invalid entity", 0.0 );
		} );
		r.SetCost( 5 );
		r.Def( "number isTrackingCollision( entity ent )", ( s, a, t ) =>
		{
			var ent = Resolve( a[0] );
			if ( !Valid( ent ) ) return s.Throw( "Attempting to check tracking of collisions for an invalid entity", 0.0 );
			return Tracked( s ).ContainsKey( ent!.EntIndex ) ? 1.0 : 0.0;
		} );
		r.Def( "void stopTrackingCollision( entity ent )", ( s, a, t ) =>
		{
			var ent = Resolve( a[0] );
			if ( !Valid( ent ) ) return s.Throw<object?>( "Attempting to stop tracking collisions for an invalid entity", null );
			if ( !Tracked( s ).TryGetValue( ent!.EntIndex, out var id ) ) return s.Throw<object?>( "Attempting to stop tracking collisions for an untracked entity", null );
			RemoveCallOnRemove( World( s ), ent, "E2Chip_CCB" + id );
			ent.RemoveCollisionCallback( id );
			Tracked( s ).Remove( ent.EntIndex );
			return null;
		} );
	}

	static double CustomMax( E2Context s ) => Game( s ).GetCvarNumber( "wire_customprops_max", Entities.WireCustomProp.PropsMax );

	/// <summary>createCustomProp(self, convexes, pos, ang, freeze).</summary>
	static object? CustomProp( E2Context s, E2Table convexes, Vec3 pos, Ang ang )
	{
		var w = World( s );
		var ply = Player( s ) ?? throw LuaErr( 423, "attempt to index field 'player' (a nil value)" );
		if ( !Entities.WireCustomProp.CanSpawn( w, ply ) )
			return s.Throw( "You have reached the maximum number of custom props you can spawn! (" + Lua.Num( Math.Truncate( CustomMax( s ) ) ) + ")", Null );
		if ( !PropLib.ValidAction( s, null, "spawn" ) ) return Null;

		const string Expected = "Expected array of convexes (array of arrays of vectors)";
		var lua = ToLuaTable( convexes );
		int count = 0;
		foreach ( var k in lua.Keys ) { if ( k is not double d || d < 1 || d % 1 != 0 ) return s.Throw( Expected, Null ); count++; }
		if ( count != Border( lua ) ) return s.Throw( Expected, Null );

		var mesh = new List<IReadOnlyList<Vec3>>();
		for ( int i = 1; i <= count; i++ )
		{
			if ( lua[(double)i] is not Dictionary<object, object?> convex ) return s.Throw( Expected, Null );
			var verts = new List<Vec3>();
			for ( int j = 1; convex.TryGetValue( (double)j, out var v ) && v != null; j++ )
			{
				if ( v is not Vec3 vec ) return s.Throw( "Expected array of vertices (array of vectors)", Null );
				s.Prf += 10;
				verts.Add( vec );
			}
			mesh.Add( verts );
		}

		IGameEntity? ent;
		try
		{
			string? error;
			(ent, error) = Entities.WireCustomProp.Create( w, ply, pos, ang, mesh );
			if ( ent == null ) return s.Throw( "Failed to spawn custom prop! " + error, Null );
		}
		catch ( InvalidOperationException ex )
		{
			return s.Throw( "Failed to spawn custom prop! " + ex.Message, Null );
		}

		var chip = PropLib.Chip( s );
		chip.Spawned[ent] = chip.SpawnUndo;
		return Ref( s, ent );
	}

	/// <summary>#t for a table whose keys are all positive integers: the length of the 1..n run.</summary>
	static int Border( Dictionary<object, object?> t )
	{
		int n = 0;
		while ( t.ContainsKey( (double)(n + 1) ) ) n++;
		return n;
	}
}
