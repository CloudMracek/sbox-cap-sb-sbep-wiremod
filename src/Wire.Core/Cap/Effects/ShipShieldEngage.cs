using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/ship_shield_engage.lua (Stargate Shield for GarrysMod10, Copyright (C) 2007 aVoN): the ship shield bubble that engages, flashes on a hit and collapses.</summary>
public sealed class ShipShieldEngage : EffectBase
{
	public static void Load( GmodWorld w ) => w.RegisterEffect( "ship_shield_engage", () => new ShipShieldEngage() );

	public static MaterialRef Materiala = Material( "effects/shielda" );
	public static MaterialRef Materialb = Material( "effects/shieldb" );

	double Radius, Alpha;
	WireColor Color;
	bool TurnOff;
	bool? Draw;
	public double Created, LifeTime;
	public bool StartWithFullAlpha;
	Entity? Parent;
	double? SizeMultiplier; // never set by the Lua (nil)
	bool JumperLast;
	bool IsJumper;

	//################# Init @aVoN
	public override void Init( EffectData data )
	{
		if ( !StarGate.VisualsMisc( "cl_shield_bubble" ) ) return;
		Radius = data.GetScale();
		Alpha = 0;
		var e = data.GetEntity();
		if ( !e!.IsValid() ) return;
		// Color (also needed for the other shield bubble
		var color = e.GetNetworkedVector( "shield_color", Vector( 1, 1, 1 ) );
		Color = GmodLib.Color( color.X, color.Y, color.Z );
		var magnitude = math.ceil( data.GetMagnitude() );
		var hit = false;
		if ( magnitude == 2 ) hit = true;
		if ( magnitude == 1 ) TurnOff = true;
		// We already have one bubble. Do not this effect, rather extend the other older...
		var shield = e["ShieldBubble"] as Entity;
		if ( IsValid( shield ) )
		{
			if ( TurnOff )
			{
				shield!.Remove();
			}
			else if ( hit )
			{
				// shield.Created / .LifeTime / .StartWithFullAlpha: the fields of its EFFECT table (shield_engage and ship_shield_engage share them)
				double created, lifeTime;
				if ( shield is ShipShieldEngage ss ) { created = ss.Created; lifeTime = ss.LifeTime; }
				else { var sh = (ShieldEngage)shield!; created = sh.Created; lifeTime = sh.LifeTime; }
				if ( ( CurTime() - created ) / lifeTime > 0.04 )
				{
					if ( shield is ShipShieldEngage s1 ) s1.StartWithFullAlpha = true; // Start at full alpha instead to avoid ugly side effects
					else ( (ShieldEngage)shield! ).StartWithFullAlpha = true;
				}
				if ( shield is ShipShieldEngage s2 ) s2.Created = CurTime();
				else ( (ShieldEngage)shield! ).Created = CurTime();
				Remove();
				return;
			}
		}
		e["ShieldBubble"] = Entity;
		//self.Entity:SetParent(e); -- Parent to the shield so it moves along with it
		// This above was the old method. Sadly, it looks ugly when the hit effect does the same barrel roll like your ship
		JumperLast = false;
		IsJumper = false;
		var model = e.GetNWString( "shield_model", "" );
		if ( model == "sg_vehicle_shuttle" ) Entity.SetModel( "models/Madman07/shields/destiny_shield.mdl" ); // Model(...)
		else if ( model == "sg_vehicle_hatak" ) Entity.SetModel( "models/Madman07/shields/hatak_shield.mdl" );
		else if ( model == "sg_vehicle_daedalus" ) Entity.SetModel( "models/Madman07/shields/daedalus_shield.mdl" );
		else if ( model == "sg_vehicle_aurora" ) Entity.SetModel( "models/Madman07/shields/aurora_shield.mdl" );
		else if ( model == "puddle_jumper" ) IsJumper = true;
		else if ( model == "puddle_jumperv4" ) IsJumper = true;
		else Entity.SetModel( "models/zup/shields/200_shield.mdl" );
		if ( IsJumper )
		{
			if ( e.GetNWBool( "shield_jumper_open" ) )
			{
				Entity.SetModel( "models/Madman07/shields/jumper_shield_open.mdl" );
			}
			else
			{
				Entity.SetModel( "models/Madman07/shields/jumper_shield_close.mdl" );
			}
			JumperLast = e.GetNWBool( "shield_jumper_open" );
		}

		Entity.SetPos( e.GetPos() );
		Entity.SetColor( GmodLib.Color( color.X * 255, color.Y * 255, color.Z * 255, 1 ) );
		Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
		Draw = true;
		Created = CurTime();
		LifeTime = 1;
		Parent = e;
	}

	//################# Think @aVoN
	public override bool Think()
	{
		if ( IsJumper )
		{
			var status = Parent!.GetNWBool( "shield_jumper_open" );
			if ( JumperLast != status )
			{
				if ( status )
				{
					Entity.SetModel( "models/Madman07/shields/jumper_shield_open.mdl" );
				}
				else
				{
					Entity.SetModel( "models/Madman07/shields/jumper_shield_close.mdl" );
				}
				JumperLast = status;
			}
		}

		return ( Draw == true && Created + LifeTime > CurTime() );
	}

	//################# Render @aVoN
	public override void Render()
	{
		if ( !( Parent != null && Parent.IsValid() ) ) Draw = null;
		if ( Draw != true ) return;
		Entity.SetPos( Parent!.GetPos() ); // Instead of parenting (look in Init why I'm doing it)
		//################# This is actually the part which makes the effect in different sizes.
		// It is created a new render target which's size is simply changed
		var multiply = ( CurTime() - Created ) / LifeTime;
		if ( multiply >= 0 )
		{
			if ( StartWithFullAlpha && multiply < 0.5 )
			{
				multiply = 0.5;
			}
			var alpha = math.Clamp( math.Clamp( math.sin( multiply * math.pi ) * 1.3, 0, 1 ) * 70, 1, 70 );
			var size = SizeMultiplier;
			if ( TurnOff )
			{
				// When the shield collapes, we will add a shrinking effect
				alpha = math.Clamp( 140 * Math.Pow( 1 - multiply, 10 ), 1, 140 );
			}
			Entity.SetColor( GmodLib.Color( Color.R * 255, Color.G * 255, Color.B * 255, alpha ) );
			render.MaterialOverride( Materiala );
			// Thanks to catdaemon telling me the existance about this function. Makes everything easier compared with difficult cam3D and normal resize
			Entity.SetAngles( Parent.GetAngles() );
			Entity.DrawModel();

			// Turn off or fail effect
			render.MaterialOverride( Materialb );
			Entity.SetAngles( Parent.GetAngles() );
			Entity.DrawModel();

			render.MaterialOverride( null );
		}
	}
}
