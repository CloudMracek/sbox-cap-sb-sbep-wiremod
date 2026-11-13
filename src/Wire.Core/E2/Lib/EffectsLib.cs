using System;
using static Wire.E2.Lib.EntityLib;

namespace Wire.E2.Lib;

/// <summary>custom/effects.lua: build a CEffectData and play it, limited to a burst per chip that refills over time.</summary>
public static class EffectsLib
{
	const string BurstKey = "effect_burst";

	static double Burst( E2Context s ) => s.Data.TryGetValue( BurstKey, out var v ) ? (double)v! : 0;

	static bool IsAllowed( E2Context s ) => Burst( s ) >= 0;

	static object? Set( E2Context s, object? self, Action<GameEffect> f )
	{
		if ( self is not GameEffect e ) return s.Throw<object?>( "Invalid effect!", null );
		f( e );
		return e;
	}

	static double Num( object? v ) => (double)v!;

	public static void Register( E2Registry r )
	{
		r.RegisterExtension( "effects", false );
		r.RegisterType( "effect", "xef", () => null, typeCheck: v => v is not GameEffect );

		r.RegisterCallback( "construct", s =>
		{
			s.Data[BurstKey] = Math.Truncate( Game( s ).GetCvarNumber( "wire_expression2_effect_burst_max", 4 ) );
			return null;
		} );

		r.SetCost( 1 );

		r.Def( "effect effect()", ( s, a, t ) => new GameEffect() );
		r.Def( "effect effect:setOrigin(vector pos)", ( s, a, t ) => Set( s, a[0], e => e.Origin = (Vec3)a[1]! ) );
		r.Def( "effect effect:setStart(vector pos)", ( s, a, t ) => Set( s, a[0], e => e.Start = (Vec3)a[1]! ) );
		r.Def( "effect effect:setMagnitude(number mag)", ( s, a, t ) => Set( s, a[0], e => e.Magnitude = Num( a[1] ) ) );
		r.Def( "effect effect:setAngles(angle ang)", ( s, a, t ) => Set( s, a[0], e => e.Angles = (Ang)a[1]! ) );
		r.Def( "effect effect:setScale(number scale)", ( s, a, t ) => Set( s, a[0], e => e.Scale = Num( a[1] ) ) );
		r.Def( "effect effect:setEntity(entity ent)", ( s, a, t ) =>
		{
			if ( a[0] is not GameEffect e ) return s.Throw<object?>( "Invalid effect!", null );
			var ent = Resolve( a[1] );
			if ( !Valid( ent ) ) return s.Throw<object?>( "Invalid entity!", null );
			e.Entity = ent;
			return e;
		} );
		r.Def( "effect effect:setNormal(vector norm)", ( s, a, t ) => Set( s, a[0], e => e.Normal = (Vec3)a[1]! ) );
		r.Def( "effect effect:setSurfaceProp(number prop)", ( s, a, t ) => Set( s, a[0], e => e.SurfaceProp = Num( a[1] ) ) );
		r.Def( "effect effect:setRadius(number radius)", ( s, a, t ) => Set( s, a[0], e => e.Radius = Num( a[1] ) ) );
		r.Def( "effect effect:setMaterialIndex(number index)", ( s, a, t ) => Set( s, a[0], e => e.MaterialIndex = Num( a[1] ) ) );
		r.Def( "effect effect:setHitBox(number index)", ( s, a, t ) => Set( s, a[0], e => e.HitBox = Num( a[1] ) ) );
		r.Def( "effect effect:setFlags(number flags)", ( s, a, t ) => Set( s, a[0], e => e.Flags = Num( a[1] ) ) );
		r.Def( "effect effect:setEntIndex(number index)", ( s, a, t ) => Set( s, a[0], e => e.EntIndex = Num( a[1] ) ) );
		r.Def( "effect effect:setDamageType(number index)", ( s, a, t ) => Set( s, a[0], e => e.DamageType = Num( a[1] ) ) );
		r.Def( "effect effect:setColor(number index)", ( s, a, t ) => Set( s, a[0], e => e.Color = Lua.Min( Lua.Max( Num( a[1] ), 0 ), 255 ) ) );
		r.Def( "effect effect:setAttachment(number index)", ( s, a, t ) => Set( s, a[0], e => e.Attachment = Num( a[1] ) ) );

		r.Def( "void effect:play(string name)", ( s, a, t ) =>
		{
			if ( a[0] is not GameEffect e ) return s.Throw<object?>( "Invalid effect!", null );
			if ( !IsAllowed( s ) ) return s.Throw<object?>( "Effect play() burst limit reached!", null );
			var name = ((string)a[1]!).ToLowerInvariant();
			if ( name == "dof_node" ) return s.Throw<object?>( "This effect is blacklisted!", null );
			var game = Game( s );
			if ( !game.CanEffect( name, true ) ) return s.Throw<object?>( "A hook prevented this function from running", null );

			// fire(self, this, name)
			s.Data[BurstKey] = Burst( s ) - 1;
			var chip = s.Entity!;
			var w = chip.World;
			var timerid = "E2_effect_burst_count_" + chip.EntIndex;
			if ( !w.Timers.Exists( timerid ) )
			{
				w.Timers.Create( timerid, game.GetCvarNumber( "wire_expression2_effect_burst_rate", 0.1 ), 0, () =>
				{
					if ( !chip.IsValid ) { w.Timers.Remove( timerid ); return; }
					s.Data[BurstKey] = Burst( s ) + 1;
					if ( Burst( s ) == Math.Truncate( game.GetCvarNumber( "wire_expression2_effect_burst_max", 4 ) ) ) w.Timers.Remove( timerid );
				} );
			}
			game.PlayEffect( name, e );
			return null;
		} );

		r.Def( "number effectCanPlay()", ( s, a, t ) => IsAllowed( s ) ? 1.0 : 0.0 );
		r.Def( "number effectCanPlay(string name)", ( s, a, t ) =>
		{
			if ( !IsAllowed( s ) ) return 0.0;
			var name = (string)a[0]!;
			if ( name == "dof_node" ) return 0.0;
			return Game( s ).CanEffect( name.ToLowerInvariant(), false ) ? 1.0 : 0.0;
		} );
	}
}
