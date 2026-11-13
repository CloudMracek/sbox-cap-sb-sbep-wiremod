using System;
using System.Collections.Generic;
using Wire.Gates;

namespace Wire.Entities;

/// <summary>gmod_wire_turret: fires bullets along its forward axis.</summary>
public class WireTurret : WireDevice
{
	public override string ClassName => "gmod_wire_turret";
	public override string PrintName => "Wire Turret";
	public override string WireDebugName => "Turret";

	static readonly HashSet<string> ValidTracers = new() { "", "AR2Tracer", "AirboatGunHeavyTracer", "AirboatGunTracer", "HelicopterTracer", "LaserTracer", "ToolTracer", "Tracer" };

	public double NextShoot, Delay, Damage, Force, Spread, TracerNum;
	public int NumBullets = 1;
	public bool Firing;
	public string? Sound;
	public string Tracer = "";
	public Vec3 Attachment;
	/// <summary>The bullet table handed to FireBullets (reused between shots, like the Lua).</summary>
	public readonly GameBullet Bullet = new() { Num = 1, Spread = Vec3.Zero, Tracer = 1, TracerName = "Tracer", Force = 0, Damage = 0 };

	public WireTurret( WireWorld w ) : base( w )
	{
		InitAttachment();
		WireLib.CreateInputs( this, new[] { "Fire (Automatic fire)", "Shoot (Single shoot)", "Force", "Damage", "NumBullets", "Spread", "Delay", "Sound [STRING]", "Tracer [STRING]" } );
		WireLib.CreateOutputs( this, new[] { "HitEntity [ENTITY]", "Bullet [RANGER]" } );
		NextThink( World.CurTime );
	}

	public override bool WantsThink => true;

	/// <summary>Initialize's muzzle position: attachment 1 in local space (zero for none); run again once the entity is attached.</summary>
	public void InitAttachment()
	{
		var e = GameEntity;
		var att = e?.GetAttachment( 1 );
		Attachment = att != null && e != null ? e.WorldToLocal( att.Pos ) : Vec3.Zero;
		Bullet.Inflictor = e;
	}

	void BulletCallback( TraceResult trace )
	{
		Out( "Bullet", trace );
		Out( "HitEntity", trace.Entity is { } t ? WireEntityRef.Of( t ) : WireEntityRef.Null );
	}

	public void FireShoot()
	{
		var now = World.CurTime;
		if ( NextShoot > now ) return;
		var e = GameEntity;
		if ( Sound != null ) e?.EmitSound( Sound, 75, null, null );
		var origin = e?.LocalToWorld( Attachment ) ?? Attachment;
		var angles = e?.GetAngles() ?? Ang.Zero;
		Bullet.Src = origin;
		Bullet.Dir = e?.GetForward() ?? new Vec3( 1, 0, 0 );
		Bullet.Attacker = GetPlayer();
		Bullet.Callback = Outputs!["HitEntity"].Connected.Count > 0 || Outputs["Bullet"].Connected.Count > 0 ? BulletCallback : null;
		NextShoot = now + Delay;
		e?.FireBullets( Bullet, true );
		World.Game?.Effect( "MuzzleEffect", origin );
	}

	public override bool Think()
	{
		if ( Firing ) FireShoot();
		NextThink( World.CurTime );
		return true;
	}

	bool CvarOn( string name ) => (World.Game?.GetCvarNumber( name, 1 ) ?? 1) != 0;

	public void SetSound( string? path ) => Sound = path == null ? null : (World.Game == null ? path : World.Game.SoundExists( path, null ));

	public void SetDelay( double delay ) => Delay = Lua.Max( delay, World.Game?.GetCvarNumber( "wire_turret_delay_minimum", 0.01 ) ?? 0.01 );

	public void SetNumBullets( double n )
	{
		NumBullets = CvarOn( "wire_turret_numbullets_enabled" ) ? (int)G.Clamp( Math.Floor( n ), 1, 10 ) : 1;
		Bullet.Num = NumBullets;
	}

	public void SetTracer( string tracer )
	{
		tracer = tracer.Trim();
		Tracer = CvarOn( "wire_turret_tracer_enabled" ) && ValidTracers.Contains( tracer ) ? tracer : "";
		Bullet.TracerName = Tracer;
	}

