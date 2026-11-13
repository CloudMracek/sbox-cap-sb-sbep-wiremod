using System.Collections.Generic;
using Wire.E2;
using Wire.E2.Lib;
using Wire.Entities;
using Wire.Egp;
using Xunit;

namespace Wire.Tests.E2;

/// <summary>
/// Carter Addon Pack core/custom/stargate.lua. The chip belongs to Bob (not an admin). G is Bob's stargate (sg1, address
/// ABC, group GR, name Nm, private, blocked, open, inbound, unstable, ring roll -90, overloading in 8 s at 20 %), H Eve's
/// stargate (universe, gate roll 45), D a DHD, R a ring transporter, A an Atlantis transporter, T an Asgard transporter, K
/// a prop with no device, J a jamming device 100 units east of the origin (200 radius, Bob immune). WG WD WR WA WT WK are
/// wirelinks to G D R A T K. Result S; the code may start with flags: "@" Bob is an admin, "?" append the device log, "m" G
/// cannot be modified, "o" G overloading, "i" G behind a closed iris, "f" G's overloader idle, "p" G far over its limit,
/// "c" G of another class, "g" the group system on.
/// </summary>
public class StargateLibTests
{
	internal sealed class Scene
	{
		public readonly FakeWorld World = new();
		public readonly FakePlayer Bob = new( 1, "Bob" ), Eve = new( 2, "Eve" );
		public readonly FakeEntity G = new( 41, "stargate_sg1" ), H = new( 42, "stargate_universe" ), D = new( 43, "dhd_sg1" ),
			R = new( 44, "ring_base" ), A = new( 45, "atlantis_transporter" ), T = new( 46, "transporter" ),
			K = new( 47, "prop_physics" ), J = new( 48, "jamming" );
		public readonly List<string> Log = new();
		public readonly FakeCapDevice Dg, Dh, Dd, Dr, Da, Dt, Dj;
		public readonly WireWorld Wire;
		public E2Chip Chip = null!;

		public Scene()
		{
			Wire = new WireWorld { Game = World };
			World.GateOwner = Bob;
			foreach ( var e in new[] { G, D, R, A, T, K, J } ) e.Owner = Bob;
			H.Owner = Eve;
			J.Pos = new Vec3( 100, 0, 0 );
			Dg = new( "G", Log ) { IsStargate = true, Class = "stargate_sg1", HasWire = true, RingRoll = -90, HasOverloader = true,
				OverloaderFiring = true, OverloaderEnergyPerSecond = 10, ExcessPower = 20, ExcessPowerLimit = 100, AsuranBeamFiring = true,
				IrisActive = true, IsOpen = true, Active = true, Unstable = true };
			Dg.SetInitial( a: "ABC", g: "GR", n: "Nm", priv: true, blocked: true );
			Dg.Addresses.Add( new[] { "a", "b", "c" } );
			Dg.Addresses.Add( new[] { "d", "e", "f" } );
			Dg.Wires["o:out"] = 5.0; Dg.Wires["o:str"] = "hi"; Dg.Wires["o:vec"] = new Vec3( 1, 2, 3 ); Dg.Wires["o:ent"] = Eve;
			Dg.Wires["i:in"] = 6.0; Dg.Wires["i:sin"] = "yo"; Dg.Wires["i:vin"] = new Vec3( 4, 5, 6 ); Dg.Wires["i:ein"] = Eve;
			Dh = new( "H", Log ) { IsStargate = true, Class = "stargate_universe", GateRoll = 45, RingRoll = 10 };
			Dh.SetInitial( a: "EVE" );
			Dd = new( "D", Log ) { IsDHD = true };
			Dr = new( "R", Log ) { IsRings = true };
			Dr.SetInitial( ring: "123" );
			Da = new( "A", Log ) { IsAtlTP = true };
			Da.SetInitial( an: "ATLN", ag: "ATLG", ap: true );
			Da.Addresses.Add( new[] { "x", "y" } );
			Dt = new( "T", Log ) { Class = "transporter" };
			Dj = new( "J", Log ) { IsJammer = true, JamEnabled = true, JamSize = 200, JamImmunity = true, JamOwner = Bob };
			World.CapDevices[G] = Dg; World.CapDevices[H] = Dh; World.CapDevices[D] = Dd; World.CapDevices[R] = Dr;
			World.CapDevices[A] = Da; World.CapDevices[T] = Dt; World.CapDevices[J] = Dj;
			foreach ( var e in new FakeEntity[] { Bob, Eve, G, H, D, R, A, T, K, J } ) { World.Entities[e.EntIndex] = e; World.All.Add( e ); }
			World.Players.AddRange( new[] { Bob, Eve } );
			World.Found.Add( J );
		}

