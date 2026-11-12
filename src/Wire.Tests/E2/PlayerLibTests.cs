using System.Collections.Generic;
using Wire.E2;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/player.lua; expectations derived by hand. The chip belongs to Bob (user id 3, admin, team 1, holding forward,
/// attack and sprint, looking at P). Eve (user id 4) is a super admin bot on TEAM_UNASSIGNED. Inputs: B Bob, E Eve,
/// P Bob's prop, V an NPC, N NULL; U / M are unset usercmd / movedata.
/// A code is "Q part ||| rerun part ||| top-level part": the Q part runs when Q is triggered, then the story below
/// is played (each step followed by a tick); the rerun part runs on any execution that is not an input change and
/// the top-level part holds event handlers. A code starting with "!" runs @strict. The result is S.
/// Story: Bob presses forward (W), Eve presses attack (mouse_left), Bob releases forward; Eve connects and changes
/// team 1001 to 1; Bob uses P and moves; Bob dies (inflictor P, attacker Eve) and respawns; Bob uses the chip; Eve
/// disconnects.
/// </summary>
public class PlayerLibTests
{
	internal sealed class Scene
	{
		public readonly FakeWorld World = new();
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" );
		public readonly FakeEntity Prop = new( 21, "prop_physics" ), Npc = new( 25, "npc_citizen" );
		public readonly WireWorld Wire;
		public E2Chip Chip = null!;
		readonly E2Registry? registry;

		public Scene( E2Registry? registry = null )
		{
			this.registry = registry;
			Wire = new WireWorld { Game = World };
			World.GateOwner = Bob;
			Prop.Owner = Bob;
			Prop.EditingData.Add( new( "health", "Float" ) );
			Prop.PhysObjects.Add( new FakePhysics() );
			Npc.Npc = true;
			Npc.ShootPos = new Vec3( 0, 0, 50 );

			Bob.User = 3; Bob.Steam64 = "76561197960269419"; Bob.Account = 4691;
			Bob.Admin = true; Bob.UserGroup = "admin"; Bob.TeamIndex = 1;
			Bob.Kills = 3; Bob.DeathCount = 2; Bob.ArmorValue = 50; Bob.IsCrouching = true; Bob.Flashlight = true;
			Bob.PingValue = 42; Bob.Connected = 120; Bob.God = true; Bob.MoveType = 8;
			Bob.Keys.UnionWith( new[] { PlayerLib.IN_FORWARD, PlayerLib.IN_ATTACK, PlayerLib.IN_SPEED } );
			Bob.KeyState = new HashSet<int> { 33, 107 };
			Bob.InfoNums["gmod_vehicle_viewmode"] = 2;
			Bob.EyeAng = new Ang( 10, 20, 0 ); Bob.LocalEye = new Ang( 0, 5, 0 ); Bob.ShootPos = new Vec3( 1, 2, 64 );
			Bob.Aim = new Vec3( 0, 1, 0 );
			Bob.EyeTrace = new TraceResult { Entity = Prop, HitPos = new Vec3( 5, 6, 7 ), HitNormal = new Vec3( 0, 0, 1 ), PhysicsBone = 0 };
			Bob.Vehicle_ = Prop; Bob.InVeh = true;
			Bob.CppiFriends = new List<IGameEntity> { Eve };

			Eve.User = 4; Eve.Steam = "STEAM_0:0:99"; Eve.SuperAdmin = true; Eve.UserGroup = "superadmin";
			Eve.Kills = 1; Eve.DeathCount = 5; Eve.Bot = true; Eve.Speaking = true; Eve.Typing = true;
			Eve.CppiFriends = new List<IGameEntity>();

			World.TeamScores[1] = 7;
			World.AllowPunt = false;
			foreach ( var e in new FakeEntity[] { Bob, Eve, Prop, Npc } ) World.Entities[e.EntIndex] = e;
			World.Players.AddRange( new[] { Bob, Eve } );
			PlayerLib.FriendStatus( Wire, Bob, "2,21" );
		}

		public string Run( string code )
		{
			bool strict = code.StartsWith( "!" );
			if ( strict ) code = code.Substring( 1 );
			var parts = code.Split( "|||" );
			Chip = new E2Chip( Wire, registry ) { Owner = Bob };
			Chip.Setup( (strict ? "@strict\n" : "")
				+ "@inputs B:entity E:entity P:entity V:entity N:entity Q\n@outputs S:string\n@persist U:usercmd M:movedata\n"
				+ (parts.Length > 2 ? parts[2] + "\n" : "")
				+ "if (inputClkName() == \"Q\") {\n" + parts[0] + "\n}\n"
				+ "elseif (Q & !inputClk()) {\n" + (parts.Length > 1 ? parts[1] : "") + "\n}" );
			Assert.False( Chip.HasError, Chip.LastError );
			foreach ( var (name, e) in new (string, IGameEntity)[] { ("B", Bob), ("E", Eve), ("P", Prop), ("V", Npc) } )
				WireLib.TriggerInput( Chip, name, new WireEntityRef( e ) );
			WireLib.TriggerInput( Chip, "Q", 1.0 );
			if ( Chip.HasError ) return "error: " + Message( Chip.LastError! );

			Step( () => PlayerLib.PlayerBindDown( Wire, Bob, "forward", 33 ) );
			Step( () => PlayerLib.PlayerBindDown( Wire, Eve, "attack", 107 ) );
			Step( () => PlayerLib.PlayerBindUp( Wire, Bob, "forward", 33 ) );
			Step( () => PlayerLib.PlayerInitialSpawn( Wire, Eve ) );
			Step( () => PlayerLib.PlayerChangedTeam( Wire, Eve, 1001, 1 ) );
			Step( () => PlayerLib.PlayerUse( Wire, Bob, Prop ) );
			Step( () => PlayerLib.SetupMove( Wire, Bob,
				new GameMoveData { ForwardSpeed = 10000, SideSpeed = -5, UpSpeed = 0, MaxSpeed = 320, MoveAngles = new Ang( 1, 2, 3 ) },
				new GameUserCmd { MouseX = 4, MouseY = -2, ForwardMove = 10000, SideMove = 0, UpMove = 0 } ) );
			Step( () => PlayerLib.PlayerDeath( Wire, Bob, Prop, Eve ) );
			Step( () => PlayerLib.PlayerSpawn( Wire, Bob ) );
			Step( () => PlayerLib.ChipUse( Chip, Bob ) );
			Step( () => PlayerLib.PlayerDisconnected( Wire, Eve ) );
			return Chip.HasError ? "error: " + Message( Chip.LastError! ) : (string)Chip.GetVar( "S" )!;
		}

		void Step( System.Action fire )
		{
			fire();
			Wire.Tick();
		}

		static string Message( string error )
		{
			var m = System.Text.RegularExpressions.Regex.Match( error, "(?:Runtime|Internal) error '(.*)'(?: at line -?\\d+, char -?\\d+)?$" );
			return m.Success ? m.Groups[1].Value : error;
		}
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, new Scene().Run( code ) );
	}

	const string IntErr = "error: entities/gmod_wire_expression2/core/player.lua:";
	const string Nil = ": attempt to index local 'this' (a nil value)";
	const string KeyRerun = "S = S + \"[\" + toString(keyClk()) + \",\" + keyClk(B) + keyClk(E) + \",\" + keyClkPressed() + \",\" + keyClkPressedBind() + \"]\"";
	const string BobDown = "[Player [1][Bob],10,w,forward]", BobUp = "[Player [1][Bob],-10,w,forward]", EveDown = "[Player [2][Eve],01,mouse_left,attack]";
	const string Move = "|||event playerMove(Ply:entity, Mv:movedata, Cmd:usercmd) { S = S + ";
	const string DeathRerun = "S = S + \"[\" + deathClk() + toString(lastDeathVictim()) + \",\" + toString(lastDeathInflictor()) + \",\" + toString(lastDeathAttacker()) + \",\" + toString(lastDeathInflictor(B)) + toString(lastDeathAttacker(B)) + (lastDeathTime() == curtime()) + (lastDeathTime(B) == curtime()) + lastDeathTime(E) + \"]\"";
	const string DeathOut = "[1Player [1][Bob],Entity [21][prop_physics],Player [2][Eve],Entity [21][prop_physics]Player [2][Eve]110]";
	const string SpawnRerun = "S = S + \"[\" + spawnClk() + toString(lastSpawnedPlayer()) + (lastSpawnTime() == curtime()) + (lastSpawnTime(B) == curtime()) + lastSpawnTime(E) + \"]\"";

	static IEnumerable<(string Sig, int In, string Name)> KeyFns() => new[]
	{
		("number entity:keyForward()", PlayerLib.IN_FORWARD, "keyForward"), ("number entity:keyLeft()", PlayerLib.IN_MOVELEFT, "keyLeft"),
		("number entity:keyBack()", PlayerLib.IN_BACK, "keyBack"), ("number entity:keyRight()", PlayerLib.IN_MOVERIGHT, "keyRight"),
		("number entity:keyJump()", PlayerLib.IN_JUMP, "keyJump"), ("number entity:keyAttack1()", PlayerLib.IN_ATTACK, "keyAttack1"),
		("number entity:keyAttack2()", PlayerLib.IN_ATTACK2, "keyAttack2"), ("number entity:keyUse()", PlayerLib.IN_USE, "keyUse"),
		("number entity:keyReload()", PlayerLib.IN_RELOAD, "keyReload"), ("number entity:keyZoom()", PlayerLib.IN_ZOOM, "keyZoom"),
		("number entity:keyWalk()", PlayerLib.IN_WALK, "keyWalk"), ("number entity:keySprint()", PlayerLib.IN_SPEED, "keySprint"),
		("number entity:keyLeftTurn()", PlayerLib.IN_LEFT, "keyLeftTurn"), ("number entity:keyRightTurn()", PlayerLib.IN_RIGHT, "keyRightTurn"),
	};

	public static readonly TheoryData<string, string, string> Cases = BuildCases();

	static TheoryData<string, string, string> BuildCases()
	{
		var d = new TheoryData<string, string, string>
		{
			{ "string entity:getUserGroup()", "S = B:getUserGroup() + E:getUserGroup() + P:getUserGroup()", "adminsuperadmin" },
			{ "string entity:getUserGroup()", "!S = P:getUserGroup()", "error: Expected a Player but got an Entity!" },
			{ "string entity:getUserGroup()", "!S = N:getUserGroup()", "error: Invalid entity!" },
			{ "number entity:isAdmin()", "S = \"\" + B:isAdmin() + E:isAdmin()", "10" },
			{ "number entity:isSuperAdmin()", "S = \"\" + B:isSuperAdmin() + E:isSuperAdmin()", "01" },

			{ "vector entity:shootPos()", "S = toString(B:shootPos()) + toString(V:shootPos())", "vec(1,2,64)vec(0,0,50)" },
			{ "vector entity:shootPos()", "!S = toString(P:shootPos())", "error: Expected a Player or NPC in shootPos" },
			{ "vector entity:eye()", "S = toString(B:eye()) + toString(P:eye())", "vec(0,1,0)vec(1,0,0)" },
			{ "vector entity:eye()", "!S = toString(N:eye())", "error: Invalid entity!" },
			{ "angle entity:eyeAngles()", "S = toString(B:eyeAngles()) + toString(P:eyeAngles())", "ang(10,20,0)ang(0,0,0)" },
			{ "angle entity:eyeAnglesVehicle()", "S = toString(B:eyeAnglesVehicle()) + toString(P:eyeAnglesVehicle())", "ang(0,5,0)ang(0,0,0)" },
			{ "angle entity:eyeAnglesVehicle()", "!S = toString(P:eyeAnglesVehicle())", "error: Expected a Player but got an Entity!" },

			{ "string entity:steamID()", "S = B:steamID() + P:steamID()", "STEAM_0:1:2345" },
			{ "string entity:steamID64()", "S = B:steamID64()", "76561197960269419" },
			{ "number entity:accountID()", "S = \"\" + B:accountID() + \",\" + P:accountID()", "4691,-1" },
			{ "number entity:userID()", "S = \"\" + B:userID() + \",\" + N:userID()", "3,-1" },
			{ "entity player(userID)", "S = toString(player(4)) + player(9):isValid() + (player(3) == B)", "Player [2][Eve]01" },
			{ "number entity:armor()", "S = \"\" + B:armor()", "50" },
			{ "number entity:armor()", "!S = \"\" + P:armor()", "error: Expected a Player but got an entity!" },

			{ "number entity:isCrouch()", "S = \"\" + B:isCrouch() + E:isCrouch() + P:isCrouch()", "100" },
			{ "number entity:isCrouch()", "!S = \"\" + N:isCrouch()", "error: Invalid entity!" },
			{ "number entity:isFlashlightOn()", "S = \"\" + B:isFlashlightOn() + E:isFlashlightOn()", "10" },
			{ "number entity:isFlashlightOn()", "!S = \"\" + P:isFlashlightOn()", "error: Expected a Player but got Entity" },
			{ "number entity:isSpeaking()", "S = \"\" + B:isSpeaking() + E:isSpeaking()", "01" },
			{ "number entity:isBot()", "S = \"\" + B:isBot() + E:isBot()", "01" },
			{ "number entity:isTyping()", "S = \"\" + B:isTyping() + E:isTyping()", "01" },
			{ "number entity:frags()", "S = \"\" + B:frags() + E:frags()", "31" },
			{ "number entity:deaths()", "S = \"\" + B:deaths() + E:deaths()", "25" },
			{ "number entity:team()", "S = \"\" + B:team() + \",\" + E:team()", "1,1001" },

			{ "string teamName(teamNum)", "S = teamName(1001) + \",\" + teamName(5) + \",\" + teamName(1.5)", "Unassigned,Team 5," },
			{ "number teamScore(teamNum)", "S = \"\" + teamScore(1) + teamScore(1.5) + teamScore(2)", "700" },
			{ "array teamMembers(teamNum)", "local A = teamMembers(1) S = A:count() + toString(A[1, entity]) + teamMembers(1.5):count()", "1Player [1][Bob]0" },
			{ "number teamMemberCount(teamNum)", "S = \"\" + teamMemberCount(1001) + teamMemberCount(7)", "10" },
			{ "number teamPlayers(teamNum) = e2function number teamMemberCount(teamNum)", "S = \"\" + teamPlayers(1)", "1" },
			{ "number teamDeaths(teamNum)", "S = \"\" + teamDeaths(1) + \",\" + teamDeaths(1001)", "2,5" },
			{ "number teamFrags(teamNum)", "S = \"\" + teamFrags(1) + \",\" + teamFrags(1001)", "3,1" },
			{ "vector teamColor(index)", "S = toString(teamColor(1001)) + toString(teamColor(2)) + toString(teamColor(2.5))", "vec(255,255,100)vec(2,2,3)vec(255,255,100)" },
			{ "array teams()", "S = teams():concat(\",\")", "0,1,1001,1002" },

			// not ducking: the vehicle view mode convar
			{ "number entity:keyDuck()", "S = \"\" + B:keyDuck() + E:keyDuck() + P:keyDuck()", "200" },
			{ "number entity:keyPressed(string char)", "S = \"\" + B:keyPressed(\"w\") + B:keyPressed(\"Mouse_Left\") + B:keyPressed(\"a\") + B:keyPressed(\"MOUSE_\") + B:keyPressed(\"mouse_first\") + E:keyPressed(\"w\") + P:keyPressed(\"w\")", "1100100" },

			{ "void runOnKeys(entity ply, on)", "runOnKeys(B, 1)|||" + KeyRerun, BobDown + BobUp },
			{ "void runOnKeys(entity ply, on)", "runOnKeys(B, 1) runOnKeys(E, 0) runOnKeys(B, 0) S = \"x\"|||" + KeyRerun, "x" },
			{ "void runOnKeys(entity ply, on)", "!runOnKeys(P, 1)", "error: Invalid player for runOnKeys!" },
			{ "void runOnKeys(entity ply, on, array filter)", "runOnKeys(E, 1, array(\"attack2\", \"mouse_left\"))|||" + KeyRerun, EveDown },
			// an empty filter allows every key
			{ "void runOnKeys(entity ply, on, array filter)", "runOnKeys(B, 1, array())|||" + KeyRerun, BobDown + BobUp },
			{ "void runOnKeys(array plys, on)", "runOnKeys(array(P, B, E), 1)|||" + KeyRerun, BobDown + EveDown + BobUp },
			{ "void runOnKeys(array plys, on, array filter)", "runOnKeys(array(B, E), 1, array(\"forward\"))|||" + KeyRerun, BobDown + BobUp },
			{ "entity keyClk()", "S = \"\" + keyClk():isValid() + keyClk(B) + keyClkPressed() + keyClkPressedBind()", "00" },
			{ "entity keyClk()", "runOnKeys(E, 1)|||S = S + toString(keyClk())", "Player [2][Eve]" },
			{ "number keyClk(entity ply)", "runOnKeys(B, 1)|||S = S + keyClk(B) + keyClk(N) + \",\"", "10,-10," },
			{ "string keyClkPressed()", "runOnKeys(array(B, E), 1)|||S = S + keyClkPressed() + \",\"", "w,mouse_left,w," },
			{ "string keyClkPressedBind()", "runOnKeys(array(B, E), 1)|||S = S + keyClkPressedBind() + \",\"", "forward,attack,forward," },

			{ "void runOnUse(value)", "runOnUse(1)|||S = S + \"[\" + toString(useClk()) + \"]\"", "[Player [1][Bob]]" },
			{ "void runOnUse(value)", "runOnUse(1) runOnUse(0)|||S = S + \"used\"", "" },
			{ "entity useClk()", "S = \"\" + useClk():isValid()", "0" },

			{ "array entity:friends()", "S = \"\" + B:friends():count() + E:friends():count()", "00" },
			{ "number entity:trusts(entity whom)", "S = \"\" + B:trusts(B) + B:trusts(E) + E:trusts(E) + N:trusts(N)", "1011" },

			{ "number entity:canTool(entity target, string toolname)", "S = \"\" + B:canTool(P, \"weld\") + B:canTool(world(), \"x\") + B:canTool(N, \"x\") + P:canTool(P, \"x\")", "1100" },
			{ "number entity:canTool(entity target, string toolname)", "!S = \"\" + B:canTool(N, \"x\")", "error: Invalid target entity!" },
			{ "number entity:canTool(entity target, string toolname)", "!S = \"\" + P:canTool(P, \"x\")", "error: Expected a Player but got Entity" },
			{ "number entity:canPhysgun(entity target)", "S = \"\" + B:canPhysgun(P)", "1" },
			{ "number entity:canPickup(entity target)", "S = \"\" + B:canPickup(P)", "1" },
			{ "number entity:canPunt(entity target)", "S = \"\" + B:canPunt(P)", "0" },
			{ "number entity:canUse(entity target)", "S = \"\" + B:canUse(P)", "1" },
			{ "number entity:canDamage(entity target)", "S = \"\" + B:canDamage(E)", "1" },
			{ "number entity:canDrive(entity target)", "S = \"\" + B:canDrive(P)", "1" },
			{ "number entity:canProperty(entity target, string property)", "S = \"\" + B:canProperty(P, \"remover\")", "1" },
			{ "number entity:canEditVariable(entity target, string key, string val)", "S = \"\" + B:canEditVariable(P, \"HEALTH\", \"5\")", "1" },
			{ "number entity:canEditVariable(entity target, string key, string val)", "!S = \"\" + B:canEditVariable(P, \"Nope\", \"5\")", "error: Property 'nope' does not exist on entity!" },

			{ "array entity:steamFriends()", "local A = B:steamFriends() S = A:count() + (A[1, entity] == E ? \"e\" : \"\") + (A[2, entity] == P ? \"p\" : \"\") + E:steamFriends():count()", "2ep0" },
			{ "number entity:isSteamFriend(entity friend)", "S = \"\" + B:isSteamFriend(E) + B:isSteamFriend(B) + E:isSteamFriend(B)", "100" },

			{ "number entity:ping()", "S = \"\" + B:ping()", "42" },
			{ "number entity:ping()", "!S = \"\" + P:ping()", "error: Expected a Player, got Entity!" },
			{ "number entity:timeConnected()", "S = \"\" + B:timeConnected()", "120" },
			{ "entity entity:vehicle()", "S = toString(B:vehicle()) + E:vehicle():isValid()", "Entity [21][prop_physics]0" },
			{ "number entity:inVehicle()", "S = \"\" + B:inVehicle() + E:inVehicle()", "10" },
			{ "number entity:inNoclip()", "S = \"\" + B:inNoclip() + P:inNoclip()", "10" },
			{ "number entity:inNoclip()", "!S = \"\" + N:inNoclip()", "error: Invalid entity!" },
			{ "number entity:inGodMode()", "S = \"\" + B:inGodMode() + E:inGodMode()", "10" },

			{ "array players()", "local A = players() S = A:count() + toString(A[2, entity])", "2Player [2][Eve]" },
			{ "array playersAdmins()", "local A = playersAdmins() S = A:count() + toString(A[1, entity])", "1Player [1][Bob]" },
			{ "array playersSuperAdmins()", "local A = playersSuperAdmins() S = A:count() + toString(A[1, entity])", "1Player [2][Eve]" },
			{ "entity entity:aimEntity()", "S = toString(B:aimEntity()) + E:aimEntity():isValid()", "Entity [21][prop_physics]0" },
			{ "entity entity:aimEntity()", "!S = toString(P:aimEntity())", "error: Expected a Player, got Entity" },
			{ "vector entity:aimPos()", "S = toString(B:aimPos())", "vec(5,6,7)" },
			{ "vector entity:aimNormal()", "S = toString(B:aimNormal())", "vec(0,0,1)" },
			{ "bone entity:aimBone()", "local X = B:aimBone() local Y = E:aimBone() S = \"ok\"", "ok" },
			{ "bone entity:aimBone()", "!local X = P:aimBone()", "error: Expected a Player, got Entity" },

			{ "void runOnPlayerConnect(activate)", "runOnPlayerConnect(1)|||S = S + \"[\" + playerConnectClk() + toString(lastConnectedPlayer()) + \"]\"", "[1Player [2][Eve]]" },
			{ "void runOnPlayerConnect(activate)", "runOnPlayerConnect(1) runOnPlayerConnect(0)|||S = S + \"x\"", "" },
			{ "number playerConnectClk()", "S = \"\" + playerConnectClk()", "0" },
			{ "entity lastConnectedPlayer()", "S = \"\" + lastConnectedPlayer():isValid()", "0" },
			{ "void runOnPlayerDisconnect(activate)", "runOnPlayerDisconnect(1)|||S = S + \"[\" + playerDisconnectClk() + toString(lastDisconnectedPlayer()) + \"]\"", "[1Player [2][Eve]]" },
			{ "number playerDisconnectClk()", "S = \"\" + playerDisconnectClk()", "0" },
			{ "entity lastDisconnectedPlayer()", "S = \"\" + lastDisconnectedPlayer():isValid()", "0" },

			{ "void runOnDeath(number active)", "runOnDeath(1)|||" + DeathRerun, DeathOut },
			{ "void runOnDeath(number active)", "runOnDeath(1) runOnDeath(0)|||S = S + \"x\"", "" },
			{ "number deathClk()", "S = \"\" + deathClk()", "0" },
			{ "number lastDeathTime()", "S = \"\" + lastDeathTime()", "0" },
			{ "number lastDeathTime(entity ply) -- When the player provided last died.", "S = \"\" + lastDeathTime(B) + lastDeathTime(P)", "00" },
			{ "number lastDeathTime(entity ply) -- When the player provided last died.", "!S = \"\" + lastDeathTime(P)", "error: Expected a Player, got Entity" },
			{ "number lastDeathTime(entity ply) -- When the player provided last died.", "!S = \"\" + lastDeathTime(N)", "error: Invalid player!" },
			{ "entity lastDeathVictim()", "S = \"\" + lastDeathVictim():isValid()", "0" },
			{ "entity lastDeathInflictor()", "S = \"\" + lastDeathInflictor():isValid()", "0" },
			{ "entity lastDeathInflictor(entity ply)", "S = \"\" + lastDeathInflictor(B):isValid() + lastDeathInflictor(P):isValid()", "00" },
			{ "entity lastDeathAttacker()", "runOnDeath(1)|||S = S + toString(lastDeathAttacker())", "Player [2][Eve]" },
			{ "entity lastDeathAttacker(entity ply)", "runOnDeath(1)|||S = S + toString(lastDeathAttacker(B)) + lastDeathAttacker(E):isValid()", "Player [2][Eve]0" },
			{ "number spawnClk()", "S = \"\" + spawnClk()", "0" },
			{ "void runOnSpawn(number activate) -- If 1, make the chip run on a player respawning. Not joining.", "runOnSpawn(1)|||" + SpawnRerun, "[1Player [1][Bob]110]" },
			{ "number lastSpawnTime()", "S = \"\" + lastSpawnTime() + lastSpawnedPlayer():isValid()", "00" },
			{ "number lastSpawnTime(entity ply)", "!S = \"\" + lastSpawnTime(P)", "error: Expected a Player, got Entity" },
			{ "number lastSpawnTime(entity ply)", "S = \"\" + lastSpawnTime(N) + lastSpawnTime(B)", "00" },
			{ "entity lastSpawnedPlayer()", "runOnSpawn(1)|||S = S + toString(lastSpawnedPlayer())", "Player [1][Bob]" },

			{ "number usercmd:getMouseDeltaX()", Move + "Cmd:getMouseDeltaX() }", "4" },
			{ "number usercmd:getMouseDeltaX()", "S = \"\" + U:getMouseDeltaX()", IntErr + "1063" + Nil },
			{ "number usercmd:getMouseDeltaY()", Move + "Cmd:getMouseDeltaY() }", "-2" },
			{ "number usercmd:getMouseDeltaY()", "S = \"\" + U:getMouseDeltaY()", IntErr + "1067" + Nil },
			{ "number usercmd:getForwardMove()", Move + "Cmd:getForwardMove() }", "10000" },
			{ "number usercmd:getForwardMove()", "S = \"\" + U:getForwardMove()", IntErr + "1071" + Nil },
			{ "number usercmd:getSideMove()", Move + "Cmd:getSideMove() }", "0" },
			{ "number usercmd:getSideMove()", "S = \"\" + U:getSideMove()", IntErr + "1075" + Nil },
			{ "number usercmd:getUpMove()", Move + "Cmd:getUpMove() }", "0" },
			{ "number usercmd:getUpMove()", "S = \"\" + U:getUpMove()", IntErr + "1079" + Nil },
			{ "number movedata:getForwardSpeed()", Move + "Mv:getForwardSpeed() }", "10000" },
			{ "number movedata:getForwardSpeed()", "S = \"\" + M:getForwardSpeed()", IntErr + "1083" + Nil },
			{ "number movedata:getSideSpeed()", Move + "Mv:getSideSpeed() }", "-5" },
			{ "number movedata:getSideSpeed()", "S = \"\" + M:getSideSpeed()", IntErr + "1087" + Nil },
			{ "number movedata:getUpSpeed()", Move + "Mv:getUpSpeed() }", "0" },
			{ "number movedata:getUpSpeed()", "S = \"\" + M:getUpSpeed()", IntErr + "1091" + Nil },
			{ "number movedata:getMaxSpeed()", Move + "Mv:getMaxSpeed() }", "320" },
			{ "number movedata:getMaxSpeed()", "S = \"\" + M:getMaxSpeed()", IntErr + "1095" + Nil },
			{ "angle movedata:getMoveAngles()", Move + "toString(Mv:getMoveAngles()) }", "ang(1,2,3)" },
			{ "angle movedata:getMoveAngles()", "S = toString(M:getMoveAngles())", IntErr + "1099" + Nil },
		};
		foreach ( var (sig, _, name) in KeyFns() )
		{
			bool held = name is "keyForward" or "keyAttack1" or "keySprint";
			d.Add( sig, "S = \"\" + B:" + name + "() + E:" + name + "() + P:" + name + "() + N:" + name + "()", held ? "1000" : "0000" );
		}
		return d;
	}

	[Fact]
	public void EventsReachListeningChips()
	{
		var sc = new Scene();
		var s = sc.Run( "|||"
			+ "|||event keyPressed(Ply:entity, Key:string, Down:number, Bind:string) { S = S + \"[key \" + toString(Ply) + \",\" + Key + \",\" + Down + \",\" + Bind + \"]\" }\n"
			+ "event playerConnected(Ply:entity) { S = S + \"[conn \" + toString(Ply) + \"]\" }\n"
			+ "event playerChangedTeam(Ply:entity, Old:number, New:number) { S = S + \"[team \" + toString(Ply) + \",\" + Old + \",\" + New + \"]\" }\n"
			+ "event playerUse(Ply:entity, Ent:entity) { S = S + \"[use \" + toString(Ply) + \",\" + toString(Ent) + \"]\" }\n"
			+ "event playerMove(Ply:entity, Mv:movedata, Cmd:usercmd) { S = S + \"[move \" + toString(Ply) + \"]\" }\n"
			+ "event playerDeath(Victim:entity, Inflictor:entity, Attacker:entity) { S = S + \"[death \" + toString(Victim) + \",\" + toString(Inflictor) + \",\" + toString(Attacker) + \"]\" }\n"
			+ "event playerSpawn(Ply:entity) { S = S + \"[spawn \" + toString(Ply) + \"]\" }\n"
			+ "event chipUsed(Ply:entity) { S = S + \"[chip \" + toString(Ply) + \"]\" }\n"
			+ "event playerDisconnected(Ply:entity) { S = S + \"[left \" + toString(Ply) + \"]\" }" );
		const string Bob = "Player [1][Bob]", Eve = "Player [2][Eve]";
		Assert.Equal( $"[key {Bob},w,1,forward][key {Eve},mouse_left,1,attack][key {Bob},w,0,forward][conn {Eve}][team {Eve},1001,1]"
			+ $"[use {Bob},Entity [21][prop_physics]][move {Bob}][death {Bob},Entity [21][prop_physics],{Eve}][spawn {Bob}][chip {Bob}][left {Eve}]", s );
	}

	[Fact]
	public void PlayerUseSkipsAHeldUseKey()
	{
		var sc = new Scene();
		sc.Bob.KeysLast.Add( PlayerLib.IN_USE );
		Assert.Equal( "", sc.Run( "||||||event playerUse(Ply:entity, Ent:entity) { S = S + \"used\" }" ) );
	}

	[Fact]
	public void UnknownKeysPassNil()
	{
		// keys_lookup[button] is nil for a code with no KEY_ / mouse name: the event gets "" and keyClkPressed() ""
		Assert.Null( PlayerLib.KeyName( 500 ) );
		Assert.Equal( "none", PlayerLib.KeyName( 0 ) );
		Assert.Equal( "scrolllocktoggle", PlayerLib.KeyName( 106 ) );
		Assert.Equal( "xbutton_ltrigger", PlayerLib.KeyName( 154 ) );
		Assert.Equal( "mouse_wheel_down", PlayerLib.KeyName( 113 ) );
		Assert.Equal( 169, PlayerLib.NumberOfKeys );
	}

	[Fact]
	public void CppiFriendsAndTrusts()
	{
		var sc = new Scene( E2Registry.CreateStandard( cppiFriends: true ) );
		// Bob trusts Eve; Eve trusts nobody, so the chip's owner (Bob) can't see who she trusts
		Assert.Equal( "1010", sc.Run( "S = \"\" + B:friends():count() + E:friends():count() + B:trusts(E) + E:trusts(B)" ) );
		Assert.Equal( "error: Expected a Player but got Entity", sc.Run( "!S = \"\" + P:friends():count()" ) );
	}

	[Fact]
	public void AimBoneIsTheCachedPhysicsObject()
	{
		var sc = new Scene();
		Assert.Same( sc.Prop.PhysObjects[0], PlayerLib.GetBone( sc.Prop, 0 ) );
		Assert.Same( sc.Prop.PhysObjects[0], PlayerLib.GetBone( sc.Prop, 0 ) );
		Assert.Equal( 1, sc.Prop.PhysLookups );
		Assert.Null( PlayerLib.GetBone( sc.Prop, 3 ) );
		sc.Prop.PhysObjects[0]!.IsValid = false;
		Assert.Null( PlayerLib.GetBone( sc.Prop, 0 ) );
	}

	[Fact]
	public void SteamFriendsNeedTheClientsList()
	{
		var sc = new Scene();
		// Eve's client never sent its list: pairs(nil)
		sc.World.GateOwner = sc.Eve;
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Eve };
		chip.Setup( "@inputs E:entity\n@outputs S:string\nif (inputClk()) { S = \"\" + E:isSteamFriend(E) + E:steamFriends():count() }" );
		WireLib.TriggerInput( chip, "E", new WireEntityRef( sc.Eve ) );
		Assert.Contains( "player.lua:668: bad argument #1 to 'pairs' (table expected, got nil)", chip.LastError );
		// a part that is not a number drops the whole list
		PlayerLib.FriendStatus( sc.Wire, sc.Eve, "1,x" );
		WireLib.TriggerInput( chip, "E", new WireEntityRef( sc.Eve ) );
		Assert.Contains( "player.lua:668", chip.LastError );
	}

	[Fact]
	public void ChiplessContextHasNoEntity()
	{
		static string? Run( string code )
		{
			var (ok, err, run) = E2Script.Compile( code );
			Assert.True( ok, err );
			return run!().Error;
		}
		Assert.Contains( "player.lua:478: attempt to index field 'entity' (a nil value)", Run( "runOnUse(1)" ) );
		Assert.Contains( "player.lua:485: attempt to index field 'entity' (a nil value)", Run( "runOnUse(0)" ) );
		Assert.Contains( "player.lua:835: table index is nil", Run( "runOnPlayerConnect(1)" ) );
		Assert.Contains( "player.lua:837: table index is nil", Run( "runOnPlayerConnect(0)" ) );
		Assert.Contains( "player.lua:854: table index is nil", Run( "runOnPlayerDisconnect(1)" ) );
		Assert.Contains( "player.lua:856: table index is nil", Run( "runOnPlayerDisconnect(0)" ) );
		Assert.Contains( "player.lua:940: table index is nil", Run( "runOnDeath(0)" ) );
		Assert.Contains( "player.lua:1008: table index is nil", Run( "runOnSpawn(1)" ) );
	}

	[Fact]
	public void RemovedChipsLeaveTheAlerts()
	{
		var sc = new Scene();
		var chip = new E2Chip( sc.Wire ) { Owner = sc.Bob };
		chip.Setup( "@outputs S:string\nrunOnDeath(1) runOnSpawn(1) runOnKeys(owner(), 1) S = S + \"x\"" );
		Assert.Equal( "x", chip.GetVar( "S" ) );
		chip.Remove();
		PlayerLib.PlayerDeath( sc.Wire, sc.Bob, null, null );
		PlayerLib.PlayerSpawn( sc.Wire, sc.Bob );
		PlayerLib.PlayerBindDown( sc.Wire, sc.Bob, "jump", 65 );
		sc.Wire.Tick();
		Assert.Equal( "x", chip.GetVar( "S" ) );
	}

	[Fact]
	public void Costs()
	{
		var r = E2Registry.Standard;
		Assert.Equal( 50, r.GetFunction( "runOnUse(n)" )!.Cost );
		Assert.Equal( 20, r.GetFunction( "runOnKeys(enr)" )!.Cost );
		Assert.Equal( 15, r.GetFunction( "steamFriends(e:)" )!.Cost );
		Assert.Equal( 10, r.GetFunction( "teams()" )!.Cost );
		Assert.Equal( 8, r.GetFunction( "eyeAngles(e:)" )!.Cost );
		Assert.Equal( 3, r.GetFunction( "runOnPlayerConnect(n)" )!.Cost );
		Assert.Equal( 1, r.GetFunction( "getMouseDeltaX(xuc:)" )!.Cost );
		Assert.Equal( "n", r.GetFunction( "teamPlayers(n)" )!.Ret );
	}
}