	public void SetSpread( double spread )
	{
		Spread = G.Clamp( spread, 0, 5 );
		Bullet.Spread = new Vec3( Spread, Spread, 0 );
	}

	public void SetDamage( double damage ) { Damage = G.Clamp( damage, 0, 100 ); Bullet.Damage = Damage; }
	public void SetForce( double force ) { Force = G.Clamp( force, 0, 5000 ); Bullet.Force = Force; }

	public void SetTraceNum( double n )
	{
		TracerNum = CvarOn( "wire_turret_tracer_enabled" ) ? G.Clamp( Math.Floor( n ), 0, 15 ) : 0;
		Bullet.Tracer = TracerNum;
	}

	public override void TriggerInput( string name, object value, OutputIterator? iter )
	{
		switch ( name )
		{
			case "Fire": Firing = (double)value > 0; break;
			case "Shoot": if ( (double)value > 0 ) FireShoot(); break;
			case "Force": SetForce( (double)value ); break;
			case "Damage": SetDamage( (double)value ); break;
			case "NumBullets": SetNumBullets( (double)value ); break;
			case "Spread": SetSpread( (double)value ); break;
			case "Delay": SetDelay( (double)value ); break;
			case "Sound": SetSound( (string)value ); break;
			case "Tracer": SetTracer( (string)value ); break;
		}
	}

	public void Setup( double delay, double damage, double force, string? sound, double numbullets, double? spread, string tracer, double? tracernum )
	{
		SetForce( force );
		SetDelay( delay );
		SetSound( sound );
		SetDamage( damage );
		SetSpread( spread ?? 0.1 );
		SetTracer( tracer );
		SetTraceNum( tracernum ?? 0 );
		SetNumBullets( numbullets );
		NextShoot = 0;
		InitAttachment();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "delay", 0.05 ), Num( s, "damage", 10 ), Num( s, "force", 1 ), Str( s, "sound", "" ), Num( s, "numbullets", 1 ),
			s.ContainsKey( "spread" ) ? Num( s, "spread", 0.1 ) : null, Str( s, "tracer", "" ), s.ContainsKey( "tracernum" ) ? Num( s, "tracernum", 0 ) : null );

	public override Dictionary<string, object> Settings => new()
	{
		["delay"] = Delay, ["damage"] = Damage, ["force"] = Force, ["sound"] = Sound ?? "", ["numbullets"] = (double)NumBullets,
		["spread"] = Spread, ["tracer"] = Tracer, ["tracernum"] = TracerNum,
	};
}

/// <summary>Shared colour helper of the explosives.</summary>
static class ExplosiveColor
{
	/// <summary>Color(255, c, c, 255) with the channel truncated to a byte.</summary>
	public static WireColor Tint( double c, double a = 255 ) => new( 255, Math.Clamp( Math.Truncate( c ), 0, 255 ), Math.Clamp( Math.Truncate( c ), 0, 255 ), Math.Clamp( Math.Truncate( a ), 0, 255 ) );
}

/// <summary>gmod_wire_explosive: a prop with health that explodes on a trigger or at zero health.</summary>
public class WireExplosive : WireDevice
{
	public override string ClassName => "gmod_wire_explosive";
	public override string PrintName => "Wire Explosive";
	public override string WireDebugName => "Explosive";

	public bool Exploding, Reloading;
	public string NormInfo = "";
	public double Count, ExplodeTime, ReloadTime, CountTime;
	public double Key, Damage, DelayTime, Radius, DelayReloadTime, MaxHealth_ = 100;
	public bool RemoveAfter, AffectOther, NotAffected, BulletProof, ExplosionProof, FallProof, ExplodeAtZero, ResetAtExplode, FireEffect, ColorEffect, InvisibleAtZero;
	double health = 100;

