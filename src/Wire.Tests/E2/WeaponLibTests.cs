using Wire.E2;
using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/weapon.lua; expectations derived by hand. The chip belongs to Bob, who carries the crowbar (31) and the
/// pistol W (32, in hand: clip 12 of 18, Pistol ammo, no secondary clip) and has 30 Pistol rounds. Eve holds the
/// tool gun T (33, mode "weld", no primary clip, secondary clip 3 of 5 with SMG1 ammo). The NPC V holds an SMG (34).
/// Inputs: B Bob, E Eve, P Bob's prop, V the NPC, W, T, N NULL. The "Weapon" list is weapon_crowbar, weapon_pistol and
/// gmod_tool; the ammo types Pistol, SMG1 and Buckshot; GiveAmmo caps a type at 100.
/// A code is "Q part ||| top-level part", its result S. Leading flags: "!" @strict, "+" every weapon convar on,
/// "~" the CanTool hook denies, "^" the PlayerGiveSWEP hook denies.
/// </summary>
public class WeaponLibTests
{
	internal sealed class Scene
	{
		public readonly FakeWorld World = new();
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" );
		public readonly FakeEntity Prop = new( 21, "prop_physics" ), Npc = new( 25, "npc_citizen" );
		public readonly FakeEntity Crowbar = new( 31, "weapon_crowbar" ), Pistol = new( 32, "weapon_pistol" ),
			Tool = new( 33, "gmod_tool" ), Smg = new( 34, "weapon_smg1" );
		public readonly WireWorld Wire;
		public E2Chip Chip = null!;

		public Scene()
		{
			Wire = new WireWorld { Game = World };
			World.GateOwner = Bob;
			Prop.Owner = Bob;
			Npc.Npc = true;
			foreach ( var w in new[] { Crowbar, Pistol, Tool, Smg } ) w.Weapon = true;
			Crowbar.Owner = Pistol.Owner = Bob;
			Pistol.Clip1Value = 12; Pistol.MaxClip1 = 18; Pistol.PrimaryAmmo = "Pistol";
			Tool.ToolMode = "weld"; Tool.Clip2Value = 3; Tool.MaxClip2 = 5; Tool.SecondaryAmmo = "SMG1";
			Bob.Weapons.AddRange( new IGameEntity[] { Crowbar, Pistol } );
			Bob.ActiveWeapon = Pistol;
			Bob.Ammo["Pistol"] = 30;
			Eve.Weapons.Add( Tool );
			Eve.ActiveWeapon = Tool;
			Npc.Weapons.Add( Smg );
			Npc.ActiveWeapon = Smg;
			foreach ( var e in new FakeEntity[] { Bob, Eve, Prop, Npc, Crowbar, Pistol, Tool, Smg } ) World.Entities[e.EntIndex] = e;
			World.Players.AddRange( new[] { Bob, Eve } );
		}

