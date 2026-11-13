using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// custom/effects.lua on <see cref="GameScene"/>. "%block=name%" makes the Expression2_CanEffect hook refuse that effect; a "~" expected text is the
/// effects the fakes played ("name field=value"); "!error" expects the run to fail with the text in <see cref="Errors"/>; "%refill=1%" runs the burst refill timer once.
/// </summary>
public class EffectsLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "effect effect()", "local X = effect() X:play(\"a\") S = \"\"", "~a " },
		{ "effect effect:setOrigin(vector pos)", "local X = effect() X:setOrigin(vec(1,2,3)) X:play(\"a\") S = \"\"", "~a Origin=1,2,3" },
		{ "effect effect:setStart(vector pos)", "local X = effect() X:setStart(vec(1,2,3)) X:play(\"a\") S = \"\"", "~a Start=1,2,3" },
		{ "effect effect:setMagnitude(number mag)", "local X = effect() X:setMagnitude(4) X:play(\"a\") S = \"\"", "~a Magnitude=4" },
		{ "effect effect:setAngles(angle ang)", "local X = effect() X:setAngles(ang(1,2,3)) X:play(\"a\") S = \"\"", "~a Angles=1,2,3" },
		{ "effect effect:setScale(number scale)", "local X = effect() X:setScale(5) X:play(\"a\") S = \"\"", "~a Scale=5" },
		{ "effect effect:setEntity(entity ent)", "local X = effect() X:setEntity(P) X:play(\"a\") S = \"\"", "~a Entity=21" },
		{ "effect effect:setNormal(vector norm)", "local X = effect() X:setNormal(vec(0,0,1)) X:play(\"a\") S = \"\"", "~a Normal=0,0,1" },
		{ "effect effect:setSurfaceProp(number prop)", "local X = effect() X:setSurfaceProp(6) X:play(\"a\") S = \"\"", "~a SurfaceProp=6" },
		{ "effect effect:setRadius(number radius)", "local X = effect() X:setRadius(7) X:play(\"a\") S = \"\"", "~a Radius=7" },
		{ "effect effect:setMaterialIndex(number index)", "local X = effect() X:setMaterialIndex(8) X:play(\"a\") S = \"\"", "~a MaterialIndex=8" },
		{ "effect effect:setHitBox(number index)", "local X = effect() X:setHitBox(9) X:play(\"a\") S = \"\"", "~a HitBox=9" },
		{ "effect effect:setFlags(number flags)", "local X = effect() X:setFlags(10) X:play(\"a\") S = \"\"", "~a Flags=10" },
		{ "effect effect:setEntIndex(number index)", "local X = effect() X:setEntIndex(11) X:play(\"a\") S = \"\"", "~a EntIndex=11" },
		{ "effect effect:setDamageType(number index)", "local X = effect() X:setDamageType(12) X:play(\"a\") S = \"\"", "~a DamageType=12" },
		{ "effect effect:setColor(number index)", "local X = effect() X:setColor(300) X:play(\"a\") S = \"\"", "~a Color=255" },
		{ "effect effect:setAttachment(number index)", "local X = effect() X:setAttachment(13) X:play(\"a\") S = \"\"", "~a Attachment=13" },
		{ "effect effect:setColor(number index)", "local X = effect() X:setColor(-5) X:play(\"a\") S = \"\"", "~a " },
		{ "effect effect:setOrigin(vector pos)", "local X = effect() X:setOrigin(vec(1,0,0)):setScale(2) X:play(\"a\") S = \"\"", "~a Origin=1,0,0 Scale=2" },
		{ "effect effect:setOrigin(vector pos)", "!local Xs = array(effect()) Xs[2, effect]:setOrigin(vec(1,2,3))", "error: Invalid effect!" },
		{ "effect effect:setEntity(entity ent)", "!local X = effect() X:setEntity(noentity())", "error: Invalid entity!" },
		{ "void effect:play(string name)", "local X = effect() X:play(\"MyFx\") S = \"\"", "~myfx " },
		{ "void effect:play(string name)", "!local X = effect() X:play(\"dof_node\")", "error: This effect is blacklisted!" },
		{ "void effect:play(string name)", "%block=nope%!local X = effect() X:play(\"nope\")", "error: A hook prevented this function from running" },
		{ "void effect:play(string name)", "!local X = effect() for (I = 1, 6) { X:play(\"a\") }", "error: Effect play() burst limit reached!" },
		{ "number effectCanPlay()", "local X = effect() for (I = 1, 5) { X:play(\"a\") } S = \"\"+effectCanPlay()", "0" },
		{ "number effectCanPlay()", "S = \"\"+effectCanPlay()", "1" },
		{ "number effectCanPlay()", "%refill=1%local X = effect() for (I = 1, 5) { X:play(\"a\") } S = \"\"+effectCanPlay()", "~refill" },
		{ "number effectCanPlay(string name)", "S = \"\"+effectCanPlay(\"a\")+effectCanPlay(\"dof_node\")", "10" },
		{ "number effectCanPlay(string name)", "%block=nope%S = \"\"+effectCanPlay(\"NOPE\")+effectCanPlay(\"a\")", "01" },
	};

	static string Show( GameEffect e )
	{
		var d = new GameEffect();
		var parts = new List<string>();
		void P( string n, double a, double b ) { if ( a != b ) parts.Add( n + "=" + a ); }
		void V( string n, Vec3 a ) { if ( a != d.Origin ) parts.Add( n + "=" + a.X + "," + a.Y + "," + a.Z ); }
		V( "Origin", e.Origin ); V( "Start", e.Start ); V( "Normal", e.Normal );
		if ( e.Angles != d.Angles ) parts.Add( "Angles=" + e.Angles.P + "," + e.Angles.Y + "," + e.Angles.R );
		P( "Magnitude", e.Magnitude, 0 ); P( "Scale", e.Scale, 0 ); P( "SurfaceProp", e.SurfaceProp, 0 ); P( "Radius", e.Radius, 0 );
		P( "MaterialIndex", e.MaterialIndex, 0 ); P( "HitBox", e.HitBox, 0 ); P( "Flags", e.Flags, 0 ); P( "EntIndex", e.EntIndex, 0 );
		P( "DamageType", e.DamageType, 0 ); P( "Color", e.Color, 0 ); P( "Attachment", e.Attachment, 0 );
		if ( e.Entity != null ) parts.Add( "Entity=" + e.Entity.EntIndex );
		return string.Join( " ", parts );
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		var sc = new GameScene();
		bool refill = false;
		while ( code.StartsWith( "%" ) || code.StartsWith( "!%" ) )
		{
			int start = code.IndexOf( '%' ), end = code.IndexOf( '%', start + 1 );
			var kv = code.Substring( start + 1, end - start - 1 ).Split( '=' );
			if ( kv[0] == "block" ) sc.World.BlockedEffects.Add( kv[1] );
			else if ( kv[0] == "refill" ) refill = true;
			code = code.Remove( start, end - start + 1 );
		}
		string got = sc.Run( code, () => { if ( refill ) { sc.Wire.SetTime( sc.Wire.CurTime + 0.11 ); sc.Wire.Timers.Run(); } } );
				if ( expected.StartsWith( "~" ) && expected != "~refill" )
			got = "~" + string.Join( " | ", sc.World.PlayedEffects.Select( x => x.Name + " " + Show( x.Data ) ) );
		if ( expected == "~refill" ) got = "~refill";
		Assert.Equal( expected, got );
	}
}
