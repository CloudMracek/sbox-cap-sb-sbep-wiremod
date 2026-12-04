using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ships;

/// <summary>
/// lua/entities/302turret.lua (Shadow): the railgun turret of the F-302. ENT.Type = "anim", ENT.Base = "base_anim", ENT.Spawnable = false.
/// The client half is only language.Add("f302", SGLanguage.GetMessage("entity_f302")) (the death notice text, the engine layer's).
/// </summary>
public class Turret302 : Entity
{
	public override string? Type => "anim";
	public string PrintName = "302 Turret";
	public string Author = "Shadow";
	public bool Spawnable = false;

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end
	// AddCSLuaFile()

	public string Railgunsound = Sound( "f302/f302_railgun.wav" );
	/// <summary>self.Firing, self.Turret (1 or 2) and self.Parent are written by the F-302 (e.Turret = 1 ...).</summary>
	public bool Firing;
	public int Turret;
	public Entity? Parent;

	public override void Initialize()
	{
		SetModel( "models/sandeno/naquadah_bottle.mdl" );
		SetSolid( SOLID_NONE );
		SetMoveType( MOVETYPE_NONE );
		PhysicsInit( SOLID_VPHYSICS );
		SetRenderMode( RENDERMODE_TRANSALPHA );
		Firing = false;
		SetColor( Color( 255, 255, 255, 0 ) );
	}

	public override bool Think()
	{
		if ( Firing )
		{
			Bullets();
			EmitSound( Railgunsound, 100, 100 );
		}
		return false;
	}

	public void Bullets()
	{
		var bullet = new GameBullet();
		bullet.Src = GetPos();
		bullet.Attacker = Backing;
		if ( Turret == 1 )
		{
			bullet.Dir = GetForward() + GetRight() * 0.1;
		}
		else if ( Turret == 2 )
		{
			bullet.Dir = GetForward() + GetRight() * -0.1;
		}
		bullet.Spread = Vector( 0.01, 0.01, 0.01 );
		bullet.Num = 3;
		bullet.Damage = 60;
		bullet.Force = 55;
		bullet.Tracer = 4;
		bullet.TracerName = "AR2Tracer";

		FireBullets( bullet );
	}

	public static void Register( GmodWorld w )
	{
		w.Register( "302turret", () => new Turret302() );
	}
}
