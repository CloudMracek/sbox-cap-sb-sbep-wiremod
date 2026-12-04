using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/shield_core_flash_atl.lua (Shield Core flash effect Atlantis, Copyright (C) 2011 Madman07): the atlantis shield bubble that wipes in or out along a clip plane.</summary>
public sealed class ShieldCoreFlashAtl : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "shield_core_flash_atl", () => new ShieldCoreFlashAtl() );

	public static MaterialRef Atlantis = Material( "effects/atlantisa" );
	public static MaterialRef Refract = Material( "effects/atlantisb" );

	double Status;
	Vec3 Siz;
	string Mod = "";
	Ang Ang;
	Vec3 Pos;
	double Time;
	double? LifeTime;
	Vec3 Normal;
	Entity? Parent;
	bool Draw;

	public override void Init( EffectData data )
	{
		var ent = data.GetEntity();
		if ( !IsValid( ent ) ) return;
		Status = data.GetMagnitude();
		Siz = ent!.GetNetworkedVector( "Size", Vector( 100, 100, 100 ) ) - Vector( 10, 10, 10 );
		Siz = Siz / 512;
		Mod = ent.GetNWString( "Mod" );
		Ang = ent.GetNWAngle( "Ang", Angle( 0, 0, 0 ) );
		Pos = ent.GetNWVector( "Pos", Vector( 0, 0, 0 ) );
		Entity.SetModel( Mod ); // Model(self.Mod)
		Entity.SetPos( ent.LocalToWorld( Pos ) );
		Entity.SetAngles( ent.GetAngles() + Ang );
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
		Time = 5;
		LifeTime = CurTime() + Time;
		Normal = Vector( 0, 0, -1 );
		var shield = ent["ShieldBubble"] as Entity;
		if ( IsValid( shield ) )
		{
			if ( Status == 0 )
			{
				shield!.Remove();
			}
		}
		ent["ShieldBubble"] = Entity;
		Parent = ent;
		Draw = true;
	}

	public override bool Think()
	{
		if ( LifeTime == null || LifeTime < CurTime() && Status == 0 ) return false;
		else return true;
	}

	public override void Render()
	{
		if ( Draw )
		{
			if ( !IsValid( Parent ) ) return;
			Entity.SetPos( Parent!.LocalToWorld( Pos ) );
			Entity.SetAngles( Parent.GetAngles() + Ang );
			var mat = Matrix();
			mat.Scale( Siz );
			Entity.EnableMatrix( "RenderMultiply", mat );
			var ( mn, mx ) = GetRenderBounds();
			mn = mn.Mul( Siz );
			mx = mx.Mul( Siz );
			var Up = ( mx - mn ).GetNormal();
			var Bottom = GetPos() + mn;
			var Top = GetPos() + mx;
			var Fraction = ( LifeTime!.Value - CurTime() ) / Time;
			Fraction = math.Clamp( Fraction, 0, 1 );
			var Lerped = Vector( 1, 1, 1 );
			if ( Status > 0.5 )
			{
				Lerped = LerpVector( Fraction, Top, Bottom );
			}
			else
			{
				Lerped = LerpVector( Fraction, Bottom, Top );
			}
			var distance = Normal.Dot( Vector( 0, 0, Lerped.Z ) );
			var uvmove = 1 - Fraction;
			SetRenderClipPlaneEnabled( true );
			SetRenderClipPlane( Normal, distance );
			//render.UpdateRefractTexture();
			//self.Atlantis:SetMaterialFloat("$ypos", uvmove);
			if ( StarGate.VisualsMisc( "cl_shieldcore_refract" ) )
			{
				render.MaterialOverride( Refract );
				Entity.DrawModel();
			}
			render.MaterialOverride( Atlantis );
			Entity.SetColor( GmodLib.Color( 255, 255, 255, 128 ) );
			Entity.DrawModel();
			render.MaterialOverride( null );
		}
	}
}
