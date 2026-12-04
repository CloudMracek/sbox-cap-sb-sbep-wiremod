using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/asuran_zpm_hub.lua (Llapp, cooldudetb, Rafael De Jongh; model by progsys): shared header, SERVER and CLIENT blocks.</summary>
public class AsuranZpmHubEntity : Entity, IZpmHub
{
	/*
		Asuran ZPM Device for GarrysMod 10
		Copyright (C) 2010 Llapp, cooldudetb, model by progsys
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim" --gmodentity
	public string PrintName = "Asuran ZPM Hub Mk2";
	public string Author = "Llapp, cooldudetb, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Asuran ZPM Hub Mk2";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if (Environments) then ENT.IsNode = false else ENT.IsNode = true end   (GAP: no Environments addon, the else branch)
	public bool IsNode = true;

	public bool ZPMHub = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("energy")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["PowerUp"] = Sound( "zpmhub/zpm_power_up.wav" ),
		["SlideIn"] = Sound( "zpmhub/zpm_hub_slide_in.wav" ),
		["SlideOut"] = Sound( "zpmhub/zpm_hub_slide_out.wav" ),
		["Idle"] = Sound( "zpmhub/zpm_hub_idle.wav" ),
	};

	public bool CanEject, HaveRD3, Active, IdleS;
	public ZpmSlot ZPM = null!;
	public (double R, double F) Position;
	public CSoundPatch? IdleSound;

	public override void Initialize()
	{
		SetModel( "models/pg_props/pg_stargate/pg_asuran_hub.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.EnableMotion( false );
			phys.SetMass( 1000 );
		}
		CreateWireInputs( "Deactivate ZPM", "Eject ZPM", "Disable Use", "Disable Sound" );
		CreateWireOutputs( "Active", "ZPM Hub %", "ZPM Hub Energy" );

		CanEject = true;

		HaveRD3 = false;
		// if (CAF and CAF.GetAddon("Resource Distribution")) then self.HaveRD3 = true end
		// (GAP: Resource Distribution is a stub of the shim, GetAddon answers nil)

		if ( HaveRD3 ) // Make us a node!
		{
			// self.netid = CAF.GetAddon("Resource Distribution").CreateNetwork(self);
			// self:SetNetworkedInt( "netid", self.netid );
			// self.range = 2048;
			// self:SetNetworkedInt( "range", self.range );
			// self.RDEnt = CAF.GetAddon("Resource Distribution");
		}
		// elseif ( RES_DISTRIB == 2 ) then self:AddResource("energy",1) end   (RES_DISTRIB is nil: not taken)

		ZPM = new ZpmSlot();
		Position = ( R: 0, F: 0 );
		Active = false;

		IdleSound ??= CreateSound( this, Sounds["Idle"] );
		IdleS = false;

		//local sequence = self:LookupSequence("up_idle")
		//self:ResetSequence(sequence)

		Skins();
		WantsTouch = true; // ENT:Touch of the engine
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 90, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+90) % 360
		var pos = t.HitPos + new Vec3( 0, 0, 0 );
		var e = ents.Create( "asuran_zpm_hub" );
		e.SetPos( pos );
		e.SetAngles( ang );
		e.DrawShadow( true );
		e.SetVar( "Owner", p );
		e.Spawn();
		e.Activate();
		return e;
	}

	public void UseZPM( int num = 0 )
	{
		if ( ZPM.Dist == 1 )
		{
			ZPM.Eject = ZPM.Eject + 1;
			timer.Simple( 0.1, () =>
			{
				if ( IsValid( this ) && ZPM.Eject >= 1 )
				{
					ZPM.Eject = ZPM.Eject - 1;
				}
			} );
		}
		else
		{
			ZPM.Dir = 1;
		}
	}

	public override void Touch( Entity ent )
	{
		var pos = GetPos();
		var ang = GetAngles();
		if ( CanEject == true && ent is IZpmEntity && ent != ZPM.Ent )
		{
			if ( !ZPM.IsValid && ZPM.Eject == 0 )
			{
				ZPM.Ent = ent;
				ZPM.Dist = 1;
				ZPM.Dir = 1;
				ZPM.Type = "ZPH";
				ZPM.IsValid = true;
				ent.SetUseType( SIMPLE_USE );
				ent.UseFn = a =>
				{
					var constr = constraint.FindConstraint( this, "Weld" );
					if ( constr != null && IsValid( constr.Ent1 ) && constr.Ent1 is IZpmHub hub )
					{
						if ( constr.Ent1.GetWire( "Disable Use", 0.0 ) > 0 ) return;
						hub.UseZPM();
					}
				};
				constraint.RemoveAll( ent );
				ent.SetPos( pos + GetRight() * ( Position.R ) + GetUp() * ( 39.1 + 10 ) + GetForward() * ( Position.F ) );
				ent.SetAngles( ang );
				constraint.Weld( this, ent, 0, 0, 0, true );
			}
		}
	}

	public override void TriggerInput( string variable, object? value )
	{
		var val = value == null ? 0 : Convert.ToDouble( value );
		if ( variable == "Deactivate ZPM" )
		{
			ZPM.Dir = val;
		}
		else if ( variable == "Eject ZPM" )
		{
			ZPM.Eject = val;
		}
		else if ( variable == "Disable Sound" )
		{
			if ( val > 0 )
			{
				IdleSound!.Stop();
			}
			else
			{
				if ( Active )
				{
					IdleSound!.ChangePitch( 85, 0 );
					IdleSound.SetSoundLevel( 70 );
					IdleSound.PlayEx( 1, 86 );
				}
			}
		}
	}

	public void Skins()
	{
		if ( Active )
		{
			SetSkin( 2 );
		}
		else
		{
			SetSkin( 1 );
		}
	}

	public override bool Think()
	{
		if ( HaveRD3 )
		{
			// the whole block of the Resource Distribution network (range check of the entities and of the linked nodes, HubUnlink + EmitSound
			// "physics/metal/metal_computer_impact_bullet"..math.random(1,3)..".wav"): HaveRD3 is false while the RD is a stub
		}

		var zpmi = (En: 0.0, Per: 0.0, Max: 0.0);

		Active = false;

		double ZPH = 0;
		double percent = 0;

		ZPM.IsValid = ZPM.Ent != null && ZPM.Ent.IsValid();
		if ( ZPM.IsValid )
		{
			var ze = (IZpmEntity)ZPM.Ent!;
			ZPM.On = ( ze.Connected && true ) || false; // (Ent.Connected and not Ent.Empty) or Ent.enabled == true: Empty and enabled are nil
			if ( ZPM.On )
			{
				if ( ZPM.Type == "ZPH" )
				{
					zpmi.En = ze.Energy;
					zpmi.Max = ze.MaxEnergy;
				}
				else
				{
					zpmi.En = ZPM.Ent!.GetResource( ZPM.Type );
					zpmi.Max = ze.MaxEnergy;
				}
				zpmi.Per = ( zpmi.En / zpmi.Max ) * 100;
				if ( zpmi.Per <= 0 )
				{
					zpmi.Per = 0;
				}
				ZPH = ZPH + zpmi.En;
				percent = percent + zpmi.Max;
			}
			var v = ZPM;
			ZPM.Ok = ( !util.tobool( v.Dist ) ) && ( ze.Connected || ze.empty );
			var constr = constraint.FindConstraint( ZPM.Ent!, "Weld" );
			if ( ZPM.Dist == 1 && ( ZPM.Eject == 1 || constr == null || constr.Ent1 != this ) )
			{
				EjectZPM();
			}
			else if ( ZPM.Dist == 0 && ZPM.On )
			{
				Active = true;
			}
		}

		ZPMsMovement();

		SoundIdle( Active );
		Skins();

		SoundSetup();

		SetWire( "Active", Active );

		if ( percent > 0 )
		{
			percent = ( ZPH / percent ) * 100;
		}
		else
		{
			percent = 0;
		}
		if ( ZPM.IsValid == false )
		{
			percent = 0;
		}

		if ( GetWire( "Disable Sound", 0.0 ) < 1 )
		{
			if ( IdleS )
			{
				IdleSound!.ChangePitch( 85, 0 );
				IdleSound.SetSoundLevel( 70 );
				IdleSound.PlayEx( 1, 86 );
			}
			else
			{
				IdleSound!.Stop();
			}
		}

		if ( IsValid( ZPM.Ent ) && ZPM.Dist == 0 )
		{
			SetWire( "ZPM Hub %", ZPM.Ok ? percent : -1 );
		}
		else
		{
			SetWire( "ZPM Hub %", -1 );
		}

		timer.Simple( 0.1, () =>
		{
			if ( IsValid( this ) )
			{
				SetNetworkedInt( "Percents", (int)percent );
			}
		} );
		SetWire( "Active", Active );
		SetWire( "ZPM Hub Energy", Math.Floor( ZPH ) );
		Output( percent, ZPH );

		SetNetworkedEntity( "ZPM", ZPM.Ent );

		NextThink( CurTime() + 0.01 );
		return true;
	}

	public void Output( double perc, double eng )
	{
		var add = "Inactive";
		if ( Active ) add = "Active";
		SetNWString( "add", add );
		SetNWString( "perc", Lua.Num( perc ) );
		SetNWString( "eng", Lua.Num( Math.Floor( eng ) ) );
	}

	public void ZPMsMovement()
	{
		var pos = GetPos();
		var ang = GetAngles();
		var spd = 0.015;
		if ( ZPM.IsValid && ZPM.Dist != ZPM.Dir )
		{
			if ( ZPM.Dist < 0 )
			{
				ZPM.Dist = 0;
			}
			else if ( ZPM.Dist > 1 )
			{
				ZPM.Dist = 1;
			}

			if ( ZPM.Dir < ZPM.Dist )
			{
				ZPM.Dist = ZPM.Dist - spd;
				if ( ZPM.SoundIn == 1 )
				{
					EmitSound( Sounds["SlideIn"], 60, 100 );
					ZPM.SoundIn = 2;
				}
				if ( ZPM.SoundOut == 2 )
				{
					ZPM.SoundOut = 0;
				}
			}
			else if ( ZPM.Dir > ZPM.Dist )
			{
				ZPM.Dist = ZPM.Dist + spd;
				if ( ZPM.SoundOut == 1 )
				{
					EmitSound( Sounds["SlideOut"], 60, 100 );
					ZPM.SoundOut = 2;
				}
				if ( ZPM.SoundIn == 2 )
				{
					ZPM.SoundIn = 0;
				}
			}
			constraint.RemoveAll( ZPM.Ent! );
			ZPM.Ent!.SetAngles( GetAngles() );
			ZPM.Ent.SetPos( pos + GetRight() * ( Position.R ) + GetUp() * ( 36.1 + 13 * ZPM.Dist ) + GetForward() * ( Position.F ) );
			constraint.Weld( this, ZPM.Ent, 0, 0, Math.Floor( ZPM.Dist ) * 5000, true );
			if ( ZPM.Dir == 0 && ZPM.Dist == 0 )
			{
				HubLink( ZPM.Ent );
			}
			else if ( ZPM.Dir == 1 )
			{
				HubUnlink( ZPM.Ent );
			}
		}
	}

	public void SoundSetup()
	{
		if ( ZPM.Dir == 0 )
		{
			if ( ZPM.SoundIn == 0 )
			{
				ZPM.SoundIn = 1;
			}
		}
		else if ( ZPM.Dir == 1 )
		{
			if ( ZPM.SoundOut == 0 )
			{
				ZPM.SoundOut = 1;
			}
		}
	}

	public void SoundIdle( bool idle )
	{
		if ( idle )
		{
			IdleS = true;
		}
		else
		{
			IdleS = false;
		}
	}

	public void HubLink( Entity ent )
	{
		// if self.HaveRD3 then CAF.GetAddon("Resource Distribution").Link(ent,self.netid);
		// elseif Environments then ent:Link(self.node); if (self.node) then self.node:Link(ent); end
		// elseif ( RES_DISTRIB == 2 ) then Dev_Link(ent,self, nil, nil, nil, nil, nil); end
		// GAP: none of the three Resource Distribution variants exists in the shim
	}

	public void HubUnlink( Entity ent )
	{
		// if self.HaveRD3 then CAF.GetAddon("Resource Distribution").Unlink(ent);
		// elseif Environments then ent:Unlink();
		// elseif ( RES_DISTRIB == 2 ) then Dev_Unlink_All(ent); end
		// GAP: none of the three Resource Distribution variants exists in the shim
	}

	public override void Use( Entity? ply )
	{
		if ( GetWire( "Disable Use", 0.0 ) > 0 ) return;
		var val = false;
		if ( ZPM.IsValid && ZPM.Dist == 1 )
		{
			val = true;
		}

		if ( val )
		{
			timer.Simple( 1, () =>
			{
				if ( IsValid( this ) )
				{
					ZPM.Dir = 0;
					//local sequence = self:LookupSequence("idle")
					//self:ResetSequence(sequence)
					//self:SetPlaybackRate(0.1) -- WHY NOT WORKING?!!!
				}
			} );
		}
		else
		{
			timer.Simple( 1, () =>
			{
				if ( IsValid( this ) )
				{
					ZPM.Dir = 1;
					//local sequence = self:LookupSequence("up_idle")
					//self:ResetSequence(sequence)
					//self:SetPlaybackRate(0.1) -- WHY NOT WORKING?!!!
				}
			} );
		}
	}

	public void SetCustomNodeName( string name )
	{
	}

	public void EjectZPM()
	{
		if ( ZPM.Ent != null )
		{
			ZPM.Ent.UseFn = a => { };
			HubUnlink( ZPM.Ent );
			var phys = ZPM.Ent.GetPhysicsObject();
			if ( phys != null && phys.IsValid() )
			{
				constraint.RemoveAll( ZPM.Ent );
			}
			var mul = 3.2;
			CanEject = false;
			timer.Simple( 1, () =>
			{
				if ( IsValid( this ) )
				{
					CanEject = true;
				}
			} );
			var pos = GetPos();
			ZPM.Ent.SetPos( pos + GetRight() * ( Position.R * mul ) + GetUp() * ( 39.1 + 12 ) + GetForward() * ( Position.F * mul ) );
		}
		ZPM.Ent = null;
		ZPM.IsValid = false;
		ZPM.On = false;
	}

	public void Repair()
	{
	}

	public void SetRange( double range )
	{
	}

	public override void OnRemove()
	{
		StarGate.WireRD.OnRemove( this );

		if ( ZPM.IsValid )
		{
			EjectZPM();
		}

		IdleSound!.Stop();
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		dupeInfo["ZPM"] = ZPM;
		if ( IsValid( ZPM.Ent ) )
		{
			dupeInfo["ZPMid"] = ZPM.Ent!.EntIndex();
		}
		else
		{
			dupeInfo["ZPMid"] = -1;
		}
		duplicator.StoreEntityModifier( this, "ZPMs", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? Player, Entity Ent, object? CreatedEntities )
	{
		if ( Ent.EntityMods.TryGetValue( "ZPMs", out var m ) && m is Dictionary<string, object?> mods )
		{
			ZPM = (ZpmSlot)mods["ZPM"]!;
			if ( (int)mods["ZPMid"]! != -1 )
			{
				var created = (IReadOnlyDictionary<int, Entity>)CreatedEntities!;
				ZPM.Ent = created[(int)mods["ZPMid"]!];
				ZPM.Ent.SetUseType( SIMPLE_USE );
				ZPM.Ent.UseFn = a =>
				{
					var constr = constraint.FindConstraint( this, "Weld" );
					if ( constr != null && IsValid( constr.Ent1 ) && constr.Ent1 is IZpmHub hub )
					{
						hub.UseZPM(); // UseZPM(i) with the global i, which is nil
					}
				};
				/*if (self.ZPM.Dir==0) then
					local sequence = self:LookupSequence("idle")
					self:ResetSequence(sequence)
				end*/
			}
		}
		StarGate.WireRD.PostEntityPaste( this, Player, Ent, CreatedEntities );
	}

	// if (Environments) then ENT.Link / ENT.Unlink ... end   (GAP: no Environments addon)

	// end

	// if CLIENT then (AsuranZpmHubCl)

	public static void Register( GmodWorld w )
	{
		w.Register( "asuran_zpm_hub", () => new AsuranZpmHubEntity(), AsuranZpmHubEntity.SpawnFunction );
		w.Register( "asuran_zpm_hub#cl", () => new AsuranZpmHubCl() );
	}
}

