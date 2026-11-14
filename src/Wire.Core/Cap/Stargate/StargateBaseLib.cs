using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Stargate;

// ======================================================================================================================================
// lua/entities/stargate_base/modules/lib.lua, Copyright (C) 2007 aVoN; Stargate Base Code Copyright (C) 2011 Madman07, Llapp
// ======================================================================================================================================

public abstract partial class StargateBase
{
	// Some necessary dummies which are getting always called
	public virtual void ActivateRing( bool b = false ) { }
	public virtual void ActivateChevron( int chev = 0, bool b = false ) { }

	//##################################
	//#### Sequence Handling & Behaviour
	//##################################

	//#################  It's a helper function for the RunActions @aVoN
	static void StartSequence( Act data ) // Helper-Function
	{
		if ( data.f != null )
			data.f();
		else if ( data.Package != null ) // It's a package. Parse it at one piece - No timers :)
		{
			foreach ( var v in data.Package )
				if ( v.f != null ) // The d key is our delay! and if v.f does not exists, this might be a pause
					v.f();
		}
	}

	//#################  Parse the actions and allocate them to a timer @aVoN
	public void RunActions( IEnumerable<Act> action )
	{
		var s = "StarGate_" + EntIndex() + "_"; // The uniqueID of the timers
		double delay = 0; // Timer delay
		var temp = new List<Act>(); // Here we store out new timers too.
		//######### Prepare timers (make packages - Actions with no delay between each other)
		Act? package = null;
		foreach ( var v in action )
		{
			if ( v.f != null || v.pause ) // Just valid stuff please!
			{
				// v.d = tonumber(v.d) or 0; -- Prevents a bug (d is a number here)
				//#### No delay - Add it to a package
				if ( v.d == 0 && !v.pause )
				{
					package ??= new Act { Package = new List<Act>() };
					package.Package!.Add( v );
				}
				else if ( package != null )
				{
					//#### We have a delay and a package exists. At this point, some sequences failed, because they sometimes mixed up the timers.
					// Lets say, this package has a delay of 0 seconds so there is no delay between the package and the next timer. So you have two timers which are "ran at the same time"
					// Sadly the last added timer runs (in most cases) before the previous added so the sequence is mixed up and the script fails randomly. So we add the
					// Next sequence to our package, so the package has first 0-delay actions and then a delayed. Now the package is delayed and ran in only one timer which can't mixup!
					package.d = v.d; // Let the package derive the delay from our "next" sequence
					package.Package!.Add( v );
					temp.Add( package );
					package = null;
				}
				else
					temp.Add( v );
			}
		}
		if ( package != null ) temp.Add( package ); // A package which was all at a delay of 0 seconds ended in that action. Let's dont forget it!
		//######### Register timers
		foreach ( var v in temp )
		{
			if ( !v.pause )
			{
				Actions = Actions + 1; // Tell our gate, how much timers we have
				var vv = v;
				timer.Create( s + Actions, delay, 1, () => StartSequence( vv ) );
			}
			delay = delay + v.d; // Prevents a bug
		}
	}

	//################# Stops any running actions (by e.g. a system fault)
	public void StopActions()
	{
		var s = "StarGate_" + EntIndex() + "_"; // The uniqueID of the timers
		for ( var k = 1; k <= Actions; k++ )
			timer.Remove( s + k );
		Actions = 0; // Reset
	}

	//################# Pause any running actions (by e.g. slow dial) by AlexALX
	public void PauseActions( bool unpause = false, bool target = false )
	{
		var s = "StarGate_" + EntIndex() + "_"; // The uniqueID of the timers
		if ( unpause || !target )
		{
			for ( var k = 1; k <= Actions; k++ )
			{
				if ( unpause )
					timer.UnPause( s + k );
				else
					timer.Pause( s + k );
			}
		}
		else
		{
			timer.Simple( 0.5, () =>
			{
				if ( IsValid( this ) && IsValid( Target ) && IsValid( Target!.Target ) && Target.Target == this )
				{
					for ( var k = 1; k <= Actions; k++ )
						timer.Pause( s + k );
				}
			} );
		}
	}

	//#################  Sets the available or not available status for the stargate @aVoN
	public void SetStatus( bool b, bool u, bool do_not_set_wire_active = false, bool newactive = false, bool fast = false )
		=> SetStatus( b, u ? 1 : 0, do_not_set_wire_active, newactive, fast ? 1 : 0 );

	/// <summary>ENT:SetStatus(b,u,do_not_set_wire_active,newactive,fast): u may be the number 1 of the slow dial ("it's dailling slowly and can be dialled in"), fast the dialling mode written to the wire.</summary>
	public void SetStatus( bool b, double u, bool do_not_set_wire_active, bool newactive, double fast )
	{
		IsOpen = b;
		Dialling = u != 0;
		if ( IsValid( this ) )
		{
			var active = !do_not_set_wire_active && ( u != 0 || b ); // If "do_not_set_wire_active" is set, (e.g. on slow dial in), the gate won't become "Active" in wire as long as this changes!
			Active = active;
			if ( newactive && !do_not_set_wire_active )
			{
				NewActive = true;
				SetWire( "Active", 1.0 );
			}
			else
			{
				NewActive = active;
				SetWire( "Active", active );
			}
			SetWire( "Open", b );
			SetWire( "Inbound", active && !Outbound );
			if ( active || newactive )
			{
				if ( !Outbound || DialType.Fast || NoxDialingType )
				{
					if ( NoxDialingType )
						SetWire( "Dialing Mode", 2.0 );
					else
					{
						if ( WireManualDial )
							SetWire( "Dialing Mode", 0.0 );
						else
							SetWire( "Dialing Mode", 1.0 );
					}
				}
				else
					SetWire( "Dialing Mode", fast );
			}
			else
				SetWire( "Dialing Mode", -1.0 );
		}
	}

	//################# Prevents GMod from not sending NWorked data if the entity is not in the players Field of View @aVoN
	//function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end;

	//##################################
	//#### Energy
	//##################################

	//################# Check connection type and prepare basic energy calculation
	public bool CheckConnection()
	{
		if ( !HasRD ) return true; // without RD always have energy

		var Sclass = GetClass();

		var isgalaxy = 0;
		var issgu = 0;

		// calculate power consumption, notusual gates take much more energy
		// make global variables, used in next function
		if ( DialledAddress.Count == 9 ) ConnectionGalaxy = true;
		else ConnectionGalaxy = false;
		if ( ConnectionGalaxy ) isgalaxy = 1;

		if ( DialledAddress.Count == 10 || Sclass == "stargate_supergate" ) ConnectionSGU = true;
		else ConnectionSGU = false;
		if ( ConnectionSGU ) issgu = 1;
		if ( Sclass == "stargate_supergate" ) issgu = 2;

		// our consumption, used in next funciton
		EnergyConsume = ( GalaxyConsumption * isgalaxy + SGUConsumption * issgu + 1 );
		LastDistance = 0;
		LastEnergy = 0;
		return false; // the Lua function returns nothing here (nil)
	}