	public WireExplosive( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "Detonate", "ResetHealth" } );
		SetMaxHealth( 100 );
		SetHealth( 100 );
		WireLib.CreateOutputs( this, new[] { "Health" } );
		NextThink( World.CurTime );
	}

	public override bool WantsThink => true;

	public double Health => GameEntity != null ? GameEntity.Health() : health;
	void SetHealth( double h ) { health = h; GameEntity?.SetHealth( h ); }
	void SetMaxHealth( double h ) { MaxHealth_ = h; GameEntity?.SetMaxHealth( h ); }
	double MaxHealthValue => GameEntity != null ? GameEntity.GetMaxHealth() : MaxHealth_;

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname == "Detonate" )
		{
			if ( !Exploding && !Reloading && Math.Abs( (double)value ) == Key ) Trigger();
		}
		else if ( iname == "ResetHealth" ) ResetHealth();
	}

	public void Setup( double key, double damage, double delaytime, bool removeafter, double radius, bool affectother, bool notaffected, double delayreloadtime,
		double maxhealth, bool bulletproof, bool explosionproof, bool fallproof, bool explodeatzero, bool resetatexplode, bool fireeffect, bool coloreffect, bool invisibleatzero )
	{
		Key = key;
		Damage = Math.Clamp( damage, 0, 1500 );
		DelayTime = delaytime;
		RemoveAfter = removeafter;
		Radius = G.Clamp( radius, 1, World.Game?.GetCvarNumber( "wire_explosive_range", 512 ) ?? 512 );
		AffectOther = affectother; NotAffected = notaffected;
		DelayReloadTime = delayreloadtime;
		BulletProof = bulletproof; ExplosionProof = explosionproof; FallProof = fallproof;
		ExplodeAtZero = explodeatzero; ResetAtExplode = resetatexplode;
		FireEffect = fireeffect; ColorEffect = coloreffect; InvisibleAtZero = invisibleatzero;
		SetMaxHealth( maxhealth );
		ResetHealth();
		SetHealth( maxhealth );
		Out( "Health", maxhealth );

		NormInfo = "";
		if ( Damage > 0 ) NormInfo += "Damage: " + Lua.Num( Damage );
		if ( Radius > 0 || DelayTime > 0 ) NormInfo += "\n";
		if ( Radius > 0 ) NormInfo += " Rad: " + Lua.Num( Radius );
		if ( DelayTime > 0 ) NormInfo += " Delay: " + Lua.Num( DelayTime );
		ShowOutput();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "key", 1 ), Num( s, "damage", 0 ), Num( s, "delaytime", 0 ), Flag( s, "removeafter", false ), Num( s, "radius", 300 ),
			Flag( s, "affectother", false ), Flag( s, "notaffected", false ), Num( s, "delayreloadtime", 0 ), Num( s, "maxhealth", 100 ),
			Flag( s, "bulletproof", false ), Flag( s, "explosionproof", false ), Flag( s, "fallproof", false ), Flag( s, "explodeatzero", true ),
			Flag( s, "resetatexplode", false ), Flag( s, "fireeffect", true ), Flag( s, "coloreffect", true ), Flag( s, "invisibleatzero", false ) );

	public override Dictionary<string, object> Settings => new()
	{
		["key"] = Key, ["damage"] = Damage, ["delaytime"] = DelayTime, ["removeafter"] = RemoveAfter, ["radius"] = Radius, ["affectother"] = AffectOther,
		["notaffected"] = NotAffected, ["delayreloadtime"] = DelayReloadTime, ["maxhealth"] = MaxHealth_, ["bulletproof"] = BulletProof,
		["explosionproof"] = ExplosionProof, ["fallproof"] = FallProof, ["explodeatzero"] = ExplodeAtZero, ["resetatexplode"] = ResetAtExplode,
		["fireeffect"] = FireEffect, ["coloreffect"] = ColorEffect, ["invisibleatzero"] = InvisibleAtZero,
	};

	public void ResetHealth()
	{
		SetHealth( MaxHealthValue );
		Out( "Health", MaxHealthValue );
		Exploding = false;
		Reloading = false;
		Count = 0;
		GameEntity?.Extinguish();
		if ( ColorEffect ) GameEntity?.SetColor( new WireColor( 255, 255, 255, 255 ) );
		GameEntity?.SetNoDraw( false );
		ShowOutput();
	}

	/// <summary>ENT:OnTakeDamage(dmginfo); the host passes the damage after applying the physics push (TakePhysicsDamage) itself.</summary>
	public void OnTakeDamage( GameDamage dmg )
	{
		var inflictor = dmg.Inflictor;
		if ( inflictor is { IsValid: true } && inflictor.ClassName == "gmod_wire_explosive" && !AffectOther ) return;
		if ( (dmg.IsBulletDamage() && BulletProof) || (dmg.IsExplosionDamage() && ExplosionProof) || (dmg.IsFallDamage() && FallProof) ) return;
		if ( Health > 0 )
		{
			var h = Health - dmg.Damage;
			if ( h < 0 ) h = 0;
			SetHealth( h );
			Out( "Health", h );
			ShowOutput();
			if ( ColorEffect )
			{
				var c = h == 0 ? 0 : 255 * (h / MaxHealthValue);
				GameEntity?.SetColor( ExplosiveColor.Tint( c ) );
			}
			if ( h == 0 && ExplodeAtZero ) Trigger();
		}
	}

	public void Trigger()
	{
		if ( DelayTime > 0 )
		{
			ExplodeTime = World.CurTime + DelayTime;
			if ( FireEffect ) GameEntity?.Ignite( DelayTime + 3, 0 );
		}
		Exploding = true;
		CountTime = 0;
	}

	public override bool Think()
	{
		var now = World.CurTime;
		if ( Exploding )
		{
			if ( ExplodeTime < now ) Explode();
		}
		else if ( Reloading )
		{
			if ( ReloadTime < now )
			{
				Reloading = false;
				if ( ResetAtExplode ) ResetHealth(); else ShowOutput();
			}
		}
		if ( CountTime < now )
		{
			double t = 0;
			if ( Exploding ) t = ExplodeTime;
			else if ( Reloading ) t = ReloadTime;
			if ( t > 0 )
			{
				Count = Math.Ceiling( t - now );
				ShowOutput();
			}
			CountTime = now + 1;
		}
		NextThink( now + 0.05 );
		return true;
	}

	public void Explode()
	{
		if ( !IsValid ) return;
		var e = GameEntity;
		e?.Extinguish();
		if ( !Exploding ) return;
		var ply = GetPlayer();
		if ( InvisibleAtZero )
		{
			e?.SetCollisionGroup( 1 ); // COLLISION_GROUP_DEBRIS
			e?.SetNoDraw( true );
			e?.SetColor( new WireColor( 255, 255, 255, 0 ) );
		}
		var pos = e?.GetPos() ?? Vec3.Zero;
		if ( Damage > 0 ) World.Game?.BlastDamage( e, ply, pos, Radius, Damage );
		World.Game?.Effect( "Explosion", pos );
		if ( RemoveAfter )
		{
			Remove();
			return;
		}
		Exploding = false;
		Reloading = true;
		ReloadTime = World.CurTime + Math.Max( World.Game?.GetCvarNumber( "wire_explosive_delay", 0.2 ) ?? 0.2, DelayReloadTime );
		CountTime = 0;
		ShowOutput();
	}

	void ShowOutput()
	{
		string txt;
		var e = GameEntity;
		if ( Reloading && DelayReloadTime > 0 )
		{
			txt = "Rearming... " + Lua.Num( Count );
			if ( ColorEffect && !InvisibleAtZero ) e?.SetColor( ExplosiveColor.Tint( 255 * ((DelayReloadTime - Count) / DelayReloadTime) ) );
			if ( InvisibleAtZero )
			{
				e?.SetNoDraw( false );
				e?.SetColor( new WireColor( 255, 255, 255, Math.Clamp( Math.Truncate( 255 * ((DelayReloadTime - Count) / DelayReloadTime) ), 0, 255 ) ) );
				e?.SetRenderMode( 4 ); // RENDERMODE_TRANSALPHA
			}
		}
		else if ( Exploding ) txt = "Triggered... " + Lua.Num( Count );
		else txt = NormInfo + "\nHealth: " + Lua.Num( Health ) + "/" + Lua.Num( MaxHealthValue );
		SetOverlayText( txt );
	}
}

