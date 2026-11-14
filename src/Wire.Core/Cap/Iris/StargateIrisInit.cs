using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using GmodLib = Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Iris;

/*
	Stargate Iris/Shield for GarrysMod10
	Copyright (C) 2007  aVoN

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

/// <summary>
/// lua/entities/stargate_iris/init.lua. The ANIM tables of entities/stargate_iris/modules/*.lua have the entity as metatable
/// (__index = __newindex = self), so what a module sets (Model, Sounds, Iris, IdleSound) lives on the entity: the members here.
/// </summary>
public partial class StargateIris : Entity
{
	// static bool IsValid(e): the instance Entity.IsValid() hides the global of the same name
	static bool IsValid( Entity? e ) => GmodLib.IsValid( e );

	// ENT.NotTeleportable = true;
	// ENT.NoDissolve = true;
	// ENT.IsIris = true; -- We are an iris, lol
	// ENT.CDSIgnore = true; -- CDS Immunity
	// function ENT:gcbt_breakactions() end; ENT.hasdamagecase = true; -- GCombat invulnarability!
	public StargateIris()
	{
		NotTeleportable = true;
		NoDissolve = true;
		this["IsIris"] = true;
		CDSIgnore = true;
	}
	public void gcbt_breakactions() { }
	public bool hasdamagecase = true;

	/// <summary>scripted_ents.Register("stargate_iris") with the language.Add of cl_init.lua (the file bodies run when the files load).</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "stargate_iris", () => new StargateIris() );
		w.Enter();
		language.Add( "stargate_iris", SGLanguage.GetMessage( "stool_iris" ) );
	}

	//################# SENT CODE ###############

	// self.NextAction, self.Action, self.Phys, self.GateLink, self.LastMoveable, self.AllowTouch, self.Model, self.Sounds, self.Iris, self.IdleSound
	public double NextAction;
	public IrisAnim? Action;
	public PhysObj? Phys;
	public Entity? GateLink;
	public bool LastMoveable;
	public double? AllowTouch;
	public string? Model;
	public IrisSounds Sounds = new();
	public Entity? Iris;
	public CSoundPatch? IdleSound;
	// self.IsActivated (the shim's Entity.IsActivated reads the same key of the entity table)
	bool Activated { get => this["IsActivated"] is true; set => this["IsActivated"] = value; }
	// self.HasRD: StarGate.LifeSupportAndWire sets it from StarGate.HasResourceDistribution
	bool HasRD => StarGate.HasRD;

	/// <summary>The Sounds table of a module (ANIM.Sounds = {Open=..., Close=..., Hit=...}); a module only fills what it has.</summary>
	public sealed class IrisSounds
	{
		public string? Open, Close, Hit, Idle, OpenEnergy, Fail;
		/// <summary>for _,v in pairs(self.Sounds)</summary>
		public IEnumerable<string> Values()
		{
			if ( Open != null ) yield return Open;
			if ( Close != null ) yield return Close;
			if ( Hit != null ) yield return Hit;
			if ( Idle != null ) yield return Idle;
			if ( OpenEnergy != null ) yield return OpenEnergy;
			if ( Fail != null ) yield return Fail;
		}
	}

	//################# Init @aVoN
	public override void Initialize()
	{
		NextAction = 0;
		if ( !RegisterModules() ) { Remove(); return; } // We are not valid!
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetTrigger( false );
		SetCollisionGroup( COLLISION_GROUP_WORLD );
		SetSolid( SOLID_NONE );
		DrawShadow( false );
		SetNoDraw( true );
		if ( GetModel() == "models/zup/stargate/sga_shield.mdl" )
		{
			SetRenderMode( RENDERMODE_GLOW );
		}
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

	public override void DeriveOnSetColor( WireColor color )
	{
		OrigColor = color;
	}
	public WireColor OrigColor;

	//################# Registers specific models to animations @aVoN
	public bool RegisterModules()
	{
		// Valid Model registered to an existing animation sequence?
		var mdl = System.Text.RegularExpressions.Regex.Replace( GetModel() ?? "", "[/\\\\]+", "/" ).ToLowerInvariant();
		// local f = function() end; -- Dummy, so the default tables are set and this script does not fail
		// local default = {Open=f,Close=f,Hit=f,Remove=f,Init=f};
		// for _,v in pairs(file.Find("entities/stargate_iris/modules/*.lua","LUA")) do   (sorted: iris.lua, iris_infinity.lua, shield.lua)
		foreach ( var (v, make) in IrisModules.Files )
		{
			if ( v == "iris_infinity.lua" && !StarGate.CheckModule( "extra" ) ) continue;
			var ANIM = make( this ); // ANIM = table.Copy(default); setmetatable(ANIM,{__index=self,__newindex=self}); include(module)
			ANIM.Load();
			if ( ANIM.Model != null && ANIM.Model.ToLowerInvariant() == mdl )
			{
				Action = ANIM;
				ANIM.Init(); // Init!
				return true;
			}
		}
		return false;
	}

	public override bool Think()
	{
		// have energy check for energy and eat it at same time, shorter code
		if ( Activated )
		{
			if ( HasRD && GetModel() == "models/zup/stargate/sga_shield.mdl" )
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

	//################# OnRemove Handler @aVoN
	public override void OnRemove()
	{
		if ( Action != null ) { Action.Remove(); }
		timer.Remove( "StarGateIrisCheck" + EntIndex() );
		timer.Remove( "StarGateIrisProtCheck" + EntIndex() );
	}

	//################# Set this Busy (in that time, a player cant change the status) @aVoN
	public void SetBusy( double? delay = null )
	{
		NextAction = GmodLib.CurTime() + ( delay ?? 0 );
	}

	//################# Iris got hit by something - R.I.P. @aVoN
	public override void HitIris( Entity e, Vec3 pos, Vec3 velo )
	{
		if ( Activated )
		{
			Action!.Hit( e, pos, velo );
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

	//################# Activate @aVoN
	public override void Toggle() => Toggle( false );
	public void Toggle( bool ignore_energy )
	{
		var gate = FindGate();
		var reactivate = false;
		if ( IsValid( gate ) && ( (StargateBase)gate! ).NoxDialingType && !( (StargateBase)gate ).NoxIrisReactivated ) { ( (StargateBase)gate ).NoxIrisReactivated = true; reactivate = true; }
		if ( NextAction <= GmodLib.CurTime() || reactivate )
		{
			var deactivate = false;
			if ( HasRD && ignore_energy && GetModel() == "models/zup/stargate/sga_shield.mdl" )
			{
				if ( IsValid( gate ) && gate!.IsStargate && !( (StargateBase)gate ).HaveEnergy( true, true ) ) deactivate = true;
			}
			if ( Activated || deactivate )
			{
				SetTrigger( false );
				SetCollisionGroup( COLLISION_GROUP_WORLD );
				SetSolid( SOLID_NONE );
				LastMoveable = Phys!.IsMoveable();
				if ( StarGate.GetConstrainedEnts( this, 1 )!.Count == 0 )
				{
					Phys.EnableMotion( false ); // Don't enable motion if it's closed or it may fall into the ground
				}
				Action!.Open( deactivate );
				Activated = false;
				SetWire( "Activated", false );
				SetNWBool( "Activated", false );
			}
			else
			{
				if ( !ignore_energy && IsValid( GateLink ) && GateLink!.GateSpawnerSpawned && !IsComputer() ) return;
				if ( HasRD && GetModel() == "models/zup/stargate/sga_shield.mdl" )
				{
					var gate2 = FindGate();
					if ( IsValid( gate2 ) && gate2!.IsStargate && !( (StargateBase)gate2 ).HaveEnergy( true, true ) ) { if ( Action != null && Sounds.Fail != null ) { EmitSound( Sounds.Fail, 90, math.random( 90, 110 ) ); } return; }
				}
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
				Action!.Close();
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
				SetTrigger( false );
				SetCollisionGroup( COLLISION_GROUP_WORLD );
				SetSolid( SOLID_NONE );
				LastMoveable = Phys!.IsMoveable();
				if ( StarGate.GetConstrainedEnts( this, 1 )!.Count == 0 )
				{
					Phys.EnableMotion( false ); // Don't enable motion if it's closed or it may fall into the ground
				}
				Action!.Open( !wire );
				Activated = false;
				SetWire( "Activated", false );
				SetNWBool( "Activated", false );
			}
			else if ( !Activated && !deactivate )
			{
				// `ignore_energy` is a global in this function of the Lua (never set): nil
				if ( IsValid( GateLink ) && GateLink!.GateSpawnerSpawned && !IsComputer() )
				{
					if ( IsValid( Owner ) )
					{
						//p:SendLua("GAMEMODE:AddNotify(SGLanguage.GetMessage(\"iris_protection\"), NOTIFY_GENERIC, 5); surface.PlaySound( \"buttons/button9.wav\" )");
					}
					return;
				}
				if ( HasRD && GetModel() == "models/zup/stargate/sga_shield.mdl" )
				{
					var gate = FindGate();
					if ( IsValid( gate ) && gate!.IsStargate && !( (StargateBase)gate ).HaveEnergy( true, true ) ) return;
				}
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
				Action!.Close();
				Activated = true;
				SetWire( "Activated", true );
				SetNWBool( "Activated", true );
			}
		}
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

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmginfo )
	{
		if ( !IsValid( this ) || GetModel() != "models/zup/stargate/sga_shield.mdl" || !Activated || dmginfo.GetAttacker()!.GetClass() == "point_hurt" || dmginfo.GetAttacker()!.GetClass() == "kawoosh_hurt" ) return;
		EmitSound( Sounds.Hit!, 90, math.random( 98, 103 ) );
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