		public string Run( string code, System.Action? fire = null )
		{
			bool strict = false, convars = false;
			for ( ; code.Length > 0 && "!+~^".Contains( code[0] ); code = code.Substring( 1 ) )
			{
				if ( code[0] == '!' ) strict = true;
				else if ( code[0] == '+' ) convars = true;
				else if ( code[0] == '~' ) World.AllowTool = false;
				else World.AllowGiveSWEP = false;
			}
			var parts = code.Split( "|||" );
			Chip = new E2Chip( Wire ) { Owner = Bob };
			Chip.Setup( (strict ? "@strict\n" : "")
				+ "@inputs B:entity E:entity P:entity V:entity W:entity T:entity N:entity Q\n@outputs S:string\n"
				+ (parts.Length > 1 ? parts[1] + "\n" : "")
				+ "if (inputClkName() == \"Q\") {\n" + parts[0] + "\n}" );
			Assert.False( Chip.HasError, Chip.LastError );
			foreach ( var (name, e) in new (string, IGameEntity)[] { ("B", Bob), ("E", Eve), ("P", Prop), ("V", Npc), ("W", Pistol), ("T", Tool) } )
				WireLib.TriggerInput( Chip, name, new WireEntityRef( e ) );
			WeaponLib.AmmoSetEnable = WeaponLib.AmmoGiveEnable = WeaponLib.GiveEnable = WeaponLib.StripEnable = convars;
			try
			{
				WireLib.TriggerInput( Chip, "Q", 1.0 );
				fire?.Invoke();
			}
			finally
			{
				WeaponLib.AmmoSetEnable = WeaponLib.AmmoGiveEnable = WeaponLib.GiveEnable = WeaponLib.StripEnable = false;
			}
			return Chip.HasError ? "error: " + Message( Chip.LastError! ) : (string)Chip.GetVar( "S" )!;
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

	const string Pistol = "Weapon [32][weapon_pistol]", NotPlayer = "error: Expected a Player but got Entity",
		Invalid = "error: Invalid entity!", NotWeapon = "error: Expected a Weapon but got Entity",
		CannotPlayer = "error: You cannot target this player", NoSet = "error: The server has disabled setting ammo",
		NoGiveAmmo = "error: The server has disabled giving ammo", NoGive = "error: The server has disabled giving weapons",
		NoStrip = "error: The server has disabled stripping weapons";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "entity entity:weapon()", "S = toString(B:weapon()) + \"/\" + toString(V:weapon()) + \"/\" + toString(E:weapon())", Pistol + "/Weapon [34][weapon_smg1]/Weapon [33][gmod_tool]" },
		{ "entity entity:weapon()", "S = toString(P:weapon()) + \"/\" + toString(N:weapon())", "(null)/(null)" },
		{ "entity entity:weapon()", "!S = toString(N:weapon())", Invalid },
		{ "entity entity:weapon()", "!S = toString(P:weapon())", "error: Expected a Player or NPC but got Entity" },
		{ "entity entity:weapon(string weaponclassname)", "S = toString(B:weapon(\"weapon_crowbar\")) + \"/\" + toString(B:weapon(\"gmod_tool\")) + \"/\" + toString(V:weapon(\"weapon_smg1\"))", "Weapon [31][weapon_crowbar]/(null)/Weapon [34][weapon_smg1]" },
		{ "entity entity:weapon(string weaponclassname)", "!S = toString(P:weapon(\"weapon_crowbar\"))", "error: Expected a Player or NPC but got Entity" },
		{ "entity entity:weapon(string weaponclassname)", "!S = toString(N:weapon(\"weapon_crowbar\"))", Invalid },
		{ "number entity:hasWeapon(string classname)", "S = B:hasWeapon(\"weapon_crowbar\") + \"\" + B:hasWeapon(\"gmod_tool\") + E:hasWeapon(\"gmod_tool\") + V:hasWeapon(\"weapon_smg1\")", "1010" },
		{ "number entity:hasWeapon(string classname)", "!S = \"\" + V:hasWeapon(\"weapon_smg1\")", NotPlayer },
		{ "number entity:hasWeapon(string classname)", "!S = \"\" + N:hasWeapon(\"weapon_smg1\")", Invalid },
		{ "array entity:weapons()", "local A = B:weapons() S = A:count() + \"/\" + toString(A[2, entity]) + \"/\" + V:weapons():count() + N:weapons():count()", "2/" + Pistol + "/00" },
		{ "string entity:primaryAmmoType()", "S = W:primaryAmmoType() + \"/\" + T:primaryAmmoType() + \"/\" + B:primaryAmmoType() + \"/\" + N:primaryAmmoType()", "Pistol///" },
		{ "string entity:secondaryAmmoType()", "S = W:secondaryAmmoType() + \"/\" + T:secondaryAmmoType() + \"/\" + B:secondaryAmmoType() + \"/\" + N:secondaryAmmoType()", "/SMG1//" },
		{ "number entity:ammoCount(string ammo_type)", "S = B:ammoCount(\"Pistol\") + \"/\" + B:ammoCount(\"SMG1\") + \"/\" + W:ammoCount(\"Pistol\") + \"/\" + N:ammoCount(\"Pistol\")", "30/0/0/0" },
		{ "number entity:clip1()", "S = W:clip1() + \"/\" + T:clip1() + \"/\" + B:clip1() + \"/\" + N:clip1()", "12/-1/0/0" },
		{ "number entity:clip1Size()", "S = W:clip1Size() + \"/\" + T:clip1Size() + \"/\" + P:clip1Size()", "18/-1/0" },
		{ "number entity:clip1Size()", "!S = \"\" + P:clip1Size()", NotWeapon },
		{ "number entity:clip1Size()", "!S = \"\" + N:clip1Size()", Invalid },
		{ "number entity:setClip1(amount)", "+W:setClip1(5) S = \"\" + W:clip1()", "5" },
		{ "number entity:setClip1(amount)", "+W:setClip1(7.9) T:setClip1(-3.5) S = W:clip1() + \"/\" + T:clip1()", "7/-3" },
		{ "number entity:setClip1(amount)", "W:setClip1(5) S = \"\" + W:clip1()", "12" },
		{ "number entity:setClip1(amount)", "!W:setClip1(5)", NoSet },
		{ "number entity:setClip1(amount)", "+!N:setClip1(5)", Invalid },
		{ "number entity:setClip1(amount)", "+!B:setClip1(5)", NotWeapon },
		{ "number entity:setClip1(amount)", "+~!W:setClip1(5)", "error: You cannot target this weapon" },
		{ "number entity:setClip1(amount)", "+~W:setClip1(5) S = \"\" + W:clip1()", "12" },
		{ "number entity:clip2()", "S = W:clip2() + \"/\" + T:clip2() + \"/\" + P:clip2() + \"/\" + N:clip2()", "-1/3/0/0" },
		{ "number entity:clip2Size()", "S = W:clip2Size() + \"/\" + T:clip2Size()", "-1/5" },
		{ "number entity:clip2Size()", "!S = \"\" + P:clip2Size()", NotWeapon },
		{ "number entity:clip2Size()", "!S = \"\" + N:clip2Size()", Invalid },
		{ "number entity:setClip2(amount)", "+T:setClip2(9) S = \"\" + T:clip2()", "9" },
		{ "number entity:setClip2(amount)", "!T:setClip2(9)", NoSet },
		{ "number entity:setClip2(amount)", "+!P:setClip2(9)", NotWeapon },
		{ "number entity:setClip2(amount)", "+~!T:setClip2(9)", "error: You cannot target this weapon" },
		{ "string entity:tool()", "S = E:tool() + \"/\" + B:tool() + \"/\" + V:tool() + \"/\" + N:tool()", "weld///" },
		{ "entity entity:giveWeapon(string classname)", "+S = toString(B:giveWeapon(\"gmod_tool\")) + \"/\" + B:hasWeapon(\"gmod_tool\")", "Weapon [502][gmod_tool]/1" },
		{ "entity entity:giveWeapon(string classname)", "+S = toString(B:giveWeapon(\"weapon_crowbar\"))", "(null)" },
		{ "entity entity:giveWeapon(string classname)", "+S = toString(E:giveWeapon(\"weapon_pistol\"))", "Weapon [501][weapon_pistol]" },
		{ "entity entity:giveWeapon(string classname)", "+~S = toString(B:giveWeapon(\"gmod_tool\"))", "Weapon [502][gmod_tool]" },
		{ "entity entity:giveWeapon(string classname)", "+~!E:giveWeapon(\"weapon_pistol\")", CannotPlayer },
		{ "entity entity:giveWeapon(string classname)", "S = toString(B:giveWeapon(\"gmod_tool\")) + B:hasWeapon(\"gmod_tool\")", "(null)0" },
		{ "entity entity:giveWeapon(string classname)", "!B:giveWeapon(\"gmod_tool\")", NoGive },
		{ "entity entity:giveWeapon(string classname)", "+!N:giveWeapon(\"gmod_tool\")", Invalid },
		{ "entity entity:giveWeapon(string classname)", "+!V:giveWeapon(\"gmod_tool\")", NotPlayer },
		{ "entity entity:giveWeapon(string classname)", "+!B:giveWeapon(\"weapon_rpg\")", "error: Invalid weapon class 'weapon_rpg'" },
		{ "entity entity:giveWeapon(string classname)", "+^!B:giveWeapon(\"gmod_tool\")", "error: The server blocked the weapon from being given" },
		{ "entity entity:giveWeapon(string classname)", "+^S = toString(B:giveWeapon(\"gmod_tool\"))", "(null)" },
		{ "entity entity:giveWeapon(string classname, noAmmo)", "+S = toString(B:giveWeapon(\"gmod_tool\", 1))", "Weapon [502][gmod_tool]" },
		{ "entity entity:giveWeapon(string classname, noAmmo)", "!B:giveWeapon(\"gmod_tool\", 1)", NoGive },
		{ "entity entity:giveWeapon(string classname, noAmmo)", "+!B:giveWeapon(\"weapon_smg1\", 0)", "error: Invalid weapon class 'weapon_smg1'" },
		{ "void entity:selectWeapon(string classname)", "B:selectWeapon(\"weapon_crowbar\") S = toString(B:weapon())", "Weapon [31][weapon_crowbar]" },
		{ "void entity:selectWeapon(string classname)", "!B:selectWeapon(\"weapon_rpg\")", "error: Invalid weapon class 'weapon_rpg'" },
		{ "void entity:selectWeapon(string classname)", "!N:selectWeapon(\"weapon_rpg\")", Invalid },
		{ "void entity:selectWeapon(string classname)", "!P:selectWeapon(\"gmod_tool\")", NotPlayer },
		{ "void entity:selectWeapon(string classname)", "~!E:selectWeapon(\"gmod_tool\")", CannotPlayer },
		{ "number entity:giveAmmo(amount, string type)", "+S = B:giveAmmo(5, \"Pistol\") + \"/\" + B:ammoCount(\"Pistol\")", "5/35" },
		{ "number entity:giveAmmo(amount, string type)", "+S = B:giveAmmo(500, \"Pistol\") + \"/\" + B:giveAmmo(2.7, \"SMG1\") + \"/\" + B:ammoCount(\"Pistol\")", "70/2/100" },
		{ "number entity:giveAmmo(amount, string type)", "+S = \"\" + B:giveAmmo(5, \"pistol\")", "-1" },
		{ "number entity:giveAmmo(amount, string type)", "+!S = \"\" + B:giveAmmo(5, \"pistol\")", "error: Invalid ammo type: 'pistol'" },
		{ "number entity:giveAmmo(amount, string type)", "S = \"\" + B:giveAmmo(5, \"Pistol\")", "0" },
		{ "number entity:giveAmmo(amount, string type)", "!S = \"\" + B:giveAmmo(5, \"Pistol\")", NoGiveAmmo },
		{ "number entity:giveAmmo(amount, string type)", "+~!S = \"\" + E:giveAmmo(5, \"Pistol\")", CannotPlayer },
		{ "number entity:giveAmmo(amount, string type)", "+!S = \"\" + W:giveAmmo(5, \"Pistol\")", NotPlayer },
		{ "number entity:giveAmmo(amount, string type, hidePopUp)", "+S = B:giveAmmo(5, \"SMG1\", 1) + \"/\" + B:ammoCount(\"SMG1\")", "5/5" },
		{ "number entity:giveAmmo(amount, string type, hidePopUp)", "!S = \"\" + B:giveAmmo(5, \"SMG1\", 1)", NoGiveAmmo },
		{ "number entity:giveAmmo(amount, string type, hidePopUp)", "+S = \"\" + B:giveAmmo(5, \"AR2\", 0)", "-1" },
		{ "void entity:setAmmo(ammoCount, string type)", "+B:setAmmo(5, \"Pistol\") S = \"\" + B:ammoCount(\"Pistol\")", "5" },
		{ "void entity:setAmmo(ammoCount, string type)", "B:setAmmo(5, \"Pistol\") S = \"\" + B:ammoCount(\"Pistol\")", "30" },
		{ "void entity:setAmmo(ammoCount, string type)", "!B:setAmmo(5, \"Pistol\")", NoSet },
		{ "void entity:setAmmo(ammoCount, string type)", "+!B:setAmmo(5, \"AR2\")", "error: Invalid ammo type: 'AR2'" },
		{ "void entity:setAmmo(ammoCount, string type)", "+!P:setAmmo(5, \"Pistol\")", NotPlayer },
		{ "void entity:removeAmmo(ammoCount, string type)", "+B:removeAmmo(12, \"Pistol\") S = \"\" + B:ammoCount(\"Pistol\")", "18" },
		{ "void entity:removeAmmo(ammoCount, string type)", "!B:removeAmmo(12, \"Pistol\")", NoSet },
		{ "void entity:removeAmmo(ammoCount, string type)", "+!B:removeAmmo(12, \"AR2\")", "error: Invalid ammo type: 'AR2'" },
		{ "void entity:removeAmmo(ammoCount, string type)", "+~!E:removeAmmo(12, \"Pistol\")", CannotPlayer },
		{ "void entity:removeAllAmmo()", "+B:removeAllAmmo() S = \"\" + B:ammoCount(\"Pistol\")", "0" },
		{ "void entity:removeAllAmmo()", "!B:removeAllAmmo()", NoSet },
		{ "void entity:removeAllAmmo()", "+!N:removeAllAmmo()", Invalid },
		{ "void entity:removeAllAmmo()", "+~!E:removeAllAmmo()", CannotPlayer },
		{ "void entity:stripWeapon(string classname)", "+B:stripWeapon(\"weapon_crowbar\") S = B:weapons():count() + \"/\" + B:hasWeapon(\"weapon_crowbar\")", "1/0" },
		{ "void entity:stripWeapon(string classname)", "!B:stripWeapon(\"weapon_crowbar\")", NoStrip },
		{ "void entity:stripWeapon(string classname)", "+!B:stripWeapon(\"weapon_rpg\")", "error: Invalid weapon class 'weapon_rpg'" },
		{ "void entity:stripWeapon(string classname)", "+!V:stripWeapon(\"weapon_smg1\")", NotPlayer },
		{ "void entity:stripWeapons()", "+B:stripWeapons() S = \"\" + B:weapons():count()", "0" },
		{ "void entity:stripWeapons()", "!B:stripWeapons()", NoStrip },
		{ "void entity:stripWeapons()", "+~!E:stripWeapons()", CannotPlayer },
		{ "void entity:stripWeapons()", "+~B:stripWeapons() S = \"\" + B:weapons():count()", "0" },
	};