/// <summary>gmod_wire_simple_explosive: explodes when the key is received, once until released.</summary>
public class WireSimpleExplosive : WireDevice
{
	public override string ClassName => "gmod_wire_simple_explosive";
	public override string PrintName => "Wire Simple Explosive";
	public override string WireDebugName => "Simple Explosive";

	public double Key, Damage, Radius, DisabledUntil;
	public bool RemoveAfter, Exploded;
	public string NormInfo = "";

	public WireSimpleExplosive( WireWorld w ) : base( w )
	{
		DisabledUntil = World.CurTime;
		WireLib.CreateInputs( this, new[] { "Detonate" } );
	}

	public void Setup( double key, double damage, bool removeafter, double radius )
	{
		Key = key;
		Damage = Math.Min( damage, 1500 );
		RemoveAfter = removeafter;
		Radius = G.Clamp( radius, 1, World.Game?.GetCvarNumber( "wire_explosive_range", 512 ) ?? 512 );
		Exploded = false;
		NormInfo = Damage > 0 ? "Damage: " + Lua.Num( Math.Floor( Damage ) ) + "\nRadius: " + Lua.Num( Math.Floor( Radius ) ) : "Radius: " + Lua.Num( Math.Floor( Radius ) );
		ShowOutput();
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Num( s, "key", 1 ), Num( s, "damage", 200 ), Flag( s, "removeafter", false ), Num( s, "radius", 300 ) );

