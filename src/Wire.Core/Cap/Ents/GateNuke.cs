using System;
using System.Collections.Generic;
using Wire.Cap.Dhd;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>
/// lua/entities/gate_nuke.lua (Teta_Bonita, re-written by DrFattyJr): the SERVER block (and the shared header).
/// This is based off TetaBonita's "sent_nuke". How to spawn it: ents.Create("gate_nuke"), nuke:Setup(pos, scale), nuke:Spawn(), nuke:Activate(). Do NOT set the position of this Entity.
/// GAPS: RecipientFilter is not modelled (umsg.Start with a null player is the broadcast rp:AddAllPlayers() makes); the Lua quirks stay: the env_shake amplitude is the string
/// "0.16*self.Scale" (it is never evaluated), (not class == "black_hole_power") compares a boolean with a string (the push is dead code), dmgmul and info are Lua globals.
/// </summary>
public class GateNuke : Entity, IHasSplodePos
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string Base = "base_entity";
	public string PrintName = "Nuke";
	public string Author = "Teta_Bonita(Re-written by DrFattyJr)";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public bool DoNotDuplicate = true;

	// if SERVER then
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end
	// AddCSLuaFile()

	// ENT.CAP_NotSave = true;
	public GateNuke() { this["CAP_NotSave"] = true; }

	public double? Scale;
	Vec3? splodePos;
	public Vec3 SplodePos { get => splodePos ?? default; set => splodePos = value; }
	public double Time, SplodeDist, BaseDamage, BlastSpeed, MaxDist, Rel, Init, LastDamagedShields;

	/// <summary>The global dmgmul the Think assigns (a global in the Lua, shared by every nuke).</summary>
	static double dmgmul;

	public void Setup( Vec3 pos, double scale ) // THIS MUST BE CALLED BEFORE IT'S SPAWNED
	{
		Scale = scale;
		SplodePos = pos + Vector( 0, 0, 4 );
	}

	public override void Initialize()
	{
		SetCollisionGroup( COLLISION_GROUP_PROJECTILE );
		DrawShadow( false );

		// Set Up main varibles
		Scale = ( Scale ?? 100 );
		splodePos = ( splodePos ?? GetPos() );

		//Tell the client where the nuke is.
		// local rp = RecipientFilter()
		//	rp:AddAllPlayers()
		umsg.Start( "NukeSunBeamsInfoXD", null ); // GAP: umsg.Start(name, rp) with every player is the broadcast
		umsg.Vector( SplodePos );
		umsg.Float( Scale.Value );
		umsg.End();

		util.PrecacheModel( "models/player/charple.mdl" );

		//remove this ent after awhile
		Fire( "kill", "", 20 );

		// Set Up the effect
		var ang = Angle( math.Rand( 115, 255 ), math.random( 0, 360 ), 0 );
		var fx = new EffectData();
		fx.SetMagnitude( Scale.Value );
		fx.SetAngles( ang );
		fx.SetOrigin( SplodePos );
		util.Effect( "Gate_Nuke_Explosion", fx );

		var blastradius = 23 * Scale.Value;

		// Find people and npcs and kill them.
		foreach ( var v in ents.FindInSphere( SplodePos, blastradius ) )
		{
			if ( v.IsValid() )
			{
				if ( v.IsNPC() )
				{
					v.Fire( "kill", "", 0.1 );
				}
				else if ( v.IsPlayer() )
				{
					if ( v.Alive() && !v.HasGodMode() )
					{
						var allow = hook.Call( "StarGate.GateNuke.KillPlayer", null, v );
						if ( allow == null || !( allow is false ) )
						{
							v.SetModel( "models/player/charple.mdl" );
							v.Kill();
						}
					}
				}
			}
		}

		//earthquake
		var shake = ents.Create( "env_shake" );
		shake.SetKeyValue( "amplitude", "0.16*self.Scale" ); // a string literal in the Lua, not evaluated
		shake.SetKeyValue( "duration", 6 );
		shake.SetKeyValue( "radius", 163.84 * Scale.Value );
		shake.SetKeyValue( "frequency", 2.3 * Scale.Value );
		shake.SetPos( SplodePos );
		shake.Spawn();
		shake.Fire( "StartShake", "", 0.6 );
		shake.Fire( "kill", "", 8 );

		//Spawn the Vaporise rings thigno
		var rings = (GateNukeRings)ents.Create( "gate_nuke_rings" );
		rings.Setup( SplodePos, ang, Scale.Value );
		rings.Spawn();
		rings.Activate();

		//shatter glass
		foreach ( var v in ents.FindByClass( "func_breakable*" ) )
		{
			var dist = ( v.GetPos() - SplodePos ).Length;
			if ( dist < 7 * blastradius )
			{
				v.Fire( "Shatter", "", dist / 17e3 );
			}
		}

		// General big damage thing.
		//util.BlastDamage(self.Entity, self.Entity, self.SplodePos, blastradius, 41*self.Scale)
		// this creating bugs that kill player in shield, we still have damage in think function so...

		// Set up some final Varibles
		Time = CurTime();
		SplodeDist = Scale.Value;
		BaseDamage = 1.5e9 * Scale.Value;
		BlastSpeed = 40 * Scale.Value;
		MaxDist = 120 * Scale.Value;
		Rel = 0;
		Init = Time;
		LastDamagedShields = 0;
	}

	public string[] GateList =
	{
		"stargate_sg1",
		"stargate_atlantis",
		"stargate_universe",
		"stargate_orlin",
		"stargate_movie",
		"stargate_tollan",
		"stargate_infinity",
	};
	public string[] DHDList =
	{
		"dhd_sg1",
		"dhd_atlantis",
		"dhd_universe",
		"dhd_infinity",
	};

	/// <summary>(not class) == rhs: a boolean compared with a string, which Lua answers with false.</summary>
	static bool NotClassEquals( string cls, string rhs ) => false;

	public override bool Think()
	{
		Time = CurTime();
		Rel = Time - Init;
		SplodeDist = BlastSpeed * Rel;
		if ( SplodeDist > MaxDist )
		{
			SplodeDist = MaxDist;
		}

		if ( Rel > 20 ) return false;

		var ent = new List<Entity>();
		var entpos = new List<Vec3>();

		// Find some ents.
		foreach ( var v in ents.FindInSphere( SplodePos, SplodeDist ) )
		{
			if ( v.IsValid() )
			{
				ent.Add( v );
				entpos.Add( v.LocalToWorld( v.OBBCenter() ) ); //more accurate than getpos
			}
		}

		// Check if we can push them
		var (hit, hitpos) = StarGate.LOS( this, ent, entpos ); // ent,entpos = StarGate.LOS(self.Entity, ent, entpos)

		for ( int k = 0; k < hit.Count; k++ )
		{
			var v = hit[k];
			if ( v == null ) continue; // a nil hole of the Lua table: pairs skips it
			var dir = hitpos[k]!.Value - SplodePos;
			var vecang = dir.GetNormalized();
			var Damage = BaseDamage / ( 4 * Math.PI * Math.Pow( SplodeDist, 2 ) );
			var cls = v.GetClass();

			var allow = hook.Call( "StarGate.GateNuke.DamageEnt", null, v );
			if ( allow is false ) continue;

			if ( Rel < 5 )
			{
				if ( Damage >= 250 )
				{
					if ( v.IsPlayer() ) //if we've hit a Player
					{
						if ( !v.HasGodMode() )
						{
							v.SetModel( "models/player/charple.mdl" ); //burn it
							v.SetHealth( 1 );
						}
					}
					else if ( Array.IndexOf( GateList, cls ) >= 0 )
					{
						if ( Scale > 30 ) v.Remove();
						else if ( Scale > 20 && Scale < 30 ) ( (StargateBase)v ).WormHoleJump();
					}
					else if ( cls == "stargate_supergate" ) // i hope it will shut down gate
					{
						if ( Scale > 80 )
						{
							ReSpawnSupergate( v );
							v.Remove();
						}
					}
					else if ( Array.IndexOf( DHDList, cls ) >= 0 )
					{
						if ( Scale > 30 ) v.Remove();
						else if ( !( (DhdBase)v ).GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_dhd_protect" ).GetInt() ) || ( (DhdBase)v ).GateSpawnerSpawned && !util.tobool( GetConVar( "stargate_dhd_protect_spawner" ).GetInt() ) )
						{
							( (DhdBase)v ).DestroyEffect();
						}
					}
					else if ( cls == "npc_strider" ) //if we've hit a strider...
					{
						v.Fire( "break", "", 0.3 );
					}
					else if ( cls == "black_hole_power" )
					{
						var bh = (BlackHolePowerEntity)v;
						bh.blackHoleMass = bh.blackHoleMass + Damage * 2;
						var size = bh.blackHoleMass / 1000;
						v.SetCollisionBounds( Vector( -size, -size, -size ), Vector( size, size, size ) );
						v.PhysicsInitSphere( size, "metal_bouncy" );
						var bphys = v.GetPhysicsObject();
						if ( bphys != null && bphys.IsValid() )
						{
							bphys.Wake();
							bphys.EnableGravity( false );
							bphys.EnableDrag( false );
							bphys.EnableCollisions( false );
						}
					}
				}

				var phys = v.GetPhysicsObject();

				if ( cls.Contains( "prop" ) ) // string.find(class,"prop") ~= nil
				{
					v.Fire( "enablemotion", "", 0 ); //bye bye fort that took you 4 hours to make
					if ( IsValid( phys ) )
					{
						constraint.RemoveAll( v );
					}
				}

				// Push stuff, dont push black hole
				if ( phys != null && phys.IsValid() && NotClassEquals( cls, "black_hole_power" ) )
				{
					phys.ApplyForceCenter( vecang * ( 40 * phys.GetMass() * Scale!.Value ) );
				}
			}

			// Do general damage to the area
			dmgmul = Math.Pow( dir.Length * 100 / Scale!.Value, -2 );
			util.BlastDamage( this, this, hitpos[k]!.Value, 8, 2e6 * ( 20 - Rel ) * dmgmul );
		}

		if ( Rel - LastDamagedShields > 0.2 )
		{
			LastDamagedShields = Rel;
			DamageShields();
		}
		return false;
	}

	public void ReSpawnSupergate( Entity gate )
	{
		var pos = gate.GetPos() + Vector( 0, 0, 0 );
		var ang = gate.GetAngles();
		var f = gate.GetForward();
		var u = gate.GetUp();
		var r = gate.GetRight();

		Entity block;
		var radius = 2375;
		double x;
		double y;

		for ( int i = 1; i <= 72; i++ )
		{
			x = Math.Sin( math.rad( i * 5 ) ) * radius;
			y = Math.Cos( math.rad( i * 5 ) ) * radius;

			block = ents.Create( "prop_physics" );
			block.SetAngles( ang + Angle( 0, 0, 5 * i ) );
			block.SetPos( pos + f * 10 + u * y + r * x );
			block.SetModel( "models/Iziraider/supergate/segment.mdl" );
			block.Spawn();
			block.Activate();
		}
	}

	public void DamageShields()
	{
		foreach ( var v in StarGate.FindEntInsideSphere( SplodePos, SplodeDist, "shield" ) )
		{
			var dmgmul = 1 / Math.Pow( SplodePos.Distance( v.GetPos() ) * 50 / Scale!.Value, 2 );
			// v:Hit(self.Entity, self.SplodePos, dmg): the normal and fireFrequency are nil in the Lua (the zero vector and 0 here, as the shield reads nil)
			( (Wire.Cap.Shield.Shield)v ).Hit( this, SplodePos, 1e7 * ( 20 - Rel ) * dmgmul, Vec3.Zero, 0 );
		}

		foreach ( var v in StarGate.FindEntInsideSphere( SplodePos, SplodeDist, "shield_core_buble" ) )
		{
			var dmgmul = 1 / Math.Pow( SplodePos.Distance( v.GetPos() ) * 50 / Scale!.Value, 2 );
			( (Wire.Cap.Shield.ShieldCoreBuble)v ).Hit( this, SplodePos, 1e7 * ( 20 - Rel ) * dmgmul, Vec3.Zero, 0 );
		}
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "gate_nuke", () => new GateNuke() );
		w.Register( "gate_nuke#cl", () => new GateNukeCl() );
		GateNukeCl.Load( w );
	}
}