		public string Run( string code )
		{
			bool log = false;
			for ( ; code.Length > 0 && "@?moifpcg".Contains( code[0] ); code = code.Substring( 1 ) )
			{
				switch ( code[0] )
				{
					case '@': Bob.Admin = true; break;
					case '?': log = true; break;
					case 'm': Dg.Modifiable = false; break;
					case 'o': Dg.IsOverloading = true; break;
					case 'i': Dg.IrisClosed = true; break;
					case 'f': Dg.OverloaderFiring = false; break;
					case 'p': Dg.ExcessPower = 500; break;
					case 'c': Dg.Class = "stargate_atlantis"; break;
					case 'g': World.GroupSystem = true; break;
				}
			}
			Log.Clear();
			Chip = new E2Chip( Wire ) { Owner = Bob };
			Chip.Setup( "@inputs G:entity H:entity D:entity R:entity A:entity T:entity K:entity N:entity B:entity E:entity WG:wirelink WD:wirelink WR:wirelink WA:wirelink WT:wirelink WK:wirelink Q\n@outputs S:string\n"
				+ "if (inputClkName() == \"Q\") {\n" + code + "\n}" );
			Assert.False( Chip.HasError, Chip.LastError );
			foreach ( var (name, e) in new (string, IGameEntity)[] { ("G", G), ("H", H), ("D", D), ("R", R), ("A", A), ("T", T), ("K", K), ("B", Bob), ("E", Eve) } )
				WireLib.TriggerInput( Chip, name, new WireEntityRef( e ) );
			foreach ( var (name, e) in new (string, IGameEntity)[] { ("WG", G), ("WD", D), ("WR", R), ("WA", A), ("WT", T), ("WK", K) } )
			{
				var node = new WireEgp( Wire );
				World.AttachWireNode( node, e );
				WireLib.TriggerInput( Chip, name, node );
			}
			WireLib.TriggerInput( Chip, "Q", 1.0 );
			var result = Chip.HasError ? "error: " + GameScene.Message( Chip.LastError! ) : (string)Chip.GetVar( "S" )!;
			return log ? result + "|" + string.Join( ";", Log ) : result;
		}
	}

	[Theory, MemberData( nameof( Cases ) )]
	public void Signature( string signature, string code, string expected )
	{
		_ = signature;
		Assert.Equal( expected, new Scene().Run( code ) );
	}

