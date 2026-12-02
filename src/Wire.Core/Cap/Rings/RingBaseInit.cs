using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Rings;

/// <summary>
/// lua/entities/ring_base/init.lua (ENT of the server). Function names, order, constants and flow are those of the Lua; `self.Entity` is
/// `this` (a scripted entity has no separate entity object).
/// </summary>
public abstract partial class RingBase
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end
	// (the module check is the host's: the classes are only registered when the "extra" module is on)
	const double base_size = 100; // the size of the ring tube

	// stuff in here cannnot be teleported
	static readonly HashSet<string> protected_entities = new()
	{
		"ramp",
		"func_door",
		"func_door_rotating",
		"func_movelinear",
		"func_rot_button",
		"func_rotating",
		"func_detail",
		"func_brush",
		"prop_door_rotating",
		// ring_* and stargate_* protected too
	};

	/// <summary>local playersonly = CreateConVar( "rings_players_only", "0" )</summary>
	static ConVar playersonly => CreateConVar( "rings_players_only", "0" );

	// AddCSLuaFile( "cl_init.lua" ) / AddCSLuaFile( "shared.lua" ) / include('shared.lua'): shared.lua is RingBaseShared.cs

	// ---- self.* members of the ENT table ----
	public readonly Dictionary<int, RingRing> Rings = new();
	public Vec3 EndPos;
	public int Ready;
	/// <summary>self.Other: null is the NULL entity.</summary>
	public RingBase? Other;
	public bool Master;
	public bool Effect;
	public HashSet<Entity> Ents = new();
	public double WaitTime;
	public double WireRange;
	public string? Address;
	public bool Laser;
	public bool Anims;
	public HashSet<string> Disallowed = new();
	public Entity? LaserBeam;
	/// <summary>self.Ramp (CartersRampsRing).</summary>
	public Entity? Ramp;
	/// <summary>self.Duplicator table of the duplicator modifier.</summary>
	public Dictionary<string, object?>? Duplicator;
	/// <summary>self.RingBase.SetRange = range (ring_panel DoCallback).</summary>
	public object? SetRange;

	RingRing? RingAt( int i ) => Rings.TryGetValue( i, out var r ) ? r : null;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		util.PrecacheModel( RingModel ); // prevent gmod freeze on ori ring activation

		Rings.Clear();

		EndPos = new Vec3( 0, 0, 0 );
		Ready = 0;
		Other = this;
		Master = false;
		Busy = false;
		Ents = new();
		Effect = false;
		WaitTime = 0;
		WireRange = 1024;
		SetUseType( SIMPLE_USE );
		Address = null;
		Laser = false;
		Anims = false;

		Disallowed = new();
		foreach ( var v in StarGateCfg.TrimExplode( StarGateCfg.Get( "ring", "classnames", "" ), "," ) )
		{
			Disallowed.Add( v.ToLowerInvariant() );
		}

		// Wire support to the ring base using stargate lib - @aVoN
		CreateWireInputs( "Dial Closest", "Dial Address [STRING]", "Set Range", "UnUsable" );
		CreateWireOutputs( "Usable", "Active" );
	}

	public override void KeyValue( string key, string value )
	{
		if ( key == "name" )
		{
			Address = value;
			SetNetworkedString( "address", value );
		}
	}

	//################# Stops rings if you remove the dialling ring-transporter while it was dialling @aVoN
	public override void OnRemove()
	{
		if ( IsValid( Other ) && Other!.Busy )
		{
			Other.Other = null;
			if ( IsValid( Other ) )
			{
				Other.ReadyChecks();
			}
		}
		if ( Laser )
		{
			Laser = false;
			if ( IsValid( LaserBeam ) )
			{
				LaserBeam!.Remove();
			}
		}
	}

	public bool CAP_CanModify( Entity? ply )
	{
		if ( !IsValid( ply ) ) return false;
		var allowed = true;
		if ( hook.Call( "StarGate.Player.CanModify.Ring", ply, this ) is false ) // hook.Call(name,GAMEMODE,ply,self.Entity): the shim's hook.Call has no gamemode argument
		{
			allowed = false;
		}
		else if ( GateSpawnerProtected )
		{
			var a = hook.Call( "StarGate.Player.CanModifyProtected.Ring", ply, this ); // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)
			if ( a == null ) allowed = ply!.IsAdmin() || game.SinglePlayer();
			else allowed = a is not false;
		}
		return allowed;
	}

	public override void Use( Entity? ply )
	{
		//if self.Address then return end -- Allow address changing!
		if ( !CAP_CanModify( ply ) ) return;
		umsg.Start( "RingTransporterShowNameWindowCap", ply );
		umsg.Entity( this );
		umsg.End();
		ply!["RingNameEnt"] = this;
	}

	static string Digits( string s ) => Regex.Replace( s, "[^0-9]", "" );

	/// <summary>function RingsNamingCallback(ply,cmd,args)</summary>
	public static void RingsNamingCallback( Entity ply, string cmd, string[] args )
	{
		if ( ply["RingNameEnt"] is RingBase ringNameEnt && ringNameEnt.IsValid() )
		{
			if ( !ringNameEnt.CAP_CanModify( ply ) ) return;
			if ( args.Length > 0 )
			{
				var adr = Digits( args[0] );
				// No multiple rings please!
				foreach ( var v in ents.FindByClass( "ring_base_*" ) )
				{
					if ( v is RingBase rb && rb.Address == adr && v != ringNameEnt )
					{
						ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"ring_error\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
						return;
					}
				}
				ringNameEnt.Address = adr;
				ringNameEnt.SetNetworkedString( "address", adr );
				ringNameEnt.SetEntityModifier( "Address", adr );
			}
			ply["RingNameEnt"] = null;
		}
	}

	public void SetRingAddress( string address )
	{
		if ( !IsValid( this ) ) return;
		var adr = Digits( address );
		// No multiple rings please!
		foreach ( var v in ents.FindByClass( "ring_base_*" ) )
		{
			if ( v is RingBase rb && rb.Address == adr && v != this )
			{
				return;
			}
		}
		Address = adr;
		SetNetworkedString( "address", adr );
		SetEntityModifier( "Address", adr );
	}

	public void ReportReachedPos( Entity ent ) // this'll be called when a ring gets to its position
	{
		Ready = Ready + 1;
	}

	/// <summary>ENT:FindNearest(address): the ring base, this one when none is found (address ""), null stands for false.</summary>
	public RingBase? FindNearest( string? address )
	{
		if ( address == "" || address == null )
		{
			double dist = -1;
			var nEnt = this;
			var rings = ents.FindByClass( "ring_base_*" );
			foreach ( var ent in rings )
			{
				if ( ent != this && ent is RingBase rb && rb.IsRings && !rb.Busy && rb.Laser == false )
				{
					var nDist = ( GetPos() - ent.GetPos() ).Length;
					if ( nDist < dist || dist < 0 )
					{
						dist = nDist;
						nEnt = rb;
					}
				}
			}
			return nEnt;
		}
		else
		{
			var rings = ents.FindByClass( "ring_base_*" );
			foreach ( var ent in rings )
			{
				if ( ent is RingBase rb && rb.IsRings && rb.Address == address && !rb.Busy && rb.Laser == false )
				{
					return rb;
				}
			}
			return null;
		}
	}

	static void CheckedEntRemove( Entity? ent )
	{
		if ( IsValid( ent ) )
		{
			ent!.Remove();
		}
	}

	public void ReturnRings()
	{
		EmitSound( "tech/ring_transporter3.wav", 100, 100 );
		var times = new[] { 0.2, 0.7, 1.0, 1.2, 1.4 };
		foreach ( var (k, v) in Rings )
		{
			timer.Simple( times[k - 1], () => { if ( IsValid( v ) ) v.ReturnPos(); } );
			timer.Simple( 3, () => CheckedEntRemove( v ) );
		}
		timer.Simple( 3, () =>
		{
			if ( IsValid( this ) )
			{
				Busy = false;
				SetWire( "Active", false );
				Anim( true );
			}
		} );
		Ents = new();
	}

	//################# Get's an entities bone's for suckup (taken from my teleportation module) @aVoN
	public List<PhysObj> GetBones( Entity e )
	{
		// And as well, get the bones of an object
		var bones = new List<PhysObj>();
		if ( e.IsVehicle() || e.GetClass() == "prop_ragdoll" )
		{
			for ( var i = 0; i <= e.GetPhysicsObjectCount() - 1; i++ )
			{
				var bone = e.GetPhysicsObjectNum( i );
				if ( bone != null && bone.IsValid() )
				{
					bones.Add( bone );
				}
			}
		}
		return bones;
	}

	/// <summary>The trace filter of DoTeleport / DoRings: {self.Entity, self.Rings[1..5], ...} plus all players.</summary>
	List<Entity> RingFilter( Entity? extra )
	{
		var filter = new List<Entity> { this };
		for ( var i = 1; i <= 5; i++ ) if ( RingAt( i ) is { } r ) filter.Add( r );
		if ( extra != null ) filter.Add( extra );
		filter.AddRange( player.GetAll() );
		return filter;
	}

	public void DoTeleport()
	{
		var entz = ents.FindInSphere( LocalToWorld( EndPos ), 80 );
		foreach ( var ent in entz )
		{
			// stargate_* and ring_* protect by AlexALX
			// fixed by mad
			// No, by AlexALX ;) xD
			var @class = ent.GetClass();
			if ( !Disallowed.Contains( @class ) && !@class.Contains( "stargate_" ) && !@class.Contains( "ring_" ) && !protected_entities.Contains( @class ) && !ent.IsWorld() && !Other!.Ents.Contains( ent ) && !Ents.Contains( ent ) && !ent.NotTeleportable && !( ent.GetParent()?.IsValid() ?? false ) && !ent.GateSpawnerProtected )
			{
				if ( playersonly.GetBool() && !ent.IsPlayer() ) { }
				else
				{
					if ( ent.GetPhysicsObject() is { } entPhys && entPhys.IsValid() )
					{
						Ents.Add( ent );
						var allow = hook.Call( "StarGate.Rings.TeleportEnt", ent, this ); // hook.Call(name,nil,ent,self): the shim's hook.Call has no gamemode argument
						if ( allow is false ) continue;
						if ( constraint.HasConstraints( ent ) )
						{
							var entities = StarGate.GetConstrainedEnts( ent, 2 );
							var cont = false;
							if ( entities != null )
							{
								foreach ( var b in entities )
								{
									if ( b.IsWorld() )
									{
										cont = true;
										break;
									}
								}
							}
							if ( cont ) continue;
						}
						var offset = ent.GetPos() - LocalToWorld( EndPos );
						var destination = Other!.LocalToWorld( Other.EndPos ) + offset;

						// Fix for stuck in ground/ramps by AlexALX
						var trace = new Trace();
						trace.start = destination;
						trace.endpos = destination + new Vec3( 0, 0, -5 );
						trace.filter = RingFilter( ent );
						var traceRes = util.TraceLine( trace );

						if ( traceRes.Hit )
						{
							destination = traceRes.HitPos + new Vec3( 0, 0, 4 );
						}

						// ragdoll fix by AlexALX
						var Bones = GetBones( ent );
						foreach ( var bone in Bones )
						{
							if ( bone.IsValid() )
							{
								var bone_offset = bone.GetPos() - LocalToWorld( EndPos );
								var bone_destination = Other!.LocalToWorld( Other.EndPos ) + bone_offset;

								var trace2 = new Trace();
								trace2.start = bone_destination;
								trace2.endpos = bone_destination + new Vec3( 0, 0, -5 );
								trace2.filter = RingFilter( ent );
								var traceRes2 = util.TraceLine( trace2 );

								if ( traceRes2.Hit )
								{
									bone_destination = traceRes2.HitPos + new Vec3( 0, 0, 10 );
								}

								bone.SetPos( bone_destination );
								bone.ApplyForceCenter( new Vec3( 0, 0, 0 ) );
							}
						}
						if ( ent.GetClass() == "player" )
						{
							ent["__PreviousMoveType"] = ent["__PreviousMoveType"] ?? ent.GetMoveType();
							ent.SetMoveType( MOVETYPE_NOCLIP ); // Needed, or person dont get teleported correctly
							timer.Simple( 0,
								() =>
								{
									if ( IsValid( ent ) )
									{
										ent.SetMoveType( ent["__PreviousMoveType"] as int? ?? 2 );
										ent["__PreviousMoveType"] = null;
									}
								}
							);
						}
						ent.SetPos( destination );
						if ( ent.GetClass() == "player" )
						{
							umsg.Start( "RingTransporterTele", ent );
							umsg.Bool( false );
							umsg.End();
						}
					}
				}
			}
		}
		// let's have a delay before returning the rings
		timer.Simple( 0.1, () => { if ( IsValid( this ) ) ReturnRings(); } );
		Ready = 0;
	}

	public void ReadyChecks()
	{
		if ( IsValid( this ) )
		{
			// Receiving end is not valid anymore - Retreive the rings!
			if ( !IsValid( Other ) )
			{
				if ( Ready == 5 )
				{
					timer.Simple( 0.3, () => { if ( IsValid( this ) ) ReturnRings(); } );
					return;
				}
				timer.Simple( 0.2, () => { if ( IsValid( this ) ) ReadyChecks(); } );
				return;
			}
			if ( Other!.Ready == 5 && Ready == 5 )
			{
				timer.Simple( 0.3, () => { if ( IsValid( this ) ) DoTeleport(); } );
				timer.Simple( 0.3, () => { if ( IsValid( Other ) ) Other!.DoTeleport(); } );

				var entz = constraint.GetAllConstrainedEntities( this );
				foreach ( var ent in entz )
				{
					Ents.Add( ent );
				}

				var entz2 = constraint.GetAllConstrainedEntities( Other );
				foreach ( var ent in entz2 )
				{
					Other.Ents.Add( ent );
				}
				var effectdata = new EffectData();
				effectdata.Origin = LocalToWorld( EndPos );
				effectdata.Magnitude = 1;
				util.Effect( "transportcore", effectdata );

				var effectdata2 = new EffectData();
				effectdata2.Origin = Other.LocalToWorld( Other.EndPos );
				effectdata2.Magnitude = 1;
				util.Effect( "transportcore", effectdata2 );

				if ( Other.GetClass() == "ring_base_ori" )
				{
					for ( var i = 1; i <= 5; i++ )
					{
						Other.Rings[i].ChangeMaterial();
					}
				}
				if ( GetClass() == "ring_base_ori" )
				{
					for ( var i = 1; i <= 5; i++ )
					{
						Rings[i].ChangeMaterial();
					}
				}


				var entz3 = ents.FindInSphere( LocalToWorld( EndPos ), 80 );
				foreach ( var ent in entz3 )
				{
					if ( ent.GetClass() == "player" )
					{
						umsg.Start( "RingTransporterTele", ent );
						umsg.Bool( true );
						umsg.End();
					}
				}
			}
			else
			{
				if ( WaitTime < CurTime() )
				{
					ReturnRings();
					if ( IsValid( Other ) )
					{
						Other!.ReturnRings();
					}
					return;
				}
				timer.Simple( 0.2, () => { if ( IsValid( this ) ) ReadyChecks(); } ); // and again and again and again and *
			}
		}
	}

	public void DoRings()
	{
		Busy = true;
		EmitSound( "tech/ring_transporter2.wav", 100, 100 );
		Anim( false );

		var dir = 1;
		// Addtion by aVoN: Use "FindRange" everytime we are facing down and the angle is below 45° (pi/4)
		if ( GetUp().Dot( new Vec3( 0, 0, -1 ) ) > 1 / Math.Sqrt( 2 ) )
		{
			//self.SetRange = 1024;
			dir = -1;
		}

		for ( var i = 1; i <= 5; i++ )
		{
			var ring = (RingRing)ents.Create( "ring_ring" );
			Rings[i] = ring;
			ring.GateSpawnerSpawned = GateSpawnerSpawned;
			ring.SetModel( RingModel );
			if ( dir == -1 )
			{
				ring.SetPos( GetPos() - GetUp() * 15 );
			}
			else
			{
				ring.SetPos( GetPos() );
			}
			ring.Dir = dir;
			ring.SetAngles( GetAngles() );
			ring.SetParent( this );
			ring.SetColor( GetColor() );
			ring.SetMaterial( GetMaterial() );
			ring.Spawn();
			ring.Activate();
			constraint.NoCollide( ring, this, 0, 0 );
			DeleteOnRemove( ring );
		}

		foreach ( var (k, v) in Rings )
		{
			if ( IsValid( v ) )
			{
				foreach ( var (k2, v2) in Rings )
				{
					if ( IsValid( v2 ) )
					{
						constraint.NoCollide( v, v2, 0, 0 );
					}
				}
				if ( IsValid( Ramp ) )
				{
					constraint.NoCollide( v, Ramp!, 0, 0 );
				}
				constraint.NoCollide( v, game.GetWorld(), 0, 0 );
				var entz = constraint.GetAllConstrainedEntities( this );
				foreach ( var ent in entz )
				{
					constraint.NoCollide( v, ent, 0, 0 );
				}
			}
		}

		var num = 20;

		Ready = 0;
		// find the end position
		var trace = new Trace();
		// Instead of using a mask to avoid "stuff in the ring's way", Catdaemon, I start the traceline a bit later
		trace.start = GetPos() + GetUp() * 110;
		trace.endpos = GetPos() + GetUp() * WireRange;
		trace.filter = RingFilter( null ).FindAll( e => e != this || true );
		//trace.mask=MASK_NPCWORLDSTATIC -- Disabled by avon - it fucking sucks!
		var traceRes = util.TraceLine( trace );
		// move the rings and set the teleport position
		var hitDist = ( traceRes.HitPos - GetPos() ).Length;
		if ( ( traceRes.HitWorld || hitDist < 999 && hitDist > 100 ) && dir == -1 )
		{
			var times = new[] { 3.6, 3.5, 3.0, 2.5, 2.0 };
			foreach ( var (k, v) in Rings )
			{
				var pos = traceRes.HitPos - ( GetUp() * 110 ) + ( GetUp() * num ) * ( k - OriFix );
				timer.Simple( times[k - 1], () => { if ( IsValid( v ) ) v.GotoPos( WorldToLocal( pos ) ); } );
			}
			var pos2 = traceRes.HitPos - ( GetUp() * 50 );
			EndPos = WorldToLocal( pos2 );
		}
		else
		{
			var times = new[] { 3.7, 3.5, 3.0, 2.5, 2.0 };
			foreach ( var (k, v) in Rings )
			{
				var pos = GetPos() + ( GetUp() * num ) * ( k + OriFix );
				timer.Simple( times[k - 1], () => { if ( IsValid( v ) ) v.GotoPos( WorldToLocal( pos ) ); } );
			}
			var pos2 = GetPos() + ( GetUp() * 50 ) + ( GetUp() * OriFix * 25 );
			EndPos = WorldToLocal( pos2 );
		}
		SetWire( "Active", true );
	}

	public void StartSequence( string address )
	{
		WaitTime = CurTime() + 10;
		// find another ring transporter
		var nearest = FindNearest( address );
		if ( nearest == null || nearest.Busy )
		{
			EmitSound( "common/warning.wav", 100, 70 );
			return;
		}
		if ( nearest == this ) return; // don't want to teleport to ourselves now do we
		Other = nearest;
		//self.Other.SetRange=self.SetRange
		Master = true;
		nearest.Other = this;
		nearest.Master = false;
		ReadyChecks(); // go to the next stage

		// set their rings going
		DoRings();
		Other.DoRings();
	}

	// #############################################################
	// Wire port, first done by Meeces, implemented by Catdaemon, and now rewritten by aVoN
	// #############################################################



	// ################### This uses my Wire class @aVoN
	public override bool Think()
	{
		SetWire( "Usable", !Busy );

		if ( Anims )
		{
			NextThink( CurTime() );
			return true;
		}
		return false;
	}

	// ################### Slightly improved wireinput version @aVoN
	public override void TriggerInput( string name, object? value )
	{
		var b = util.tobool( value );
		if ( name == "Dial Closest" )
		{
			if ( b && !Busy )
			{
				Dial( "" );
			}
		}
		else if ( name == "Dial Address" )
		{
			if ( !Busy && !( value is string s0 && s0 == "" ) )
			{
				Dial( value?.ToString() ?? "" );
			}
		}
		else if ( name == "Set Range" )
		{
			if ( b && !Busy )
			{
				WireRange = Convert.ToDouble( value );
			}
		}
		else if ( name == "UnUsable" )
		{
			Busy = b;
			SetNWBool( "Busy", b );
		}
	}

	//################# Dials @aVoN
	public void Dial( string address )
	{
		if ( Busy ) return;
		if ( address != "" )
		{
			var adr = Digits( address );
			if ( adr != "" )
			{
				StartSequence( adr );
			}
			else
			{
				StartSequence( " " ); // fail
			}
		}
		else
		{
			StartSequence( address );
		}
	}

	// Easter Egg ;]

	public void StopLaser()
	{
		Laser = false;
		Busy = false;
		if ( IsValid( LaserBeam ) ) LaserBeam!.Remove();
	}

	public void StartLaser()
	{

		Busy = true;
		Laser = true;

		var energyBeam = (EnergyLaser)ents.Create( "energy_laser" );
		energyBeam.OwnerField = this;
		energyBeam.SetPos( StarGate.GetEntityCentre( this )!.Value );
		energyBeam.Spawn();
		energyBeam.Activate();
		energyBeam.SetOwner( this );
		energyBeam.Setup( this, "ONeill", true );
		LaserBeam = energyBeam;

		var ringbaseshutdown = this; // Haha, i have to make some limits ;p
		timer.Create( EntIndex() + "LaserBeam", 30, 1, () =>
		{
			if ( IsValid( ringbaseshutdown ) ) ringbaseshutdown.StopLaser();
		} );

	}

	// ################### This function originally has been added to the ring_panel. But my "ring caller" swep sets Player.RingDialEnt to the actual ring_base rather than the ring_panel entity so we need it here again to avoid lua errors @aVoN
	public void DoCallback( object? range, string address )
	{
		int? ranger = null;
		if ( range is "1" )
		{
			ranger = 1024;
		}
		if ( !Busy )
		{
			//self.SetRange = tonumber(ranger or 50);
			Dial( address );
		}
	}

	//##################################
	//#### Duplicator Entity Modifiers (for the rings)
	//##################################

	//################# Sets a new value to one modifier @aVoN
	public void SetEntityModifier( string k, object? v )
	{
		Duplicator ??= new();
		Duplicator[k] = v;
		duplicator.StoreEntityModifier( this, "RingBase", Duplicator );
	}

	// FIXME: Maybe a recode? The PostEntityPaste etc functions are already used by Wire/RD2 so I do not want to override them.
	public static void DuplicatorEntityModifier( Entity? _, Entity e, object? data )
	{
		if ( data is Dictionary<string, object?> d )
		{
			foreach ( var (k, v) in new List<KeyValuePair<string, object?>>( d ) )
			{
				if ( k == "Address" )
				{
					var allow = true;
					foreach ( var ring in ents.FindByClass( "ring_base_*" ) )
					{
						if ( ring is RingBase rb && rb.Address == (string?)v ) { allow = false; break; }
					}
					if ( allow )
					{
						e.SetNetworkedString( "address", (string)v! );
						( (RingBase)e ).Address = (string?)v;
					}
				}
				( (RingBase)e ).SetEntityModifier( k, v );
			}
		}
	}

	/// <summary>The file level part of init.lua: ConVar, concommand.Add("setringname"), duplicator.RegisterEntityModifier("RingBase"), run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		CreateConVar( "rings_players_only", "0" );
		concommand.Add( "setringname", RingsNamingCallback );
		duplicator.RegisterEntityModifier( "RingBase", DuplicatorEntityModifier );
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		StarGate.WireRDPostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	//######################## @AlexALX, aVoN -- snap gates to cap ramps
	public void CartersRampsRing( TraceRes t )
	{
		var e = t.Entity;
		if ( !IsValid( e ) ) return;
		var RampOffset = StarGate.RampOffsetRing;
		var mdl = e!.GetModel().ToLowerInvariant(); // GMod answers model paths in lower case
		if ( RampOffset.TryGetValue( mdl, out var off ) )
		{
			if ( off.Ang is { } a )
			{
				SetAngles( e.GetAngles() + a );
			}
			else
			{
				SetAngles( e.GetAngles() );
			}
			SetPos( e.LocalToWorld( off.Pos ) );
			Ramp = e;
			constraint.Weld( e, this, 0, 0, 0, true );
			// Is this needed?
			//e.CDSIgnore = true; -- Fixes Combat Damage System destroying Ramps - http://mantis.39051.vs.webtropia.com/view.php?id=45
			//return e;
		}
	}

	//######################## Check if gate in ramp (for gatespawner) by AlexALX
	public void CheckRamp()
	{
		foreach ( var e in ents.FindInSphere( GetPos(), 20 ) )
		{
			if ( StarGate.RampsRing.Contains( e.GetModel().ToLowerInvariant() ) )
			{
				constraint.Weld( this, e, 0, 0, 0, true );
				break;
			}
		}
	}

	// -----------------------------------ANIM----------------------------------

	public void Anim( bool up )
	{
		if ( !Anims )
		{
			if ( up )
			{
				var seq = LookupSequence( "up" );
				ResetSequence( seq );
				Anims = true;
				timer.Create( "Anim" + EntIndex(), 0.01, 1, () =>
				{
					Anims = false;
				} );
			}
			else
			{
				var seq = LookupSequence( "down" );
				ResetSequence( seq );
				Anims = true;
				timer.Create( "Anim" + EntIndex(), 0.01, 1, () =>
				{
					Anims = false;
				} );
			}
		}
	}
}
