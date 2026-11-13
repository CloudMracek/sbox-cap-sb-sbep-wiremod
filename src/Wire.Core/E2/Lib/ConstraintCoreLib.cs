using System;
using System.Collections.Generic;
using Wire.Gates;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>
/// custom/constraintcore.lua: axis, ballsocket, weld, hydraulic / winch, rope, slider, nocollide and constraintBreak. The Lua's
/// quirks stay: the entity+bone forms of hydraulic / rope shadow the storage index with the bone index, an omitted stretch / rigid
/// is nil and so counts as ~= 0, and setConstant(index, constant) / setDamping test an undefined variable and never do anything.
/// </summary>
public static class ConstraintCoreLib
{
	const string File = "entities/gmod_wire_expression2/core/custom/constraintcore.lua:";
	const string RopesKey = "constraintcore_ropes";
	const string CountsKey = "constraintcore_counts";
	const string AllKey = "allConstraints";
	const string UndoKey = "constraintUndos";

	static double N( object? v ) => (double)v!;
	static Vec3 V( object? v ) => (Vec3)v!;
	static string S( object? v ) => (string)v!;

	/// <summary>An entity argument as the Lua sees it: nil (from an invalid bone) or an entity that may be NULL.</summary>
	readonly record struct Arg( IGameEntity? Ent, bool Nil, int Bone );

	static Arg EntArg( object? v ) => new( Resolve( v ), false, 0 );
	/// <summary>isValidBone(bone): the bone's entity (nil when invalid) and its index (0 when invalid).</summary>
	static Arg BoneArg( object? v ) => BoneLib.ValidBone( v ) is { } e ? new( e, false, ((IGamePhysics)v!).GetIndex() ) : new( null, true, 0 );

	static Dictionary<IGameEntity, Dictionary<double, IGameConstraint>> Ropes( E2Context s )
	{
		var g = s.Entity!.World.Globals;
		if ( !g.TryGetValue( RopesKey, out var d ) ) g[RopesKey] = d = new Dictionary<IGameEntity, Dictionary<double, IGameConstraint>>();
		return (Dictionary<IGameEntity, Dictionary<double, IGameConstraint>>)d;
	}

	static Dictionary<double, IGameConstraint> EntRopes( E2Context s, IGameEntity e )
	{
		var all = Ropes( s );
		if ( !all.TryGetValue( e, out var r ) ) all[e] = r = new();
		return r;
	}

	static Dictionary<object, List<(Func<bool> Valid, Action Remove)>> Counts( E2Context s )
	{
		var g = s.Entity!.World.Globals;
		if ( !g.TryGetValue( CountsKey, out var d ) ) g[CountsKey] = d = new Dictionary<object, List<(Func<bool> Valid, Action Remove)>>();
		return (Dictionary<object, List<(Func<bool> Valid, Action Remove)>>)d;
	}

	static void Setup( Dictionary<string, object?> data ) { if ( !data.ContainsKey( AllKey ) ) data[AllKey] = new List<(Func<bool> Valid, Action Remove)>(); }

	/// <summary>getCountHolder(self): the player's list while the player is valid, the chip's otherwise.</summary>
	static List<(Func<bool> Valid, Action Remove)> Holder( E2Context s )
	{
		var ply = Player( s );
		if ( ply is { IsValid: true } && Counts( s ).TryGetValue( ply, out var l ) ) return l;
		return (List<(Func<bool> Valid, Action Remove)>)s.Data[AllKey]!;
	}

	static bool ShouldCleanup( E2Context s ) => Game( s ).GetCvarBool( "wire_expression2_constraints_cleanup" );

	static bool CheckEnts( E2Context s, Arg a, Arg b )
	{
		if ( a.Nil || b.Nil ) return s.Throw( "Invalid entity!", false );
		var e1 = a.Ent; var e2 = b.Ent;
		if ( e1 == null || !e1.IsWorld() )
		{
			if ( !Valid( e1 ) ) return s.Throw( "Invalid entity!", false );
			if ( e1!.IsPlayer() ) return s.Throw( "Cannot constrain players!", false );
			if ( !IsOwner( s, e1 ) ) return s.Throw( "You are not the owner of the entity!", false );
		}
		if ( e2 == null || !e2.IsWorld() )
		{
			if ( !Valid( e2 ) ) return s.Throw( "Invalid target entity!", false );
			if ( e2!.IsPlayer() ) return s.Throw( "Cannot constrain players!", false );
			if ( !IsOwner( s, e2 ) ) return s.Throw( "You are not the owner of the target entity!", false );
		}
		return true;
	}

