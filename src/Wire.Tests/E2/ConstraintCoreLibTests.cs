using System;
using System.Collections.Generic;
using System.Linq;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// custom/constraintcore.lua on <see cref="GameScene"/>: P (Bob, three bodies) is joined to V (Bob's NPC). A "%name=value%" prefix sets
/// a cvar, "%limit=1%" makes the player's limit hit, "%refuse=Kind%" makes the host refuse that constraint. A "~" expected text is
/// what the fakes recorded: the constraints made (kind and arguments), their bookkeeping, fired inputs and removals.
/// </summary>
public class ConstraintCoreLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "void enableConstraintUndo(state)", "enableConstraintUndo(0) weld(P, V) S = \"\"", "~Weld(e21 e25 0 0 fl=0 nc=True); reg Weld rope=False undo=False; limit constraints" },
		{ "void enableConstraintUndo(state)", "enableConstraintUndo(1) weld(P, V) S = \"\"", "~Weld(e21 e25 0 0 fl=0 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2)", "axis(P, vec(1,2,3), V, vec(4,5,6)) S = \"\"", "~Axis(e21 e25 0 0 1 2 3 4 5 6 fr=0 la=); reg Axis rope=False undo=True; limit constraints" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2, friction)", "axis(P, vec(1,2,3), V, vec(4,5,6), 7) S = \"\"", "~Axis(e21 e25 0 0 1 2 3 4 5 6 fr=7 la=); reg Axis rope=False undo=True; limit constraints" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2, friction, vector localaxis)", "axis(P, vec(1,2,3), V, vec(4,5,6), 7, vec(0,0,1)) S = \"\"", "~Axis(e21 e25 0 0 1 2 3 4 5 6 fr=7 la=0 0 1); reg Axis rope=False undo=True; limit constraints" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2)", "!axis(P, vec(), B, vec())", "error: Cannot constrain players!" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2)", "!axis(P, vec(), F, vec())", "error: You are not the owner of the target entity!" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2)", "!axis(F, vec(), P, vec())", "error: You are not the owner of the entity!" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2)", "!axis(N, vec(), P, vec())", "error: Invalid entity!" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2)", "!axis(P, vec(), N, vec())", "error: Invalid target entity!" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2)", "%limit=1%axis(P, vec(1,2,3), V, vec(4,5,6)) S = \"\"", "~limit constraints" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2)", "%refuse=Axis%!axis(P, vec(1,2,3), V, vec(4,5,6))", "error: entities/gmod_wire_expression2/core/custom/constraintcore.lua:112: attempt to index local 'const' (a boolean value)" },
		{ "void axis(entity ent1, vector v1, entity ent2, vector v2, friction, vector localaxis)", "%refuse=Axis%!axis(P, vec(1,2,3), V, vec(4,5,6), 1, vec(0,0,1))", "error: Constraint creation failed!" },
		{ "void ballsocket(entity ent1, vector v, entity ent2)", "ballsocket(P, vec(1,2,3), V) S = \"\"", "~Ballsocket(); reg Ballsocket rope=False undo=True; limit constraints" },
		{ "void ballsocket(entity ent1, vector v, entity ent2, friction)", "ballsocket(P, vec(1,2,3), V, 5) S = \"\"", "~AdvBallsocket(e21 e25 1 2 3 -180 -180 -180 180 180 180 5 5 5 rot=0); reg AdvBallsocket rope=False undo=True; limit constraints" },
		{ "void ballsocket(entity ent1, vector v, entity ent2, vector mins, vector maxs, vector frictions)", "ballsocket(P, vec(1,2,3), V, vec(-1,-2,-3), vec(1,2,3), vec(4,5,6)) S = \"\"", "~AdvBallsocket(e21 e25 1 2 3 -1 -2 -3 1 2 3 4 5 6 rot=0); reg AdvBallsocket rope=False undo=True; limit constraints" },
		{ "void ballsocket(entity ent1, vector v, entity ent2, vector mins, vector maxs, vector frictions, rotateonly)", "ballsocket(P, vec(1,2,3), V, vec(-1,-2,-3), vec(1,2,3), vec(4,5,6), 1) S = \"\"", "~AdvBallsocket(e21 e25 1 2 3 -1 -2 -3 1 2 3 4 5 6 rot=1); reg AdvBallsocket rope=False undo=True; limit constraints" },
		{ "void weldAng(entity ent1, vector v, entity ent2)", "weldAng(P, vec(1,2,3), V) S = \"\"", "~AdvBallsocket(e21 e25 1 2 3 0 0 0 0 0 0 0 0 0 rot=1); reg AdvBallsocket rope=False undo=True; limit constraints" },
		{ "void hydraulic(index, entity ent, vector v1, bone bone, vector v2, width)", "hydraulic(3, P, vec(1,2,3), V:bone(0), vec(4,5,6), 2) S = \"\"", "~Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=2 stretch=True c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, entity ent, vector v1, bone bone, vector v2, constant, damping, rdamping, string mat, width, stretch)", "hydraulic(3, P, vec(1,2,3), V:bone(0), vec(4,5,6), 10, 20, 30, \"m\", 2, 0) S = \"\"", "~Elastic(e21 e25 0 0 k=10 d=20 rd=30 m w=2 stretch=False c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, entity ent, vector v1, bone bone, vector v2, constant, damping, rdamping, string mat, width, stretch, vector color)", "hydraulic(3, P, vec(1,2,3), V:bone(0), vec(4,5,6), 10, 20, 30, \"\", 99, 1, vec(255,0,0)) S = \"\"", "~Elastic(e21 e25 0 0 k=10 d=20 rd=30 cable/cable2 w=50 stretch=True c=255); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, bone bone1, vector v1, bone bone2, vector v2, width)", "hydraulic(3, P:bone(1), vec(1,2,3), V:bone(0), vec(4,5,6), 2) S = \"\"", "~Elastic(e21 e25 1 0 k=400 d=80 rd=0 cable/cable2 w=2 stretch=True c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, bone bone1, vector v1, bone bone2, vector v2, constant, damping, rdamping, string mat, width, stretch)", "hydraulic(3, P:bone(1), vec(1,2,3), V:bone(0), vec(4,5,6), 10, 20, 30, \"m\", 2, 0) S = \"\"", "~Elastic(e21 e25 1 0 k=10 d=20 rd=30 m w=2 stretch=False c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, bone bone1, vector v1, bone bone2, vector v2, constant, damping, rdamping, string mat, width, stretch, vector color)", "hydraulic(3, P:bone(1), vec(1,2,3), V:bone(0), vec(4,5,6), 10, 20, 30, \"m\", 2, 0, vec(1,2,3)) S = \"\"", "~Elastic(e21 e25 1 0 k=10 d=20 rd=30 m w=2 stretch=False c=1); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, constant, damping, rdamping, string mat, width, stretch, vector color)", "hydraulic(3, P, vec(1,2,3), V, vec(4,5,6), 10, 20, 30, \"m\", 2, 0, vec(9,8,7)) S = \"\"", "~Elastic(e21 e25 0 0 k=10 d=20 rd=30 m w=2 stretch=False c=9); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void winch(index, entity ent1, vector v1, entity ent2, vector v2, width)", "winch(3, P, vec(1,2,3), V, vec(4,5,6), 2) S = \"\"", "~Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=2 stretch=True c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, width)", "hydraulic(3, P, vec(1,2,3), V, vec(4,5,6), 2) S = \"\"", "~Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=2 stretch=True c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, constant, damping, string mat, width, stretch)", "hydraulic(3, P, vec(1,2,3), V, vec(4,5,6), 10, 20, \"m\", 2, 0) S = \"\"", "~Elastic(e21 e25 0 0 k=10 d=20 rd=0 m w=2 stretch=False c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, constant, damping, rdamping, string mat, width, stretch)", "hydraulic(3, P, vec(1,2,3), V, vec(4,5,6), 10, 20, 30, \"m\", 2, 0) S = \"\"", "~Elastic(e21 e25 0 0 k=10 d=20 rd=30 m w=2 stretch=False c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void hydraulic(index, entity ent1, vector v1, entity ent2, vector v2, width)", "hydraulic(3, P, vec(1,2,3), V, vec(4,5,6), 2) hydraulic(3, P, vec(1,2,3), V, vec(4,5,6), 2) S = \"\"", "~Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=2 stretch=True c=) removed; Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=2 stretch=True c=); reg Hydraulic rope=False undo=True; reg Hydraulic rope=False undo=True; limit ropeconstraints; limit ropeconstraints" },
		{ "void rope(index, entity ent1, vector v1, entity ent2, vector v2, addlength, width, string mat, rigid, vector color )", "rope(2, P, vec(0,0,0), V, vec(0,0,0), 5, 3, \"m\", 0, vec(1,2,3)) S = \"\"", "~Rope(e21 e25 0 0 len=20 add=5 m w=3 rigid=False c=1); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void rope(index, entity ent, vector v1, bone bone, vector v2)", "rope(2, P, vec(0,0,0), V:bone(0), vec(0,0,0)) S = \"\"", "~Rope(e21 e25 0 0 len=20 add=0 cable/rope w=1 rigid=True c=); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void rope(index, entity ent, vector v1, bone bone, vector v2, addlength, width, string mat, rigid, vector color )", "rope(2, P, vec(0,0,0), V:bone(0), vec(0,0,0), 5, 3, \"m\", 1, vec(1,2,3)) S = \"\"", "~Rope(e21 e25 0 0 len=20 add=5 m w=3 rigid=True c=1); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void rope(index, bone bone1, vector v1, bone bone2, vector v2)", "rope(2, P:bone(1), vec(0,0,0), V:bone(0), vec(0,0,0)) S = \"\"", "~Rope(e21 e25 1 0 len=20 add=0 cable/rope w=1 rigid=True c=); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void rope(index, bone bone1, vector v1, bone bone2, vector v2, addlength, width, string mat, rigid, vector color )", "rope(2, P:bone(1), vec(0,0,0), V:bone(0), vec(0,0,0), 5, 3, \"m\", 1, vec(1,2,3)) S = \"\"", "~Rope(e21 e25 1 0 len=20 add=5 m w=3 rigid=True c=1); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void rope(index, entity ent1, vector v1, entity ent2, vector v2)", "rope(2, P, vec(0,0,0), V, vec(0,0,0)) S = \"\"", "~Rope(e21 e25 0 0 len=20 add=0 cable/rope w=1 rigid=True c=); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void rope(index, entity ent1, vector v1, entity ent2, vector v2, addlength, width, string mat)", "rope(2, P, vec(0,0,0), V, vec(0,0,0), 5, 3, \"\") S = \"\"", "~Rope(e21 e25 0 0 len=20 add=5 cable/rope w=3 rigid=True c=); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void rope(index, entity ent1, vector v1, entity ent2, vector v2, addlength, width, string mat, rigid )", "rope(2, P, vec(0,0,0), V, vec(0,0,0), 5, 3, \"m\", 0) S = \"\"", "~Rope(e21 e25 0 0 len=20 add=5 m w=3 rigid=False c=); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void rope(index, entity ent1, vector v1, entity ent2, vector v2)", "rope(2, P, vec(3,4,0), V, vec(0,0,0)) S = \"\"", "~Rope(e21 e25 0 0 len=17.46424919657298 add=0 cable/rope w=1 rigid=True c=); reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void entity:setLength(index, length)", "hydraulic(2, P, vec(), V, vec(), 1) P:setLength(2, 50) P:setLength(2, -5) S = \"\"", "~Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=1 stretch=True c=)[SetSpringLength 50,SetSpringLength 0]; reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void entity:setLength(index, length)", "rope(2, P, vec(), V, vec()) P:setLength(2, 50) S = \"\"", "~Rope(e21 e25 0 0 len=20 add=0 cable/rope w=1 rigid=True c=)[key addlength 50]; reg Rope rope=False undo=True; limit ropeconstraints" },
		{ "void entity:setLength(index, length)", "F:setLength(2, 50) S = \"\"", "~" },
		{ "void entity:setConstant(index, constant)", "hydraulic(2, P, vec(), V, vec(), 1) P:setConstant(2, 50) S = \"\"", "~Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=1 stretch=True c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void entity:setConstant(index, constant, damping)", "hydraulic(2, P, vec(), V, vec(), 1) P:setConstant(2, 50, -1) S = \"\"", "~Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=1 stretch=True c=)[SetSpringConstant 50,SetSpringDamping 0]; reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void entity:setDamping(index, damping)", "hydraulic(2, P, vec(), V, vec(), 1) P:setDamping(2, 50) S = \"\"", "~Elastic(e21 e25 0 0 k=400 d=80 rd=0 cable/cable2 w=1 stretch=True c=); reg Hydraulic rope=False undo=True; limit ropeconstraints" },
		{ "void slider(entity ent, vector v1, bone bone, vector v2)", "slider(P, vec(1,2,3), V:bone(0), vec(4,5,6)) S = \"\"", "~Slider(e21 e25 0 0 w=1 cable/cable2 c=); reg Slider rope=False undo=True; limit ropeconstraints" },
		{ "void slider(entity ent, vector v1, bone bone, vector v2, width, string mat, vector color)", "slider(P, vec(1,2,3), V:bone(0), vec(4,5,6), 4, \"m\", vec(7,8,9)) S = \"\"", "~Slider(e21 e25 0 0 w=4 m c=7); reg Slider rope=False undo=True; limit ropeconstraints" },
		{ "void slider(bone bone1, vector v1, bone bone2, vector v2)", "slider(P:bone(2), vec(1,2,3), V:bone(0), vec(4,5,6)) S = \"\"", "~Slider(e21 e25 2 0 w=1 cable/cable2 c=); reg Slider rope=False undo=True; limit ropeconstraints" },
		{ "void slider(bone bone1, vector v1, bone bone2, vector v2, width, string mat, vector color)", "slider(P:bone(2), vec(1,2,3), V:bone(0), vec(4,5,6), 4, \"m\", vec(7,8,9)) S = \"\"", "~Slider(e21 e25 2 0 w=4 m c=7); reg Slider rope=False undo=True; limit ropeconstraints" },
		{ "void slider(entity ent1, vector v1, entity ent2, vector v2, width, string mat, vector color)", "slider(P, vec(1,2,3), V, vec(4,5,6), 100, \"\", vec(7,8,9)) S = \"\"", "~Slider(e21 e25 0 0 w=50 cable/cable2 c=7); reg Slider rope=False undo=True; limit ropeconstraints" },
		{ "void slider(entity ent1, vector v1, entity ent2, vector v2)", "slider(P, vec(1,2,3), V, vec(4,5,6)) S = \"\"", "~Slider(e21 e25 0 0 w=1 cable/cable2 c=); reg Slider rope=False undo=True; limit ropeconstraints" },
		{ "void slider(entity ent1, vector v1, entity ent2, vector v2, width)", "slider(P, vec(1,2,3), V, vec(4,5,6), 3) S = \"\"", "~Slider(e21 e25 0 0 w=3 cable/cable2 c=); reg Slider rope=False undo=True; limit ropeconstraints" },
		{ "void entity:noCollide(entity target)", "P:noCollide(V) S = \"\"", "~NoCollide(); reg NoCollide rope=False undo=True; limit constraints" },
		{ "void entity:noCollide(bone target)", "P:noCollide(V:bone(0)) S = \"\"", "~NoCollide(); reg NoCollide rope=False undo=True; limit constraints" },
		{ "void bone:noCollide(entity target)", "P:bone(1):noCollide(V) S = \"\"", "~NoCollide(); reg NoCollide rope=False undo=True; limit constraints" },
		{ "void bone:noCollide(bone target)", "P:bone(1):noCollide(V:bone(0)) S = \"\"", "~NoCollide(); reg NoCollide rope=False undo=True; limit constraints" },
		{ "void noCollide(entity ent1, entity ent2)", "noCollide(P, V) S = \"\"", "~NoCollide(); reg NoCollide rope=False undo=True; limit constraints" },
		{ "void noCollideAll(entity ent, state)", "noCollideAll(P, 1) S = \"\"", "~" },
		{ "void noCollideAll(entity ent, state)", "!noCollideAll(F, 1)", "error: You do not own this prop!" },
		{ "void entity:weld(entity target)", "P:weld(V) S = \"\"", "~Weld(e21 e25 0 0 fl=0 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void entity:weld(entity target, forcelimit, nocollide)", "P:weld(V, 500, 0) S = \"\"", "~Weld(e21 e25 0 0 fl=500 nc=False); reg Weld rope=False undo=True; limit constraints" },
		{ "void entity:weld(bone target)", "P:weld(V:bone(0)) S = \"\"", "~Weld(e21 e25 0 0 fl=0 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void entity:weld(bone target, forcelimit, nocollide)", "P:weld(V:bone(0), 500, 1) S = \"\"", "~Weld(e21 e25 0 0 fl=500 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void bone:weld(entity target)", "P:bone(1):weld(V) S = \"\"", "~Weld(e21 e25 1 0 fl=0 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void bone:weld(entity target, forcelimit, nocollide)", "P:bone(1):weld(V, 500, 1) S = \"\"", "~Weld(e21 e25 1 0 fl=500 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void bone:weld(bone target)", "P:bone(1):weld(V:bone(0)) S = \"\"", "~Weld(e21 e25 1 0 fl=0 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void bone:weld(bone target, forcelimit, nocollide)", "P:bone(1):weld(V:bone(0), 500, 1) S = \"\"", "~Weld(e21 e25 1 0 fl=500 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void weld(entity ent1, entity ent2)", "weld(P, V) S = \"\"", "~Weld(e21 e25 0 0 fl=0 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void weld(entity ent1, entity ent2)", "%cleanup=1%weld(P, V) S = \"\"", "~Weld(e21 e25 0 0 fl=0 nc=True); reg Weld rope=False undo=True; limit constraints" },
		{ "void entity:constraintBreak()", "P:constraintBreak() S = \"\"", "~rm all 21" },
		{ "void entity:constraintBreak()", "!F:constraintBreak()", "error: You do not own this prop!" },
		{ "void entity:constraintBreak()", "!N:constraintBreak()", "error: Invalid entity!" },
		{ "void entity:constraintBreak(entity ent2)", "P:constraintBreak(F) S = \"\"", "~weld removed" },
		{ "void entity:constraintBreak(string consType)", "P:constraintBreak(\"nocollide\") P:constraintBreak(\"advballsocket\") P:constraintBreak(\"WELD\") S = \"\"", "~rm NoCollide 21; rm AdvBallsocket 21; rm Weld 21" },
		{ "void entity:constraintBreak(string consType, entity ent2)", "P:constraintBreak(\"weld\", F) S = \"\"", "~weld removed" },
	};

	static void Setup( GameScene sc )
	{
		var ps = new[] { new FakePhysics(), new FakePhysics(), new FakePhysics() };
		for ( int i = 0; i < 3; i++ ) { ps[i].Entity = sc.Prop; ps[i].Index = i; }
		sc.Prop.PhysObjects.AddRange( ps );
		sc.Prop.Phys = ps[0];
		var vp = new FakePhysics { Entity = sc.Npc, Mass = 4 };
		sc.Npc.PhysObjects.Add( vp ); sc.Npc.Phys = vp;
		var handle = new FakeConstraint { Kind = "Weld" };
		sc.Prop.Constraints.Add( new GameConstraint( "Weld", sc.Prop, sc.EveProp ) { Handle = handle } );
		sc.World.Made.Add( handle );
	}

	static string Dump( GameScene sc )
	{
		var parts = new List<string>();
		foreach ( var c in sc.World.Made.Skip( 1 ) )
			parts.Add( c.Kind + "(" + c.Info + ")" + (c.Fires.Count > 0 ? "[" + string.Join( ",", c.Fires ) + "]" : "") + (c.IsValid ? "" : " removed") );
		if ( !sc.World.Made[0].IsValid ) parts.Add( "weld removed" );
		parts.AddRange( sc.World.Registered.Select( x => "reg " + x ) );
		parts.AddRange( sc.World.Removals.Select( x => "rm " + x ) );
		parts.AddRange( sc.World.Limits.Select( x => "limit " + x ) );
		return string.Join( "; ", parts );
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		string original = code;
		var sc = new GameScene();
		Setup( sc );
		while ( code.StartsWith( "%" ) )
		{
			int end = code.IndexOf( '%', 1 );
			var kv = code.Substring( 1, end - 1 ).Split( '=' );
			if ( kv[0] == "limit" ) sc.World.LimitHit = true;
			else if ( kv[0] == "refuse" ) sc.World.RefuseKinds.Add( kv[1] );
			else if ( kv[0] == "cleanup" ) sc.World.Cvars["wire_expression2_constraints_cleanup"] = 1;
			else sc.World.Cvars[kv[0]] = double.Parse( kv[1], System.Globalization.CultureInfo.InvariantCulture );
			code = code.Substring( end + 1 );
		}
		string got = sc.Run( code );
		if ( expected.StartsWith( "~" ) ) got = "~" + Dump( sc );
		if ( Environment.GetEnvironmentVariable( "CC_REGEN" ) != null )
			System.IO.File.AppendAllText( "/tmp/cc_actual.tsv", signature + "\t" + original + "\t" + got.Replace( "\n", " " ) + "\n" );
		Assert.Equal( expected, got );
	}
}