/// <summary>lua/entities/gate_nuke.lua, the <c>if CLIENT then</c> block.</summary>
public class GateNukeCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("gate_nuke", SGLanguage.GetMessage("gate_nuke")) end   (GAP: language.Add is not modelled)

	/// <summary>info = { Pos = Vector(0,0,0), Scale = 100 }: a Lua global of the client.</summary>
	public static (Vec3 Pos, double Scale) info = (Vec3.Zero, 100);

	public double Rel, SplodeDist, BlastSpeed, Time, Init;
	public bool HPIS, HPSS, HPBS;

	public bool NukeSunBeams() // All Credits for this goes to Jinto :}) -- Moustache
	{
		if ( !render.SupportsPixelShaders_2_0() ) return false;
		if ( !StarGate.VisualsWeapons( "cl_gate_nuke_sunbeams" ) ) return false;

		var pos = info.Pos;
		var viewdiff = ( pos - EyePos() );
		var viewdir = viewdiff.GetNormalized();
		var viewdist = viewdiff.Length;
		var eyedir = EyeAngles().Forward();

		// Calculate the dot product of our view.
		var dot = ( viewdir.Dot( EyeVector() ) - 0.8 ) * 5;

		// Die percent
		var dp = math.Clamp( 2 - Rel / 10, 0, 1 );

		// Multiply
		dot = dot * dp * info.Scale / 100;

		// Sun beams
		var screenpos = ( EyePos() + viewdir * viewdist * 0.5 ).ToScreen();

		if ( dot > 0 )
		{
			DrawSunbeams(
				0.95,
				0.5 * dot,
				0.075,
				screenpos.x / ScrW(),
				screenpos.y / ScrH()
			);
		}
		return true;
	}

	static void NukeSunBeamInfo( UserMessage Info ) // I could just do this with network varibles but there sent the same way soo... meh.
	{
		var pos = Info.ReadVector();
		var scale = Info.ReadFloat();
		info = (pos, scale);
	}

	/// <summary>The file level of the client block: usermessage.Hook("NukeSunBeamsInfoXD", NukeSunBeamInfo).</summary>
	public static void Load( GmodWorld w )
	{
		usermessage.Hook( "NukeSunBeamsInfoXD", NukeSunBeamInfo );
	}

	//###################### EVERYTHING BELOW IS TETABONITA'S

	static readonly string sndWaveBlast = Sound( "ambient/levels/streetwar/city_battle11.wav" );
	static readonly string sndWaveIncoming = Sound( "ambient/levels/labs/teleport_preblast_suckin1.wav" );
	static readonly string sndSplode = Sound( "ambient/explosions/explode_6.wav" );
	static readonly string sndRumble = Sound( "ambient/explosions/exp1.wav" );
	static readonly string sndPop = Sound( "weapons/pistol/pistol_fire3.wav" );

	public override void Initialize()
	{
		SplodeDist = 1000;
		BlastSpeed = 4000;
		SplodeDist = 0;
		Time = CurTime();
		Init = Time;
		Rel = 0;
		HPIS = false;
		HPSS = false;
		HPBS = false;

		hook.Add( "RenderScreenspaceEffects", "NukeSunBeams", _ => { NukeSunBeams(); return null; } );
		surface.PlaySound( sndRumble );
	}

	public override bool Think()
	{
		Time = CurTime();
		Rel = Time - Init;

		if ( Rel > 20 ) return false;

		SplodeDist = BlastSpeed * Rel;

		var EntPos = GetPos();
		var CurDist = ( EntPos - LocalPlayer().GetPos() ).Length;

		if ( CurDist < 900 + BlastSpeed )
		{
			HPIS = true;
		}

		if ( !HPSS )
		{
			timer.Simple( CurDist / 18e3, () => PlaySplodeSound( 7e5 / CurDist ) );
			HPSS = true;
		}

		if ( Rel < 7 )
		{
			if ( ( !HPIS ) && SplodeDist + BlastSpeed * 1.6 > CurDist )
			{
				surface.PlaySound( sndWaveIncoming );
				HPIS = true;
			}

			if ( ( !HPBS ) && SplodeDist + BlastSpeed * 0.2 > CurDist )
			{
				surface.PlaySound( sndWaveBlast );
				HPBS = true;
			}
		}
		return false;
	}

	public static void PlaySplodeSound( double volume )
	{
		if ( volume > 400 )
		{
			surface.PlaySound( sndSplode );
			return;
		}

		if ( volume < 60 ) volume = 60;

		LocalPlayer().EmitSound( sndSplode, volume, 100 );
	}

	public static void PlayPopSound( Entity ent )
	{
		ent.EmitSound( sndPop, 500, 100 );
	}

	public override void Draw()
	{
	}

	public override void OnRemove()
	{
		hook.Remove( "RenderScreenspaceEffects", "NukeSunBeams" );
	}
}
