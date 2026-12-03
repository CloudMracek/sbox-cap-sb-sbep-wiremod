using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.GateExtras;

/// <summary>lua/entities/brazier.lua (Madman07), the SERVER block: a brazier with a fire and a lamp.</summary>
public class BrazierEntity : Entity
{
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public string PrintName = "Braziers";
	public string Author = "Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";

	// ENT.Spawnable = false; ENT.AdminSpawnable = false

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see GateExtrasClasses.Register)
	// AddCSLuaFile();

	public string Act = "";
	public Vec3 Pos;
	public Entity? FireEnt, LampEnt;

	public override void Initialize()
	{
		SetName( "Brazier" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );

		CreateWireInputs( "Disable Fire" );
		CreateWireOutputs( "Fire ON" );

		Act = "5";
		if ( ( GetModel() ?? "" ).Contains( "ori" ) ) Pos = new Vec3( 0, 0, OBBMaxs().Z - 25 );
		else Pos = new Vec3( 0, 0, OBBMaxs().Z );

		MakeFire();
		Light();
		SetWire( "Fire ON", true );
	}

	public override void TriggerInput( string k, object? v )
	{
		if ( k == "Disable Fire" )
		{
			if ( System.Convert.ToDouble( v ?? 0.0 ) > 0 )
			{
				if ( IsValid( FireEnt ) )
				{
					FireEnt!.Remove();
				}
				if ( IsValid( LampEnt ) )
				{
					LampEnt!.Remove();
				}
				SetWire( "Fire ON", false );
			}
			else
			{
				MakeFire();
				Light();
				SetWire( "Fire ON", true );
			}
		}
	}

	public void MakeFire()
	{
		if ( IsValid( FireEnt ) ) return;
		var fire = ents.Create( "env_fire" );

		fire.SetKeyValue( "health", "5" );
		fire.SetKeyValue( "firesize", Act );
		fire.SetKeyValue( "fireattack", "1" );
		fire.SetKeyValue( "damagescale", "5" );
		fire.SetKeyValue( "spawnflags", "159" );

		fire.SetPos( LocalToWorld( Pos ) );
		fire.Spawn();
		fire.Activate();
		fire.Fire( "StartFire", "", 0 );
		fire.SetParent( this );
		FireEnt = fire;
	}

	public void Light()
	{
		if ( IsValid( LampEnt ) ) return;
		var lamp = ents.Create( "gmod_light" );
		if ( !IsValid( lamp ) ) { Remove(); return; }

		lamp.SetColor( Color( 255, 128, 0 ) );
		if ( lamp is GmodLight gl ) // if (lamp.SetBrightness) then
		{
			gl.SetBrightness( 2 );
			gl.SetLightSize( 200 );
		}

		lamp.SetPos( LocalToWorld( Pos ) );
		lamp.Spawn();
		( lamp as GmodLight )?.Toggle();
		lamp.SetRenderMode( RENDERMODE_NONE );
		lamp.SetParent( this );
		lamp.SetSolid( SOLID_NONE );

		LampEnt = lamp;
	}

	public override void OnRemove()
	{
		if ( IsValid( FireEnt ) )
		{
			FireEnt!.Remove();
		}
		if ( IsValid( LampEnt ) )
		{
			LampEnt!.Remove();
		}
	}

	// end

	/// <summary>The file body at load: scripted_ents.Register of "brazier".</summary>
	public static void Register( GmodWorld w ) => w.Register( "brazier", () => new BrazierEntity() );
}