	//################# Check if gate are powered somehow and if source is capable of handling gate consumption
	public bool HaveEnergy( bool check = false, bool iris = false, bool first = false )
	{
		if ( !HasRD ) return true; // without RD always have energy
		if ( !util.tobool( GetConVar( "stargate_energy_dial" ).GetInt() ) ) return true;
		if ( GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_energy_dial_spawner" ).GetInt() ) ) return true;
		var energy = false;
		var target = util.tobool( GetConVar( "stargate_energy_target" ).GetInt() );
		if ( !IsValid( Target ) || !IsOpen ) target = false;
		var en = GetResource( "energy" );
		double t_en = 0;
		double distance = 100;
		if ( LastDistance != 0 ) distance = LastDistance;
		if ( IsValid( Target ) ) distance = ( GetPos() - Target!.GetPos() ).Length;
		if ( IsValid( Target ) && Target == this ) distance = 10000;
		var consume = distance * EnergyConsume;
		if ( ConnectionSGU ) consume = consume + SGUAdd; else if ( ConnectionGalaxy ) consume = consume + GalaxyAdd; else consume = consume + ChevAdd;
		if ( !ConnectionSGU && !ConnectionGalaxy ) consume = consume / ChevConsumption;
		//  energy :)
		if ( iris ) consume = 500;
		if ( en >= consume ) energy = true; else energy = false;
		if ( !check || iris )
		{
			if ( !iris )
			{
				if ( target )
				{
					t_en = Target!.GetResource( "energy" );
				}
				if ( t_en > 0 && en >= consume / 2 && t_en >= consume / 2 )
				{
					Target!.ConsumeResource( "energy", consume / 2 );
					ConsumeResource( "energy", consume / 2 );
					energy = true;
				}
				else if ( t_en <= 0 || t_en > 0 && en >= consume && t_en < consume / 2 )
				{
					ConsumeResource( "energy", consume );
					if ( en >= consume ) energy = true;
				}
				else if ( t_en > 0 && en < consume / 2 && t_en >= consume )
				{
					Target!.ConsumeResource( "energy", consume );
					if ( t_en >= consume ) energy = true;
				}
			}
			else
			{
				ConsumeResource( "energy", consume );
			}
		}
		if ( !iris && ( !ConnectionSGU && !ConnectionGalaxy && !energy || check && !energy ) )
		{
			foreach ( var v in FindPowerDHD() ) // look for other power sources -- look for dhd :)
			{
				if ( v.IsValid() ) energy = true;
			}
		}
		if ( !ConnectionSGU && !ConnectionGalaxy && !check && !iris && target )
		{
			foreach ( var v in Target!.FindPowerDHD() ) // look for other power sources -- look for dhd :)
			{
				if ( v.IsValid() ) energy = true;
			}
		}
		if ( FindBlackHole() || !iris && target && Target!.FindBlackHole() ) energy = true; // black hole can power everything
		// some cool effects
		if ( !energy && !check ) { Flicker( 1 ); LastDistance = distance; }
		if ( check && en > 0 ) energy = true;
		return energy;
	}

	public bool CheckEnergy( bool dhd = false, bool no_consume = false )
	{
		if ( !HasRD ) return true; // without RD always have energy
		if ( !util.tobool( GetConVar( "stargate_energy_dial" ).GetInt() ) ) return true;
		if ( GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_energy_dial_spawner" ).GetInt() ) ) return true;
		var energy = false;
		var en = GetResource( "energy" );
		if ( dhd || LastEnergy == 0 ) LastEnergy = en; else en = LastEnergy;
		double distance = 100;
		if ( IsValid( Target ) && Target != this ) distance = ( GetPos() - Target!.GetPos() ).Length;
		var consume = distance * EnergyConsume;
		if ( ConnectionSGU ) consume = consume + SGUAdd; else if ( ConnectionGalaxy ) consume = consume + GalaxyAdd; else consume = consume + ChevAdd;
		if ( !ConnectionSGU && !ConnectionGalaxy ) consume = consume / ChevConsumption;
		if ( ConnectionSGU )
		{
			consume = consume * 2;
		}
		else
		{
			consume = consume * 5;
		}
		//  energy :)
		if ( en >= consume ) energy = true; else energy = false;
		if ( dhd && en > 0 ) energy = true;
		if ( !no_consume )
		{
			ConsumeResource( "energy", consume );
		}
		if ( !ConnectionSGU && !ConnectionGalaxy && !energy || dhd && !energy )
		{
			foreach ( var v in FindPowerDHD() ) // look for other power sources -- look for dhd :)
			{
				if ( v.IsValid() ) energy = true;
			}
		}
		if ( FindBlackHole() ) energy = true; // black hole can power everything
		return energy;
	}

	public bool CheckEnergyDHD()
	{
		if ( !HasRD ) return false;
		if ( !util.tobool( GetConVar( "stargate_energy_dial" ).GetInt() ) ) return false;
		if ( GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_energy_dial_spawner" ).GetInt() ) ) return false;
		var energy = false;
		var en = GetResource( "energy" );
		if ( en > 0 ) energy = true;
		if ( FindBlackHole() ) energy = true; // black hole can power everything
		return energy;
	}

	public double WireGetEnergy( string addr, bool dist = false )
	{
		if ( addr.Trim() == "" ) return 0;
		var address = addr.Select( c => c.ToString() ).ToList(); // string.Explode("",addr)
		if ( address.Count == 6 || address.Count == 7 && address[6] != "#" ) address.Add( "#" );
		var isgalaxy = 0;
		var issgu = 0;
		if ( address.Count == 8 ) isgalaxy = 1;
		if ( address.Count == 9 ) issgu = 1;
		if ( GetClass() == "stargate_supergate" ) issgu = 2;
		address.Add( "DIAL" );
		var target = FindGate( true, address );
		double distance = 100;
		if ( IsValid( target ) ) distance = ( GetPos() - target!.GetPos() ).Length; else if ( dist ) distance = -1;
		if ( dist ) return distance;
		if ( !HasRD ) return -1; // without RD always have energy
		if ( !util.tobool( GetConVar( "stargate_energy_dial" ).GetInt() ) ) return -1;
		if ( GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_energy_dial_spawner" ).GetInt() ) ) return -1;
		var enconsume = ( GalaxyConsumption * isgalaxy + SGUConsumption * issgu + 1 );
		double energy = 0;
		var en = GetResource( "energy" );
		var consume = distance * enconsume;
		if ( address.Count == 10 ) consume = consume + SGUAdd; else if ( address.Count == 9 ) consume = consume + GalaxyAdd; else consume = consume + ChevAdd;
		if ( address.Count == 8 && GetClass() != "stargate_supergate" ) consume = consume / ChevConsumption;
		if ( true ) // Lua: if (issgu) then -- issgu is a number, and every number (0 too) is true in Lua
		{
			consume = consume * 2;
		}
		else
		{
			consume = consume * 5;
		}
		//  energy :)
		energy = consume;
		if ( address.Count == 8 && GetClass() != "stargate_supergate" )
		{
			foreach ( var v in FindPowerDHD() ) // look for other power sources -- look for dhd :)
			{
				if ( v.IsValid() ) energy = -1;
			}
		}
		if ( FindBlackHole() ) energy = -1; // black hole can power everything
		return energy;
	}

	public void Disconnect()
	{
		DeactivateStargate( true );
		if ( IsValid( Target ) ) Target!.DeactivateStargate( true );
	}

	public void Viru( bool vir = false )
	{
		Virus = false;
		if ( vir ) Virus = true;
	}

	public bool CheckWormJump( StargateBase target, double range, double c_range, StargateBase old_target, bool groupsystem )
	{
		var result = true;
		var chevs = DialledAddress.Count;
		if ( groupsystem )
		{
			/*if (chevs==10) then
				if (target.IsSupergate or target:GetLocale()) then
					result = false;
				end
				result = false;
			else*/
			if ( chevs == 9 )
			{
				if ( IsUniverseGate )
				{
					if ( !target.IsUniverseGate || target.IsSupergate || c_range != 0 && range >= c_range )
					{
						result = false;
					}
				}
				else
				{
					if ( target.IsUniverseGate || target.IsSupergate || target.GetGateGroup() != old_target.GetGateGroup() )
					{
						result = false;
					}
				}
			}
			else
			{
				if ( IsUniverseGate )
				{
					if ( !target.IsUniverseGate && !target.IsSupergate || c_range != 0 && range >= c_range )
					{
						result = false;
					}
				}
				else
				{
					if ( !target.IsSupergate && GetGateGroup() != target.GetGateGroup() )
					{
						result = false;
					}
				}
			}
		}
		else
		{
			if ( chevs == 9 )
			{
				if ( IsUniverseGate )
				{
					if ( !target.IsUniverseGate || target.GetGalaxy() != old_target.GetGalaxy() )
					{
						result = false;
					}
				}
				else
				{
					if ( target.IsUniverseGate || target.GetGalaxy() != old_target.GetGalaxy() )
					{
						result = false;
					}
				}
			}
			else
			{
				if ( IsUniverseGate )
				{
					if ( !target.IsUniverseGate && !target.IsSupergate || target.GetGalaxy() != old_target.GetGalaxy() )
					{
						result = false;
					}
				}
				else
				{
					if ( target.IsUniverseGate || !target.IsSupergate && target.GetGalaxy() != old_target.GetGalaxy() )
					{
						result = false;
					}
				}
			}
		}
		return result;
	}

	public void WormHoleShutdown( StargateBase? old )
	{
		SubFlicker( false, true );
		Jumping = true;
		if ( IsValid( old ) )
		{
			old!.Close();
			old.EventHorizon!.Shutdown( true );
		}
		timer.Simple( 2, () =>
		{
			if ( IsValid( this ) )
			{
				Jumping = false;
				AbortDialling();
			}
		} );
		Jumped = true;
		Target = this;
	}

	//################# Jump wormhole to nearest gate
	public void WormHoleJump()
	{
		if ( IsOpen && Outbound && IsValid( EventHorizon as Entity ) && GetClass() != "stargate_orlin" && !IsSupergate && ( !IsValid( Target ) || !Target!.jammed ) )
		{
			var old = Target;

			if ( Jumped )
			{
				WormHoleShutdown( old );
				return;
			}

			if ( !IsValid( old ) ) return;

			var groupsystem = GetConVar( "stargate_group_system" ).GetBool();

			StargateBase? gate = null;
			double dist = 32000;
			var pos = old!.GetPos();
			foreach ( var e in ents.FindByClass( "stargate_*" ) )
			{
				if ( e is not StargateBase v ) continue;
				if ( ( v.IsGroupStargate || v.GetClass() == "stargate_supergate" ) && v != this && v != old && !v.IsOpen && !v.Dialling && v.GetClass() != "stargate_orlin" )
				{
					var sg_dist = ( pos - v.GetPos() ).Length;
					double range = GetConVar( "stargate_sgu_find_range" ).GetInt();
					if ( !CheckWormJump( v, sg_dist, range, old, groupsystem ) ) continue;
					if ( dist >= sg_dist )
					{
						dist = sg_dist;
						gate = v;
					}
				}
			}

			if ( !IsValid( gate ) || DialledAddress.Count == 10 )
			{
				WormHoleShutdown( old );
				return;
			}

			old.Close();
			old.EventHorizon!.Shutdown( true );
			gate!.Target = this;
			Target = gate;
			Jumping = true;
			gate.Jumping = true;
			gate.Outbound = false;

			var action = gate.Sequence.New();

			if ( gate.GetClass() == "stargate_supergate" )
				gate.InstantLightUp();
			else
				action = action + gate.Sequence.InstantOpen( null, 0.0, true, true, false );

			action = action + gate.Sequence.OpenGate();
			gate.RunActions( action );

			SubFlicker( false, true, gate.IsSupergate );

			// little delay or it will give us nil
			timer.Simple( 0.3, () =>
			{
				if ( IsValid( this ) && IsValid( gate ) && IsValid( EventHorizon as Entity ) )
				{
					EventHorizon!.Target = gate.EventHorizon;
					EventHorizon.TargetGate = gate;
				}
			} );
			timer.Simple( 3.0, () =>
			{
				if ( IsValid( this ) )
					Jumping = false;
				if ( IsValid( gate ) )
					gate.Jumping = false;
			} );
			Jumped = true;
		}
	}

	//##################################
	//#### DHD helper functions
	//##################################

	//################# Find's all DHD's which may call this gate @aVoN
	public List<IGateDhd> FindDHD()
	{
		if ( IsValid( LockedDHD as Entity ) )
		{
			if ( LockedDHD!.Disabled ) return new();
			return new() { LockedDHD };
		}
		var pos = GetPos();
		var dhd = new List<IGateDhd>();
		foreach ( var e in ents.FindByClass( "dhd_*" ) )
		{
			if ( e is not IGateDhd v ) continue;
			if ( v.IsGroupDHD && !v.Disabled && DHDRange != 0 && ( !IsValid( v.LockedGate ) || v.LockedGate == this ) )
			{
				var e_pos = e.GetPos();
				var dist = ( e_pos - pos ).Length; // Distance from DHD to this stargate
				if ( dist <= DHDRange )
				{
					// Check, if this DHD really belongs to this gate
					var add = true;
					foreach ( var gate in GetAllGates() )
					{
						if ( gate != this && ( !IsValid( gate.LockedDHD as Entity ) || gate.LockedDHD == v ) && ( gate.GetPos() - e_pos ).Length < dist )
						{
							add = false;
							break;
						}
					}
					if ( add )
						dhd.Add( v );
				}
			}
		}
		return dhd;
	}

	//################# Find's special DHD's which may power this gate @Mad
	public List<Entity> FindPowerDHD()
	{
		if ( IsValid( LockedDHD as Entity ) && ( !LockedDHD!.Destroyed || util.tobool( GetConVar( "stargate_dhd_destroyed_energy" ).GetInt() ) ) )
		{
			if ( LockedDHD.Disabled ) return new();
			return new() { (Entity)LockedDHD };
		}
		if ( IsValid( LockedMDHD ) ) return new() { LockedMDHD! };
		if ( IsValid( LockedDestC ) ) return new() { LockedDestC! };
		var pos = GetPos();
		var dhd = new List<Entity>();
		var posibble_dhd = new List<Entity>();

		posibble_dhd.AddRange( ents.FindByClass( "mobile_dhd" ) );
		posibble_dhd.AddRange( ents.FindByClass( "goauld_dhd_prop" ) );
		posibble_dhd.AddRange( ents.FindByClass( "gravitycontroller" ) );
		posibble_dhd.AddRange( ents.FindByClass( "destiny_console" ) );
		posibble_dhd.AddRange( FindDHD().Cast<Entity>() );

		// ramp energy for sgu @Llapp
		if ( GetClass() == "stargate_universe" )
		{
			foreach ( var v in StarGate.GetConstrainedEnts( this, 2 ) ?? new List<Entity>() )
			{
				if ( IsValid( v ) && !v.GetClass().Contains( "stargate_" ) )
				{
					if ( StarGate.RampOffsetGates.ContainsKey( v.GetModel() ) )
					{
						dhd.Add( v );
						return dhd;
					}
				}
			}
		}

		foreach ( var v in posibble_dhd )
		{
			var lg = v["LockedGate"] as Entity;
			if ( v.GetClass() == "dhd_city" || IsValid( lg ) && lg != this ) continue;
			var e_pos = v.GetPos();
			var dist = ( e_pos - pos ).Length; // Distance from DHD to this stargate
			var range = DHDRange != 0 ? DHDRange : 1000;
			if ( dist <= range )
			{
				// Check, if this DHD really belongs to this gate
				var add = true;
				foreach ( var gate in GetAllGates() )
				{
					if ( gate != this && ( !IsValid( gate.LockedMDHD ) || gate.LockedMDHD == v )
					 && ( !IsValid( gate.LockedDestC ) || gate.LockedDestC == v ) && ( gate.GetPos() - e_pos ).Length < dist )
					{
						add = false;
						break;
					}
				}
				if ( v.GetClass().Contains( "dhd_" ) && v["Destroyed"] is true && !util.tobool( GetConVar( "stargate_dhd_destroyed_energy" ).GetInt() ) )
				{
					add = false;
				}
				if ( add )
					dhd.Add( v );
			}
		}

		return dhd;
	}

	//################# Find's Black holes
	public bool FindBlackHole()
	{
		var pos = GetPos();
		var hole = false;

		foreach ( var v in ents.FindByClass( "black_hole_power" ) )
		{
			var e_pos = v.GetPos();
			var dist = ( e_pos - pos ).Length; // Distance from hole to this stargate
			if ( dist <= DHDRange * 4 )
			{
				if ( !hole ) hole = true;
			}
		}

		return hole;
	}

	//################# Light every DHD near us up @aVoN
	// Chevron,Delay,NoShutdon (Noshutdown is used, when every DHD near the gate will get "light up" again, when the stagate openes)
	public void DHDSetChevron( int ch, double? delay_ = null, bool ns = false )
	{
		var delay = delay_ ?? 0.4;
		if ( DialledAddress == null || DialledAddress.Count < 8 || DialledAddress.Count > 10 )
		{
			DialledAddress = new() { "", "", "", "", "", "", "", "DIAL" };
			if ( IsValid( Target ) )
			{
				if ( Target!.DialledAddress.Count == 9 )
					DialledAddress = new() { "", "", "", "", "", "", "", "", "DIAL" };
				else if ( Target.DialledAddress.Count == 10 )
					DialledAddress = new() { "", "", "", "", "", "", "", "", "", "DIAL" };
			}
		}
		var k = 0;
		foreach ( var v in FindDHD() )
		{
			k++; // pairs() over the array: 1-based key
			if ( v.IsValid() && v.Target != this )
			{
				if ( ch == 1 && !ns )
					v.Shutdown( 0 );
				var btn = ch >= 1 && ch <= DialledAddress.Count ? DialledAddress[ch - 1] : null;
				var DialledAddress_ = DialledAddress;
				var vv = v;
				timer.Create( "dhd_chevron" + k + ch + EntIndex(), delay, 1,
					() =>
					{
						if ( IsValid( vv as Entity ) )
						{
							vv.AddChevron( btn, true, true );
							vv.SetBusy( 10 );
							if ( ch == DialledAddress_.Count )
								vv.SetBusy( 0.8 ); // Unset busy
						}
					}
				);
			}
		}
	}

	//################# Disables near DHDs @aVoN
	public void DHDSetAllBusy()
	{
		// Set all DHD's busy during the opening sequence - necessary to avoid some evil bugs
		foreach ( var v in FindDHD() )
			v.SetBusy( 4 );
	}

	//################# Disables near DHDs @aVoN
	public void DHDDisable( double d, bool shutdown_all = false )
	{
		foreach ( var v in FindDHD() )
		{
			if ( v.IsValid() )
			{
				if ( shutdown_all || v.Target != this )
				{
					v.Shutdown( d );
					v.SetBusy( 0.8 ); // Unset busy
				}
			}
		}
	}

	//##################################
	//#### Gate finding functions
	//##################################

	//################# Gets all (valid) gates @aVoN
	public List<StargateBase> GetAllGates( bool closed = false )
	{
		var sg = new List<StargateBase>();
		var super = "stargate_supergate";
		var cls = GetClass();
		foreach ( var e in ents.FindByClass( "stargate_*" ) )
		{
			if ( e is StargateBase v && v.IsStargate && !( closed && ( v.IsOpen || v.Dialling ) ) )
			{
				if ( ( cls == super && v.GetClass() == super ) || ( cls != super && v.GetClass() != super ) )
					sg.Add( v );
			}
		}
		return sg;
	}

	// Lua string.find(address, pattern) with the (plain symbol) pattern; "" is found everywhere
	static bool Find( string address, string a ) => address.Contains( a );
	static string Sub( string s, int i, int j ) => string.Concat( s.Skip( i - 1 ).Take( Math.Max( 0, j - i + 1 ) ) ); // s:sub(i,j) (1-based)

	//################# Find's a gate to the gateaddress stored in self.DialledAddress
	public StargateBase? FindGate( bool no_target = false, List<string>? addr = null )
	{
		var groupsystem = GetConVar( "stargate_group_system" ).GetBool();

		if ( !groupsystem ) return FindGateGalaxy( no_target, addr );

		if ( !( IsOpen || Dialling ) || no_target )
		{
			var dialadr = DialledAddress;
			if ( addr != null ) dialadr = addr;
			if ( dialadr != null && ( dialadr.Count >= 8 && dialadr.Count <= 10 && !Chev9Special || dialadr.Count == 10 ) )
			{
				var gates = new List<StargateBase>();
				var a = dialadr; // Fast index (Code shorter);
				var g = GetGateGroup();
				string A( int i ) => i <= a.Count ? a[i - 1] : ""; // a[i] (1-based)
				foreach ( var v in GetAllGates() )
				{
					if ( v != this )
					{
						var address = v.GetGateAddress();
						var group = v.GetGateGroup();
						var locale = v.GetLocale();
						var range = ( GetPos() - v.GetPos() ).Length;
						double c_range = GetConVar( "stargate_sgu_find_range" ).GetInt();
						var caddress = false;
						if ( Find( address, A( 1 ) ) && Find( address, A( 2 ) ) && Find( address, A( 3 ) ) && Find( address, A( 4 ) ) && Find( address, A( 5 ) ) && Find( address, A( 6 ) ) && !Virus && !ChevDestroyed && !v.ChevDestroyed )
						{
							caddress = true;
						}
						if ( dialadr.Count == 8 &&
							caddress &&
							A( 7 ) == "#" &&
							( group == g || GetClass() == "stargate_universe" ) &&
							( GetClass() != "stargate_universe" ||
							c_range == 0 ||
							c_range > 0 &&
							group.Length == 3 &&
							g.Length == 3 &&
							range <= c_range )
						)
						{
							gates.Add( v );
						}
						else if ( dialadr.Count == 9 && chev_destroyed != null && v.chev_destroyed != null &&
							!chev_destroyed[7] &&
							!v.chev_destroyed[7] &&
							!locale &&
							!GetLocale() &&
							caddress &&
							Find( Sub( group, 1, 1 ), A( 7 ) ) &&
							A( 8 ) == "#" &&
							( g.Length == 2 &&
							group != g && group.Length == 2 ||
							c_range > 0 &&
							group.Length == 3 &&
							g.Length == 3 &&
							( range > c_range ) )
						)
						{
							gates.Add( v );
						}
						else if ( dialadr.Count == 10 && chev_destroyed != null && v.chev_destroyed != null &&
							!chev_destroyed[7] &&
							!chev_destroyed[8] &&
							!v.chev_destroyed[7] &&
							!v.chev_destroyed[8] &&
							!locale &&
							!GetLocale() &&
							caddress &&
							( Find( Sub( group, 1, 1 ), A( 7 ) ) &&
							Find( Sub( group, 2, 2 ), A( 8 ) ) &&
							Find( Sub( group, 3, 3 ), A( 9 ) ) &&
							group.Length != 2 && g.Length == 2 ||
							Find( Sub( group, 1, 1 ), A( 7 ) ) &&
							Find( Sub( group, 2, 2 ), A( 8 ) ) &&
							A( 9 ) == "#" &&
							group.Length == 2 && g.Length != 2 )
						)
						{
							gates.Add( v );
						}
					}
					else if ( dialadr.Count == 10 && string.Concat( a ) == ScrAddress + "DIAL" )
					{
						gates.Add( v );
					}
				}
				// We just found ONE gate (what we actually need)
				if ( gates.Count >= 1 )
				{
					var target = gates[0];
					if ( gates.Count > 1 && GetConVar( "stargate_atlantis_override" ).GetInt() >= 1 )
					{
						foreach ( var v in gates )
						{
							if ( IsValid( v ) && v.GetClass() == "stargate_atlantis" )
							{
								target = v;
								break;
							}
						}
					}
					if ( no_target ) return target;
					Target = target;
					if ( this == Target ) return null;
					// Tell the other gate, who is calling
					var n = GetGateAddress();
					var g2 = GetGateGroup();
					if ( n != Target.GetGateAddress() || g2 != Target.GetGateGroup() )
					{
						if ( n.Length == 6 )
						{
							var hide = GetConVar( "stargate_show_inbound_address" ).GetInt();
							var hidden = hide == 0 || hide == 1 && GetPrivate() == true;
							if ( g2 == Target.GetGateGroup() )
							{
								if ( hidden )
									Target.DialledAddress = new() { "", "", "", "", "", "", "", "DIAL" };
								else
									Target.DialledAddress = new() { Sub( n, 1, 1 ), Sub( n, 2, 2 ), Sub( n, 3, 3 ), Sub( n, 4, 4 ), Sub( n, 5, 5 ), Sub( n, 6, 6 ), "#", "DIAL" };
							}
							else if ( g2 != Target.GetGateGroup() && g2.Length == 2 && Target.GetGateGroup().Length == 2 )
							{
								if ( hidden )
									Target.DialledAddress = new() { "", "", "", "", "", "", "", "", "DIAL" };
								else
									Target.DialledAddress = new() { Sub( n, 1, 1 ), Sub( n, 2, 2 ), Sub( n, 3, 3 ), Sub( n, 4, 4 ), Sub( n, 5, 5 ), Sub( n, 6, 6 ), Sub( g2, 1, 1 ), "#", "DIAL" };
							}
							else if ( g2 != Target.GetGateGroup() && g2.Length == 2 && Target.GetGateGroup().Length == 3 )
							{
								if ( hidden )
									Target.DialledAddress = new() { "", "", "", "", "", "", "", "", "", "DIAL" };
								else
									Target.DialledAddress = new() { Sub( n, 1, 1 ), Sub( n, 2, 2 ), Sub( n, 3, 3 ), Sub( n, 4, 4 ), Sub( n, 5, 5 ), Sub( n, 6, 6 ), Sub( g2, 1, 1 ), Sub( g2, 2, 2 ), "#", "DIAL" };
							}
							else if ( g2 != Target.GetGateGroup() && g2.Length == 3 )
							{
								if ( hidden )
									Target.DialledAddress = new() { "", "", "", "", "", "", "", "", "", "DIAL" };
								else
									Target.DialledAddress = new() { Sub( n, 1, 1 ), Sub( n, 2, 2 ), Sub( n, 3, 3 ), Sub( n, 4, 4 ), Sub( n, 5, 5 ), Sub( n, 6, 6 ), Sub( g2, 1, 1 ), Sub( g2, 2, 2 ), Sub( g2, 3, 3 ), "DIAL" };
							}
						}
						return null;
					}
				}
			}
			Target = null;
		}
		return null;
	}

	//################# Find's a gate to the gateaddress stored in self.DialledAddress
	public StargateBase? FindGateGalaxy( bool no_target = false, List<string>? addr = null )
	{
		if ( !( IsOpen || Dialling ) )
		{
			var dialadr = DialledAddress;
			if ( addr != null ) dialadr = addr;
			if ( dialadr != null && ( dialadr.Count >= 8 && dialadr.Count <= 10 && !Chev9Special || dialadr.Count == 10 ) || no_target )
			{
				var gates = new List<StargateBase>();
				var a = dialadr!; // Fast index (Code shorter);
				var g = GetGalaxy();
				string A( int i ) => i <= a.Count ? a[i - 1] : ""; // a[i] (1-based)
				foreach ( var v in GetAllGates() )
				{
					if ( v != this )
					{
						var address = v.GetGateAddress();
						var galaxy = v.GetGalaxy();
						//local locale = v:GetLocale();
						var range = ( GetPos() - v.GetPos() ).Length;
						double c_range = GetConVar( "stargate_sgu_find_range" ).GetInt();
						var caddress = false;
						if ( Find( address, A( 1 ) ) && Find( address, A( 2 ) ) && Find( address, A( 3 ) ) && Find( address, A( 4 ) ) && Find( address, A( 5 ) ) && Find( address, A( 6 ) ) && !Virus && !ChevDestroyed && !v.ChevDestroyed )
						{
							caddress = true;
						}
						if ( dialadr!.Count == 8 &&
							caddress &&
							A( 7 ) == "#" &&
							g == galaxy &&
							( GetClass() != "stargate_universe" ||
							c_range == 0 ||
							c_range > 0 &&
							v.GetClass() == "stargate_universe" &&
							GetClass() == "stargate_universe" &&
							range <= c_range )
						)
						{
							gates.Add( v );
						}
						else if ( dialadr.Count == 9 &&
							!chev_destroyed[7] &&
							!v.chev_destroyed[7] &&
							//not locale and
							//not self:GetLocale() and
							caddress &&
							A( 7 ) == "@" &&
							A( 8 ) == "#" &&
							( g != galaxy || v.GetClass() == "stargate_universe" &&
							GetClass() == "stargate_universe" &&
							c_range > 0 &&
							range > c_range )
						)
						{
							gates.Add( v );
						}
						else if ( dialadr.Count == 10 &&
							!chev_destroyed[7] &&
							!chev_destroyed[8] &&
							!v.chev_destroyed[7] &&
							!v.chev_destroyed[8] &&
							//not locale and
							//not self:GetLocale() and
							caddress &&
							A( 7 ) == "@" &&
							A( 8 ) == "!" &&
							A( 9 ) == "#" &&
							( v.GetClass() == "stargate_universe" &&
							GetClass() != "stargate_universe" ||
							v.GetClass() != "stargate_universe" &&
							GetClass() == "stargate_universe" )
						)
						{
							gates.Add( v );
						}
					}
					else if ( dialadr!.Count == 10 && string.Concat( a ) == ScrAddress + "DIAL" )
					{
						gates.Add( v );
					}
				}
				// We just found ONE gate (what we actually need)
				if ( gates.Count >= 1 )
				{
					var target = gates[0];
					if ( gates.Count > 1 )
					{
						foreach ( var v in gates )
						{
							if ( IsValid( v ) && v.GetClass() == "stargate_atlantis" )
							{
								target = v;
								break;
							}
						}
					}
					if ( no_target ) return target;
					Target = target;
					if ( this == Target ) return null;
					// Tell the other gate, who is calling
					var n = GetGateAddress();
					if ( n != Target.GetGateAddress() || g != Target.GetGalaxy() )
					{
						if ( n.Length == 6 )
						{
							var hide = GetConVar( "stargate_show_inbound_address" ).GetInt();
							var hidden = hide == 0 || hide == 1 && GetPrivate() == true;
							if ( dialadr.Count == 8 )
							{
								if ( hidden )
									Target.DialledAddress = new() { "", "", "", "", "", "", "", "DIAL" };
								else
									Target.DialledAddress = new() { Sub( n, 1, 1 ), Sub( n, 2, 2 ), Sub( n, 3, 3 ), Sub( n, 4, 4 ), Sub( n, 5, 5 ), Sub( n, 6, 6 ), "#", "DIAL" };
							}
							else if ( dialadr.Count == 9 )
							{
								if ( hidden )
									Target.DialledAddress = new() { "", "", "", "", "", "", "", "", "DIAL" };
								else
									Target.DialledAddress = new() { Sub( n, 1, 1 ), Sub( n, 2, 2 ), Sub( n, 3, 3 ), Sub( n, 4, 4 ), Sub( n, 5, 5 ), Sub( n, 6, 6 ), "@", "#", "DIAL" };
							}
							else if ( dialadr.Count == 10 )
							{
								if ( hidden )
									Target.DialledAddress = new() { "", "", "", "", "", "", "", "", "", "DIAL" };
								else
									Target.DialledAddress = new() { Sub( n, 1, 1 ), Sub( n, 2, 2 ), Sub( n, 3, 3 ), Sub( n, 4, 4 ), Sub( n, 5, 5 ), Sub( n, 6, 6 ), "@", "!", "#", "DIAL" };
							}
						}
						return null;
					}
				}
			}
			Target = null;
		}
		return null;
	}

	public double GetDelayNN( StargateBase tgate )
	{
		if ( tgate.EventHorizonData.OpeningDelay > EventHorizonData.OpeningDelay )
			return tgate.EventHorizonData.OpeningDelay - EventHorizonData.OpeningDelay;
		return 0;
	}

	public double CalcDelaySlow( StargateBase target, bool inbound = false )
	{
		var t_dly = target.DialSlowDelay;
		var teh_dly = target.EventHorizonData.OpeningDelay;
		var dly = DialSlowDelay;
		var eh_dly = EventHorizonData.OpeningDelay;
		if ( inbound )
		{
			if ( dly < t_dly ) dly = t_dly;
			if ( eh_dly < teh_dly ) dly = dly + ( teh_dly - eh_dly );
			dly = dly - 0.2;
		}
		else
		{
			if ( t_dly > dly ) dly = t_dly;
			if ( teh_dly > eh_dly ) dly = dly + ( teh_dly - eh_dly );
			//dly = dly - 0.1
		}
		return dly;
	}

	public double CalcDelayFast( StargateBase target, bool inbound = false )
	{
		var t_dly = target.DialFastTime;
		var teh_dly = target.EventHorizonData.OpeningDelay;
		var dly = DialFastTime;
		var eh_dly = EventHorizonData.OpeningDelay;
		if ( inbound )
		{
			if ( dly < t_dly ) dly = t_dly;
			if ( eh_dly < teh_dly ) dly = dly + ( teh_dly - eh_dly );
		}
		else
		{
			if ( t_dly > dly ) dly = t_dly;
			if ( teh_dly > eh_dly ) dly = dly + ( teh_dly - eh_dly );
		}
		if ( dly > DialFastTime ) dly = dly - DialFastTime;
		else dly = 0;
		return dly;
	}

	public virtual double DialSlowTime( int chevs, StargateBase? caller )
	{
		return 0;
	}

	//##################################
	//#### Duplicator Entity Modifiers (for the gates)
	//##################################

	//################# Sets a new value to one modifier @aVoN
	public Dictionary<string, object?>? Duplicator;
	public void SetEntityModifier( string k, object? v )
	{
		Duplicator ??= new();
		Duplicator[k] = v;
		duplicator.StoreEntityModifier( this, "StarGate", Duplicator );
	}

	// FIXME: Maybe a recode? The PostEntityPaste etc functions are already used by Wire/RD2 so I do not want to override them.
	public static void DuplicatorEntityModifier( Entity? _, Entity e_, object? data_ )
	{
		if ( data_ is IDictionary<string, object?> data && e_ is StargateBase e )
		{
			foreach ( var (k, v) in data )
			{
				if ( k == "Address" )
					e.SetGateAddress( v );
				if ( k == "Group" )
					e.SetGateGroup( v );
				if ( k == "Name" )
					e.SetGateName( v );
				if ( k == "Private" )
					e.SetPrivate( v );
				if ( k == "Locale" )
					e.SetLocale( v );
				if ( k == "Galaxy" )
					e.SetGalaxy( v );
				if ( k == "Blocked" )
					e.SetBlocked( v );
				e.SetEntityModifier( k, v );
			}
		}
	}
	// duplicator.RegisterEntityModifier("StarGate",ENT.DuplicatorEntityModifier); -- once per world in StargateBase.RegisterLib()
	public static void RegisterLib()
	{
		duplicator.RegisterEntityModifier( "StarGate", DuplicatorEntityModifier );
		util.AddNetworkString( "RefreshGateList" );
		util.AddNetworkString( "RemoveGateFromList" );
		concommand.Add( "_StarGate.SetValue", SetValueCommand );
	}

	public void RefreshGateList( string type, object? value, string? typ = null, Entity? pl = null )
	{
		if ( !IsValid( this ) ) return;
		net.Start( "RefreshGateList" );
		net.WriteInt( EntIndex(), 16 );
		net.WriteString( GetClass() );
		net.WriteBit( IsGroupStargate );
		net.WriteString( type );
		net.WriteString( typ ?? "" );
		if ( typ == "bool" )
			net.WriteBit( value is true );
		else if ( typ == "vector" )
			net.WriteVector( (Vec3)value! );
		else
			net.WriteString( value?.ToString() ?? "" );
		if ( pl != null )
			net.Send( pl );
		else
			net.Broadcast();
	}

	public void SendGateInfo( Entity? pl )
	{
		var v = this;
		var info = new List<(string, object?)>(); // pairs() order of the table is unspecified in Lua; kept in the order written
		info.Add( ("ent", v.EntIndex()) );
		info.Add( ("groupgate", v.IsGroupStargate) );
		info.Add( ("address", v.GetGateAddress()) );
		info.Add( ("group", v.GetGateGroup()) );
		info.Add( ("name", v.GetGateName()) );
		info.Add( ("private", v.GetPrivate()) );
		info.Add( ("blocked", v.GetBlocked()) );
		info.Add( ("locale", v.GetLocale()) );
		info.Add( ("galaxy", v.GetGalaxy()) );
		info.Add( ("class", v.GetClass()) );
		info.Add( ("pos", v.GetPos()) );

		double t = 0;
		foreach ( var (k, i) in info )
		{
			t = t + 0.01;
			var typ = "";
			if ( i is bool ) typ = "bool"; else if ( i is Vec3 ) typ = "vector";
			var kk = k; var ii = i;
			timer.Simple( t, () => { if ( IsValid( v ) ) v.RefreshGateList( kk, ii, typ, pl ); } );
		}
	}

	public void RemoveGateFromList()
	{
		net.Start( "RemoveGateFromList" );
		net.WriteInt( EntIndex(), 16 );
		net.Broadcast();
	}

	//##################################
	//#### Name/Address/Private Handling
	//##################################

	// Address interaction - Use this for your own scripts

	public bool CheckAddress( string address, string group )
	{
		if ( address == "" ) return true;
		var letters = address.Select( c => c.ToString() ).ToList(); // address:TrimExplode("")
		var lettersg = group.Select( c => c.ToString() ).ToList();
		if ( !GetConVar( "stargate_group_system" ).GetBool() ) lettersg = new();
		var text = "";
		var add = true;
		foreach ( var v in letters )
		{
			if ( lettersg.Count >= 1 && Find( v, lettersg[0] ) || lettersg.Count >= 2 && Find( v, lettersg[1] ) )
			{
				return false;
			}
			if ( !Find( text, v ) && ( lettersg.Count == 0 || add ) )
			{
				text = text + v;
			}
			else
			{
				return false;
			}
		}
		return true;
	}

	public virtual bool CheckGroup( string group, string address )
	{
		if ( address == "" ) return true;
		var lettersa = address.Select( c => c.ToString() ).ToList();
		var letters = group.Select( c => c.ToString() ).ToList();
		var text = "";
		if ( GetClass() == "stargate_universe" )
		{
			var add1 = true;
			var add2 = true;
			var add3 = true;
			foreach ( var v in lettersa )
			{
				if ( letters.Count >= 1 && Find( v, letters[0] ) )
				{
					return false;
				}
				if ( letters.Count >= 2 && Find( v, letters[1] ) )
				{
					return false;
				}
				if ( letters.Count == 3 && Find( v, letters[2] ) )
				{
					return false;
				}
			}
			if ( letters.Count > 0 && letters[0] == "#" ) add1 = false;
			if ( letters.Count > 1 && letters[1] == "#" ) add2 = false;
			var i = 1;
			foreach ( var v in letters )
			{
				if ( ( add1 && i == 1 || add2 && i == 2 || add3 && i == 3 ) && !Find( text, v ) )
				{
					text = text + v;
				}
				else
				{
					return false;
				}
				i = i + 1;
			}
		}
		else
		{
			var add1 = true;
			var add2 = true;
			foreach ( var v in lettersa )
			{
				if ( letters.Count >= 1 && Find( v, letters[0] ) )
				{
					return false;
				}
				if ( letters.Count >= 2 && Find( v, letters[1] ) )
				{
					return false;
				}
			}
			var i = 1;
			foreach ( var v in letters )
			{
				if ( ( add1 && i == 1 || add2 && i == 2 ) && !Find( text, v ) )
				{
					text = text + v;
				}
				else
				{
					return false;
				}
				i = i + 1;
			}
		}
		return true;
	}

	//################# Retrieves the address of this Stargate @aVoN
	public string GetGateAddress()
	{
		return GateAddress ?? "";
	}

	/// <summary>[^set] gsub of tostring(s): keeps only the characters in the set.</summary>
	/// <summary>tostring(s or ""):gsub("[^"..set.."]","") - set is a Lua pattern class body such as "A-Z0-9@#" (ranges included).</summary>
	static string KeepChars( object? s, string set ) => Regex.Replace( s?.ToString() ?? "", "[^" + set + "]", "" );

	//################# Sets the address @aVoN
	public void SetGateAddress( object? s_ )
	{
		if ( GetClass() == "stargate_orlin" ) return;
		var s = KeepChars( s_, WireCharters.Replace( "#", "" ) );
		if ( s.Length == 6 || s == "" )
		{
			if ( !CheckAddress( s, GateGroup ) ) return;
			var address = s.ToUpper();
			address = hook.Call( "StarGate.SetGateAddress", this, GateAddress ?? "", address ) as string ?? address;
			if ( !( address != null && ( address.Length == 6 || address == "" ) ) ) return;
			GateAddress = address;
			SetEntityModifier( "Address", address ); // Entity Modifiers for Duplicator
			SetNetworkedString( "Address", address );
			RefreshGateList( "address", GateAddress );
		}
	}

	//################# Get the group of this gate by AlexALX
	public string GetGateGroup()
	{
		if ( !GetConVar( "stargate_group_system" ).GetBool() ) return "";
		return GateGroup ?? "";
	}

	//################# Sets the point of origin by AlexALX
	public void SetGateGroup( object? s_ )
	{
		if ( GetClass() == "stargate_supergate" ) return;
		string s;
		if ( GetClass() == "stargate_universe" )
		{
			s = KeepChars( s_, WireCharters );
			if ( s != "" && s.Length == 3 && ( Sub( s, 1, 1 ) == "#" || Sub( s, 2, 2 ) == "#" ) ) return;
		}
		else
		{
			s = KeepChars( s_, WireCharters.Replace( "#", "" ) );
		}
		if ( s.Length == 1 ) s = s + "@";
		if ( s.Length == 2 && GetClass() != "stargate_universe" || s.Length == 3 && GetClass() == "stargate_universe" )
		{
			var group = s.ToUpper();
			if ( !CheckGroup( s, GateAddress ) ) return;
			group = hook.Call( "StarGate.SetGateGroup", this, GateGroup ?? "", group ) as string ?? group;
			if ( !( group != null && ( group.Length == 2 || group.Length == 3 ) ) ) return;
			GateGroup = group;
			SetEntityModifier( "Group", group ); // Entity Modifiers for Duplicator
			SetNWString( "Group", group );
			RefreshGateList( "group", GateGroup );
		}
	}

	//################# Retrieves the name of this Stargate @aVoN
	public string GetGateName()
	{
		return GateName ?? "";
	}

	//################# Sets the name of this stargate @aVoN
	public void SetGateName( object? s_ )
	{
		if ( s_ != null )
		{
			s_ = hook.Call( "StarGate.SetGateName", this, GateName ?? "", s_ ) ?? s_;
			if ( !( s_ is string || s_ is double || s_ is int ) ) return;
			var s = s_.ToString()!;
			GateName = s;
			SetEntityModifier( "Name", s ); // Entity Modifiers for Duplicator
			SetNWString( "Name", s );
			RefreshGateList( "name", GateName );
		}
	}

	//################# Is this gate Private? @aVoN
	public bool GetPrivate()
	{
		return GatePrivat;
	}

	//################# Set it private @aVoN
	public void SetPrivate( object? b_ )
	{
		var b = util.tobool( b_ );
		var over = hook.Call( "StarGate.SetPrivate", this, GatePrivat, b );
		if ( over is bool ob ) b = ob;
		GatePrivat = b;
		SetEntityModifier( "Private", b ); // Entity Modifiers for Duplicator
		SetNWBool( "Private", b );
		RefreshGateList( "private", GatePrivat, "bool" );
	}

	//################# Is this gate local? by AlexALX
	public bool GetLocale()
	{
		if ( !GetConVar( "stargate_group_system" ).GetBool() ) return false;
		return GateLocal;
	}

	//################# Set local by AlexALX
	public void SetLocale( object? b_ )
	{
		if ( GetClass() == "stargate_supergate" || GetClass() == "stargate_orlin" ) return;
		if ( !GetConVar( "stargate_group_system" ).GetBool() )
		{
			GateLocal = false;
			SetEntityModifier( "Locale", false ); // Entity Modifiers for Duplicator
			SetNWBool( "Locale", false );
			RefreshGateList( "locale", GateLocal, "bool" );
			return;
		}
		var b = util.tobool( b_ );
		var over = hook.Call( "StarGate.SetLocal", this, GateLocal, b );
		if ( over is bool ob ) b = ob;
		GateLocal = b;
		SetEntityModifier( "Locale", b ); // Entity Modifiers for Duplicator
		SetNWBool( "Locale", b );
		RefreshGateList( "locale", GateLocal, "bool" );
	}

	public bool GetGalaxy()
	{
		if ( GetConVar( "stargate_group_system" ).GetBool() ) return false;
		return GateGalaxy;
	}

	public void SetGalaxy( object? b_ )
	{
		if ( GetClass() == "stargate_supergate" || GetClass() == "stargate_orlin" ) return;
		if ( GetConVar( "stargate_group_system" ).GetBool() )
		{
			GateGalaxy = false;
			SetEntityModifier( "Galaxy", false ); // Entity Modifiers for Duplicator
			SetNWBool( "Galaxy", false );
			RefreshGateList( "galaxy", GateGalaxy, "bool" );
			return;
		}
		var b = util.tobool( b_ );
		var over = hook.Call( "StarGate.SetGalaxy", this, GateGalaxy, b );
		if ( over is bool ob ) b = ob;
		GateGalaxy = b;
		SetEntityModifier( "Galaxy", b ); // Entity Modifiers for Duplicator
		SetNWBool( "Galaxy", b );
		RefreshGateList( "galaxy", GateGalaxy, "bool" );
	}

	//################# Is this gate blocked? by AlexALX
	public bool GetBlocked()
	{
		if ( GetNetworkedInt( "SG_BLOCK_ADDRESS" ) <= 0 || GetNetworkedInt( "SG_BLOCK_ADDRESS" ) == 1 && GetClass() != "stargate_universe" ) return false;
		return GateBlocked;
	}

	//################# Set it blocked by AlexALX
	public void SetBlocked( object? b_ )
	{
		if ( GetClass() == "stargate_supergate" || GetClass() == "stargate_orlin" ) return;
		var b = util.tobool( b_ );
		var over = hook.Call( "StarGate.SetBlocked", this, GateBlocked, b );
		if ( over is bool ob ) b = ob;
		GateBlocked = b;
		SetEntityModifier( "Blocked", b ); // Entity Modifiers for Duplicator
		SetNWBool( "Blocked", b );
		RefreshGateList( "blocked", GateBlocked, "bool" );
	}

	//################# Client->Server communication @aVoN
	// concommand.Remove("_StarGate.SetValue"); -- In case of a sent_reload (the shim's concommand.Add replaces the entry)
	static void SetValueCommand( Entity p, string _, string[] arg )
	{
		var e = GmodGlobals.Entity( arg.Length > 0 && int.TryParse( arg[0], out var idx ) ? idx : -1 ) as StargateBase; // Entity
		var c = arg.Length > 1 ? arg[1] : null; // Command
		var d = arg.Length > 2 ? arg[2] : null; // Data
		var d2 = arg.Length > 3 ? arg[3] : null; // Data2 (e.g. for dial!)
		if ( IsValid( e ) && c != null && d != null )
		{
			//##### Allowed? (Prevents clients using the clientside functions to cheat on my system)
			if ( c == "Address" || c == "Name" || c == "Private" || c == "Group" || c == "Locale" )
			{
				// Is he allowed to change an address/name/private state?
				if ( hook.Call( "StarGate.Player.CanModifyGate", p, e ) is false ) return; // On any gate?
				if ( e!.GateSpawnerProtected ) // On a protected gate?
				{
					var allowed = hook.Call( "StarGate.Player.CanModifyProtectedGate", p, e ) as bool?;
					if ( allowed == null ) allowed = ( p.IsAdmin() || game.SinglePlayer() );
					if ( allowed != true ) return;
				}
			}
			else if ( c == "Dial" || c == "AbortDialling" )
			{
				if ( hook.Call( "StarGate.Player.CanDialGate", p, e ) is false ) return;
			}
			if ( c == "Address" )
				e!.SetGateAddress( d );
			else if ( c == "Group" )
				e!.SetGateGroup( d );
			else if ( c == "Name" )
				e!.SetGateName( d );
			else if ( c == "Private" )
				e!.SetPrivate( util.tobool( d ) );
			else if ( c == "Locale" )
				e!.SetLocale( util.tobool( d ) );
			else if ( c == "Galaxy" )
				e!.SetGalaxy( util.tobool( d ) );
			else if ( c == "Blocked" )
				e!.SetBlocked( util.tobool( d ) );
			else if ( c == "Dial" && d2 != null )
			{
				var b = util.tobool( d );
				if ( e!.GetClass() == "stargate_orlin" ) b = true; // SGA is ALWAYS dialling fast! - FIXME: Add new dialling to this gate (with the new sounds!)
				/*if (e.NoxDialingType == true) then //nox dialing type
					e:NoxDialGate(d2);
				else */
				e.DialGate( d2, b );
				//end
				hook.Call( "StarGate.Player.DialledGate", p, e, d2, b );
			}
			else if ( c == "NoxDial" )
			{
				e!.NoxDialGate( d );
				hook.Call( "StarGate.Player.DialledGate", p, e, d, true, true );
			}
			else if ( c == "AbortDialling" )
			{
				e!.AbortDialling();
				hook.Call( "StarGate.Player.ClosedGate", p, e );
			}
		}
	}

	//################# Is the gate blocked or can it get opened? @aVoN
	public bool IsBlocked( bool only_by_iris = false, bool no_open = false, bool only_block = false )
	{
		if ( IsOpen || no_open || only_block )
		{
			foreach ( var e in ents.FindInSphere( GetPos(), 10 ) )
			{
				if ( e.IsIris )
				{
					if ( e.IsActivated )
					{
						if ( !no_open )
						{
							Iris = e; // So we have an iris - Fine (Called by event_horizon SENT to "draw" hiteffects)
						}
						if ( !only_block ) return true; else break;
					}
					break;
				}
			}
		}
		if ( only_block && DialBlocked ) return false;
		if ( !only_by_iris ) // Avoids this long and probably CPU intensive check when a bullet shall be transported
		{
			var hits = 0;
			var radius = Math.Floor( 1.0 / 10 * BoundingRadius() * 2 / 3 ); // About 5 units space between each circle (saves performance) and just 2/3 of the actual gates size (event horizon shall be blocked! not the gate rings lol)
			var min_hits = radius * 20 * 0.7; // If 70% is covered call this gate "blocked"
			// Polar coordinates - I love them
			for ( var r_ = 1; r_ <= radius; r_++ )
			{
				var r = r_ * 10;
				for ( var phi_ = 0; phi_ <= 20; phi_++ )
				{
					var phi = Math.PI * phi_ / 10; // Fraction of 2pi
					var pos = LocalToWorld( new Vec3( 0, r * Math.Cos( phi ), r * Math.Sin( phi ) ) ); // Position on the surface of the eventhorizon
					var trace = util.QuickTrace( pos, GetForward() * 15, new Entity?[] { this, Iris, EventHorizon as Entity } );
					if ( trace.Hit )
					{
						if ( trace.HitWorld ) // Just the boring world. World always counts as a hit
						{
							hits = hits + 1;
						}
						else if ( ( IsOpen || only_block && !DialBlockedWorld ) && IsValid( trace.Entity ) && !trace.Entity!.IsIris /* and v ~= self.Entity: v is an undefined global in the Lua (nil), always true */ ) // Hit an Entity!
						{
							if ( ( ( trace.Entity["__StargateTeleport"] as Dictionary<string, object?> )?.GetValueOrDefault( "__LastTeleport" ) as double? ?? 0 ) + 2 < CurTime() )
							{
								if ( !IsValid( trace.Entity.GetParent() ) ) // Do not allow parented props!
								{
									hits = hits + 1;
								}
							}
						}
						if ( hits >= min_hits )
						{
							return true;
						}
					}
				}
			}
		}
		return false;
	}

	// for iris comp by AlexALX
	public Entity? GetIris()
	{
		foreach ( var v in ents.FindInSphere( GetPos(), 10 ) )
		{
			if ( v.IsIris )
			{
				return v;
			}
		}
		return null; // NULL
	}

	// for e2 lib by AlexALX
	public bool IrisToggle()
	{
		var iris = GetIris();
		if ( IsValid( iris ) )
		{
			iris!.Toggle();
			return iris.IsActivated;
		}
		return false;
	}

	//################# On Button Chevron Press Feature @Madman07

	public void OnButtDialGate()
	{
		if ( IsValid( EventHorizon as Entity ) )
		{
			if ( IsOpen || Dialling ) return; // We are opened or dialling - Do not allow additional dialling.
			( (Entity)EventHorizon! ).Remove(); // Remove the EH. We neither are dialling, nor we are opened so it's a bug and the EH stood. Remove it now immediately!
		}

		/*if self.Target and self.Target.OnButtLock and IsValid(self.Target) and self.Target.Outbound and not self.Target.IsOpen and self.Target.Dialling then
			local target = "";
			if (self.Target.Target and IsValid(self.Target.Target)) then target = self.Target.Target end
			self.Target:StopActions();
			if (target != self.Entity) then
				--target:Close();
				target:EmergencyShutdown(true,true);
			end
			self.Target:EmergencyShutdown(true,false);
		end  */
		SetDialMode( false, true );
		OnButtStartDialling();
	}

	public void LightUpGates( int n )
	{
		FindGate();
		var e = Target;

		if ( IsValid( e ) )
		{
			//self:ActivateChevron(7, true);
			var action = e!.Sequence.New();
			action = e.Sequence.InstantOpen( action, 0.5 ); // =incoming
			e.RunActions( action );
		}
		else
		{
			DHDDisable( 1, false );
			var action = Sequence.New();
			action = Sequence.OnButtonDialFail( n ); //fail
			RunActions( action );
			return;
		}

		foreach ( var v in FindDHD() )
			v.SetBusy( 1.5 );
	}

	public void NoxDialGate( string address )
	{
		var allow_override_dial = false;
		// We can't dial again while we already dial!
		if ( !allow_override_dial && ( Dialling || IsOpen ) ) return;
		// I hope this fixes issues the EH staying open
		if ( IsValid( EventHorizon as Entity ) )
		{
			if ( IsOpen || Dialling ) return; // We are opened or dialling - Do not allow additional dialling.
			( (Entity)EventHorizon! ).Remove(); // Remove the EH. We neither are dialling, nor we are opened so it's a bug and the EH stood. Remove it now immediately!
		}
		SetAddress( address );
		SetDialMode( false, true, true );
		NoxStartDialling();
	}

	//##################################
	//#### Dial a gate or abort dialling.
	//##################################

	// !!!!!ONLY USE THESE FUNCTIONS FOR YOUR SCRIPTS!!!!!!!

	//################# Dials a gate direcly (mode means: true = DHD like, false = SGC-Computer like) @aVoN
	public virtual void DialGate( string address, bool mode = false )
	{
		var allow_override_dial = false;
		// Someone dials in. Are we getting dialled slowly? If yes, allow dialling out (and abort the dial-in)
		if ( !Outbound && !Active && IsValid( Target ) )
		{
			allow_override_dial = true;
		}
		// We can't dial again while we already dial!
		if ( !allow_override_dial && ( Dialling || IsOpen ) ) return;
		// I hope this fixes issues the EH staying open
		if ( IsValid( EventHorizon as Entity ) )
		{
			if ( IsOpen || Dialling ) return; // We are opened or dialling - Do not allow additional dialling.
			( (Entity)EventHorizon! ).Remove(); // Remove the EH. We neither are dialling, nor we are opened so it's a bug and the EH stood. Remove it now immediately!
		}
		// Do we override this dial-in?
		if ( allow_override_dial )
		{
			Target!.AbortDialling();
		}
		SetAddress( address );
		SetDialMode( false, mode );
		StartDialling();
	}

	//################# Aborts Dialling a gate @aVoN
	public void AbortDialling()
	{
		if ( Shutingdown || Jumping ) return;
		// Do not allow closing, if the eventhorizon is currently establishing (Or you will have massive bugs)
		if ( IsValid( EventHorizon as Entity ) )
		{
			if ( !EventHorizon!.IsOpen() ) return;
		}
		if ( IsValid( Target ) && IsValid( Target!.EventHorizon as Entity ) )
		{
			if ( !Target.EventHorizon!.IsOpen() ) return;
		}
		if ( IsOpen )
			DeactivateStargate( true );
		else if ( Dialling && Outbound )
		{
			if ( IsValid( Target ) )
				Target!.EmergencyShutdown();
			EmergencyShutdown();
		}
		else if ( NewActive && !Dialling )
		{
			if ( IsValid( Target ) && Target!.OnButtLock )
			{
				var action = Target.Sequence.New();
				action = action + Target.Sequence.DialFail( false, true );
				Target.RunActions( action );
				Target.OnButtLock = false;
			}
			var action2 = Sequence.New();
			action2 = action2 + Sequence.DialFail( false, true );
			RunActions( action2 );
		}
	}

	public int Chev9Spec( int chev )
	{
		if ( !Outbound && DialledAddress.Count != 10 ) return chev;
		if ( chev == 4 ) chev = 8;
		else if ( chev == 5 ) chev = 9;
		else if ( chev == 6 ) chev = 4;
		else if ( chev == 8 ) chev = 5;
		else if ( chev == 9 ) chev = 6;
		return chev;
	}

	//################# Wire output with chevrons by AlexALX
	public void SetChevrons( int chev, int set, bool chevs = false )
	{
		if ( WireChevrons == null ) return;
		if ( Chev9Special && !chevs )
			chev = Chev9Spec( chev );
		if ( chev > 0 )
		{
			if ( chevs )
			{
				for ( var i = 1; i <= chev; i++ )
					WireChevrons[i] = set;
			}
			else
				WireChevrons[chev] = set;
		}
		else
		{
			for ( var i = 1; i <= 9; i++ )
				WireChevrons[i] = set;
		}
		var ch = WireChevrons;
		SetWire( "Chevrons", $"{ch[1]}{ch[2]}{ch[3]}{ch[4]}{ch[5]}{ch[6]}{ch[7]}{ch[8]}{ch[9]}" );
	}

	// ENT.ScrAddress = "H5C?W#3E*"; ENT.ScrSymCnt = {3,8}; -- fields (see StargateBaseInit)

	//################# Set shutdown status by AlexALX
	public void SetShutdown( bool b )
	{
		Shutingdown = b;
	}

	//################# Get shutdown status by AlexALX
	public bool IsShutdown()
	{
		return Shutingdown;
	}

	public bool IsSelfDial()
	{
		var a = DialledAddress;
		var address = GetGateAddress();
		string A( int i ) => i <= a.Count ? a[i - 1] : "";
		if ( DialledAddress.Count == 8 && Find( address, A( 1 ) ) && Find( address, A( 2 ) ) && Find( address, A( 3 ) ) && Find( address, A( 4 ) ) && Find( address, A( 5 ) ) && Find( address, A( 6 ) ) )
		{
			return true;
		}
		return false;
	}

	public virtual void DialFailSound()
	{
		if ( !IsValid( this ) || Sounds == null ) return;
		if ( Sounds.TryGetValue( "Fail_NC", out var nc ) && GetWire( "Chevron", 0, true ) == 0 )
			EmitSound( nc, 90, math.random( 90, 92 ) );
		else
			EmitSound( Sounds["Fail"], 90, math.random( 95, 105 ) );
	}
}
