using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/entities/stargate_base/modules/wire_lib.lua
/*
	Wire dialling by AlexALX (c) 2011
*/
// ======================================================================================================================================

public abstract partial class StargateBase
{
	//################# Block wire inputs function by AlexALX
	public void BlockWire( bool block )
	{
		WireBlock = block;
	}

	//################# Check right symbols for groupsystem/galaxysystem by AlexALX
	public bool CheckWireSymbol( string symbol )
	{
		var groupsystem = GetConVar( "stargate_group_system" ).GetBool();
		var secret = false;
		var joined = string.Concat( WireDialledAddress );
		if ( ScrSymCnt != null && ScrSymCnt.Length > 1 && symbol == "*" && WireDialledAddress.Count == ScrSymCnt[1] && joined == Sub( ScrAddress, 1, ScrSymCnt[1] )
		|| ScrSymCnt != null && ScrSymCnt.Length > 0 && symbol == "?" && WireDialledAddress.Count == ScrSymCnt[0] && joined == Sub( ScrAddress, 1, ScrSymCnt[0] ) && GetNetworkedInt( "Point_of_Origin" ) == 1 ) secret = true;
		if ( groupsystem )
		{
			if ( ( symbol == "*" || symbol == "?" ) && !secret || symbol == "!" ) return false;
		}
		else
		{
			if ( ( symbol == "*" || symbol == "?" ) && !secret || symbol == "0" ) return false;
		}
		return true;
	}

	//################# First activation function by AlexALX
	public void FirstActivation()
	{
		WireManualDial = true;
		Outbound = true;
		var action = Sequence.New();
		action = Sequence.SeqFirstActivation(); // self.Sequence:SeqFirstActivation(n,true): n is an undefined global (nil)
		RunActions( action );
	}

	//################# Encode chevron function by AlexALX
	public void EncodeChevron()
	{
		var n = WireDialledAddress.Count;
		var candialg = GetConVar( "stargate_candial_groups_wire" ).GetInt();
		var allowed_symbols = 8;
		Outbound = true;
		if ( n >= allowed_symbols || RingSymbol == "" || RingSymbol != "" && ( WireDialledAddress.Contains( RingSymbol ) || !CheckWireSymbol( RingSymbol ) ) )
		{
			var action = Sequence.New();
			action = Sequence.OnButtonDialFail( n, true );
			action = action + Sequence.DialFail( false, true, true );
			RunActions( action );
		}
		else
		{
			var action = Sequence.New();
			if ( n == 0 && !WireManualDial )
			{
				FirstActivation();
				WireManualDial = true;
			}
			else if ( n > 0 )
			{
				WireManualDial = true;
			}
			WireDialledAddress.Add( RingSymbol );
			action = action + Sequence.SeqEncodeChevron( n + 1, WireDialledAddress );
			RunActions( action );
		}
	}

	//################# Chevron 7 lock function by AlexALX
	public void Chevron7Lock()
	{
		var n = WireDialledAddress.Count;
		var candialg = GetConVar( "stargate_candial_groups_wire" ).GetInt();
		var allowed_symbols = 9;
		if ( candialg == 0 || GetLocale() == true )
		{
			allowed_symbols = 7;
		}
		Outbound = true;
		if ( n < 6 || n >= allowed_symbols || RingSymbol == "" || RingSymbol != "" && ( WireDialledAddress.Contains( RingSymbol ) || !CheckWireSymbol( RingSymbol ) ) )
		{
			var action = Sequence.New();
			if ( n >= allowed_symbols )
			{
				action = Sequence.SeqChevron7Lock( WireDialledAddress.Count + 1, WireDialledAddress, true ) + Sequence.DialFail( false, true, true );
			}
			else
			{
				action = Sequence.OnButtonDialFail( n, true );
				action = action + Sequence.DialFail( false, true );
			}
			RunActions( action );
		}
		else
		{
			WireDialledAddress.Add( RingSymbol );
			WireDialledAddress.Add( "DIAL" );
			DialledAddress = WireDialledAddress;
			WireManualDial = false;
			WireDialGate();
		}
	}