public class AsuranZpmHubCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("asuran_zpm_hub",SGLanguage.GetMessage("stool_asuran_hub")); end

	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end   (GAP: always there)

	public MaterialRef ZpmSprite;

	public Vec3[] SpritePositions = {
		new Vec3( 0, 0, 5 ),
		new Vec3( 0, 0, 3 ),
		new Vec3( 0, 0, 0 ),
		new Vec3( 0, 0, -3 ),
		new Vec3( 0, 0, -5 ),
	};

	public int Zpm_hud;
	public double DAmt;
	public (double R, double F)[] Positions = null!;

	static string add = "", perc = "", eng = ""; // the globals of the HUDPaint function

	public AsuranZpmHubCl()
	{
		ZpmSprite = StarGate.MaterialFromVMT(
			"ZpmSprite",
			"\"Sprite\"\n\t{\n\t\t\"$spriteorientation\" \"vp_parallel\"\n\t\t\"$spriteorigin\" \"[ 0.50 0.50 ]\"\n\t\t\"$basetexture\" \"sprites/glow04\"\n\t\t\"$spriterendermode\" 5\n\t}" );

		Zpm_hud = surface.GetTextureID( "VGUI/resources_hud/asuran_hub" );
	}

	public override void Initialize()
	{
		DAmt = 0;
		SetNetworkedString( "add", "Inactive" );
		SetNWString( "perc", "0" );
		SetNWString( "eng", "0" );
		SetNWString( "zpm1", "0" );
		SetNWString( "zpm2", "0" );
		SetNWString( "zpm3", "0" );
		var mul = 0.93;
		Positions = new[] { ( R: 0.0, F: -13 * mul ), ( R: -11.2 * mul, F: 6.5 * mul ), ( R: 11.2 * mul, F: 6.5 * mul ) };
	}

	public override bool Think()
	{
		NextThink( CurTime() + 0.001 );
		return true;
	}

	public override void Draw()
	{
		if ( GetNetworkedBool( "DrawText" ) )
		{
			DAmt = math.Clamp( DAmt + 0.1, 0, 1 );
		}
		else
		{
			DAmt = math.Clamp( DAmt - 0.05, 0, 1 );
		}
		DrawModel();
		if ( !StarGate.VisualsMisc( "cl_draw_huds", true ) ) { hook.Remove( "HUDPaint", tostring( this ) + "SGAsuranH" ); return; }
		var ang = EyeAngles();
		ang = new Ang( ang.P, ang.Y, ang.R ); // ang.y = ang.y
		ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Right, 90 );
		ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, -90 );

		for ( var k = 1; k <= 3; k++ )
		{
			var pos = GetPos() + GetRight() * ( Positions[k - 1].R ) + GetUp() * ( 62 ) + GetForward() * ( Positions[k - 1].F );
			var str = "ZPM " + k;
			surface.SetFont( "SandboxLabel" );
			var ( w, h ) = surface.GetTextSize( str );
			cam.Start3D2D( pos, ang, 0.02 );
			surface.SetDrawColor( 0, 0, 0, 0 );
			surface.DrawRect( 0 - w / 1, 0, w, h );
			draw.DrawText( str, "SandboxLabel", 0, 0, new WireColor( 255, 255, 255, (int)( 255 * DAmt ) ), TEXT_ALIGN_CENTER );
			cam.End3D2D();
		}

		hook.Remove( "HUDPaint", tostring( this ) + "SGAsuranH" );
		if ( LocalPlayer().GetEyeTrace().Entity == this && EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", tostring( this ) + "SGAsuranH", a =>
			{
				var w = 0;
				var h = 260;
				surface.SetTexture( Zpm_hud );
				surface.SetDrawColor( new WireColor( 255, 255, 255, 255 ) );
				surface.DrawTexturedRect( ScrW() / 2 + 6 + w, ScrH() / 2 - 50 - h, 180, 360 );

				surface.SetFont( "center2" );
				surface.SetFont( "header" );
				surface.SetFont( "center" );

				draw.DrawText( "Asuran HUB", "header", ScrW() / 2 + 54 + w, ScrH() / 2 + 41 - h, new WireColor( 0, 255, 255, 255 ), 0 );
				if ( SGLanguage.GetMessage != null )
				{
					draw.DrawText( SGLanguage.GetMessage( "hud_status" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 65 - h, new WireColor( 209, 238, 238, 255 ), 0 );
					draw.DrawText( SGLanguage.GetMessage( "hud_energy" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 115 - h, new WireColor( 209, 238, 238, 255 ), 0 );
					draw.DrawText( SGLanguage.GetMessage( "hud_capacity" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 165 - h, new WireColor( 209, 238, 238, 255 ), 0 );

				}


				if ( IsValid( this ) )
				{
					add = GetNWString( "add" );
					perc = GetNWString( "perc" );
					eng = GetNWString( "eng" );
				}

				surface.SetFont( "center" );

				var color = new WireColor( 0, 255, 0, 255 );
				if ( add == "Inactive" )
				{
					color = new WireColor( 255, 0, 0, 255 );
				}
				if ( ( tonumber( perc ) ?? 0 ) > 0 ) { perc = string.Format( "{0:F6}", Convert.ToDouble( perc ) ); } // string.format("%f",perc)

				if ( SGLanguage.GetMessage != null )
				{
					draw.SimpleText( SGLanguage.GetMessage( "hud_sts_" + add.ToLowerInvariant() ), "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 85 - h, color, 0 );
				}
				draw.SimpleText( tostring( eng ), "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 135 - h, new WireColor( 255, 255, 255, 255 ), 0 );
				draw.SimpleText( tostring( perc ) + "%", "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 185 - h, new WireColor( 255, 255, 255, 255 ), 0 );

				return null;
			} );
		}

		render.SetMaterial( ZpmSprite );
		var alpha1 = GetNWInt( "zpm1yellowlightalpha" );
		var col1 = new WireColor( 255, 165, 0, alpha1 );

		if ( GetNetworkedEntity( "ZPMA" ) is not { } zA ) return;
		for ( var i = 1; i <= 5; i++ )
		{
			render.DrawSprite( zA.LocalToWorld( SpritePositions[i - 1] ), 10, 10, col1 );
		}

		var alpha = GetNWInt( "zpm2yellowlightalpha" );
		var col = new WireColor( 255, 165, 0, alpha );
		if ( GetNetworkedEntity( "ZPMB" ) is not { } zB ) return;
		for ( var i = 1; i <= 5; i++ )
		{
			render.DrawSprite( zB.LocalToWorld( SpritePositions[i - 1] ), 10, 10, col );
		}

		alpha = GetNWInt( "zpm3yellowlightalpha" );
		col = new WireColor( 255, 165, 0, alpha );
		if ( GetNetworkedEntity( "ZPMC" ) is not { } zC ) return;
		for ( var i = 1; i <= 5; i++ )
		{
			render.DrawSprite( zC.LocalToWorld( SpritePositions[i - 1] ), 10, 10, col );
		}
	}

	public override void OnRemove()
	{
		hook.Remove( "HUDPaint", tostring( this ) + "SGAsuranH" );
	}
}
