using System;
using System.Collections.Generic;
using System.Globalization;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Supergate;

/*
	Stargate SENT for GarrysMod10
	Copyright (C) 2007  aVoN,Assassin21, Madman07s

	This program is free software: you can redistribute it and/or modify
	it under the terms of the GNU General Public License as published by
	the Free Software Foundation, either version 3 of the License, or
	(at your option) any later version.

	This program is distributed in the hope that it will be useful,
	but WITHOUT ANY WARRANTY; without even the implied warranty of
	MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
	GNU General Public License for more details.

	You should have received a copy of the GNU General Public License
	along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

/// <summary>lua/entities/stargate_supergate/init.lua (server side of the Supergate). See <see cref="StargateSupergate"/> in StargateSupergateShared.cs.</summary>
public partial class StargateSupergate
{
	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end
	//################# Include
	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua"); include("modules/dialling.lua");

	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// Sounds
	/// <summary>ENT.Sounds of init.lua (stored on the gate by <see cref="Initialize"/>, before the base runs).</summary>
	static Dictionary<string, string> SoundsTable() => new()
	{
		["Dial"] = Sound( "stargate/supergate/supergate.wav" ),
		["Ring"] = Sound( "stargate/gate_roll.mp3" ),
		["Open"] = Sound( "stargate/sg1/open.mp3" ),
		["Travel"] = Sound( "stargate/gate_travel.mp3" ),
		["Close"] = Sound( "stargate/gate_close.mp3" ),
		["ChevronDHD"] = Sound( "stargate/chevron_dhd.mp3" ),
		["Inbound"] = Sound( "stargate/chevron_incoming.mp3" ),
		["Lock"] = Sound( "stargate/chevron_lock.mp3" ),
		["LockDHD"] = Sound( "stargate/chevron_lock_dhd.mp3" ),
		["Fail"] = Sound( "stargate/dial_fail.mp3" ),
	};

	//################# SENT CODE ###############

	/// <summary>self.Segments / self.EffectSegments</summary>
	public List<Entity> Segments = new(), EffectSegments = new();

	/// <summary>self.ActiveSound (set by GateSound)</summary>
	public CSoundPatch? ActiveSound;

	protected override StargateSequence NewSequenceTable() => new SupergateSequence( this );

	//################# Init @aVoN,Assassin21
	public override void Initialize()
	{
		Sounds = SoundsTable();
		base.Initialize(); // BaseClass Initialize call

		util.PrecacheModel( "models/Iziraider/supergate/segment.mdl" );
		util.PrecacheModel( "models/Iziraider/supergate/electric.mdl" );
		SetModel( "models/Iziraider/supergate/circle.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetColor( Color( 0, 0, 0, 0 ) );
		DeriveIgnoreParent = true;
		SetRenderMode( RENDERMODE_TRANSALPHA );
		Segments = new();
		EffectSegments = new();

		Entity? block;
		var radius = 2375;
		double x;
		double y;
		var i = 0;
		Entity? effblock;

		timer.Create( "Spawning" + EntIndex(), 0.1, 72, () =>
		{
			var ent = this;
			var ang = GetAngles();
			var forw = GetForward();
			var rig = GetRight();
			var up = GetUp();
			var pos = GetPos();

			x = math.sin( math.rad( i * 5 ) ) * radius;
			y = math.cos( math.rad( i * 5 ) ) * radius;

			block = ents.Create( "prop_dynamic" );
			block.SetAngles( ang + Angle( 0, 0, 5 * i ) );
			block.SetPos( pos + forw * 10 + up * y + rig * x );
			block.SetModel( "models/Iziraider/supergate/segment.mdl" );
			block.Spawn();
			block.Activate();
			block.SetParent( ent );
			block.SetDerive( ent );
			if ( i != 0 )
			{
				block.SetColor( ent.Segments[0].GetColor() );
			}
			//block.CAP_NotSave = true;

			var ed = new EffectData();
			ed.SetEntity( block );
			util.Effect( "old_propspawn", ed, true, true );
			ent.Segments.Add( block );

			effblock = ents.Create( "prop_dynamic" );
			effblock.SetAngles( ang + Angle( 0, 0, i * 5 - 2.5 ) );
			effblock.SetPos( pos + forw * 10 );
			effblock.SetModel( "models/Iziraider/supergate/electric.mdl" );
			effblock.SetColor( Color( 255, 255, 255, 0 ) );
			effblock.SetRenderMode( RENDERMODE_TRANSALPHA );
			effblock.Spawn();
			effblock.Activate();
			effblock.SetParent( ent );
			//effblock.CAP_NotSave = true;

			EffectSegments.Add( effblock );
			i = i + 1;
		} );
	}

	//#################  Called when stargate_group_system changed
	public override void ChangeSystemType( bool groupsystem, bool reload = false )
	{
		GateWireInputs( groupsystem );
		GateWireOutputs( groupsystem );
		SetWire( "Dialing Mode", -1 );
		WireCharters = "A-Z0-9@#!";
		if ( reload )
		{
			StarGate.ReloadSystem( groupsystem );
		}
	}

	public override void GateWireInputs( bool groupsystem )
	{
		CreateWireInputs( "Dial Address", "Dial String [STRING]", "Dial Mode", "Start String Dial", "Close", "Disable Autoclose", "Transmit [STRING]", "Disable Menu", "Event Horizon Color [VECTOR]" );
	}

	public override void GateWireOutputs( bool groupsystem )
	{
		CreateWireOutputs( "Active", "Open", "Inbound", "Dialing Address [STRING]", "Dialing Mode", "Active Segment", "Received [STRING]" );
	}

	//################# @Madman07, Assassin21
	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		return SpawnFunctionAt( p.GetPos(), p.GetAngles() );
	}

	/// <summary>The body of SpawnFunction after the position and the angles of the player are known (the host spawns a gate without a player through it).</summary>
	public static StargateSupergate SpawnFunctionAt( Vec3 pos, Ang pAngles, IGameEntity? backing = null )
	{
		var ent = backing == null ? (StargateSupergate)ents.Create( "stargate_supergate" ) : GmodWorld.Current.Attach<StargateSupergate>( "stargate_supergate", backing ); // the engine entity of a spawned device stands for the scripted one
		if ( backing == null ) ent.SetPos( pos );
		if ( backing != null ) ent.SpawnAngles = new Ang( 0, 0, 0 ); // children are made at the identity pose and rotated with the parent afterwards
		ent.Spawn();
		ent.Activate();
		ent.SpawnAngles = null;
		if ( backing == null ) ent.SetAngles( pAngles + Angle( 0, 180, 0 ) ); // the pose of an attached gate is its engine entity's
		ent.SetWire( "Dialing Mode", -1 );
		return ent;
	}

	//##################@Madman07,Assassin21
	public override void OnRemove()
	{
		StopActions();
		DisActivateLights( true );
		RemoveGateFromList();

		if ( timer.Exists( "LowPriorityThink" + EntIndex() ) ) timer.Remove( "LowPriorityThink" + EntIndex() );
		if ( timer.Exists( "ConvarsThink" + EntIndex() ) ) timer.Remove( "ConvarsThink" + EntIndex() );
		if ( timer.Exists( "Spawning" + EntIndex() ) ) timer.Destroy( "Spawning" + EntIndex() );

		for ( var i = 1; i <= 72; i++ )
		{
			if ( Segments.Count > 0 && IsValid( Segments[0] ) )
			{
				var ent = Segments[0];
				Segments.RemoveAt( 0 );
				ent.Remove();
			}
		}
		if ( Target != null )
		{
			if ( Target.IsValid() && Target.IsOpen == true )
			{
				Target.Close();
			}
		}
		Remove();
	}

	///###################Instant Dial light for EH jumping @Assassin21
	public override void InstantLightUp()
	{
		for ( var i = 1; i <= 72; i++ )
		{
			Fade( EffectSegments[i - 1], true );
		}
	}

	//################# Overwrite base code, we dont want flicker
	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		// WormholeJump call is in gate_nuke
	}

	//################# @Madman07,Assassin21 Light Effect
	public void LightUp( double Tick )
	{
		var i = 1;
		var ent = this;

		timer.Create( "Effects" + ent.EntIndex(), Tick, 72, () =>
		{
			if ( IsValid( ent ) )
			{
				Fade( EffectSegments[i - 1], true );
				SetWire( "Active Segment", i );

				var pos = Segments[i - 1].GetPos();
				var e = Segments[i - 1];

				timer.Create( "Zaping" + e.EntIndex() + math.Rand( 0, 100 ).ToString( CultureInfo.InvariantCulture ), 0.07, 5, () =>
				{
					// hmm, i decreased them as spawn effect is also nice and les laggy

					var fx3 = new EffectData();
					fx3.SetStart( pos );
					fx3.SetOrigin( pos );
					fx3.SetScale( 50 );
					fx3.SetMagnitude( 50 );
					fx3.SetEntity( e );
					util.Effect( "TeslaHitBoxes", fx3 );
				} );
				/*
				local ed = EffectData()
					ed:SetEntity(e)
				util.Effect( "old_propspawn", ed, true, true )
				*/
				i = i + 1;
			}
		} );
	}

	//################# Segments Fadding @Madman07
	public void Fade( Entity segment, bool tofull )
	{
		if ( tofull )
		{
			segment["direction"] = 16.0;
			segment["alpha"] = 0.0;
		}
		else
		{
			segment["direction"] = -16.0;
			segment["alpha"] = 255.0;
		}
		var color = Segments[0].GetColor();
		timer.Create( "FadeSegmentss" + segment.EntIndex(), 0.001, 16, () =>
		{
			if ( IsValid( segment ) )
			{
				var alpha = (double)segment["alpha"]! + (double)segment["direction"]!;
				segment["alpha"] = alpha;
				if ( !tofull && alpha < 17 ) { alpha = 0; segment["alpha"] = alpha; }
				if ( tofull && alpha > 237 ) { alpha = 255; segment["alpha"] = alpha; }
				color = color with { A = alpha }; // color.a = segment.alpha
				segment.SetColor( color );
			}
		} );
	}

	//################# @Madman07,Assassin21 Light Effect
	//Madman, do NOT remove this, your fix failed
	//next time you chang this, check if it works ingame, before upload
	public void LightUps( double Tick )
	{
		var i = 1;
		var ent = this;

		timer.Create( "Effectss" + ent.EntIndex(), Tick, 72, () =>
		{
			if ( !IsValid( ent ) ) return;
			Fades( EffectSegments[i - 1], true );
			SetWire( "Active Segment", i );

			var pos = Segments[i - 1].GetPos();
			var e = Segments[i - 1];

			timer.Create( "Zappings" + e.EntIndex() + math.Rand( 0, 100 ).ToString( CultureInfo.InvariantCulture ), 0.07, 5, () =>
			{
				if ( !IsValid( e ) ) return;
				// hmm, i decreased them as spawn effect is also nice and les laggy

				var fx3 = new EffectData();
				fx3.SetStart( pos );
				fx3.SetOrigin( pos );
				fx3.SetScale( 50 );
				fx3.SetMagnitude( 50 );
				fx3.SetEntity( e );
				util.Effect( "TeslaHitBoxes", fx3 );
			} );
			/*
			local ed = EffectData()
				ed:SetEntity(e)
			util.Effect( "old_propspawn", ed, true, true )
			*/
			i = i + 1;
		} );
	}

	//################# Segments Fadding @Madman07
	public void Fades( Entity segment, bool tofull )
	{
		if ( tofull )
		{
			segment["direction"] = 16.0;
			segment["alpha"] = 0.0;
		}
		else
		{
			segment["direction"] = -16.0;
			segment["alpha"] = 255.0;
		}
		var color = Segments[0].GetColor();
		timer.Create( "FadeSegmentss" + segment.EntIndex(), 0.001, 13, () =>
		{
			if ( IsValid( segment ) )
			{
				var alpha = (double)segment["alpha"]! + (double)segment["direction"]!;
				segment["alpha"] = alpha;
				if ( !tofull && alpha < 17 ) { alpha = 0; segment["alpha"] = alpha; }
				if ( tofull && alpha > 237 ) { alpha = 255; segment["alpha"] = alpha; }
				color = color with { A = alpha }; // color.a = segment.alpha
				segment.SetColor( color );
			}
		} );
	}

	//################# Sound @LLapp, Assassin21
	public void GateSound()
	{
		util.PrecacheSound( Sounds["Dial"] ); // self.ActiveSound = util.PrecacheSound(self.Sounds.Dial); (overwritten at once)
		ActiveSound = CreateSound( this, Sound( Sounds["Dial"] ) );
		ActiveSound.Play();
		//self.ActiveSound:ChangeVolume(100);
	}

	public override void OnEventHorizonType( IGateEventHorizon eh_, bool reset, string type, EventHorizonType? Data )
	{
		if ( reset ) return;
		var eh = (Entity)eh_;
		eh.SetPos( eh.GetPos() - eh.GetUp() * 2375 );
	}

	//################# @Madman07 Disactivate Light Effect
	public override void DisActivateLights( bool instant = false, bool fail = false )
	{
		if ( !Active && !fail ) return;
		timer.Destroy( "Effectss" + EntIndex() );
		timer.Destroy( "Effects" + EntIndex() );
		timer.Destroy( "FadeSegmentss" + EntIndex() );
		for ( var i = 1; i <= 72; i++ )
		{
			var seg = i <= Segments.Count ? Segments[i - 1] : null;
			var effseg = i <= EffectSegments.Count ? EffectSegments[i - 1] : null;
			if ( IsValid( this ) && IsValid( seg ) ) // because i will use same funciton in some other place
			{
				SetNetworkedBool( "chevron" + i, false );
			}
			if ( IsValid( seg ) ) // because i will use same funciton in some other place
			{
				var ent = seg!.EntIndex();
				if ( timer.Exists( "Zapping" + ent ) ) timer.Destroy( "Zapping" + ent );
				//if timer.Exists("Effects") then timer.Destroy("Effects"); end

				// we want to fade out or just remove whole gate?
				if ( instant )
				{
					if ( IsValid( effseg ) ) effseg!.Remove();
				}
				else
				{
					if ( IsValid( effseg ) ) Fade( effseg!, false );
				}
			}
		}
		SetWire( "Active Segment", 0 );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass("stargate_supergate", StarGate.CAP_GmodDuplicator, "Data") end
	// (GAP: the duplicator class registration is the engine's; the translated gate stores no SaveVars of its own beyond the base)
}