	static bool Verify( E2Context s, object? cons )
	{
		if ( cons != null ) return true;
		s.Throw( "Constraint creation failed!", false );
		return false;
	}

	static bool CheckCount( E2Context s, bool rope ) => Game( s ).CheckLimit( Player( s ), rope ? "ropeconstraints" : "constraints" );

	static void PostCreate( E2Context s, string type, IGameConstraint cons, IGameEntity? rope )
	{
		if ( Player( s ) is { } ply ) Game( s ).RegisterConstraint( ply, type, cons, rope, rope != null, s.Data[UndoKey] is true );
		if ( !ShouldCleanup( s ) ) return;
		var data = Holder( s );
		data.Add( (() => cons.IsValid, cons.Remove) );
		if ( rope != null ) data.Add( (() => rope.IsValid, rope.Remove) );
	}

	static void PostCreateRaw( E2Context s, string type, IGameConstraint? cons )
	{
		// Axis without a verify: a failed constraint is `false` and `const:GetClass()` raises on it.
		if ( cons == null ) throw new E2InternalException( File + "112: attempt to index local 'const' (a boolean value)" );
		PostCreate( s, type, cons, null );
	}

	static string Caps( string text )
	{
		if ( text == "nocollide" ) return "NoCollide";
		if ( text == "advballsocket" ) return "AdvBallsocket";
		return text.Length == 0 ? "" : Lua.Upper( text.Substring( 0, 1 ) ) + Lua.Lower( text.Substring( 1 ) );
	}

	static WireColor? Col( object? v ) => v is Vec3 c ? new WireColor( c.X, c.Y, c.Z ) : null;

	static double Mass( E2Context s, IGameEntity ent, int bone, string name )
		=> (BoneLib.GetBone( s, ent, bone ) ?? throw new E2InternalException( File + "211: attempt to index local '" + name + "' (a nil value)" )).GetMass();

	/// <summary>CalcElasticConsts(Phys1, Phys2, Ent1, Ent2).</summary>
	static (double, double) CalcElastic( E2Context s, IGameEntity e1, int b1, IGameEntity e2, int b2 )
	{
		double minMass;
		if ( e1.IsWorld() ) minMass = Mass( s, e2, b2, "Phys2" );
		else if ( e2.IsWorld() ) minMass = Mass( s, e1, b1, "Phys1" );
		else minMass = Math.Min( Mass( s, e1, b1, "Phys1" ), Mass( s, e2, b2, "Phys2" ) );
		double c = minMass * 100;
		return (c, c * 0.2);
	}

	static double Clamp50( double? w ) => w is { } x ? G.Clamp( x, 0, 50 ) : 1;

	static void CreateHydraulic( E2Context s, double index, Arg a, Arg b, Vec3 v1, Vec3 v2, double? width, int bone1, int bone2,
		double? constant = null, double? damping = null, double? rdamping = null, string? mat = null, double? stretch = null, Vec3? color = null )
	{
		if ( !CheckEnts( s, a, b ) ) return;
		if ( !CheckCount( s, true ) ) return;
		var e1 = a.Ent!; var e2 = b.Ent!;
		var ropes = EntRopes( s, e1 );
		if ( ropes.TryGetValue( index, out var existing ) && existing.IsValid ) existing.Remove();
		if ( constant == null || damping == null ) (constant, damping) = CalcElastic( s, e1, bone1, e2, bone2 );
		var made = Game( s ).CreateElastic( e1, e2, bone1, bone2, v1, v2, constant.Value, damping.Value, rdamping ?? 0, mat != null && mat != "" ? mat : "cable/cable2",
			Clamp50( width ), stretch != 0, Col( color ) );
		if ( !Verify( s, made ) ) return;
		ropes[index] = made!.Value.Constraint;
		PostCreate( s, "Hydraulic", made.Value.Constraint, made.Value.Rope );
	}

