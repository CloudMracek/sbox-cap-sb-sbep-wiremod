using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/wraith_harvester.lua (Wraith Harveser for GarrysMod10, Copyright (C) 2007 Catdaemon): the SERVER block. ENT.Base = "base_gmodentity",
/// ENT.Type = "anim", ENT.Author = "Catdaemon". The CLIENT block is <see cref="WraithHarvesterCl"/>.
/// </summary>
public class WraithHarvester : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public bool HasWire = true;

	// ENT.Type = "anim"; ENT.Base = "base_gmodentity"
	public string Author = "Catdaemon";
	public string WireDebugName = "Wraith Harvester";
	public string PrintName = "Wraith Harvester";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	/// <summary>The restore table of a sucked up entity: { MoveType, Solid, Color, Bones, RenderMode, Weapons, ActiveWeapon }.</summary>
	public sealed class Restore
	{
		public int MoveType, Solid, RenderMode;
		public WireColor Color;
		public List<HarvesterBone> Bones = new();
		public List<string>? Weapons;
		public string? ActiveWeapon;
	}
	/// <summary>{ Entity = physobj, Position = local position }.</summary>
	public sealed class HarvesterBone { public PhysObj Entity = null!; public Vec3 Position; }

	//################# Gets the beam normal @aVoN
	public Vec3 GetBeamNormal()
	{
		if ( GetNetworkedBool( "always_down", false ) )
		{
			return Vector( 0, 0, -1000 );
		}
		return GetUp() * 1000;
	}

	//################# Header
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: the module is always there)
	// AddCSLuaFile();
	// Defines
	public static class SoundsT
	{
		public static readonly string SuckLoop = Sound( "tech/wraith_cullbeam.wav" );
		public static readonly string Spit = Sound( "ambient/levels/labs/electric_explosion4.wav" );
		public static readonly string Suck = Sound( "ambient/levels/labs/electric_explosion1.wav" );
		public static readonly string[] Shutdown = { Sound( "ambient/levels/labs/electric_explosion2.wav" ), Sound( "vehicles/apc/apc_shutdown.wav" ) };
	}
	//################# SENT CODE

	public CSoundPatch Sound_ = null!; // self.Sound
	public double MaxEnts;
	public bool AllowConstrained, AllowPlayers, AllowFrozen;
	public double ConsumeEnergy;
	public Dictionary<string, bool> Disallowed = new();
	public Dictionary<Entity, Restore> Ents = new();

	//################# Init @Catdaemon
	public override void Initialize()
	{
		Sound_ = CreateSound( this, SoundsT.SuckLoop )!;
		//self.Entity:SetModel("models/props_c17/pottery03a.mdl"); -- Done by the STOOL now @aVoN
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetNetworkedBool( "on", false );
		// Use the StarGate Pack's config @aVoN
		MaxEnts = StarGateCfg.Get( "harvester", "max_ents", 5.0 );
		AllowConstrained = StarGateCfg.Get( "harvester", "allow_constrained", false );
		AllowPlayers = StarGateCfg.Get( "harvester", "allow_players", true );
		AllowFrozen = StarGateCfg.Get( "harvester", "allow_frozen", false );
		ConsumeEnergy = StarGateCfg.Get( "harvester", "energy", 100.0 );
		Disallowed = new();
		foreach ( var v in StarGateCfg.TrimExplode( StarGateCfg.Get( "harvester", "disallowed_entities", "" ), "," ) )
		{
			Disallowed[v] = true;
		}
		Ents = new();
		AddResource( "energy", 1 );
		CreateWireInputs( "on", "spit" );
		CreateWireOutputs( "Objects" );
		SetWire( "Objects", 0 );
		var phys = GetPhysicsObject();
		if ( IsValid( phys ) )
		{
			phys!.Wake();
		}
		ShowOutput( false );
	}

	//################# OnRemove @Catdaemon
	public override void OnRemove()
	{
		Sound_.Stop();
		Spit( true );
		StarGate.WireRD.OnRemove( this );
	}

	//################# for Wire @Catdaemon,aVoN
	public override void TriggerInput( string k, object? v )
	{
		var n = Convert.ToDouble( v ?? 0 );
		if ( k == "on" )
		{
			if ( n == 1 )
			{
				TurnOn( true );
			}
			else
			{
				TurnOn( false );
			}
		}
		else if ( k == "spit" && n == 1 )
		{
			Spit();
		}
	}

	//################# Updates the overlay text @aVoN
	public void ShowOutput( bool enabled )
	{
		var add = "Off";
		if ( enabled ) add = "On";
		var count = 0;
		foreach ( var k in Ents.Keys.ToList() )
		{
			if ( IsValid( k ) )
			{
				count = count + 1;
			}
			else
			{
				Ents.Remove( k );
			}
		}
		SetWire( "Objects", count );
		SetOverlayText( "Harvester (" + add + ")\nStored Entities: " + count );
	}

	//################# Ent_Fire wrapper @Catdaemon
	protected override void AcceptInput( string k, string a )
	{
		if ( k == "on" )
		{
			TurnOn( true );
		}
		else if ( k == "off" )
		{
			TurnOn( false );
		}
		// elseif(name == "spit") then self:Spit(); end   (name is an undefined global of the Lua: always nil, the branch never runs)
	}

	//################# Turns on or off @aVoN
	public void TurnOn( bool b )
	{
		var state = GetNetworkedBool( "on" );
		if ( b && !state )
		{
			if ( GetResource( "energy", ConsumeEnergy ) < ConsumeEnergy ) return;
			SetNetworkedBool( "on", true );
			Sound_.Play();
			Sound_.SetSoundLevel( 85 );
			//self.Sound:ChangeVolume(100,1);
			//self.Sound:ChangePitch(math.random(180,200),1);
			ShowOutput( true );
			NextThink( CurTime() );
		}
		else if ( state )
		{
			SetNWBool( "on", false );
			Sound_.FadeOut( 1 );
			ShowOutput( false );
			//self.Entity:EmitSound(self.Sounds.Shutdown[1],80,math.random(110,130));
			//self.Entity:EmitSound(self.Sounds.Shutdown[2],90,math.random(90,110));
		}
	}

	//################# Spit, it out! @Catdaemon,aVoN
	public void Spit( bool override_ = false )
	{
		var pos = GetPos();
		//local trace = util.QuickTrace(pos,self:GetBeamNormal(),self.Entity);
		var trace = StarGate.Trace.New( pos, GetBeamNormal(), this );
		foreach ( var (k, v) in Ents.ToList() )
		{
			if ( IsValid( k ) )
			{
				// Respawn effect
				var fx = new EffectData();
				fx.SetStart( pos );
				fx.SetOrigin( trace.HitPos );
				fx.SetEntity( k );
				fx.SetScale( 0 ); // 0 means "spit out";
				util.Effect( "wraithbeam", fx );
				EmitSound( SoundsT.Spit, 90, 130 );
				// Special settings for a player
				if ( k.IsPlayer() )
				{
					k.SetParent( null );
					k["DisableSpawning"] = null; // Allow him again to spawn things
					k["DisableSuicide"] = null; // Allow him to commit suicide again
					k["DisableNoclip"] = null;
					k.UnSpectate();
					k.DrawViewModel( true );
					k.DrawWorldModel( true );
					k.Spawn();
					// Just to be 100% sure!
					k.SetColor( new WireColor( 255, 255, 255, 255 ) );
					timer.Simple( 0, () =>
					{
						if ( k != null && IsValid( k ) )
						{
							k.SetColor( new WireColor( 255, 255, 255, 255 ) ); // Make sure!
						}
					} );
					// FIXME: Does sometimes not work. Timer is NO SOLUTION as the fucking timer lags players
					foreach ( var w in v.Weapons! )
					{
						if ( !k.HasWeapon( w ) )
						{
							k.Give( w );
						}
					}
					// This is a workaround for my own scripts. Using SelectWeapon two times (or just frequently) results into a spawnlag
					if ( v.ActiveWeapon != null )
					{
						k["DefaultWeapon"] = v.ActiveWeapon;
						timer.Simple( 0, () =>
						{
							// We found out, WeaponManager is either in the wrong addon-load-order or not installed. So select it this way!
							if ( IsValid( k ) && k["DefaultWeapon"] is string dw )
							{
								k.SelectWeapon( dw );
								k["DefaultWeapon"] = null;
							}
						} );
					}
				}
				// General settings
				k.SetMoveType( v.MoveType );
				k.SetSolid( v.Solid );
				k.SetParent( null ); // Again!
				k.SetPos( trace.HitPos - trace.HitNormal * k.OBBMins().Z );
				k.SetAngles( new Ang( 0, 0, 0 ) );
				//Failsafe
				timer.Simple( 0.5, () =>
				{
					if ( k != null && IsValid( k ) )
					{
						k.SetColor( v.Color );
						k.SetRenderMode( v.RenderMode );
					}
				} );
				// Fix up the bones
				// Now, let's change the bone's positions!
				foreach ( var bone in v.Bones )
				{
					if ( IsValid( bone.Entity ) )
					{
						bone.Entity.SetPos( k.LocalToWorld( bone.Position ) );
					}
				}
				// Wake the entity up
				if ( v.MoveType == MOVETYPE_VPHYSICS )
				{
					var phys = k.GetPhysicsObject();
					if ( IsValid( phys ) )
					{
						phys!.EnableMotion( true );
						phys.Wake();
					}
				}
				Ents.Remove( k );
				k["LastWraith"] = CurTime(); // Necessary to avoid ugly conflicts
				if ( !override_ ) break;
			}
			else
			{
				Ents.Remove( k );
			}
		}
		ShowOutput( GetNWBool( "on" ) );
	}

	//################# Init @Catdaemon,aVoN
	public bool Allowed( Entity e )
	{
		if ( !IsValid( e.GetPhysicsObject() ) ) return false; // fix
		if ( !( Ents.ContainsKey( e ) || Disallowed.ContainsKey( e.GetClass() ) || e.IsStargate || e.IsDHD || e.IsRings || e.IsPlayer() && e.HasGodMode() || e == game.GetWorld() || e.GetModel().Contains( '*' ) ) ) // "*" in modelname is always a brush/map entity
		{
			var allow = hook.Call( "StarGate.Harvester.Ent", null, e, this );
			if ( allow is false ) return false;
			return true;
		}
		return false;
	}

	//################# Get's an entities bone's for suckup (taken from my teleportation module) @aVoN
	public List<HarvesterBone> GetBones( Entity e )
	{
		// And as well, get the bones of an object
		var bones = new List<HarvesterBone>();
		if ( e.IsVehicle() || e.GetClass() == "prop_ragdoll" )
		{
			for ( var i = 0; i <= e.GetPhysicsObjectCount() - 1; i++ )
			{
				var bone = e.GetPhysicsObjectNum( i );
				if ( IsValid( bone ) )
				{
					bones.Add( new HarvesterBone
					{
						Entity = bone!,
						Position = e.WorldToLocal( bone!.GetPos() ),
						//Velocity=e:WorldToLocal(pos+bone:GetVelocity()), -- Not required
					} );
				}
			}
		}
		return bones;
	}

	//################# Think @Catdaemon,aVoN
	public override bool Think()
	{
		if ( GetNWBool( "on" ) && Ents.Count < MaxEnts )
		{
			if ( GetResource( "energy", ConsumeEnergy ) < ConsumeEnergy )
			{
				ShowOutput( false );
				SetNetworkedBool( "on", false );
				Sound_.Stop();
				return false;
			}
			ConsumeResource( "energy", ConsumeEnergy ); // Consumes every 0.2 seconds 100 units of energy (makes 500 units a second) - Yes I'm hungry!
			var pos = GetPos();
			//local trace = util.QuickTrace(pos,self:GetBeamNormal(),self.Entity);
			var trace = StarGate.Trace.New( pos, GetBeamNormal(), this );
			if ( IsValid( trace.Entity ) && trace.Entity!.GetClass() == "shield" )
			{
				trace.Entity.Hit( this, trace.HitPos, 0, Vec3.Zero, 0 ); // Lua: Hit(self.Entity,trace.HitPos,0): normal and frequency are nil
			}
			var time = CurTime();
			foreach ( var v in ents.FindInSphere( trace.HitPos, 100 ) )
			{
				if ( Ents.Count >= MaxEnts ) return false;
				if ( v != this && ( pos - trace.HitPos ).Length > 110 && Allowed( v ) && ( v["LastWraith"] as double? ?? 0 ) + 0.7 < time )
				{
					if ( !( v.IsConstrained() && !AllowConstrained ) && !IsValid( v.GetParent() ) )
					{
						var phys = v.GetPhysicsObject();
						if ( ( IsValid( phys ) && ( AllowFrozen || phys!.IsMoveable() ) ) || ( v.IsPlayer() && AllowPlayers ) )
						{
							var fx = new EffectData();
							fx.SetStart( v.GetPos() );
							fx.SetEntity( v );
							fx.SetOrigin( pos );
							fx.SetScale( 1 ); // 1 means "suck in"
							util.Effect( "wraithbeam", fx );
							//self.Entity:EmitSound(self.Sounds.Suck,90,100);
							// Store restore informations
							var restore = new Restore
							{
								MoveType = v.GetMoveType(),
								Solid = v.GetSolid(),
								Color = v.GetColor(),
								Bones = GetBones( v ),
								RenderMode = v.GetRenderMode(),
							};
							// Attach the Entity to the harvester
							v.SetRenderMode( RENDERMODE_TRANSALPHA );
							v.SetColor( new WireColor( 0, 0, 0, 0 ) );
							v.SetSolid( SOLID_NONE );
							v.SetMoveType( MOVETYPE_NONE );
							v.SetPos( pos );
							v.SetParent( this );
							// Now, let's change the bone's positions!
							foreach ( var bone in restore.Bones )
							{
								bone.Entity.SetPos( v.LocalToWorld( bone.Position ) );
							}
							// Make players spectate the harvester
							if ( v.IsPlayer() )
							{
								v["DisableSpawning"] = true; // Can't spawn props
								v["DisableSuicide"] = true; // Can't suicide
								v["DisableNoclip"] = true; // Disallows him to move or change his movetypez
								v.Spectate( OBS_MODE_CHASE );
								v.SpectateEntity( this );
								v.DrawViewModel( false );
								v.DrawWorldModel( false );
								restore.Weapons = new();
								foreach ( var w in v.GetWeapons() )
								{
									restore.Weapons.Add( w.GetClass() );
								}
								var w2 = v.GetActiveWeapon();
								if ( w2 != null && IsValid( w2 ) )
								{
									restore.ActiveWeapon = w2.GetClass();
								}
								v.StripWeapons();
							}
							Ents[v] = restore;
							ShowOutput( true );
							// We will just add ONE entity every 0.2 seconds (better, trust me)
							NextThink( CurTime() + 0.2 );
							return true;
						}
					}
				}
			}
			NextThink( CurTime() + 0.2 );
			return true;
		}
		else
		{
			NextThink( CurTime() + 1 );
			return true;
		}
	}

	public static void Register( GmodWorld w )
	{
		w.Register( "wraith_harvester", () => new WraithHarvester() );
		w.Register( "wraith_harvester#cl", () => new WraithHarvesterCl() );
	}
}


