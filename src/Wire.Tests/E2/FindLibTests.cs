using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/find.lua on the shared <see cref="GameScene"/>. FakeWorld.Found is Bob, Eve, P, F, V, X (x = 0, 100, 10, 20, 30,
/// 40); the chip is not among them, so the default filter keeps all six. A chip starts with 10 queries. Signatures
/// without a behaviour of their own are called once and must run (S = "ok").
/// </summary>
public class FindLibTests
{
	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number findUpdateRate()", "S = findUpdateRate() + \"/\" + findMax()", "0.05/10" },
		{ "number findMax()", "S = \"\" + findMax()", "10" },
		{ "number findCount()", "S = \"\" + findCount()", "10" },
		{ "number findCanQuery()", "for (I = 1, 10) { findInSphere(vec(0,0,0), 1) } S = \"\" + findCanQuery() + findCount()", "00" },
		{ "number findInSphere(vector center, radius)", "S = findInSphere(vec(0,0,0), 100) + \"/\" + findCount()", "6/9" },
		{ "number findInCone(vector position, vector direction, length, degrees)", "S = findInCone(vec(0,0,0), vec(1,0,0), 100, 10) + \"/\" + findCount()", "5/9" },
		{ "number findInBox(vector min, vector max)", "S = findInBox(vec(0,0,0), vec(1,1,1)) + \"/\" + findCount()", "6/9" },
		{ "number findByName(string name)", "S = findByName(\"x\") + \"/\" + findCount()", "0/9" },
		{ "number findByModel(string model)", "S = findByModel(\"x\") + \"/\" + findCount()", "0/9" },
		{ "number findByClass(string class)", "S = findByClass(\"prop_physics\") + \"/\" + findCount()", "2/9" },
		{ "entity findPlayerByName(string name)", "S = toString(findPlayerByName(\"EV\")) + toString(findPlayerByName(\"zz\"))", "Player [2][Eve](null)" },
		{ "entity findPlayerBySteamID(string id)", "S = toString(findPlayerBySteamID(\"steam_0:1:1\"))", "Player [1][Bob]" },
		{ "entity findPlayerBySteamID64(string id)", "S = toString(findPlayerBySteamID64(\"7656\")) + toString(findPlayerBySteamID64(\"1\"))", "Player [1][Bob](null)" },
		{ "void findExcludeEntities(array arr)", "findExcludeEntities(array(P, F)) S = \"\" + findInSphere(vec(0,0,0), 1)", "4" },
		{ "void findExcludeEntity(entity ent)", "findExcludeEntity(P) S = \"\" + findInSphere(vec(0,0,0), 1)", "5" },
		{ "void findExcludePlayer(entity ply) = e2function void findExcludeEntity(entity ent)", "findExcludePlayer(E) S = \"\" + findInSphere(vec(0,0,0), 1)", "5" },
		{ "void findExcludePlayer(string name)", "findExcludePlayer(\"ev\") S = \"\" + findInSphere(vec(0,0,0), 1)", "5" },
		{ "void findExcludePlayerProps(entity ply)", "findExcludePlayerProps(P) S = \"ok\"", "ok" },
		{ "void findExcludePlayerProps(string name)", "findExcludePlayerProps(\"p\") S = \"ok\"", "ok" },
		{ "void findExcludeModel(string model)", "findExcludeModel(\"p\") S = \"ok\"", "ok" },
		{ "void findExcludeClass(string class)", "findExcludeClass(\"^prop\") S = \"\" + findInSphere(vec(0,0,0), 1)", "4" },
		{ "void findAllowEntities(array arr)", "findAllowEntities(array(P)) S = \"ok\"", "ok" },
		{ "void findAllowEntity(entity ent)", "findExcludeEntity(P) findAllowEntity(P) S = \"\" + findInSphere(vec(0,0,0), 1)", "6" },
		{ "void findAllowPlayer(entity ply) = e2function void findAllowEntity(entity ent)", "findAllowPlayer(P) S = \"ok\"", "ok" },
		{ "void findAllowPlayer(string name)", "findAllowPlayer(\"p\") S = \"ok\"", "ok" },
		{ "void findAllowPlayerProps(entity ply)", "findAllowPlayerProps(P) S = \"ok\"", "ok" },
		{ "void findAllowPlayerProps(string name)", "findAllowPlayerProps(\"p\") S = \"ok\"", "ok" },
		{ "void findAllowModel(string model)", "findAllowModel(\"p\") S = \"ok\"", "ok" },
		{ "void findAllowClass(string class)", "findExcludeClass(\"^prop\") findAllowClass(\"^prop\") S = \"\" + findInSphere(vec(0,0,0), 1)", "6" },
		{ "void findIncludeEntities(array arr)", "findIncludeEntities(array(P, F)) S = \"\" + findInSphere(vec(0,0,0), 1)", "2" },
		{ "void findIncludeEntity(entity ent)", "findIncludeEntity(P) S = \"\" + findInSphere(vec(0,0,0), 1)", "1" },
		{ "void findIncludePlayer(entity ply) = e2function void findIncludeEntity(entity ent)", "findIncludePlayer(P) S = \"ok\"", "ok" },
		{ "void findIncludePlayer(string name)", "findIncludePlayer(\"p\") S = \"ok\"", "ok" },
		{ "void findIncludePlayerProps(entity ply)", "findIncludePlayerProps(P) S = \"ok\"", "ok" },
		{ "void findIncludePlayerProps(string name)", "findIncludePlayerProps(\"p\") S = \"ok\"", "ok" },
		{ "void findIncludeModel(string model)", "findIncludeModel(\"p\") S = \"ok\"", "ok" },
		{ "void findIncludeClass(string class)", "findIncludeClass(\"^npc\") S = \"\" + findInSphere(vec(0,0,0), 1)", "2" },
		{ "void findDisallowEntities(array arr)", "findDisallowEntities(array(P)) S = \"ok\"", "ok" },
		{ "void findDisallowEntity(entity ent)", "findIncludeEntity(P) findIncludeEntity(F) findDisallowEntity(P) S = \"\" + findInSphere(vec(0,0,0), 1)", "1" },
		{ "void findDisallowPlayer(entity ply) = e2function void findDisallowEntity(entity ent)", "findDisallowPlayer(P) S = \"ok\"", "ok" },
		{ "void findDisallowPlayer(string name)", "findDisallowPlayer(\"p\") S = \"ok\"", "ok" },
		{ "void findDisallowPlayerProps(entity ply)", "findDisallowPlayerProps(P) S = \"ok\"", "ok" },
		{ "void findDisallowPlayerProps(string name)", "findDisallowPlayerProps(\"p\") S = \"ok\"", "ok" },
		{ "void findDisallowModel(string model)", "findDisallowModel(\"p\") S = \"ok\"", "ok" },
		{ "void findDisallowClass(string class)", "findDisallowClass(\"p\") S = \"ok\"", "ok" },
		{ "void findClearBlackList()", "findExcludeEntity(P) findClearBlackList() S = \"\" + findInSphere(vec(0,0,0), 1)", "6" },
		{ "void findClearBlackEntityList()", "findClearBlackEntityList() S = \"ok\"", "ok" },
		{ "void findClearBlackPlayerPropList()", "findClearBlackPlayerPropList() S = \"ok\"", "ok" },
		{ "void findClearBlackModelList()", "findClearBlackModelList() S = \"ok\"", "ok" },
		{ "void findClearBlackClassList()", "findClearBlackClassList() S = \"ok\"", "ok" },
		{ "void findClearWhiteList()", "findIncludeEntity(P) findClearWhiteList() S = \"\" + findInSphere(vec(0,0,0), 1)", "6" },
		{ "void findClearWhiteEntityList()", "findClearWhiteEntityList() S = \"ok\"", "ok" },
		{ "void findClearWhitePlayerPropList()", "findClearWhitePlayerPropList() S = \"ok\"", "ok" },
		{ "void findClearWhiteModelList()", "findClearWhiteModelList() S = \"ok\"", "ok" },
		{ "void findClearWhiteClassList()", "findClearWhiteClassList() S = \"ok\"", "ok" },
		{ "void findAllowBlockedClasses(useHardcodedFilter)", "findAllowBlockedClasses(1) S = \"\" + findInSphere(vec(0,0,0), 1)", "6" },
		{ "entity findResult(index)", "findInSphere(vec(0,0,0), 1) S = toString(findResult(1)) + toString(findResult(0)) + toString(findResult(7))", "Player [1][Bob](null)(null)" },
		{ "entity findClosest(vector position)", "findInSphere(vec(0,0,0), 1) S = \"\" + findClosest(vec(35,0,0)):id()", "25" },
		{ "array findToArray()", "findInSphere(vec(0,0,0), 1) S = \"\" + findToArray():count()", "6" },
		{ "entity find()", "findInSphere(vec(0,0,0), 1) S = toString(find())", "Player [1][Bob]" },
		{ "number findSortByDistance(vector position)", "findInSphere(vec(0,0,0), 1) S = findSortByDistance(vec(100,0,0)) + \"/\" + find():id() + \"/\" + findResult(6):id()", "6/2/1" },
		{ "number findClipToClass(string class)", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipToClass(\"^NPC\")", "2" },
		{ "number findClipFromClass(string class)", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipFromClass(\"^npc\")", "4" },
		{ "number findClipToModel(string model)", "findClipToModel(\"p\") S = \"ok\"", "ok" },
		{ "number findClipFromModel(string model)", "findClipFromModel(\"p\") S = \"ok\"", "ok" },
		{ "number findClipToName(string name)", "findClipToName(\"p\") S = \"ok\"", "ok" },
		{ "number findClipFromName(string name)", "findClipFromName(\"p\") S = \"ok\"", "ok" },
		{ "number findClipToSphere(vector center, radius)", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipToSphere(vec(0,0,0), 25)", "3" },
		{ "number findClipFromSphere(vector center, radius)", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipFromSphere(vec(0,0,0), 25)", "3" },
		{ "number findClipToRegion(vector origin, vector perpendicular)", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipToRegion(vec(25,0,0), vec(1,0,0))", "3" },
		{ "number findClipFromBox( vector min, vector max )", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipFromBox(vec(5,-1,-1), vec(35,1,1))", "3" },
		{ "number findClipToBox( vector min, vector max )", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipToBox(vec(35,1,1), vec(5,-1,-1))", "3" },
		{ "number findClipFromEntity( entity ent )", "findInSphere(vec(0,0,0), 1) S = findClipFromEntity(P) + \"/\" + findClipFromEntity(N)", "5/-1" },
		{ "number findClipFromEntities( array entities )", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipFromEntities(array(P, F))", "4" },
		{ "number findClipToEntity( entity ent )", "findInSphere(vec(0,0,0), 1) S = findClipToEntity(P) + \"/\" + findClipToEntity(N)", "1/-1" },
		{ "number findClipToEntities( array entities )", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipToEntities(array(P, F))", "2" },
		{ "number findClipToPlayerProps( entity ply )", "findInSphere(vec(0,0,0), 1) S = findClipToPlayerProps(E) + \"/\" + findClipToPlayerProps(N)", "2/-1" },
		{ "number findClipFromPlayerProps( entity ply )", "findInSphere(vec(0,0,0), 1) S = \"\" + findClipFromPlayerProps(N)", "-1" },
	};

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		var sc = new GameScene();
		sc.Bob.Steam = "STEAM_0:1:1"; sc.Bob.Steam64 = "7656";
		sc.World.Found = new System.Collections.Generic.List<IGameEntity> { sc.Bob, sc.Eve, sc.Prop, sc.EveProp, sc.Npc, sc.EveNpc };
		Assert.Equal( expected, sc.Run( code ) );
	}
}