	//################# Wire Manual Slow Dial Feature by AlexALX
	public void WireDialGate()
	{
		if ( IsValid( EventHorizon as Entity ) )
		{
			if ( IsOpen || Dialling ) return; // We are opened or dialling - Do not allow additional dialling.
			( (Entity)EventHorizon! ).Remove(); // Remove the EH. We neither are dialling, nor we are opened so it's a bug and the EH stood. Remove it now immediately!
		}
		if ( Target != null && IsValid( Target ) && Target.Outbound && !Target.IsOpen && Target.Dialling )
		{
			StargateBase? target = null; // local target = ""; the string never equals the gate
			if ( Target.Target != null && IsValid( Target.Target ) ) target = Target.Target;
			Target.StopActions();
			if ( target != this )
			{
				//target:Close();
				if ( target != null ) target.EmergencyShutdown( true, true ); // target is the string "" when there is no target gate: "".EmergencyShutdown is a Lua error
				else throw new InvalidOperationException( "attempt to call method 'EmergencyShutdown' (a nil value)" );
			}
			Target.EmergencyShutdown( true, false );
		}
		SetDialMode( false, false );
		WireStartDialling();
	}

	public void WireStartDialling()
	{
		FindGate();
		var allow = hook.Call( "StarGate.Dial", this, Target, DialAddressString(), DialType );
		if ( allow is false || GetConVar( "stargate_group_system" ).GetBool() && GetGateGroup() == "" ) return;
		WireActivateStargate( DialType.Inbound );
	}

	public void WireActivateStargate( bool inbound = false )
	{
		var e = Target; // Quick reference (keeps code shorter)
		var fail = false;
		var busy = false;
		// prepare power calculations, and check for energy
		CheckConnection(); // prepare power calculations
		NoxDialingType = false;
		if ( HasRD && !CheckEnergy() && !Dialling && !inbound )
		{
			var action = Sequence.New();
			action = Sequence.SeqChevron7Lock( DialledAddress.Count - 1, DialledAddress, true ) + Sequence.DialFail( false, true, true );
			RunActions( action );
		}
		else
		{
			// proper dialing
			if ( !Dialling )
			{
				var action = Sequence.New();
				if ( IsOpen )
				{
					DeactivateStargate();
				}
				else
				{
					if ( inbound || ( DialledAddress != null && ( DialledAddress.Count >= 8 && DialledAddress.Count <= 10 ) && ( inbound || !IsBlocked( false, false, true ) ) ) )
					{
						var secret = false;
						if ( DialledAddress!.Count == 10 && string.Concat( DialledAddress ) == ScrAddress + "DIAL" ) { secret = true; }
						if ( IsValid( e ) && e!.IsStargate && !( e.IsOpen || e.Dialling == true ) || secret )
						{
							action = Sequence.OpenGate();
							//################# And open the other gate
							if ( !inbound )
							{
								StopActions();
								if ( !secret )
								{
									// When the other gate just was going to dial out, stop it now!
									if ( IsValid( e!.Target ) )
									{
										e.Target!.StopActions();
										if ( e.Target != this )
										{
											// FIXME: CHECK IF THIS IS A BUG!
											e.Target.Close();
											e.Target.EmergencyShutdown( true, false );
										}
									}
									e.EmergencyShutdown( true, true ); // Interrupt manual dialing, but keep the address (second true means, to make the gate's chevron disabled immediately)

									e.Target = this; // Tell the other gate, who is calling now
									e.NoxDialingType = false;
									e.WireActivateStargate( true ); // Dialed by a DHD
									foreach ( var v in e.FindDHD() )
									{
										v.SetBusy( 2 );
									}
								}
								foreach ( var v in FindDHD() ) // Lock DHD, so ppl wont shutdown gates so fast
								{
									v.SetBusy( 2 );
								}
							}
						}
						else
						{
							if ( IsValid( e ) && e!.IsStargate && ( e.IsOpen || e.Dialling == true || e.IsBlocked( false, false, true ) ) || IsSelfDial() )
							{
								busy = true;
							}
							Target = null;
							action = action + Sequence.SeqChevron7Lock( DialledAddress.Count - 1, DialledAddress, true, busy ) + Sequence.DialFail( false, true, true );
							fail = true;
						}
						if ( !DEBUG && !fail ) // No debug, no instant open
						{
							var dly = GetDelayNN( Target! );
							if ( !inbound )
							{
								action = Sequence.InstantOpen( null, 0 + dly, true, inbound, true ) + action;
								action = Sequence.SeqChevron7Lock( DialledAddress.Count - 1, DialledAddress ) + action;
							}
							else
							{
								action = Sequence.InstantOpen( null, 2.0 + dly, false, inbound, true ) + action;
							}
						}
					}
					else
					{
						// action = self:DialFail(nil,true): the entity has no DialFail (it is a function of ENT.Sequence), so this is a Lua error
						throw new InvalidOperationException( "attempt to call method 'DialFail' (a nil value)" );
					}
					if ( inbound )
					{
						Outbound = false;
					}
					else
					{
						Outbound = true;
					}
				}
				action.Add( Act.Of( () => { DialledAddress = new(); }, 0 ) ); // Clear old address after dial
				RunActions( action );
			}
		}
	}