	[Fact]
	public void GiveFlagsReachThePlayer()
	{
		var sc = new Scene();
		sc.Run( "+B:giveWeapon(\"gmod_tool\", 1) B:giveWeapon(\"weapon_pistol\", 0) B:giveWeapon(\"weapon_crowbar\") B:giveAmmo(1, \"Pistol\", 1) B:giveAmmo(1, \"Pistol\", 0) B:giveAmmo(1, \"Pistol\")" );
		Assert.Equal( new[] { ("gmod_tool", true), ("weapon_pistol", false), ("weapon_crowbar", false) }, sc.Bob.Given );
		Assert.Equal( new[] { (1, "Pistol", true), (1, "Pistol", false), (1, "Pistol", false) }, sc.Bob.AmmoGiven );
	}

	[Fact]
	public void EventsReachListeningChips()
	{
		var sc = new Scene();
		var s = sc.Run( "|||"
			+ "event weaponPickup(Weapon:entity, Owner:entity) { S = S + \"[pickup \" + toString(Weapon) + \",\" + toString(Owner) + \"]\" }\n"
			+ "event weaponSwitched(Ply:entity, Old:entity, New:entity) { S = S + \"[switch \" + toString(Ply) + \",\" + toString(Old) + \",\" + toString(New) + \"]\" }",
			() =>
			{
				WeaponLib.WeaponEquip( sc.Wire, sc.Smg, sc.Npc );
				WeaponLib.PlayerSwitchWeapon( sc.Wire, sc.Bob, sc.Pistol, null );
				WeaponLib.PlayerSwitchWeapon( sc.Wire, sc.Eve, null, sc.Tool );
			} );
		Assert.Equal( "[pickup Weapon [34][weapon_smg1],NPC [25][npc_citizen]][switch Player [1][Bob]," + Pistol + ",(null)]"
			+ "[switch Player [2][Eve],(null),Weapon [33][gmod_tool]]", s );
	}
}