/// <summary>lua/entities/wraith_harvester.lua: the CLIENT block (ENT.RenderGroup = RENDERGROUP_BOTH; the dynamic light, the beam and the glow sprites).</summary>
public class WraithHarvesterCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.RenderGroup = RENDERGROUP_BOTH;   (GAP: RenderGroup is not modelled)
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end   (GAP: the shim always has it)
	public static MaterialRef Beam = StarGate.MaterialCopy( "HarvesterBeam", "models/alyx/emptool_glow" );
	public static MaterialRef LightMaterial = StarGate.MaterialFromVMT(
		"HarvesterSprite",
		"\"UnLitGeneric\"\n\t\t{\n\t\t\t\"$basetexture\"\t\t\"sprites/light_glow01\"\n\t\t\t\"$nocull\" 1\n\t\t\t\"$additive\" 1\n\t\t\t\"$vertexalpha\" 1\n\t\t\t\"$vertexcolor\" 1\n\t\t\t\"$ignorez\"\t1\n\t\t}" );
	public static PixVis PixVis = util.GetPixelVisibleHandle(); // Visibility handler

	public double NextLight;

	//################# Gets the beam normal @aVoN
	public Vec3 GetBeamNormal()
	{
		if ( GetNetworkedBool( "always_down", false ) )
		{
			return Vector( 0, 0, -1000 );
		}
		return GetUp() * 1000;
	}

	//################# Think @Catdaemon
	public override bool Think()
	{
		if ( GetNetworkedBool( "on", false ) )
		{
			if ( !StarGate.VisualsMisc( "cl_harvester_dynlights" ) ) return false;
			if ( NextLight < CurTime() ) // Fixes a crashing bug, which spawns more and more lights all over the time until the clientside "overflowed blubb" message appears
			{
				NextLight = CurTime() + 0.001;
				var dlight = DynamicLight( EntIndex() );
				if ( dlight != null )
				{
					//local trace=util.QuickTrace(self.Entity:GetPos(),self:GetBeamNormal(),self.Entity)
					var trace = StarGate.Trace.New( GetPos(), GetBeamNormal(), this );
					dlight.Pos = trace.HitPos;
					dlight.r = 255;
					dlight.g = 255;
					dlight.b = 255;
					dlight.Brightness = 5;
					dlight.Decay = 500;
					dlight.Size = 500;
					dlight.DieTime = CurTime() + 1;
				}
			}
		}
		return false;
	}

	//################# Draw @Catdaemon
	public override void Draw()
	{
		DrawModel(); // self.BaseClass.Draw(self); -- For the WorldTips
		SetRenderBoundsWS( GetPos(), GetPos() + GetBeamNormal() );
		if ( GetNWBool( "on", false ) )
		{
			var pos = GetPos();
			//local trace = util.QuickTrace(pos,self:GetBeamNormal(),self.Entity)
			var trace = StarGate.Trace.New( pos, GetBeamNormal(), this );
			render.SetMaterial( Beam );
			render.DrawBeam( GetPos(), trace.HitPos, 10, 1, 1, new WireColor( 255, 255, 255, 255 ) );
			for ( var i = 1; i <= 5; i++ )
			{
				render.DrawBeam( GetPos(), trace.HitPos + Vector( math.random( -50, 50 ), math.random( -50, 50 ), math.random( -50, 50 ) ), 5, 1, 1, new WireColor( 255, 255, 200, 255 ) );
			}

			var ViewNormal = GetPos() - EyePos();
			var Distance = ViewNormal.Length;
			ViewNormal = ViewNormal.GetNormalized();
			var color = GetColor();
			var r = color.R; var g = color.G; var b = color.B; // local r,g,b,a = color.r,color.g,color.b,color.a;

			render.SetMaterial( LightMaterial );
			var Visibile = util.PixelVisible( trace.HitPos, 16, PixVis );
			if ( Visibile != 0 )
			{
				var Size = math.Clamp( Distance * Visibile * 2, 64, 512 );

				Distance = math.Clamp( Distance, 32, 800 );
				var Alpha = math.Clamp( ( 1000 - Distance ) * Visibile, 0, 100 );
				var Col = new WireColor( r, g, b, (int)Alpha );
				render.DrawSprite( trace.HitPos, Size * 0.5, Size * 0.5, Col, Visibile );
				for ( var i = 1; i <= 4; i++ )
				{
					render.DrawSprite( trace.HitPos, 16, 16, new WireColor( 255, 255, 255, (int)Alpha ), Visibile );
				}
			}
			render.SetMaterial( LightMaterial );
			Visibile = util.PixelVisible( pos, 16, PixVis );
			if ( Visibile != 0 )
			{
				var Size = math.Clamp( Distance * Visibile * 2, 64, 512 );

				Distance = math.Clamp( Distance, 32, 800 );
				var Alpha = math.Clamp( ( 1000 - Distance ) * Visibile, 0, 100 );
				var Col = new WireColor( r, g, b, (int)Alpha );
				render.DrawSprite( pos, Size * 0.5, Size * 0.5, Col, Visibile );
				for ( var i = 1; i <= 4; i++ )
				{
					render.DrawSprite( pos, 16, 16, new WireColor( 255, 255, 255, (int)Alpha ), Visibile );
				}
			}
		}
	}
}
