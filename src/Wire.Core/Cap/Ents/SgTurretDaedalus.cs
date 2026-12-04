using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sg_turret_daedalus.lua (Madman07, Copyright (C) 2011): the Daedalus turret, driven by sg_vehicle_daedalus.</summary>
public class SgTurretDaedalus : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Daedalus Turret";
	public string Author = "Madman07";
	public string Instructions = "";
	public string Contact = "madman097@gmail.com";
	public string Category = "Stargate Carter Addon Pack: Ships";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("ship")) then return end
	// AddCSLuaFile()

	public double Speed = 0.5;
	public double DownClamp = 0;
	public double UpClamp = 60;

	public Entity? Parent; // set by the vehicle that owns the turret (bullet.Attacker = self.Parent)
	public double Pitch, Yaw;
	public bool CanFire;
	public TraceRes StargateTrace = null!;

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		SetName( "Daedalus Turret" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		Pitch = 0;
		Yaw = 0;
		CanFire = true;
	}

	//-----------------------------------PHYS----------------------------------

	public void Aim( Vec3 target )
	{
		// calculate local angles for target
		var ShootAngle = SourceMath.VectorAngles( target - GetPos() );
		ShootAngle = WorldToLocalAngles( ShootAngle );

		var new_p = math.NormalizeAngle( ShootAngle.P );
		var new_y = math.NormalizeAngle( ShootAngle.Y );

		Pitch = math.ApproachAngle( Pitch, new_p, Speed );
		Yaw = math.ApproachAngle( Yaw, new_y, Speed );

		var newpitch = math.Clamp( Pitch, DownClamp, UpClamp );
		SetPoseParameter( "turret_pitch", newpitch );
		SetPoseParameter( "turret_yaw", Yaw );
	}

	//-----------------------------------SHOOT----------------------------------

	public void DoShoot()
	{
		if ( CanFire )
		{
			Shoot( 1 );
			Shoot( 2 );
		}
	}

	public void Shoot( int cann )
	{
		CanFire = false;
		var att = new[]
		{
			"Fire1",
			"Fire2"
		};

		var data = GetAttachment( LookupAttachment( att[cann - 1] ) );
		if ( data == null ) return; // if(not (data and data.Pos and data.Ang)) then return end

		StargateTrace = StarGate.Trace.New( data.Pos + SourceMath.AngleVectors( data.Ang ).Forward * 100, data.Pos + SourceMath.AngleVectors( data.Ang ).Forward * 1e14, (Entity?)null ); // Lua: 2 arguments, no ignore

		var mat = StargateTrace.MatType;
		var smoke = 1;
		if ( StargateTrace.HitSky || ( mat == MAT_FLESH ) || ( mat == MAT_METAL ) || ( mat == MAT_GLASS ) ) smoke = 0;

		var fx = new EffectData();
		fx.SetStart( data.Pos );
		fx.SetOrigin( StargateTrace.HitPos );
		fx.SetMagnitude( smoke );
		fx.SetRadius( 1 );
		util.Effect( "Bullet_tracer", fx );

		var effectdata = new EffectData();
		effectdata.SetOrigin( data.Pos );
		effectdata.SetAngles( data.Ang );
		effectdata.SetScale( 2 );
		util.Effect( "MuzzleEffect", effectdata );

		var damage = StarGateCfg.Get( "ship_railgun", "damage", 10.0 );
		// GAP: the Lua sets bullet.Dir = data.Ang (an Angle where FireBullets wants a Vector); the shim takes the forward vector of that angle
		var bullet = new GameBullet
		{
			Src = data.Pos,
			Attacker = Parent?.Backing,
			Dir = SourceMath.AngleVectors( data.Ang ).Forward,
			Spread = new Vec3( 0.01, 0.01, 0 ),
			Num = 1,
			Damage = damage,
			Force = damage,
			Tracer = 0,
		};
		FireBullets( bullet );

		// self:EmitSound(self.Sounds.Shoot,100,math.random(98,102));
		util.ScreenShake( data.Pos, 1, 2.5, 0.5, 500 );

		timer.Simple( 0.03, () => { CanFire = true; } );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sg_turret_daedalus", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "sg_turret_daedalus", () => new SgTurretDaedalus() );
	}
}