	public static readonly TheoryData<string, string, string> Cases = new()
	{
		{ "string entity:stargateAddress()", "S = G:stargateAddress() + \"/\" + H:stargateAddress() + \"/\" + K:stargateAddress() + \"/\" + N:stargateAddress()", "ABC///" },
		{ "string entity:stargateAddress()", "@S = G:stargateAddress() + \"/\" + H:stargateAddress()", "ABC/EVE" },
		{ "string wirelink:stargateAddress()", "S = WG:stargateAddress() + \"/\" + WK:stargateAddress()", "ABC/" },
		{ "void entity:stargateSetAddress(string address)", "?G:stargateSetAddress(\"XYZ\") H:stargateSetAddress(\"no\") K:stargateSetAddress(\"no\")", "|G:address=XYZ" },
		{ "void entity:stargateSetAddress(string address)", "@?H:stargateSetAddress(\"Q\")", "|H:address=Q" },
		{ "void entity:stargateSetAddress(string address)", "m?G:stargateSetAddress(\"XYZ\")", "|" },
		{ "void wirelink:stargateSetAddress(string address)", "?WG:stargateSetAddress(\"W\") WK:stargateSetAddress(\"W\")", "|G:address=W" },
		{ "void wirelink:stargateSetAddress(string address)", "m?WG:stargateSetAddress(\"W\")", "|" },
		{ "string entity:stargateGroup()", "S = G:stargateGroup() + \"/\" + H:stargateGroup()", "GR/" },
		{ "string wirelink:stargateGroup()", "S = WG:stargateGroup() + WK:stargateGroup()", "GR" },
		{ "void entity:stargateSetGroup(string group)", "?G:stargateSetGroup(\"X\") H:stargateSetGroup(\"Y\")", "|G:group=X" },
		{ "void wirelink:stargateSetGroup(string group)", "?WG:stargateSetGroup(\"X\")", "|G:group=X" },
		{ "string entity:stargateName()", "S = G:stargateName() + \"/\" + H:stargateName()", "Nm/" },
		{ "string wirelink:stargateName()", "S = WG:stargateName() + WK:stargateName()", "Nm" },
		{ "void entity:stargateSetName(string name)", "?G:stargateSetName(\"X\") H:stargateSetName(\"Y\")", "|G:name=X" },
		{ "void wirelink:stargateSetName(string name)", "?WG:stargateSetName(\"X\")", "|G:name=X" },
		{ "number entity:stargatePrivate()", "S = G:stargatePrivate() + \"/\" + H:stargatePrivate() + \"/\" + K:stargatePrivate()", "1/-1/-1" },
		{ "number entity:stargatePrivate()", "@S = G:stargatePrivate() + \"/\" + H:stargatePrivate()", "1/0" },
		{ "number wirelink:stargatePrivate()", "S = WG:stargatePrivate() + \"/\" + WK:stargatePrivate()", "1/-1" },
		{ "void entity:stargateSetPrivate(number bool)", "?G:stargateSetPrivate(0) G:stargateSetPrivate(1) H:stargateSetPrivate(1)", "|G:private=False;G:private=True" },
		{ "void wirelink:stargateSetPrivate(number bool)", "?WG:stargateSetPrivate(0)", "|G:private=False" },
		{ "number entity:stargateLocal()", "S = G:stargateLocal() + \"/\" + H:stargateLocal()", "0/-1" },
		{ "number wirelink:stargateLocal()", "S = WG:stargateLocal() + \"/\" + WK:stargateLocal()", "0/-1" },
		{ "void entity:stargateSetLocal(number bool)", "?G:stargateSetLocal(5)", "|G:locale=True" },
		{ "void wirelink:stargateSetLocal(number bool)", "?WG:stargateSetLocal(1)", "|G:locale=True" },
		{ "number entity:stargateBlocked()", "S = G:stargateBlocked() + \"/\" + H:stargateBlocked()", "1/-1" },
		{ "number wirelink:stargateBlocked()", "S = WG:stargateBlocked() + \"/\" + WK:stargateBlocked()", "1/-1" },
		{ "void entity:stargateSetBlocked(number bool)", "?G:stargateSetBlocked(0)", "|G:blocked=False" },
		{ "void wirelink:stargateSetBlocked(number bool)", "?WG:stargateSetBlocked(0)", "|G:blocked=False" },
		{ "number entity:stargateGalaxy()", "S = G:stargateGalaxy() + \"/\" + H:stargateGalaxy()", "0/-1" },
		{ "number wirelink:stargateGalaxy()", "S = WG:stargateGalaxy() + \"/\" + WK:stargateGalaxy()", "0/-1" },
		{ "void entity:stargateSetGalaxy(number bool)", "?G:stargateSetGalaxy(1)", "|G:galaxy=True" },
		{ "void wirelink:stargateSetGalaxy(number bool)", "?WG:stargateSetGalaxy(1)", "|G:galaxy=True" },
		{ "number entity:stargateOpen()", "S = G:stargateOpen() + \"/\" + H:stargateOpen()", "1/-1" },
		{ "number wirelink:stargateOpen()", "S = WG:stargateOpen() + \"/\" + WK:stargateOpen()", "1/-1" },
		{ "number entity:stargateInbound()", "S = G:stargateInbound() + \"/\" + H:stargateInbound()", "1/-1" },
		{ "number wirelink:stargateInbound()", "S = WG:stargateInbound() + \"/\" + WK:stargateInbound()", "1/-1" },
		{ "number entity:stargateActive()", "S = G:stargateActive() + \"/\" + H:stargateActive()", "0/-1" },
		{ "number wirelink:stargateActive()", "S = WG:stargateActive() + \"/\" + WK:stargateActive()", "0/-1" },
		{ "number entity:stargateUnstable()", "S = G:stargateUnstable() + \"/\" + H:stargateUnstable()", "1/-1" },
		{ "number wirelink:stargateUnstable()", "S = WG:stargateUnstable() + \"/\" + WK:stargateUnstable()", "1/-1" },
		{ "number entity:stargateGetRingAngle()", "S = G:stargateGetRingAngle() + \"/\" + H:stargateGetRingAngle()", "270/-1" },
		{ "number entity:stargateGetRingAngle()", "@S = \"\" + H:stargateGetRingAngle()", "45" },
		{ "number entity:stargateGetRingAngle()", "cS = \"\" + G:stargateGetRingAngle()", "-1" },
		{ "number wirelink:stargateGetRingAngle()", "S = WG:stargateGetRingAngle() + \"/\" + WK:stargateGetRingAngle()", "270/-1" },
		{ "number wirelink:stargateGetWire(string name)", "S = WG:stargateGetWire(\"out\") + \"/\" + WG:stargateGetWire(\"none\") + \"/\" + WK:stargateGetWire(\"out\")", "5/-1/-1" },
		{ "string wirelink:stargateGetWireString(string name)", "S = WG:stargateGetWireString(\"str\") + \"/\" + WG:stargateGetWireString(\"out\") + WK:stargateGetWireString(\"str\")", "hi/" },
		{ "vector wirelink:stargateGetWireVector(string name)", "S = toString(WG:stargateGetWireVector(\"vec\")) + toString(WG:stargateGetWireVector(\"str\")) + toString(WK:stargateGetWireVector(\"vec\"))", "vec(1,2,3)vec(0,0,0)vec(0,0,0)" },
		{ "entity wirelink:stargateGetWireEntity(string name)", "S = \"\" + (WG:stargateGetWireEntity(\"ent\") == E) + (WG:stargateGetWireEntity(\"out\") == noentity()) + (WK:stargateGetWireEntity(\"ent\") == noentity())", "111" },
		{ "number wirelink:stargateGetWireInput(string name)", "S = WG:stargateGetWireInput(\"in\") + \"/\" + WG:stargateGetWireInput(\"out\") + \"/\" + WK:stargateGetWireInput(\"in\")", "6/-1/-1" },
		{ "string wirelink:stargateGetWireStringInput(string name)", "S = WG:stargateGetWireStringInput(\"sin\") + WK:stargateGetWireStringInput(\"sin\")", "yo" },
		{ "vector wirelink:stargateGetWireVectorInput(string name)", "S = toString(WG:stargateGetWireVectorInput(\"vin\")) + toString(WK:stargateGetWireVectorInput(\"vin\"))", "vec(4,5,6)vec(0,0,0)" },
		{ "entity wirelink:stargateGetWireEntityInput(string name)", "S = \"\" + (WG:stargateGetWireEntityInput(\"ein\") == E) + (WK:stargateGetWireEntityInput(\"ein\") == E)", "10" },
		{ "void wirelink:stargateSetWire(string name, number value)", "?WG:stargateSetWire(\"a\", 7) WK:stargateSetWire(\"a\", 8)", "|G:setwire a 7" },
		{ "void wirelink:stargateSetWire(string name, string value)", "?WG:stargateSetWire(\"a\", \"v\")", "|G:setwire a v" },
		{ "void wirelink:stargateSetWire(string name, vector value)", "?WG:stargateSetWire(\"a\", vec(1, 2, 3))", "|G:setwire a 1 2 3" },
		{ "void wirelink:stargateSetWire(string name, entity value)", "?WG:stargateSetWire(\"a\", E) WG:stargateSetWire(\"b\", noentity())", "|G:setwire a Player [2][Eve];G:setwire b nil" },
		{ "number entity:stargateOverload()", "S = G:stargateOverload() + \"/\" + H:stargateOverload()", "1/-1" },
		{ "number entity:stargateOverload()", "oS = \"\" + G:stargateOverload()", "2" },
		{ "number entity:stargateOverload()", "fS = \"\" + G:stargateOverload()", "0" },
		{ "number wirelink:stargateOverload()", "S = WG:stargateOverload() + \"/\" + WK:stargateOverload()", "1/-1" },
		{ "number entity:stargateOverloadPerc()", "S = G:stargateOverloadPerc() + \"/\" + H:stargateOverloadPerc()", "20/-1" },
		{ "number entity:stargateOverloadPerc()", "pS = \"\" + G:stargateOverloadPerc()", "100" },
		{ "number entity:stargateOverloadPerc()", "@S = \"\" + H:stargateOverloadPerc()", "0" },
		{ "number wirelink:stargateOverloadPerc()", "S = WG:stargateOverloadPerc() + \"/\" + WK:stargateOverloadPerc()", "20/-1" },
		{ "number entity:stargateOverloadTime()", "S = G:stargateOverloadTime() + \"/\" + H:stargateOverloadTime()", "8/-1" },
		{ "number entity:stargateOverloadTime()", "iS = \"\" + G:stargateOverloadTime()", "16" },
		{ "number entity:stargateOverloadTime()", "oS = \"\" + G:stargateOverloadTime()", "0" },
		{ "number entity:stargateOverloadTime()", "fS = \"\" + G:stargateOverloadTime()", "-1" },
		{ "number wirelink:stargateOverloadTime()", "S = WG:stargateOverloadTime() + \"/\" + WK:stargateOverloadTime()", "8/-1" },
		{ "number entity:stargateAsuranBeam()", "S = G:stargateAsuranBeam() + \"/\" + H:stargateAsuranBeam()", "1/-1" },
		{ "number wirelink:stargateAsuranBeam()", "S = WG:stargateAsuranBeam() + \"/\" + WK:stargateAsuranBeam()", "1/-1" },
		{ "void entity:stargateDial(string address)", "?G:stargateDial(\"abc\") H:stargateDial(\"abc\")", "|G:dial ABC nil" },
		{ "void wirelink:stargateDial(string address)", "?WG:stargateDial(\"abc\")", "|G:dial ABC nil" },
		{ "void entity:stargateDial(string address, number mode)", "?G:stargateDial(\"ab\", 0) G:stargateDial(\"ab\", 1) G:stargateDial(\"ab\", 2) H:stargateDial(\"ab\", 1)", "|G:dial AB False;G:dial AB True;G:nox AB" },
		{ "void wirelink:stargateDial(string address, number mode)", "?WG:stargateDial(\"ab\", 1) WG:stargateDial(\"ab\", 3)", "|G:dial AB True;G:nox AB" },
		{ "void entity:stargateClose()", "?G:stargateClose() H:stargateClose()", "|G:abort" },
		{ "void wirelink:stargateClose()", "?WG:stargateClose() WK:stargateClose()", "|G:abort" },
		{ "number entity:stargateIrisActive()", "S = G:stargateIrisActive() + \"/\" + H:stargateIrisActive()", "1/-1" },
		{ "number wirelink:stargateIrisActive()", "S = WG:stargateIrisActive() + \"/\" + WK:stargateIrisActive()", "1/-1" },
		{ "void entity:stargateIrisToggle()", "?G:stargateIrisToggle() H:stargateIrisToggle()", "|G:iris" },
		{ "void wirelink:stargateIrisToggle()", "?WG:stargateIrisToggle()", "|G:iris" },
		{ "void entity:stargateDHDPressButton(string char)", "?D:stargateDHDPressButton(\"A\") G:stargateDHDPressButton(\"A\")", "|D:input Press Button 65" },
		{ "void wirelink:stargateDHDPressButton(string char)", "?WD:stargateDHDPressButton(\"#\") WG:stargateDHDPressButton(\"A\")", "|D:input Press Button 35" },
		{ "number wirelink:stargateGetEnergyFromAddress(string address)", "?S = WG:stargateGetEnergyFromAddress(\"abcdefghijkl\") + \"/\" + WK:stargateGetEnergyFromAddress(\"a\")", "7/-2|G:energy ABCDEFGHI False" },
		{ "number entity:stargateGetEnergyFromAddress(string address)", "?S = G:stargateGetEnergyFromAddress(\"abc\") + \"/\" + H:stargateGetEnergyFromAddress(\"abc\")", "7/-2|G:energy ABC False" },
		{ "number wirelink:stargateGetDistanceFromAddress(string address)", "?S = WG:stargateGetDistanceFromAddress(\"abcdefghijkl\") + \"/\" + WK:stargateGetDistanceFromAddress(\"a\")", "3/-2|G:energy ABCDEFGHI True" },
		{ "number entity:stargateGetDistanceFromAddress(string address)", "?S = G:stargateGetDistanceFromAddress(\"abc\") + \"/\" + H:stargateGetDistanceFromAddress(\"abc\")", "3/-2|G:energy ABC True" },
		{ "table wirelink:stargateAddressList()", "local T = WG:stargateAddressList() local A = T[0, array] S = T:count() + \"/\" + A[1, string] + A[3, string] + T[1, array][2, string] + WK:stargateAddressList():count()", "2/ac" + "e0" },
		{ "table entity:stargateAddressList()", "local T = G:stargateAddressList() S = T:count() + \"/\" + H:stargateAddressList():count()", "2/0" },
		{ "void wirelink:stargateRandomAddress(number mode)", "?WG:stargateRandomAddress(2)", "|G:random 2" },
		{ "void entity:stargateRandomAddress(number mode)", "?G:stargateRandomAddress(1) H:stargateRandomAddress(1)", "|G:random 1" },
		{ "number entity:stargateTransferEnergy(number value)", "?S = G:stargateTransferEnergy(5) + \"/\" + H:stargateTransferEnergy(5)", "10/-1|G:transfer energy 5" },
		{ "number wirelink:stargateTransferEnergy(number value)", "?S = WG:stargateTransferEnergy(4) + \"/\" + WK:stargateTransferEnergy(4)", "8/-1|G:transfer energy 4" },
		{ "number entity:stargateTransferResource(string resname, number value)", "?S = G:stargateTransferResource(\"water\", 3) + \"/\" + H:stargateTransferResource(\"water\", 3)", "6/-1|G:transfer water 3" },
		{ "number wirelink:stargateTransferResource(string resname, number value)", "?S = WG:stargateTransferResource(\"water\", 2) + \"/\" + WK:stargateTransferResource(\"water\", 2)", "4/-1|G:transfer water 2" },
		{ "number stargateSystemType()", "S = \"\" + stargateSystemType()", "0" },
		{ "number stargateSystemType()", "gS = \"\" + stargateSystemType()", "1" },
		{ "number stargateIsInJamming(vector from)", "S = stargateIsInJamming(vec(0, 0, 0)) + \"/\" + stargateIsInJamming(vec(0, 0, 500))", "1/0" },
		{ "number stargateIsInJamming(vector from, entity player)", "S = stargateIsInJamming(vec(0, 0, 0), B) + \"/\" + stargateIsInJamming(vec(0, 0, 0), E) + \"/\" + stargateIsInJamming(vec(0, 0, 0), K)", "0/1/-1" },
		{ "string wirelink:stargateTransmit(string value)", "S = WG:stargateTransmit(\"hello\") + \"/\" + WK:stargateTransmit(\"x\")", "/" },
		{ "number entity:stargateTransmit(number value)", "?S = G:stargateTransmit(3) + \"/\" + H:stargateTransmit(3)", "0/0|G:input Transmit 3" },
		{ "string entity:stargateRingAddress()", "S = R:stargateRingAddress() + \"/\" + G:stargateRingAddress()", "123/" },
		{ "string wirelink:stargateRingAddress()", "S = WR:stargateRingAddress() + \"/\" + WG:stargateRingAddress()", "123/" },
		{ "void entity:stargateRingSetAddress(string address)", "?R:stargateRingSetAddress(\"45\") G:stargateRingSetAddress(\"9\")", "|R:ringaddress=45" },
		{ "void wirelink:stargateRingSetAddress(string address)", "?WR:stargateRingSetAddress(\"45\")", "|R:ringaddress=45" },
		{ "void entity:stargateRingDial(string address)", "?R:stargateRingDial(\"12ab\") R:stargateRingDial(\"abc\") R:stargateRingDial(\"\")", "|R:ringdial [12ab];R:ringdial [ ];R:ringdial [ ]" },
		{ "void entity:stargateRingDialClosest()", "?R:stargateRingDialClosest() G:stargateRingDialClosest()", "|R:ringdial []" },
		{ "void wirelink:stargateRingDial(string address)", "?WR:stargateRingDial(\"7\") WR:stargateRingDial(\"x\")", "|R:ringdial [7];R:ringdial [ ]" },
		{ "void wirelink:stargateRingDialClosest()", "?WR:stargateRingDialClosest()", "|R:ringdial []" },
		{ "void entity:stargateAsgardTeleport(vector origin, vector dest, number all)", "?T:stargateAsgardTeleport(vec(1, 2, 3), vec(4, 5, 6), 1) G:stargateAsgardTeleport(vec(), vec(), 0)", "|T:all=True;T:teleport 1 2 3 4 5 6 True" },
		{ "void wirelink:stargateAsgardTeleport(vector origin, vector dest, number all)", "?WT:stargateAsgardTeleport(vec(1, 2, 3), vec(4, 5, 6), 0) WG:stargateAsgardTeleport(vec(), vec(), 0)", "|T:all=False;T:teleport 1 2 3 4 5 6 False" },
		{ "string wirelink:stargateAtlantisTPGetName()", "S = WA:stargateAtlantisTPGetName() + \"/\" + WG:stargateAtlantisTPGetName()", "ATLN/" },
		{ "void wirelink:stargateAtlantisTPSetName(string name)", "?WA:stargateAtlantisTPSetName(\"n\")", "|A:atlname=n" },
		{ "string wirelink:stargateAtlantisTPGetGroup()", "S = WA:stargateAtlantisTPGetGroup() + \"/\" + WG:stargateAtlantisTPGetGroup()", "ATLG/" },
		{ "void wirelink:stargateAtlantisTPSetGroup(string group)", "?WA:stargateAtlantisTPSetGroup(\"g\")", "|A:atlgroup=g" },
		{ "number wirelink:stargateAtlantisTPGetPrivate()", "S = WA:stargateAtlantisTPGetPrivate() + \"/\" + WG:stargateAtlantisTPGetPrivate()", "1/-1" },
		{ "void wirelink:stargateAtlantisTPSetPrivate(number bool)", "?WA:stargateAtlantisTPSetPrivate(0)", "|A:atlprivate=False" },
		{ "number wirelink:stargateAtlantisTPGetLocal()", "S = WA:stargateAtlantisTPGetLocal() + \"/\" + WG:stargateAtlantisTPGetLocal()", "0/-1" },
		{ "void wirelink:stargateAtlantisTPSetLocal(number bool)", "?WA:stargateAtlantisTPSetLocal(1)", "|A:atllocal=True" },
		{ "void wirelink:stargateAtlantisTPTeleport(string name)", "?WA:stargateAtlantisTPTeleport(\"dest\")", "|A:atldest=dest;A:atlteleport dest" },
		{ "table wirelink:stargateAtlantisTPAddressList()", "S = WA:stargateAtlantisTPAddressList():count() + \"/\" + WG:stargateAtlantisTPAddressList():count()", "1/0" },
		{ "string entity:stargateAtlantisTPGetName()", "S = A:stargateAtlantisTPGetName() + \"/\" + G:stargateAtlantisTPGetName()", "ATLN/" },
		{ "void entity:stargateAtlantisTPSetName(string name)", "?A:stargateAtlantisTPSetName(\"n\") G:stargateAtlantisTPSetName(\"n\")", "|A:atlname=n" },
		{ "string entity:stargateAtlantisTPGetGroup()", "S = A:stargateAtlantisTPGetGroup() + \"/\" + G:stargateAtlantisTPGetGroup()", "ATLG/" },
		{ "void entity:stargateAtlantisTPSetGroup(string group)", "?A:stargateAtlantisTPSetGroup(\"g\")", "|A:atlgroup=g" },
		{ "number entity:stargateAtlantisTPGetPrivate()", "S = A:stargateAtlantisTPGetPrivate() + \"/\" + G:stargateAtlantisTPGetPrivate()", "1/-1" },
		{ "void entity:stargateAtlantisTPSetPrivate(number bool)", "?A:stargateAtlantisTPSetPrivate(0)", "|A:atlprivate=False" },
		{ "number entity:stargateAtlantisTPGetLocal()", "S = A:stargateAtlantisTPGetLocal() + \"/\" + G:stargateAtlantisTPGetLocal()", "0/-1" },
		{ "void entity:stargateAtlantisTPSetLocal(number bool)", "?A:stargateAtlantisTPSetLocal(1)", "|A:atllocal=True" },
		{ "void entity:stargateAtlantisTPTeleport(string name)", "?A:stargateAtlantisTPTeleport(\"dest\") G:stargateAtlantisTPTeleport(\"dest\")", "|A:atldest=dest;A:atlteleport dest" },
		{ "table entity:stargateAtlantisTPAddressList()", "S = A:stargateAtlantisTPAddressList():count() + \"/\" + G:stargateAtlantisTPAddressList():count()", "1/0" },
	};

	[Fact]
	public void ModifyRefused()
	{
		var sc = new Scene();
		sc.Dg.Modifiable = false;
		Assert.Equal( "", sc.Run( "m?G:stargateSetName(\"x\")" ).Split( '|' )[0] );
	}
}