	static void CreateRope( E2Context s, double index, Arg a, Arg b, Vec3 v1, Vec3 v2, int bone1 = 0, int bone2 = 0, double? addLength = null, double? width = null,
		string? mat = null, double? rigid = null, Vec3? color = null )
	{
		if ( !CheckEnts( s, a, b ) ) return;
		if ( !CheckCount( s, true ) ) return;
		var e1 = a.Ent!; var e2 = b.Ent!;
		var ropes = EntRopes( s, e1 );
		double length = (e1.LocalToWorld( v1 ) - e2.LocalToWorld( v2 )).Length;
		if ( ropes.TryGetValue( index, out var existing ) && existing.IsValid ) existing.Remove();
		var made = Game( s ).CreateRopeEx( e1, e2, bone1, bone2, v1, v2, length, addLength ?? 0, 0, Clamp50( width ), mat != null && mat != "" ? mat : "cable/rope", rigid != 0, Col( color ) );
		if ( !Verify( s, made ) ) return;
		ropes[index] = made!.Value.Constraint;
		PostCreate( s, "Rope", made.Value.Constraint, made.Value.Rope );
	}

	static void CreateSlider( E2Context s, Arg a, Arg b, Vec3 v1, Vec3 v2, double? width = null, int bone1 = 0, int bone2 = 0, string? mat = null, Vec3? color = null )
	{
		if ( !CheckEnts( s, a, b ) ) return;
		if ( !CheckCount( s, true ) ) return;
		var made = Game( s ).CreateSlider( a.Ent!, b.Ent!, bone1, bone2, v1, v2, Clamp50( width ), mat != null && mat != "" ? mat : "cable/cable2", Col( color ) );
		if ( !Verify( s, made ) ) return;
		PostCreate( s, "Slider", made!.Value.Constraint, made.Value.Rope );
	}

	static void NoCollideCreate( E2Context s, Arg a, Arg b, int bone1 = 0, int bone2 = 0 )
	{
		if ( !CheckEnts( s, a, b ) ) return;
		if ( !CheckCount( s, false ) ) return;
		var cons = Game( s ).CreateNoCollide( a.Ent!, b.Ent!, bone1, bone2 );
		if ( !Verify( s, cons ) ) return;
		PostCreate( s, "NoCollide", cons!, null );
	}

	static void WeldCreate( E2Context s, Arg a, Arg b, int bone1 = 0, int bone2 = 0, double? forceLimit = null, double? noCollide = null )
	{
		if ( !CheckEnts( s, a, b ) ) return;
		if ( !CheckCount( s, false ) ) return;
		var cons = Game( s ).CreateWeldEx( a.Ent!, b.Ent!, bone1, bone2, forceLimit ?? 0, noCollide != 0 );
		if ( !Verify( s, cons ) ) return;
		PostCreate( s, "Weld", cons!, null );
	}

	static void AdvBall( E2Context s, object?[] a, Vec3 mins, Vec3 maxs, Vec3 fr, double onlyRot )
	{
		var e1 = EntArg( a[0] ); var e2 = EntArg( a[2] );
		if ( !CheckEnts( s, e1, e2 ) ) return;
		if ( !CheckCount( s, false ) ) return;
		var cons = Game( s ).CreateAdvBallsocket( e1.Ent!, e2.Ent!, 0, 0, V( a[1] ), Vec3.Zero, 0, 0, mins, maxs, fr, onlyRot, 0 );
		if ( !Verify( s, cons ) ) return;
		PostCreate( s, "AdvBallsocket", cons!, null );
	}

	static void Axis( E2Context s, object?[] a, double friction, Vec3? localAxis )
	{
		var e1 = EntArg( a[0] ); var e2 = EntArg( a[2] );
		if ( !CheckEnts( s, e1, e2 ) ) return;
		if ( !CheckCount( s, false ) ) return;
		var cons = Game( s ).CreateAxisEx( e1.Ent!, e2.Ent!, 0, 0, V( a[1] ), V( a[3] ), 0, 0, friction, 0, localAxis );
		if ( localAxis != null && !Verify( s, cons ) ) return;
		PostCreateRaw( s, "Axis", cons );
	}

