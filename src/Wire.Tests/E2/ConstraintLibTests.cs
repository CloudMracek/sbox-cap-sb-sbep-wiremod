using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/constraint.lua on the shared <see cref="GameScene"/>. Setup: P is welded to F (Weld, Ent1=P, Ent2=F), P is
/// roped to V (Rope, Ent1=V, Ent2=P), P has an invalid Axis constraint to X; N is NULL. X is parented to V
/// (so V's children are X), and X's parent bone is physics bone 1 of V.
/// </summary>
public class ConstraintLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "array entity:getConstraints()", "local R = P:getConstraints() S = R:count() + \":\" + toString(R[1, entity]) + toString(R[2, entity])", "2:Entity [22][prop_physics]NPC [25][npc_citizen]" },
		{ "array entity:getConstraints()", "S = \"\" + X:getConstraints():count() + B:getConstraints():count()", "00" },
		{ "array entity:getConstraints()", "!S = \"\" + N:getConstraints():count()", "error: Invalid entity!" },
		{ "array entity:getConnectedEntities(...filters)", "S = \"\" + P:getConnectedEntities():count()", "4" },
		{ "array entity:getConnectedEntities(...filters)", "S = \"\" + P:getConnectedEntities(\"weld\"):count()", "2" },
		{ "array entity:getConnectedEntities(...filters)", "S = \"\" + P:getConnectedEntities(\"all\", \"-rope\"):count()", "2" },
		{ "array entity:getConnectedEntities(...filters)", "S = \"\" + P:getConnectedEntities(\"parented\"):count() + \"/\" + V:getConnectedEntities(\"parents\"):count()", "1/2" },
		{ "array entity:getConnectedEntities(...filters)", "S = \"\" + V:getConnectedEntities(\"all\", \"-constraint\"):count() + \"/\" + V:getConnectedEntities(\"-rope\"):count()", "2/1" },
		{ "array entity:getConnectedEntities(...filters)", "!S = \"\" + N:getConnectedEntities():count()", "error: Invalid entity!" },
		{ "array entity:getConnectedEntities(array filters)", "S = \"\" + P:getConnectedEntities(array(\"Weld\")):count() + \"/\" + P:getConnectedEntities(array()):count() + \"/\" + N:getConnectedEntities(array()):count()", "2/4/0" },
		{ "number entity:hasConstraints()", "S = \"\" + P:hasConstraints() + X:hasConstraints()", "20" },
		{ "number entity:hasConstraints()", "!S = \"\" + N:hasConstraints()", "error: Invalid entity!" },
		{ "number entity:hasConstraints(string constraintType)", "S = \"\" + P:hasConstraints(\"weld\") + P:hasConstraints(\"Axis\") + N:hasConstraints(\"weld\")", "100" },
		{ "number entity:isConstrained()", "S = \"\" + P:isConstrained() + X:isConstrained() + F:isConstrained()", "101" },
		{ "number entity:isConstrained()", "!S = \"\" + N:isConstrained()", "error: Invalid entity!" },
		{ "entity entity:isWeldedTo()", "S = toString(P:isWeldedTo()) + toString(F:isWeldedTo()) + toString(V:isWeldedTo())", "Entity [22][prop_physics]Entity [21][prop_physics](null)" },
		{ "entity entity:isWeldedTo(index)", "S = toString(P:isWeldedTo(1)) + toString(P:isWeldedTo(2)) + toString(P:isWeldedTo(0))", "Entity [22][prop_physics](null)(null)" },
		{ "entity entity:isConstrainedTo()", "S = toString(P:isConstrainedTo()) + toString(V:isConstrainedTo())", "Entity [22][prop_physics]Entity [21][prop_physics]" },
		{ "entity entity:isConstrainedTo(index)", "S = toString(P:isConstrainedTo(2)) + toString(P:isConstrainedTo(3)) + toString(P:isConstrainedTo(1.9))", "NPC [25][npc_citizen](null)Entity [22][prop_physics]" },
		{ "entity entity:isConstrainedTo(string constraintType)", "S = toString(P:isConstrainedTo(\"ROPE\")) + toString(P:isConstrainedTo(\"axis\"))", "NPC [25][npc_citizen](null)" },
		{ "entity entity:isConstrainedTo(string constraintType, index)", "S = toString(P:isConstrainedTo(\"rope\", 1)) + toString(P:isConstrainedTo(\"rope\", 2))", "NPC [25][npc_citizen](null)" },
		{ "entity entity:parent()", "S = toString(X:parent()) + toString(P:parent())", "NPC [25][npc_citizen](null)" },
		{ "entity entity:parent()", "!S = toString(N:parent())", "error: Invalid entity!" },
		{ "bone entity:parentBone()", "S = toString(X:parentBone()) + toString(P:parentBone()) + toString(N:parentBone())", "(null bone)(null bone)(null bone)" },
		{ "array entity:children()", "local R = V:children() S = R:count() + toString(R[1, entity]) + P:children():count() + N:children():count()", "1NPC [26][npc_combine_s]00" },
	};

	static void Setup( GameScene sc )
	{
		sc.Prop.Constraints.Add( new GameConstraint( "Weld", sc.Prop, sc.EveProp ) );
		sc.Prop.Constraints.Add( new GameConstraint( "Rope", sc.Npc, sc.Prop ) );
		sc.Prop.Constraints.Add( new GameConstraint( "Axis", sc.Prop, sc.EveNpc ) { IsValid = false } );
		sc.EveProp.Constraints.Add( sc.Prop.Constraints[0] );
		sc.Npc.Constraints.Add( sc.Prop.Constraints[1] );
		sc.EveNpc.Parent = sc.Npc; sc.Npc.Children.Add( sc.EveNpc ); sc.EveNpc.ParentPhysNum = 1;
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		var sc = new GameScene();
		Setup( sc );
		Assert.Equal( expected, sc.Run( code ) );
	}
}
