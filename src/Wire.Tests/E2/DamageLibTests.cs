using Wire.E2.Lib;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// core/damage.lua on the shared <see cref="GameScene"/>. A leading '+' turns wire_expression2_damage_enabled on, '~'
/// makes the game refuse damage (CanDamage) and '-' refuses WireLib.CanTool. The damage object in the event tests is
/// type 2 (BULLET) | 64 (BLAST), amount 10 of max 20, position (1,2,3), force (4,5,6), inflictor P, attacker V, weapon
/// F, ammo type 7. The chip's own entity has index 100.
/// </summary>
public class DamageLibTests
{
	const string Off = "error: Dealing damage is disabled via wire_expression2_damage_enabled";
	const string Event = "|||event entityDamage(Victim:entity, D:damage) {\n";

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "number operator_is(damage dmg)", "+" + Event + "S = (D ? \"y\" : \"n\") }", "y" },
		{ "number damage:getDamageType()", "+" + Event + "S = \"\" + D:getDamageType() }", "66" },
		{ "number damage:isType(number type)", "+" + Event + "S = \"\" + D:isType(_DMG_BULLET) + D:isType(_DMG_CRUSH) + D:isType(_DMG_BLAST || _DMG_FALL) }", "101" },
		{ "number damage:getAmount()", "+" + Event + "S = \"\" + D:getAmount() }", "10" },
		{ "number damage:getMaxAmount()", "+" + Event + "S = \"\" + D:getMaxAmount() }", "20" },
		{ "vector damage:getPosition()", "+" + Event + "S = \"\" + D:getPosition() }", "vec(1,2,3)" },
		{ "vector damage:getForce()", "+" + Event + "S = \"\" + D:getForce() }", "vec(4,5,6)" },
		{ "entity damage:getInflictor()", "+" + Event + "S = toString(D:getInflictor()) }", "Entity [21][prop_physics]" },
		{ "entity damage:getAttacker()", "+" + Event + "S = toString(D:getAttacker()) }", "NPC [25][npc_citizen]" },
		{ "entity damage:getWeapon()", "+" + Event + "S = toString(D:getWeapon()) }", "Entity [22][prop_physics]" },
		{ "number damage:getAmmoType()", "+" + Event + "S = \"\" + D:getAmmoType() }", "7" },
		{ "void entity:takeDamage(number amount)", "+P:takeDamage(5) S = \"ok\"", "ok" },
		{ "void entity:takeDamage(number amount)", "!P:takeDamage(5)", Off },
		{ "void entity:takeDamage(number amount)", "+!N:takeDamage(5)", "error: Invalid entity!" },
		{ "void entity:takeDamage(number amount)", "+~!P:takeDamage(5)", "error: You cannot damage this entity!" },
		{ "void entity:takeDamage(number amount)", "+-!E:takeDamage(5)", "error: You cannot damage this player!" },
		{ "void entity:takeDamage(number amount)", "+-B:takeDamage(5) S = \"self\"", "self" },
		{ "void entity:takeDamage(number amount, entity attacker)", "+P:takeDamage(5, B) S = \"ok\"", "ok" },
		{ "void entity:takeDamage(number amount, entity attacker)", "+!P:takeDamage(5, N)", "error: Invalid attacker entity!" },
		{ "void entity:takeDamage(number amount, entity attacker)", "+!P:takeDamage(5, F)", "error: You do not own the attacker entity!" },
		{ "void entity:takeDamage(number amount, entity attacker)", "!P:takeDamage(5, B)", Off },
		{ "void entity:takeDamage(number amount, entity attacker, entity inflictor)", "+P:takeDamage(5, B, V) S = \"ok\"", "ok" },
		{ "void entity:takeDamage(number amount, entity attacker, entity inflictor)", "+!P:takeDamage(5, B, N)", "error: Invalid inflictor entity!" },
		{ "void entity:takeDamage(number amount, entity attacker, entity inflictor)", "+!P:takeDamage(5, B, X)", "error: You do not own the inflictor entity!" },
		{ "void entity:takeDamage(number amount, entity attacker, entity inflictor)", "+!P:takeDamage(5, N, V)", "error: Invalid attacker entity!" },
		{ "void blastDamage(vector origin, number radius, number damage)", "+blastDamage(vec(1,2,3), 50, 7) S = \"ok\"", "ok" },
		{ "void blastDamage(vector origin, number radius, number damage)", "!blastDamage(vec(), 1, 1)", Off },
	};

	static GameDamage Dmg( GameScene sc ) => new()
	{
		DamageType = 66, Damage = 10, MaxDamage = 20, Position = new Vec3( 1, 2, 3 ), Force = new Vec3( 4, 5, 6 ),
		Inflictor = sc.Prop, Attacker = sc.Npc, Weapon = sc.EveProp, AmmoType = 7,
	};

	static string Go( GameScene sc, string code )
	{
		// flags: leading characters among + ~ -, then an optional ! handled by GameScene.Run
		int i = 0;
		bool enable = false;
		while ( i < code.Length && (code[i] == '+' || code[i] == '~' || code[i] == '-') )
		{
			if ( code[i] == '+' ) enable = true;
			else if ( code[i] == '~' ) sc.World.AllowDamage = false;
			else sc.World.AllowTool = false;
			i++;
		}
		code = code.Substring( i );
		DamageLib.Enabled = enable;
		try
		{
			return sc.Run( code, () => { if ( code.Contains( "entityDamage" ) ) DamageLib.PostEntityTakeDamage( sc.Wire, sc.Prop, Dmg( sc ) ); } );
		}
		finally { DamageLib.Enabled = false; }
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, Go( new GameScene(), code ) );
	}

	[Fact]
	public void TakeDamageDefaultsAttackerToTheOwnerAndInflictorToTheChip()
	{
		var sc = new GameScene();
		Assert.Equal( "ok", Go( sc, "+P:takeDamage(5) P:takeDamage(6, V) P:takeDamage(7, V, B) S = \"ok\"" ) );
		Assert.Equal( new[] { "damage 5 1 100", "damage 6 25 100", "damage 7 25 1" }, sc.Prop.Log );
	}

	[Fact]
	public void BlastDamageClampsTheRadiusToTheMaximum()
	{
		var sc = new GameScene();
		Go( sc, "+blastDamage(vec(1,2,3), 5000, 7) blastDamage(vec(), -3, 1)" );
		Assert.Equal( new[] { "blast 100 1 1 2 3 2000 7", "blast 100 1 0 0 0 0 1" }, sc.World.Blasts );
	}

	[Fact]
	public void ConstantsHoldTheSourceValues()
	{
		var sc = new GameScene();
		Assert.Equal( "0/1/64/134217728/1073741824/2147483648", Go( sc, "S = _DMG_GENERIC + \"/\" + _DMG_CRUSH + \"/\" + _DMG_BLAST + \"/\" + _DMG_BLAST_SURFACE + \"/\" + _DMG_SNIPER + \"/\" + _DMG_MISSILEDEFENSE" ) );
	}
}