	static bool IsOwned( E2Context s, IGameEntity? e ) => IsOwner( s, e );

	static double? Opt( object?[] a, int i ) => i < a.Length ? N( a[i] ) : null;

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "constraintcore", false );

		r.RegisterCallback( "construct", s =>
		{
			Setup( s.Data );
			if ( Player( s ) is { IsValid: true } ply )
			{
				var counts = Counts( s );
				if ( !counts.ContainsKey( ply ) ) counts[ply] = new List<(Func<bool> Valid, Action Remove)>();
			}
			s.Data[UndoKey] = true;
			return null;
		} );
		r.RegisterCallback( "destruct", s =>
		{
			if ( !ShouldCleanup( s ) ) return null;
			var data = Holder( s );
			foreach ( var c in data.ToArray() ) if ( c.Valid() ) c.Remove();
			data.Clear();
			return null;
		} );

		r.SetCost( 1 );
		r.Def( "void enableConstraintUndo(state)", ( s, a, t ) => { s.Data[UndoKey] = N( a[0] ) != 0; return null; } );

		r.SetCost( 30 );
		// ---- axis ----
		r.Def( "void axis(entity ent1, vector v1, entity ent2, vector v2)", ( s, a, t ) => { Axis( s, a, 0, null ); return null; } );
		r.Def( "void axis(entity ent1, vector v1, entity ent2, vector v2, friction)", ( s, a, t ) => { Axis( s, a, N( a[4] ), null ); return null; } );
		r.Def( "void axis(entity ent1, vector v1, entity ent2, vector v2, friction, vector localaxis)", ( s, a, t ) => { Axis( s, a, N( a[4] ), V( a[5] ) ); return null; } );

		// ---- ballsocket ----
		r.Def( "void ballsocket(entity ent1, vector v, entity ent2)", ( s, a, t ) =>
		{
			var e1 = EntArg( a[0] ); var e2 = EntArg( a[2] );
			if ( !CheckEnts( s, e1, e2 ) || !CheckCount( s, false ) ) return null;
			var cons = Game( s ).CreateBallsocket( e1.Ent!, e2.Ent!, 0, 0, V( a[1] ), 0 );
			if ( !Verify( s, cons ) ) return null;
			PostCreate( s, "Ballsocket", cons!, null );
			return null;
		} );
		r.Def( "void ballsocket(entity ent1, vector v, entity ent2, friction)", ( s, a, t ) =>
		{
			double f = N( a[3] );
			AdvBall( s, a, new Vec3( -180, -180, -180 ), new Vec3( 180, 180, 180 ), new Vec3( f, f, f ), 0 );
			return null;
		} );
		r.Def( "void ballsocket(entity ent1, vector v, entity ent2, vector mins, vector maxs, vector frictions)", ( s, a, t ) => { AdvBall( s, a, V( a[3] ), V( a[4] ), V( a[5] ), 0 ); return null; } );
		r.Def( "void ballsocket(entity ent1, vector v, entity ent2, vector mins, vector maxs, vector frictions, rotateonly)", ( s, a, t ) => { AdvBall( s, a, V( a[3] ), V( a[4] ), V( a[5] ), N( a[6] ) ); return null; } );
		r.Def( "void weldAng(entity ent1, vector v, entity ent2)", ( s, a, t ) => { AdvBall( s, a, Vec3.Zero, Vec3.Zero, Vec3.Zero, 1 ); return null; } );

		// ---- hydraulic / winch ----
		// The entity+bone forms rebind `index` to the bone's index, so that is where they store the constraint.
		r.Def( "void hydraulic(index, entity ent, vector v1, bone bone, vector v2, width)", ( s, a, t ) =>
		{ var b = BoneArg( a[3] ); CreateHydraulic( s, b.Bone, EntArg( a[1] ), b, V( a[2] ), V( a[4] ), N( a[5] ), 0, b.Bone ); return null; } );
		r.Def( "void hydraulic(index, entity ent, vector v1, bone bone, vector v2, constant, damping, rdamping, string mat, width, stretch)", ( s, a, t ) =>
		{ var b = BoneArg( a[3] ); CreateHydraulic( s, b.Bone, EntArg( a[1] ), b, V( a[2] ), V( a[4] ), N( a[9] ), 0, b.Bone, N( a[5] ), N( a[6] ), N( a[7] ), S( a[8] ), N( a[10] ) ); return null; } );
		r.Def( "void hydraulic(index, entity ent, vector v1, bone bone, vector v2, constant, damping, rdamping, string mat, width, stretch, vector color)", ( s, a, t ) =>
		{ var b = BoneArg( a[3] ); CreateHydraulic( s, b.Bone, EntArg( a[1] ), b, V( a[2] ), V( a[4] ), N( a[9] ), 0, b.Bone, N( a[5] ), N( a[6] ), N( a[7] ), S( a[8] ), N( a[10] ), V( a[11] ) ); return null; } );
		r.Def( "void hydraulic(index, bone bone1, vector v1, bone bone2, vector v2, width)", ( s, a, t ) =>
		{ var b1 = BoneArg( a[1] ); var b2 = BoneArg( a[3] ); CreateHydraulic( s, N( a[0] ), b1, b2, V( a[2] ), V( a[4] ), N( a[5] ), b1.Bone, b2.Bone ); return null; } );
		r.Def( "void hydraulic(index, bone bone1, vector v1, bone bone2, vector v2, constant, damping, rdamping, string mat, width, stretch)", ( s, a, t ) =>
		{ var b1 = BoneArg( a[1] ); var b2 = BoneArg( a[3] ); CreateHydraulic( s, N( a[0] ), b1, b2, V( a[2] ), V( a[4] ), N( a[9] ), b1.Bone, b2.Bone, N( a[5] ), N( a[6] ), N( a[7] ), S( a[8] ), N( a[10] ) ); return null; } );
		r.Def( "void hydraulic(index, bone bone1, vector v1, bone bone2, vector v2, constant, damping, rdamping, string mat, width, stretch, vector color)", ( s, a, t ) =>
		{ var b1 = BoneArg( a[1] ); var b2 = BoneArg( a[3] ); CreateHydraulic( s, N( a[0] ), b1, b2, V( a[2] ), V( a[4] ), N( a[9] ), b1.Bone, b2.Bone, N( a[5] ), N( a[6] ), N( a[7] ), S( a[8] ), N( a[10] ), V( a[11] ) ); return null; } );
		r.Def( "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, constant, damping, rdamping, string mat, width, stretch, vector color)", ( s, a, t ) =>
		{ CreateHydraulic( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ), N( a[9] ), 0, 0, N( a[5] ), N( a[6] ), N( a[7] ), S( a[8] ), N( a[10] ), V( a[11] ) ); return null; } );
		r.Def( "void winch(index, entity ent1, vector v1, entity ent2, vector v2, width)", ( s, a, t ) =>
		{ CreateHydraulic( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ), N( a[5] ), 0, 0, null, null, 0, "cable/cable2", 1 ); return null; } );
		r.Def( "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, width)", ( s, a, t ) =>
		{ CreateHydraulic( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ), N( a[5] ), 0, 0 ); return null; } );
		r.Def( "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, constant, damping, string mat, width, stretch)", ( s, a, t ) =>
		{ CreateHydraulic( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ), N( a[8] ), 0, 0, N( a[5] ), N( a[6] ), 0, S( a[7] ), N( a[9] ) ); return null; } );
		r.Def( "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, constant, damping, rdamping, string mat, width, stretch)", ( s, a, t ) =>
		{ CreateHydraulic( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ), N( a[9] ), 0, 0, N( a[5] ), N( a[6] ), N( a[7] ), S( a[8] ), N( a[10] ) ); return null; } );

		// ---- rope ----
		r.Def( "void rope(index, entity ent1, vector v1, entity ent2, vector v2, addlength, width, string mat, rigid, vector color )", ( s, a, t ) =>
		{ CreateRope( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ), 0, 0, N( a[5] ), N( a[6] ), S( a[7] ), N( a[8] ), V( a[9] ) ); return null; } );
		r.Def( "void rope(index, entity ent, vector v1, bone bone, vector v2)", ( s, a, t ) =>
		{ var b = BoneArg( a[3] ); CreateRope( s, b.Bone, EntArg( a[1] ), b, V( a[2] ), V( a[4] ), 0, b.Bone ); return null; } );
		r.Def( "void rope(index, entity ent, vector v1, bone bone, vector v2, addlength, width, string mat, rigid, vector color )", ( s, a, t ) =>
		{ var b = BoneArg( a[3] ); CreateRope( s, b.Bone, EntArg( a[1] ), b, V( a[2] ), V( a[4] ), 0, b.Bone, N( a[5] ), N( a[6] ), S( a[7] ), N( a[8] ), V( a[9] ) ); return null; } );
		r.Def( "void rope(index, bone bone1, vector v1, bone bone2, vector v2)", ( s, a, t ) =>
		{ var b1 = BoneArg( a[1] ); var b2 = BoneArg( a[3] ); CreateRope( s, N( a[0] ), b1, b2, V( a[2] ), V( a[4] ), b1.Bone, b2.Bone ); return null; } );
		r.Def( "void rope(index, bone bone1, vector v1, bone bone2, vector v2, addlength, width, string mat, rigid, vector color )", ( s, a, t ) =>
		{ var b1 = BoneArg( a[1] ); var b2 = BoneArg( a[3] ); CreateRope( s, N( a[0] ), b1, b2, V( a[2] ), V( a[4] ), b1.Bone, b2.Bone, N( a[5] ), N( a[6] ), S( a[7] ), N( a[8] ), V( a[9] ) ); return null; } );
		r.Def( "void rope(index, entity ent1, vector v1, entity ent2, vector v2)", ( s, a, t ) =>
		{ CreateRope( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ) ); return null; } );
		r.Def( "void rope(index, entity ent1, vector v1, entity ent2, vector v2, addlength, width, string mat)", ( s, a, t ) =>
		{ CreateRope( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ), 0, 0, N( a[5] ), N( a[6] ), S( a[7] ) ); return null; } );
		r.Def( "void rope(index, entity ent1, vector v1, entity ent2, vector v2, addlength, width, string mat, rigid )", ( s, a, t ) =>
		{ CreateRope( s, N( a[0] ), EntArg( a[1] ), EntArg( a[3] ), V( a[2] ), V( a[4] ), 0, 0, N( a[5] ), N( a[6] ), S( a[7] ), N( a[8] ) ); return null; } );

		// ---- spring settings ----
		r.SetCost( 5 );
		r.Def( "void entity:setLength(index, length)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !IsOwner( s, e ) ) return null;
			double length = Math.Max( N( a[2] ), 0 );
			var cons = EntRopes( s, e! ).GetValueOrDefault( N( a[1] ) );
			if ( cons is not { IsValid: true } ) return null;
			if ( cons.ConstraintType == "Rope" ) cons.SetConstraintKey( "addlength", length );
			else cons.FireConstraint( "SetSpringLength", Lua.Num( length ), 0 );
			return null;
		} );
		// `con` is no variable of the function: IsValid(nil) is false and the function always returns.
		r.Def( "void entity:setConstant(index, constant)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !IsOwner( s, e ) ) return null;
			EntRopes( s, e! );
			return null;
		} );
		r.Def( "void entity:setConstant(index, constant, damping)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !IsOwner( s, e ) ) return null;
			double constant = Math.Max( N( a[2] ), 0 ), damping = Math.Max( N( a[3] ), 0 );
			var cons = EntRopes( s, e! ).GetValueOrDefault( N( a[1] ) );
			if ( cons is not { IsValid: true } ) return null;
			cons.FireConstraint( "SetSpringConstant", Lua.Num( constant ), 0 );
			cons.FireConstraint( "SetSpringDamping", Lua.Num( damping ), 0 );
			return null;
		} );
		r.Def( "void entity:setDamping(index, damping)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) || !IsOwner( s, e ) ) return null;
			EntRopes( s, e! );
			return null;
		} );

		r.SetCost( 30 );
		// ---- sliders ----
		r.Def( "void slider(entity ent, vector v1, bone bone, vector v2)", ( s, a, t ) =>
		{ var b = BoneArg( a[2] ); CreateSlider( s, EntArg( a[0] ), b, V( a[1] ), V( a[3] ), 1, 0, b.Bone ); return null; } );
		r.Def( "void slider(entity ent, vector v1, bone bone, vector v2, width, string mat, vector color)", ( s, a, t ) =>
		{ var b = BoneArg( a[2] ); CreateSlider( s, EntArg( a[0] ), b, V( a[1] ), V( a[3] ), N( a[4] ), 0, b.Bone, S( a[5] ), V( a[6] ) ); return null; } );
		r.Def( "void slider(bone bone1, vector v1, bone bone2, vector v2)", ( s, a, t ) =>
		{ var b1 = BoneArg( a[0] ); var b2 = BoneArg( a[2] ); CreateSlider( s, b1, b2, V( a[1] ), V( a[3] ), 1, b1.Bone, b2.Bone ); return null; } );
		r.Def( "void slider(bone bone1, vector v1, bone bone2, vector v2, width, string mat, vector color)", ( s, a, t ) =>
		{ var b1 = BoneArg( a[0] ); var b2 = BoneArg( a[2] ); CreateSlider( s, b1, b2, V( a[1] ), V( a[3] ), N( a[4] ), b1.Bone, b2.Bone, S( a[5] ), V( a[6] ) ); return null; } );
		r.Def( "void slider(entity ent1, vector v1, entity ent2, vector v2, width, string mat, vector color)", ( s, a, t ) =>
		{ CreateSlider( s, EntArg( a[0] ), EntArg( a[2] ), V( a[1] ), V( a[3] ), N( a[4] ), 0, 0, S( a[5] ), V( a[6] ) ); return null; } );
		r.Def( "void slider(entity ent1, vector v1, entity ent2, vector v2)", ( s, a, t ) =>
		{ CreateSlider( s, EntArg( a[0] ), EntArg( a[2] ), V( a[1] ), V( a[3] ) ); return null; } );
		r.Def( "void slider(entity ent1, vector v1, entity ent2, vector v2, width)", ( s, a, t ) =>
		{ CreateSlider( s, EntArg( a[0] ), EntArg( a[2] ), V( a[1] ), V( a[3] ), N( a[4] ) ); return null; } );

		// ---- nocollide ----
		r.Def( "void entity:noCollide(entity target)", ( s, a, t ) => { NoCollideCreate( s, EntArg( a[0] ), EntArg( a[1] ) ); return null; } );
		r.Def( "void entity:noCollide(bone target)", ( s, a, t ) => { var b = BoneArg( a[1] ); NoCollideCreate( s, EntArg( a[0] ), b, 0, b.Bone ); return null; } );
		r.Def( "void bone:noCollide(entity target)", ( s, a, t ) => { var b = BoneArg( a[0] ); NoCollideCreate( s, b, EntArg( a[1] ), b.Bone ); return null; } );
		r.Def( "void bone:noCollide(bone target)", ( s, a, t ) => { var b1 = BoneArg( a[0] ); var b2 = BoneArg( a[1] ); NoCollideCreate( s, b1, b2, b1.Bone, b2.Bone ); return null; } );
		r.Def( "void noCollide(entity ent1, entity ent2)", ( s, a, t ) => { NoCollideCreate( s, EntArg( a[0] ), EntArg( a[1] ) ); return null; }, "[deprecated]" );
		r.Def( "void noCollideAll(entity ent, state)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this prop!", null );
			e!.SetCollisionGroup( N( a[1] ) == 0 ? 0 : 20 );
			return null;
		}, "[deprecated]" );

		// ---- welds ----
		r.Def( "void entity:weld(entity target)", ( s, a, t ) => { WeldCreate( s, EntArg( a[0] ), EntArg( a[1] ) ); return null; } );
		r.Def( "void entity:weld(entity target, forcelimit, nocollide)", ( s, a, t ) => { WeldCreate( s, EntArg( a[0] ), EntArg( a[1] ), 0, 0, N( a[2] ), N( a[3] ) ); return null; } );
		r.Def( "void entity:weld(bone target)", ( s, a, t ) => { var b = BoneArg( a[1] ); WeldCreate( s, EntArg( a[0] ), b, 0, b.Bone ); return null; } );
		r.Def( "void entity:weld(bone target, forcelimit, nocollide)", ( s, a, t ) => { var b = BoneArg( a[1] ); WeldCreate( s, EntArg( a[0] ), b, 0, b.Bone, N( a[2] ), N( a[3] ) ); return null; } );
		r.Def( "void bone:weld(entity target)", ( s, a, t ) => { var b = BoneArg( a[0] ); WeldCreate( s, b, EntArg( a[1] ), b.Bone ); return null; } );
		r.Def( "void bone:weld(entity target, forcelimit, nocollide)", ( s, a, t ) => { var b = BoneArg( a[0] ); WeldCreate( s, b, EntArg( a[1] ), b.Bone, 0, N( a[2] ), N( a[3] ) ); return null; } );
		r.Def( "void bone:weld(bone target)", ( s, a, t ) => { var b1 = BoneArg( a[0] ); var b2 = BoneArg( a[1] ); WeldCreate( s, b1, b2, b1.Bone, b2.Bone ); return null; } );
		r.Def( "void bone:weld(bone target, forcelimit, nocollide)", ( s, a, t ) => { var b1 = BoneArg( a[0] ); var b2 = BoneArg( a[1] ); WeldCreate( s, b1, b2, b1.Bone, b2.Bone, N( a[2] ), N( a[3] ) ); return null; } );
		r.Def( "void weld(entity ent1, entity ent2)", ( s, a, t ) => { WeldCreate( s, EntArg( a[0] ), EntArg( a[1] ) ); return null; }, "[deprecated]" );

		// ---- break ----
		r.SetCost( 5 );
		r.Def( "void entity:constraintBreak()", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this prop!", null );
			Game( s ).RemoveAllConstraints( e! );
			return null;
		} );
		r.Def( "void entity:constraintBreak(entity ent2)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this prop!", null );
			var ent2 = Resolve( a[1] );
			foreach ( var c in Constraints( e!, ent2 ) )
			{
				if ( !c.IsValid ) continue;
				bool case1 = c.Ents[0] == e && c.Ents[1] == ent2;
				if ( case1 || (c.Ents[0] == ent2 && c.Ents[1] == e) ) c.Handle?.Remove();
			}
			return null;
		} );
		r.Def( "void entity:constraintBreak(string consType)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this prop!", null );
			Game( s ).RemoveConstraintsOfType( e!, Caps( S( a[1] ) ) );
			return null;
		} );
		r.Def( "void entity:constraintBreak(string consType, entity ent2)", ( s, a, t ) =>
		{
			var e = Resolve( a[0] );
			if ( !Valid( e ) ) return s.Throw<object?>( "Invalid entity!", null );
			if ( !IsOwner( s, e ) ) return s.Throw<object?>( "You do not own this prop!", null );
			var ent2 = Resolve( a[2] );
			string type = Caps( S( a[1] ) );
			foreach ( var c in Constraints( e!, ent2 ) )
			{
				if ( !c.IsValid ) continue;
				bool correct = c.Type == type;
				bool case1 = correct && c.Ents[0] == e && c.Ents[1] == ent2;
				if ( case1 || (correct && c.Ents[0] == ent2 && c.Ents[1] == e) ) { c.Handle?.Remove(); break; }
			}
			return null;
		} );
	}

	/// <summary>this.Constraints or ent2.Constraints.</summary>
	static IReadOnlyList<GameConstraint> Constraints( IGameEntity e, IGameEntity? ent2 )
	{
		var own = e.GetConstraints();
		if ( own.Count > 0 || ent2 == null ) return own;
		return ent2.GetConstraints();
	}
}