	public override Dictionary<string, object> Settings => new() { ["key"] = Key, ["damage"] = Damage, ["removeafter"] = RemoveAfter, ["radius"] = Radius };

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		if ( iname != "Detonate" ) return;
		var v = (double)value;
		if ( !Exploded && Math.Abs( v ) == Key ) Explode();
		else if ( v == 0 ) Exploded = false;
	}

	public void Explode()
	{
		if ( !IsValid ) return;
		if ( Exploded ) return;
		if ( DisabledUntil > World.CurTime ) return;
		DisabledUntil = World.CurTime + (World.Game?.GetCvarNumber( "wire_explosive_delay", 0.2 ) ?? 0.2);
		var e = GameEntity;
		var pos = e?.GetPos() ?? Vec3.Zero;
		if ( Damage > 0 ) World.Game?.BlastDamage( e, GetPlayer(), pos, Radius, Damage );
		World.Game?.Effect( "Explosion", pos );
		Exploded = true;
		ShowOutput();
		if ( RemoveAfter ) Remove();
	}

	void ShowOutput() => SetOverlayText( (Exploded ? "Exploded\n" : "Explosive\n") + NormInfo );
}

/// <summary>gmod_wire_igniter: sets whatever its beam points at on fire.</summary>
public class WireIgniter : WireDevice
{
	public override string ClassName => "gmod_wire_igniter";
	public override string PrintName => "Wire Igniter";
	public override string WireDebugName => "Igniter";

	public bool TargetPlayers;
	public double BeamLength, IgniteLength = 10;

	public WireIgniter( WireWorld w ) : base( w )
	{
		WireLib.CreateInputs( this, new[] { "A", "Length", "Extinguish" } );
		Setup( false, 2048 );
	}

	public void Setup( bool targetPlayers, double? range )
	{
		TargetPlayers = targetPlayers;
		if ( range != null ) BeamLength = range.Value;
	}

	public override void ApplySettings( IReadOnlyDictionary<string, object> s )
		=> Setup( Flag( s, "TargetPlayers", false ), s.ContainsKey( "Range" ) ? Num( s, "Range", 2048 ) : null );

	public override Dictionary<string, object> Settings => new() { ["TargetPlayers"] = TargetPlayers, ["Range"] = BeamLength };

	IGameEntity? DoTrace()
	{
		var e = GameEntity;
		var game = World.Game;
		if ( e == null || game == null ) return null;
		var start = e.GetPos();
		var trace = game.TraceLine( new TraceData { Start = start, EndPos = start + e.GetUp() * BeamLength, Filter = new[] { e } } );
		var allow = game.GetCvarNumber( "sbox_wire_igniters_allowtrgply", 1 ) > 0;
		var hit = trace.Entity;
		if ( hit is not { IsValid: true } ) return null;
		if ( !game.CanProperty( GetPlayer(), hit, "ignite" ) ) return null;
		if ( hit.IsPlayer() && (!TargetPlayers || !allow) ) return null;
		if ( hit.IsWorld() ) return null;
		return hit;
	}

	public override void TriggerInput( string iname, object value, OutputIterator? iter )
	{
		var v = (double)value;
		if ( iname == "A" )
		{
			if ( v == 0 ) return;
			var target = DoTrace();
			if ( target == null ) return;
			target.Extinguish();
			target.Ignite( IgniteLength, 0 );
		}
		else if ( iname == "Length" ) IgniteLength = Math.Min( v, World.Game?.GetCvarNumber( "sbox_wire_igniters_maxlen", 30 ) ?? 30 );
		else if ( iname == "Extinguish" )
		{
			if ( v == 0 ) return;
			DoTrace()?.Extinguish();
		}
	}
}
