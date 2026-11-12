using Wire.E2;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// The shared scene of the game-world library tests. The chip belongs to Bob. Entities: Bob (player 1), Eve (player 2),
/// P Bob's prop (21), F Eve's prop (22), V an NPC owned by Bob (25), X an NPC owned by Eve (26), N NULL. Inputs are
/// B E P F V X N, plus Q which triggers the code. A code is "part ||| top-level part", the result is S (string).
/// A leading "!" runs @strict. Tests that need more subclass nothing: they poke the public fields.
/// </summary>
internal sealed class GameScene
{
	public readonly FakeWorld World = new();
	public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" );
	public readonly FakeEntity Prop = new( 21, "prop_physics" ), EveProp = new( 22, "prop_physics" ),
		Npc = new( 25, "npc_citizen" ), EveNpc = new( 26, "npc_combine_s" );
	public readonly WireWorld Wire;
	public E2Chip Chip = null!;
	public string Extra = "";

	public GameScene( int maxPlayers = 8 )
	{
		Wire = new WireWorld { Game = World };
		World.MaxPlayersValue = maxPlayers;
		World.GateOwner = Bob;
		Prop.Owner = Bob; Npc.Owner = Bob; EveProp.Owner = Eve; EveNpc.Owner = Eve;
		Npc.Npc = EveNpc.Npc = true;
		Bob.Pos = new Vec3( 0, 0, 0 ); Eve.Pos = new Vec3( 100, 0, 0 );
		Prop.Pos = new Vec3( 10, 0, 0 ); EveProp.Pos = new Vec3( 20, 0, 0 );
		Npc.Pos = new Vec3( 30, 0, 0 ); EveNpc.Pos = new Vec3( 40, 0, 0 );
		foreach ( var e in new FakeEntity[] { Bob, Eve, Prop, EveProp, Npc, EveNpc } ) World.Entities[e.EntIndex] = e;
		World.Players.AddRange( new[] { Bob, Eve } );
		World.All.AddRange( new IGameEntity[] { Bob, Eve, Prop, EveProp, Npc, EveNpc } );
	}

	/// <summary>Sets up the chip and triggers Q; returns S or "error: message".</summary>
	public string Run( string code, System.Action? after = null )
	{
		bool strict = false;
		if ( code.StartsWith( "!" ) ) { strict = true; code = code.Substring( 1 ); }
		var parts = code.Split( "|||" );
		Chip = new E2Chip( Wire ) { Owner = Bob };
		Chip.Setup( (strict ? "@strict\n" : "") + Extra
			+ "@inputs B:entity E:entity P:entity F:entity V:entity X:entity N:entity Q\n@outputs S:string\n"
			+ (parts.Length > 1 ? parts[1] + "\n" : "")
			+ "if (inputClkName() == \"Q\") {\n" + parts[0] + "\n}" );
		Assert.False( Chip.HasError, Chip.LastError );
		foreach ( var (name, e) in new (string, IGameEntity)[] { ("B", Bob), ("E", Eve), ("P", Prop), ("F", EveProp), ("V", Npc), ("X", EveNpc) } )
			WireLib.TriggerInput( Chip, name, new WireEntityRef( e ) );
		WireLib.TriggerInput( Chip, "Q", 1.0 );
		after?.Invoke();
		return Chip.HasError ? "error: " + Message( Chip.LastError! ) : (string)Chip.GetVar( "S" )!;
	}

	public static string Message( string error )
	{
		var m = System.Text.RegularExpressions.Regex.Match( error, "(?:Runtime|Internal) error '(.*)'(?: at line -?\\d+, char -?\\d+)?$" );
		return m.Success ? m.Groups[1].Value : error;
	}
}
