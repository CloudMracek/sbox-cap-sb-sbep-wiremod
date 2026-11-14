using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Iris;

/*
	Goauld Iris/Shield for GarrysMod10
	Copyright (C) 2007  aVoN, 2010 Madman07
*/

/// <summary>
/// lua/entities/goauld_iris.lua. A separate entity of the addon (not an ANIM module of stargate_iris): its model is invisible (colour alpha 0, RENDERMODE_TRANSALPHA),
/// the bubble the player sees is the clientside effect iris_buble that DrawBuble raises.
/// </summary>
public partial class GoauldIris : Entity
{
	static bool IsValid( Entity? e ) => GmodLib.IsValid( e );

	// ENT.NotTeleportable = true;
	// ENT.NoDissolve = true;
	// ENT.IsIris = true; -- We are an iris, lol
	// ENT.CDSIgnore = true; -- CDS Immunity
	// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
	public GoauldIris()
	{
		NotTeleportable = true;
		NoDissolve = true;
		this["IsIris"] = true;
		CDSIgnore = true;
	}
	public void gcbt_breakactions() { }
	public bool hasdamagecase = true;

	/// <summary>scripted_ents.Register("goauld_iris") with the language.Add of the client part (the file body runs when the file loads).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "goauld_iris", () => new GoauldIris() );
		w.Enter();
		language.Add( "goauld_iris", SGLanguage.GetMessage( "stool_giris" ) );
	}

	/// <summary>ENT.Sounds</summary>
	public sealed class IrisSounds
	{
		public string Open = GmodLib.Sound( "stargate/iris_atlantis_open.mp3" );
		public string Close = GmodLib.Sound( "stargate/iris_atlantis_close.mp3" );
		public string Hit = GmodLib.Sound( "stargate/iris_atlantis_hit.mp3" );
		public string Idle = GmodLib.Sound( "stargate/iris_atlantis_loop.wav" );
		public string OpenEnergy = GmodLib.Sound( "stargate/iris_open_atlantis.mp3" );
		public string Fail = GmodLib.Sound( "buttons/button19.wav" );
		/// <summary>for _,v in pairs(self.Sounds)</summary>
		public IEnumerable<string> Values() { yield return Open; yield return Close; yield return Hit; yield return Idle; yield return OpenEnergy; yield return Fail; }
	}
	public IrisSounds Sounds = new();

	// self.NextAction, self.LastMoveable, self.Phys, self.GateLink, self.AllowTouch, self.IdleSound
	public double NextAction;
	public bool LastMoveable;
	public PhysObj? Phys;
	public Entity? GateLink;
	public double? AllowTouch;
	public CSoundPatch? IdleSound;
	bool Activated { get => this["IsActivated"] is true; set => this["IsActivated"] = value; }
	bool HasRD => StarGate.HasRD;

	//################# Init @aVoN
	public override void Initialize()
	{
		SetModel( "models/Madman07/shields/goauld_iris.mdl" );

		SetRenderMode( RENDERMODE_NONE );
		SetMoveType( MOVETYPE_NONE );
		PhysicsInit( SOLID_VPHYSICS );
		SetCollisionGroup( COLLISION_GROUP_WORLD );
		SetSolid( SOLID_NONE );
		DrawShadow( false );
		SetRenderMode( RENDERMODE_TRANSALPHA );
		SetColor( GmodLib.Color( 0, 0, 0, 0 ) );

		NextAction = 0;
		CreateWireInputs( "Activate", "Toggle" );
		CreateWireOutputs( "Activated" );
		LastMoveable = true;

		// Always spawn frozen, except we are welded to something (prevents it from falling into the map's ground)
		Phys = GetPhysicsObject();
		Phys!.SetMass( 5000 ); // Avoids playing running against it making it snap back so they die
		if ( StarGate.GetConstrainedEnts( this, 1 )!.Count == 0 )
		{
			Phys.EnableMotion( false );
		}

		Activated = false;
		SetNetworkedVector( "Col", new Vec3( 200, 100, 0 ) );
		GateLink = null; // self.GateLink = NULL;
		timer.Create( "StarGateIrisCheck" + EntIndex(), 10.0, 0, () =>
		{
			var remove = true;
			if ( IsValid( this ) && IsValid( GateLink ) && constraint.HasConstraints( this ) )
			{
				var entities = StarGate.GetConstrainedEnts( this, 2 );
				if ( entities != null )
				{
					foreach ( var v in entities )
					{
						if ( v.IsStargate && v == GateLink )
						{
							remove = false;
						}
					}
				}
			}
			else
			{
				remove = true;
			}
			if ( remove ) { Remove(); }
		} );

		// if (pewpew and pewpew.NeverEverList and not table.HasValue(pewpew.NeverEverList,self.Entity:GetClass())) then table.insert(pewpew.NeverEverList,self.Entity:GetClass()); end -- pewpew support
		// (GAP: the pewpew addon is not part of the port, pewpew is nil)
	}

	// function ENT:UpdateTransmitState() return TRANSMIT_ALWAYS end  (Entity.UpdateTransmitState of the shim, no-op)

	public override bool Think()
	{
		// have energy check for energy and eat it at same time, shorter code
		if ( Activated )
		{
			if ( HasRD )
			{
				var gate = FindGate();
				if ( IsValid( gate ) && gate!.IsStargate && !( (StargateBase)gate ).HaveEnergy( true, true ) ) TrueActivate( true );
			}
		}
		NextThink( GmodLib.CurTime() + 0.5 );
		return true;
	}

	//################# Finds a gate @aVoN
	public Entity? FindGate()
	{
		Entity? gate = null;
		double dist = 150;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "stargate_*" ) )
		{
			if ( v.IsStargate && v.GetClass() != "stargate_supergate" )
			{
				var sg_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= sg_dist )
				{
					dist = sg_dist;
					gate = v;
				}
			}
		}
		return gate;
	}

	//################# Set this Busy (in that time, a player cant change the status) @aVoN
	public void SetBusy( double? delay = null )
	{
		NextAction = GmodLib.CurTime() + ( delay ?? 0 );
	}

	public override void StartTouch( Entity e )
	{
		if ( e.IsStargate || IsValid( e.GetParent() ) && e.GetParent()!.IsStargate ) return;
		HitEffect( e, e.LocalToWorld( e.OBBCenter() ), 5 );
	}

	public override void HitIris( Entity e, Vec3 pos, Vec3 velo )
	{
		EmitSound( Sounds.Hit, 90, math.random( 98, 103 ) );
		HitEffect( e, pos, 5, true );
	}

	// function ENT:Remove() overrides Entity:Remove for this class: it only stops the sounds (the entity itself is removed by the engine, NativeRemove)
	public override void Remove()
	{
		if ( IdleSound != null ) { IdleSound.Stop(); }
		foreach ( var v in Sounds.Values() )
		{
			StopSound( v );
		}
	}

	public override void OnRemove()
	{
		if ( IdleSound != null ) { IdleSound.Stop(); }
		foreach ( var v in Sounds.Values() )
		{
			StopSound( v );
		}
		timer.Remove( "StarGateIrisCheck" + EntIndex() );
		timer.Remove( "StarGateIrisProtCheck" + EntIndex() );
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmginfo )
	{
		if ( !Activated ) return;
		EmitSound( Sounds.Hit, 90, math.random( 98, 103 ) );
		HitEffect( this, dmginfo.GetDamagePosition(), 1 );
	}

	public void HitEffect( Entity e, Vec3 pos, double strength, bool side = false )
	{
		var pos1 = WorldToLocal( pos );
		var pos2 = SourceMath.Normalized( pos1 ) * 2;

		var tracedata = new Trace();
		if ( side )
		{
			tracedata.start = pos - pos2;
			tracedata.endpos = pos + pos2;
		}
		else
		{
			tracedata.start = pos + pos2;
			tracedata.endpos = pos - pos2;
		}
		var trace = util.TraceLine( tracedata );

		var fx = new EffectData();
		fx.SetOrigin( pos );
		fx.SetEntity( this );
		fx.SetNormal( trace.HitNormal );
		fx.SetScale( strength );
		util.Effect( "shield_core_hit", fx, true, true );
	}

	public void DrawBuble( bool grow = false )
	{
		SetNWBool( "StopBuble", true ); // update
		SetNWBool( "StopBuble", false );
		// should be delayed!
		timer.Simple( 0.1, () =>
		{
			if ( IsValid( this ) )
			{
				var fx = new EffectData();
				fx.SetEntity( this );
				util.Effect( "iris_buble", fx, true, true );
			}
		} );
	}

	//################# Close the Shield (aka Activate) @aVoN
	public void Close()
	{
		SetNoDraw( false );
		var id = "ShieldSound." + EntIndex();
		EmitSound( Sounds.Close, 90, math.random( 98, 103 ) );
		if ( IdleSound != null ) { IdleSound.Stop(); }
		IdleSound = GmodLib.CreateSound( this, Sounds.Idle );
		var snd = IdleSound;
		var e = this;
		timer.Remove( id );
		timer.Create( id, 1.5, 1,
			() =>
			{
				if ( IsValid( e ) )
				{
					snd!.PlayEx( 90, math.random( 98, 103 ) );
				}
			}
		);
		SetBusy( 0.7 );
	}

	//################# Open the Shield (aka Deactivate) @aVoN
	public void Open( bool energy = false )
	{
		SetNoDraw( true );
		if ( energy )
		{
			EmitSound( Sounds.OpenEnergy, 90, math.random( 98, 103 ) );
		}
		else
		{
			EmitSound( Sounds.Open, 90, math.random( 98, 103 ) );
		}
		timer.Remove( "ShieldSound." + EntIndex() );
		if ( IdleSound != null )
		{
			IdleSound.FadeOut( 0.2 );
			IdleSound = null;
		}
		SetBusy( 0.7 );
	}

	//################# Activate @aVoN
	public override void Toggle() => Toggle( false );
	public void Toggle( bool ignore_energy )
	{
		if ( NextAction <= GmodLib.CurTime() )
		{
			var deactivate = false;
			if ( HasRD && ignore_energy )
			{
				var gate = FindGate();
				if ( IsValid( gate ) && gate!.IsStargate && !( (StargateBase)gate ).HaveEnergy( true, true ) ) deactivate = true;
			}
			if ( Activated || deactivate )
			{
				SetNWBool( "StopBuble", true );
				Open( deactivate );
				SetTrigger( false );
				SetCollisionGroup( COLLISION_GROUP_WORLD );
				SetSolid( SOLID_NONE );
				LastMoveable = Phys!.IsMoveable();
				if ( StarGate.GetConstrainedEnts( this, 1 )!.Count == 0 )
				{
					Phys.EnableMotion( false ); // Don't enable motion if it's closed or it may fall into the ground
				}
				Activated = false;
				SetWire( "Activated", false );
				SetNWBool( "Activated", false );
			}
			else
			{
				if ( !ignore_energy && IsValid( GateLink ) && GateLink!.GateSpawnerSpawned && !IsComputer() ) return;
				if ( HasRD )
				{
					var gate = FindGate();
					if ( IsValid( gate ) && gate!.IsStargate && !( (StargateBase)gate ).HaveEnergy( true, true ) ) { if ( Sounds != null && Sounds.Fail != null ) { EmitSound( Sounds.Fail, 90, math.random( 90, 110 ) ); } return; }
				}
				DrawBuble();
				Close();
				SetCollisionGroup( COLLISION_GROUP_NONE );
				SetSolid( SOLID_VPHYSICS );
				//To kill any prop/player which got "stuck in iris/shield" - (Only works if SetTrigger is true, but SetTrigger also makes bullets hit the shield if disabled so we need to "unset" settrigger after a short period of time)
				AllowTouch = GmodLib.CurTime();
				SetTrigger( true );
				var e = this;
				timer.Simple( 0.1,
					() =>
					{
						if ( IsValid( e ) ) { e.SetTrigger( false ); }
					}
				);
				Phys!.EnableMotion( LastMoveable );
				Phys.Wake();
				Activated = true;
				SetWire( "Activated", true );
				SetNWBool( "Activated", true );
			}
		}
	}

	//################# Activate @aVoN
	public void TrueActivate( bool deactivate = false, bool wire = false )
	{
		if ( NextAction <= GmodLib.CurTime() )
		{
			if ( Activated && deactivate )
			{
				SetNWBool( "StopBuble", true );
				Open( !wire );
				SetTrigger( false );
				SetCollisionGroup( COLLISION_GROUP_WORLD );
				SetSolid( SOLID_NONE );
				LastMoveable = Phys!.IsMoveable();
				if ( StarGate.GetConstrainedEnts( this, 1 )!.Count == 0 )
				{
					Phys.EnableMotion( false ); // Don't enable motion if it's closed or it may fall into the ground
				}
				Activated = false;
				SetWire( "Activated", false );
				SetNWBool( "Activated", false );
			}
			else if ( !Activated && !deactivate )
			{
				// `ignore_energy` is a global in this function of the Lua (never set): nil
				if ( IsValid( GateLink ) && GateLink!.GateSpawnerSpawned && !IsComputer() ) return;
				if ( HasRD && GetModel() == "models/zup/stargate/sga_shield.mdl" )
				{
					var gate = FindGate();
					if ( IsValid( gate ) && gate!.IsStargate && !( (StargateBase)gate ).HaveEnergy( true, true ) ) return;
				}
				DrawBuble();
				Close();
				SetCollisionGroup( COLLISION_GROUP_NONE );
				SetSolid( SOLID_VPHYSICS );
				//To kill any prop/player which got "stuck in iris/shield" - (Only works if SetTrigger is true, but SetTrigger also makes bullets hit the shield if disabled so we need to "unset" settrigger after a short period of time)
				AllowTouch = GmodLib.CurTime();
				SetTrigger( true );
				var e = this;
				timer.Simple( 0.1,
					() =>
					{
						if ( IsValid( e ) ) { e.SetTrigger( false ); }
					}
				);
				Phys!.EnableMotion( LastMoveable );
				Phys.Wake();
				Activated = true;
				SetWire( "Activated", true );
				SetNWBool( "Activated", true );
			}
		}
	}

	public bool IsBusy()
	{
		if ( NextAction <= GmodLib.CurTime() )
		{
			return false;
		}
		return true;
	}

	//################# Touch @aVoN
	public override void Touch( Entity e )
	{
		if ( AllowTouch != null && AllowTouch + 0.1 > GmodLib.CurTime() )
		{
			if ( e.IsPlayer() && !e.HasGodMode() || e.IsNPC() )
			{
				e.SetHealth( 1 );
				e.TakeDamage( 10, this );
			}
		}
		else
		{
			AllowTouch = null;
		}
	}

	//################# Wire input @aVoN
	public override void TriggerInput( string k, object? v )
	{
		var n = Convert.ToDouble( v ?? 0, System.Globalization.CultureInfo.InvariantCulture );
		if (
			k == "Activate" &&
			(
				( !Activated && n >= 1 ) ||
				( Activated && n == 0 )
			)
		)
		{
			Toggle();
		}
		else if ( k == "Toggle" )
		{
			Toggle();
		}
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		if ( IsValid( GateLink ) )
		{
			dupeInfo["Gate"] = GateLink!.EntIndex();
		}
		duplicator.StoreEntityModifier( this, "Iris", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? Player, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), null /* the Lua passes the undefined global `ply` */ ) ) { Remove(); return; }
		if ( Ent.EntityMods.TryGetValue( "Iris", out var m ) && m is Dictionary<string, object?> iris )
		{
			if ( iris.TryGetValue( "Gate", out var g ) && g != null )
			{
				GateLink = ( CreatedEntities as IDictionary<int, Entity> )?.TryGetValue( Convert.ToInt32( g ), out var ge ) == true ? ge : null;
			}
		}
		StarGate.WireRD.PostEntityPaste( this, Player, Ent, CreatedEntities );
	}

	public bool IsComputer()
	{
		double dist = 1000;
		var pos = GetPos();
		var ret = false;
		foreach ( var v in ents.FindByClass( "iris_computer" ) )
		{
			if ( ReferenceEquals( v["LockedIris"], this ) )
			{
				ret = true;
				break;
			}
			else if ( ReferenceEquals( v["LockedIris"], v ) )
			{
				var ir_dist = ( pos - v.GetPos() ).Length;
				if ( dist >= ir_dist )
				{
					ret = true;
					break;
				}
			}
		}
		return ret;
	}

	public void IrisProtection()
	{
		var ent = this;
		timer.Create( "StargateIrisProtCheck" + EntIndex(), 15.0, 0, () =>
		{
			if ( IsValid( ent ) )
			{
				if ( ent.Activated )
				{
					double dist = 1000;
					var pos = ent.GetPos();
					var open = true;
					if ( ent.IsComputer() ) open = false;
					if ( open )
					{
						ent.Toggle();
					}
				}
			}
		} );
	}
}
