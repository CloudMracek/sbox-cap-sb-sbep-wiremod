using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/hd_kill.lua (Hand Device Beam for GarrysMod10, Copyright (C) 2007 aVoN): the orange beam of the hand device from the weapon to the target.</summary>
public sealed class HdKill : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static MaterialRef Material1 = Material( " " );
	public static MaterialRef Material2 = Material( " " );

	public static void Load( GmodWorld w )
	{
		Material1 = StarGate.MaterialCopy( "HandBeam", "generic_laser" );
		Material2 = StarGate.MaterialFromVMT(
			"HandGlow",
			"""
			"UnLitGeneric"
			{
				"$basetexture"		"sprites/light_glow01"
				"$nocull" 1
				"$additive" 1
				"$vertexalpha" 1
				"$vertexcolor" 1
			}
			""" );
		w.RegisterEffect( "hd_kill", () => new HdKill() );
	}

	double Range;
	bool IsSpectating;
	Vec3 Start, End;
	Entity? Parent;
	double TimeOut;
	bool Draw;
	Entity? Target;
	double? LastAim;

	//################### Init @aVoN
	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		if ( !( e != null && e.IsValid() ) ) return;
		if ( e.IsNPC() ) return; // NPC currently not supported due to limitations (Lua state of some necessary functions - I asked garry to make them shared next update)
		if ( e["HandBeam"] is Entity hb && hb.IsValid() ) return; // No double beams
		e["HandBeam"] = Entity;
		Entity.SetParent( e );
		Range = 200; // maximum distance to hit a target
		IsSpectating = util.tobool( data.GetScale() ); // Are we specting out self? If yes, render the effect differently
		Start = e.GetPos();
		End = Start + e.GetAimVector() * Range;
		Parent = e;
		TimeOut = 0.25; // How much seconds a player can aim not on a target but the beam will still be drawn on his head
		Draw = true;
	}

	//################### Think @aVoN
	public override bool Think()
	{
		if ( Draw ) Entity.SetRenderBoundsWS( Start, End );
		return Draw;
	}

	//################### Render the tracer @aVoN
	public override void Render()
	{
		if ( !( Parent != null && Parent.IsValid() ) )
		{
			Draw = false;
		}
		else
		{
			var is_me = Parent == LocalPlayer();
			if ( ( is_me && Parent.KeyDown( IN_ATTACK ) ) || ( !is_me && Parent.GetNetworkedBool( "shooting_hand", false ) ) )
			{
				if ( Parent.GetNWBool( "handdevice_depleted", false ) )
				{
					Parent.SetNetworkedBool( "handdevice_depleted", false );
					Draw = false;
				}
			}
			else
			{
				Draw = false;
				Parent["HandBeam"] = null;
				//self.Entity:Remove();
			}
		}
		if ( !Draw ) return;
		//################### Calculate shootpos
		Entity? viewmodel;
		if ( Parent == LocalPlayer() && !IsSpectating )
		{
			viewmodel = Parent!.GetViewModel();
		}
		else
		{
			if ( Parent!.IsPlayer() )
			{
				viewmodel = Parent.GetActiveWeapon();
			}
			else
			{
				// THIS PART IS STILL A COPY & PASTE FROM MY ZAT - I asked garry to put theses functions to shared (GetAimVector and GetActiveWeapon)
				// For NPCs (Because NPC:GetActiveWeapon() is currently serverside)
				// http://www.garrysmod.com/bugs/view.php?id=802 and http://www.garrysmod.com/bugs/view.php?id=801
				viewmodel = Parent.GetNWEntity( "zat" );
			}
		}
		if ( !( viewmodel != null && viewmodel.IsValid() ) ) { Draw = false; return; } // Failsafe
		var attach = viewmodel.GetAttachment( 1 );
		if ( attach == null ) { Draw = false; return; } // Failsafe
		Start = attach.Pos;
		//################### Autoaim for the head
		var time = CurTime();
		var normal = Parent.GetAimVector();
		var pos = Parent.GetShootPos();
		var trace = util.QuickTrace( pos, normal * Range, new Entity?[] { Parent } );
		if ( trace.Hit )
		{
			if ( trace.Entity != null && trace.Entity.IsValid() )
			{
				Target = trace.Entity;
				LastAim = time;
			}
			else if ( ( LastAim ?? 0 ) + TimeOut < time )
			{
				Target = null;
			}
		}
		else if ( ( LastAim ?? 0 ) + TimeOut < time )
		{
			Target = null;
		}
		var valid = false;
		if ( Target != null && Target.IsValid() )
		{
			if ( Target.IsNPC() )
			{
				End = Target.GetPos() + Vector( 0, 0, 60 );
				valid = true;
			}
			else if ( Target.IsPlayer() )
			{
				End = Target.GetShootPos();
				valid = true;
			}
		}
		if ( valid )
		{
			// Well we found the endpos, but correct this a little bit to hit the NPC's/Players real face and not somwhere inside his head
			var trace2 = util.QuickTrace( pos, ( End - Start ).GetNormalized() * Range, new Entity?[] { Parent } );
			if ( trace2.Hit )
			{
				End = trace2.HitPos;
			}
		}
		else
		{
			if ( trace.Hit )
			{
				End = trace.HitPos;
			}
			else
			{
				End = Start + normal * Range;
			}
		}
		//################### Draw the beam
		var sin = math.sin( time * math.pi * 2 );
		var dist = ( Start - End ).Length;
		var tex1 = time * 2;
		var tex2 = tex1 - dist / 128;
		// Draw the actual beam
		render.SetMaterial( Material1 );
		render.DrawBeam(
			Start,
			End,
			5,
			tex1,
			tex2,
			GmodLib.Color( 255, 128, 0, 255 )
		);
		render.SetMaterial( Material2 );
		// Draw a muzzle light
		render.DrawSprite(
			Start,
			64, 64,
			GmodLib.Color( 255, 128, 0, 200 + 55 * sin )
		);
		// Drawn the effect on the end
		render.DrawSprite(
			End,
			24, 24,
			GmodLib.Color( 255, 128, 0, 200 + 55 * sin )
		);
	}
}