	//################# Light every DHD near us up @aVoN, AlexALX
	// Chevron,Delay,NoShutdon (Noshutdown is used, when every DHD near the gate will get "light up" again, when the stagate openes)
	public bool DHDSetChevronWire( int ch, double? delay_ = null, bool ns = false )
	{
		var delay = delay_ ?? 0.4;
		if ( WireDialledAddress == null ) return false;
		var k = 0;
		foreach ( var v in FindDHD() )
		{
			k++;
			if ( v.IsValid() && v.Target != this )
			{
				if ( ch == 1 && !ns )
				{
					v.Shutdown( 0 );
				}
				var btn = ch >= 1 && ch <= WireDialledAddress.Count ? WireDialledAddress[ch - 1] : null;
				var vv = v;
				timer.Create( "dhd_chevron" + k + ch + EntIndex(), delay, 1,
					() =>
					{
						if ( IsValid( vv as Entity ) )
						{
							vv.AddChevron( btn, true, true );
							vv.SetBusy( 10 );
						}
					}
				);
			}
		}
		return true; // the Lua returns nothing here; the callers ignore it
	}

	// Set all available addresses for this gate by AlexALX
	// The Lua tests table.HasValue(list, {address,name,blocked}) with a fresh table, which never equals an entry (tables compare by reference),
	// so no entry is ever skipped as a duplicate.
	public List<(string, string, int)> WireGetAddresses()
	{
		var list = new List<(string, string, int)>();
		var gates = GetGates();
		var candialg = GetConVar( "stargate_candial_groups_wire" ).GetInt();
		if ( GetLocale() == true ) candialg = 0;
		if ( GetClass() == "stargate_supergate" )
		{
			foreach ( var v in gates )
			{
				if ( IsValid( v ) && v != this && !v.GetPrivate() )
				{
					var address = v.GetGateAddress();
					if ( address != "" )
					{
						var name = v.GetGateName();
						if ( name == "" ) name = "N/A";
						list.Add( (address, name, 0) );
					}
				}
			}
		}
		else
		{
			if ( GetConVar( "stargate_group_system" ).GetBool() == true )
			{
				if ( candialg == 1 )
				{
					foreach ( var v in gates )
					{
						if ( IsValid( v ) && v != this && !v.GetPrivate() )
						{
							var address = v.GetGateAddress();
							var group = v.GetGateGroup();
							var locale = v.GetLocale();
							var ent = this;
							if ( address != "" && group != "" && IsValid( ent ) && ( !locale && !ent.GetLocale() || ( ent.GetGateGroup() == group || v.GetClass() == "stargate_universe" && ent.GetClass() == "stargate_universe" ) ) && ( address != ent.GetGateAddress() || group != ent.GetGateGroup() ) )
							{
								var range = ( ent.GetPos() - v.GetPos() ).Length;
								double c_range = ent.GetNetworkedInt( "SGU_FIND_RANDE" ); // GetConVar("stargate_sgu_find_range"):GetInt();
								if ( ent.GetGateGroup() != group && ( v.GetClass() != "stargate_universe" || ent.GetClass() != "stargate_universe" ) || c_range > 0 && range > c_range && ent.GetGateGroup().Length == 3 )
								{
									if ( locale || ent.GetLocale() ) continue;
									if ( ent.GetGateGroup().Length == 3 && group.Length == 3 || ent.GetGateGroup().Length == 2 && group.Length == 2 )
									{
										address = address + Sub( group, 1, 1 );
									}
									else
									{
										address = address + group;
									}
									if ( group.Length == 2 && ent.GetGateGroup().Length == 3 )
									{
										address = address + "#";
									}
								}
								var name = v.GetGateName();
								if ( name == "" ) name = "N/A";
								var blocked = 0;
								if ( v.GetBlocked() ) { blocked = 1; }
								if ( !ent.GetNWBool( "Chev9Special" ) || address.Length == 9 )
								{
									list.Add( (address, name, blocked) );
								}
							}
						}
					}
				}
				else
				{
					foreach ( var v in gates )
					{
						if ( IsValid( v ) && v != this && !v.GetPrivate() )
						{
							var address = v.GetGateAddress();
							var group = v.GetGateGroup();
							var ent = this;
							if ( address != "" && group != "" && IsValid( ent ) && ( address != ent.GetGateAddress() || group != ent.GetGateGroup() ) )
							{
								var range = ( ent.GetPos() - v.GetPos() ).Length;
								double c_range = ent.GetNetworkedInt( "SGU_FIND_RANDE" ); // GetConVar("stargate_sgu_find_range"):GetInt();
								if ( ( ent.GetGateGroup() == group || v.GetClass() == "stargate_universe" && ent.GetClass() == "stargate_universe" ) && ( range <= c_range && ent.GetGateGroup().Length == 3 || ent.GetGateGroup().Length == 2 || c_range == 0 && ent.GetGateGroup().Length == 3 ) )
								{
									var name = v.GetGateName();
									if ( name == "" ) name = "N/A";
									var blocked = 0;
									if ( v.GetBlocked() ) { blocked = 1; }
									if ( !ent.GetNWBool( "Chev9Special" ) )
									{
										list.Add( (address, name, blocked) );
									}
								}
							}
						}
					}
				}
			}
			else
			{
				foreach ( var v in gates )
				{
					if ( IsValid( v ) && v != this && !v.GetPrivate() )
					{
						var address = v.GetGateAddress();
						var g = this;
						if ( address != "" )
						{
							var range = ( g.GetPos() - v.GetPos() ).Length;
							double c_range = g.GetNetworkedInt( "SGU_FIND_RANDE" );
							if ( v.GetGalaxy() || g.GetGalaxy() ||
							   v.GetClass() == "stargate_universe" && g.GetClass() == "stargate_universe" &&
							   c_range > 0 && range > c_range )
							{
								address = address + "@";
							}
							if ( v.GetClass() == "stargate_atlantis" && g.GetClass() == "stargate_atlantis" && address.Length == 7 && g.GetGalaxy() && v.GetGalaxy() )
							{
								address = address.Split( '@' )[0]; // string.Explode("@",...)[1]
							}
							if ( address.Length == 7 && g.GetGalaxy() && v.GetGalaxy() && ( ( v.GetClass() != "stargate_atlantis" && g.GetClass() != "stargate_atlantis" ) &&
								( v.GetClass() != "stargate_universe" && g.GetClass() != "stargate_universe" ) ) )
							{
								address = address.Split( '@' )[0];
							}
							if ( ( v.GetClass() == "stargate_universe" && g.GetClass() != "stargate_universe" ) || //#address == 7 and
								( v.GetClass() != "stargate_universe" && g.GetClass() == "stargate_universe" ) )
							{
								address = address.Split( '@' )[0] + "@!";
							}
							var name = v.GetGateName();
							if ( name == "" ) name = "N/A";
							if ( ( address.Length == 6 || candialg == 1 ) && ( !g.GetNWBool( "Chev9Special" ) || address.Length == 9 ) )
							{
								if ( v.GetBlocked() ) { address = "1 " + address; }
								list.Add( (address, name, 0) );
							}
						}
					}
				}
			}
		}
		return list;
	}

	//################# Get every valid gates by AlexALX
	public List<StargateBase> GetGates()
	{
		var cls = "stargate_*";
		if ( GetClass() == "stargate_supergate" ) cls = "stargate_supergate";
		var stargate = ents.FindByClass( cls );
		var gates = new List<StargateBase>();
		foreach ( var e in stargate )
		{
			if ( e is StargateBase v && ( v.IsStargate && GetClass() == "stargate_supergate" || v.IsGroupStargate ) )
			{
				gates.Add( v );
			}
		}
		return gates;
	}
}
