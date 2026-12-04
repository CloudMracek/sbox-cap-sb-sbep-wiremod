using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>One of the tables { On, Ent, IsValid, Dir, Dist, Eject, Type, SoundIn, SoundOut } of ENT.ZPMs / ENT.ZPM of the hubs.</summary>
public class ZpmSlot
{
	public bool On;
	public Entity? Ent;
	public bool IsValid;
	public double Dir = 1, Dist = 1, Eject = 0;
	public string Type = "ZPH";
	public bool Ok; // self.ZPM.Ok of the Asuran hub
	public int SoundIn = 0, SoundOut = 0;
}

/// <summary>ENT.UseZPM of the three ZPM hubs: the function the Use of a slotted ZPM calls on the hub that welded it.</summary>
public interface IZpmHub
{
	void UseZPM( int num = 0 );
}

/// <summary>lua/entities/zpmhub.lua (Llapp, cooldudetb, Rafael De Jongh): shared header, SERVER and CLIENT blocks.</summary>
public class ZpmHubEntity : Entity, IZpmHub
{
	/*
		ZPM Hub for GarrysMod10
		Copyright (C) 2010  Llapp, cooldudetb
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim" --gmodentity
	public string PrintName = "ZPM Hub Mk2";
	public string Author = "Llapp, cooldudetb, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "ZPM Hub Mk2";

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
	public ZpmSlot[] ZPMs = null!;
	public (double R, double F)[] Positions = null!;
	public CSoundPatch? IdleSound;
	public double ZPMMaxEnergy;

	public override void Initialize()
	{
		SetModel( "models/pg_props/pg_zpm/pg_zpm_hub.mdl" );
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
		CreateWireInputs( "Deactivate ZPM 1", "Deactivate ZPM 2", "Deactivate ZPM 3", "Eject ZPM 1", "Eject ZPM 2", "Eject ZPM 3", "Unhide ZPM Text", "Disable Use", "Disable Sound" );
		CreateWireOutputs( "Active", "ZPM Hub %", "ZPM Hub Energy", "ZPM 1 %", "ZPM 2 %", "ZPM 3 %" );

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

		ZPMs = new[] { new ZpmSlot(), new ZpmSlot(), new ZpmSlot() };
		var mul = 0.93;
		Positions = new[] { ( R: 0.0, F: -13 * mul ), ( R: -11.2 * mul, F: 6.5 * mul ), ( R: 11.2 * mul, F: 6.5 * mul ) };
		Active = false;

		IdleSound ??= CreateSound( this, Sounds["Idle"] );
		IdleS = false;

		Skins();

		ZPMMaxEnergy = StarGateCfg.Get( "zpm_mk3", "capacity", 88000000.0 );
		WantsTouch = true; // ENT:Touch of the engine
	}

	public static Entity? SpawnFunction( Entity p, TraceRes t )
	{
		if ( !t.Hit ) return null;
		var ang = SourceMath.VectorAngles( p.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 90, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+90) % 360
		var pos = t.HitPos + new Vec3( 0, 0, -10 );
		var e = ents.Create( "zpmhub" );
		e.SetPos( pos );
		e.SetAngles( ang );
		e.DrawShadow( true );
		e.SetVar( "Owner", p );
		e.Spawn();
		e.Activate();
		return e;
	}

	public void UseZPM( int num )
	{
		if ( ZPMs[num - 1].Dist == 1 )
		{
			ZPMs[num - 1].Eject = ZPMs[num - 1].Eject + 1;
			timer.Simple( 0.1, () =>
			{
				if ( IsValid( this ) && ZPMs[num - 1].Eject >= 1 )
				{
					ZPMs[num - 1].Eject = ZPMs[num - 1].Eject - 1;
				}
			} );
		}
		else
		{
			ZPMs[num - 1].Dir = 1;
		}
	}

	public override void Touch( Entity ent )
	{
		var pos = GetPos();
		var ang = GetAngles();
		if ( CanEject == true && ent is IZpmEntity && ZPMs != null && ent != ZPMs[0].Ent && ent != ZPMs[1].Ent && ent != ZPMs[2].Ent )
		{
			for ( var n = 0; n < ZPMs.Length; n++ )
			{
				var i = n + 1;
				var v = ZPMs[n];
				if ( !v.IsValid && v.Eject == 0 )
				{
					v.Ent = ent;
					v.Dist = 1;
					v.Dir = 1;
					v.Type = "ZPH";
					v.IsValid = true;
					ent.SetUseType( SIMPLE_USE );
					ent.UseFn = a =>
					{
						var constr = constraint.FindConstraint( this, "Weld" );
						if ( constr != null && IsValid( constr.Ent1 ) && constr.Ent1 is IZpmHub hub )
						{
							if ( constr.Ent1.GetWire( "Disable Use", 0.0 ) > 0 ) return;
							hub.UseZPM( i );
						}
					};
					constraint.RemoveAll( ent );
					ent.SetPos( pos + GetRight() * ( Positions[n].R ) + GetUp() * ( 41 + 10 ) + GetForward() * ( Positions[n].F ) );
					ent.SetAngles( ang );
					constraint.Weld( this, ent, 0, 0, 0, true );
					break;
				}
			}
		}
	}

	public override void TriggerInput( string variable, object? value )
	{
		var val = value == null ? 0 : Convert.ToDouble( value );
		for ( var i = 1; i <= 3; i++ )
		{
			if ( variable == "Deactivate ZPM " + i )
			{
				ZPMs[i - 1].Dir = val;
			}
			else if ( variable == "Eject ZPM " + i )
			{
				ZPMs[i - 1].Eject = val;
			}
		}

		if ( variable == "Unhide ZPM Text" && val >= 1 )
		{
			SetNetworkedBool( "DrawText", true );
		}
		else if ( variable == "Unhide ZPM Text" && val <= 0 )
		{
			SetNWBool( "DrawText", false );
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

		var zpm = new[] { (En: 0.0, Per: 0.0, Max: 0.0, On: false), (En: 0.0, Per: 0.0, Max: 0.0, On: false), (En: 0.0, Per: 0.0, Max: 0.0, On: false) };

		Active = false;

		double ZPH = 0;
		double percent = 0;

		for ( var n = 0; n < ZPMs.Length; n++ )
		{
			var i = n + 1;
			var v = ZPMs[n];
			v.IsValid = v.Ent != null && v.Ent.IsValid();
			if ( v.IsValid )
			{
				var ze = (IZpmEntity)v.Ent!;
				v.On = ( ze.Connected && true ) || false; // (v.Ent.Connected and not v.Ent.Empty) or v.Ent.enabled == true: Empty and enabled are nil
				if ( v.On )
				{
					if ( v.Type == "ZPH" )
					{
						zpm[n].En = ze.Energy;
						zpm[n].Max = ze.MaxEnergy;
					}
					else
					{
						zpm[n].En = v.Ent!.GetResource( v.Type );
						zpm[n].Max = ze.MaxEnergy;
					}
					zpm[n].Per = ( zpm[n].En / zpm[n].Max ) * 100;
					if ( zpm[n].Per <= 0 )
					{
						zpm[n].Per = 0;
					}
					ZPH = ZPH + zpm[n].En;
					percent = percent + zpm[n].Max;
				}
				else
				{
					percent = percent + ZPMMaxEnergy;
				}
				zpm[n].On = ( !util.tobool( v.Dist ) ) && ( ze.Connected || ze.empty );
				var constr = constraint.FindConstraint( v.Ent!, "Weld" );
				if ( v.Dist == 1 && ( v.Eject == 1 || constr == null || constr.Ent1 != this ) )
				{
					EjectZPM( i );
				}
				else if ( v.Dist == 0 && v.On )
				{
					Active = true;
				}
			}
			else
			{
				percent = percent + ZPMMaxEnergy;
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

		for ( var i = 1; i <= 3; i++ )
		{
			if ( ZPMs[i - 1] != null && IsValid( ZPMs[i - 1].Ent ) && ZPMs[i - 1].Dist == 0 )
			{
				SetWire( "ZPM " + i + " %", zpm[i - 1].On ? zpm[i - 1].Per : -1 );
			}
			else
			{
				SetWire( "ZPM " + i + " %", -1 );
			}
		}

		timer.Simple( 0.1, () =>
		{
			if ( IsValid( this ) )
			{
				SetNWInt( "Percents", (int)percent );
			}
		} );
		SetWire( "Active", Active );
		SetWire( "ZPM Hub Energy", Math.Floor( ZPH ) );
		SetWire( "ZPM Hub %", percent );
		Output( percent, ZPH, zpm[0].Per, zpm[1].Per, zpm[2].Per );

		NextThink( CurTime() + 0.01 );
		return true;
	}

	public void Output( double perc, double eng, double zpm1, double zpm2, double zpm3 )
	{
		var add = "Inactive";
		if ( Active ) add = "Active";
		SetNWString( "add", add );
		SetNWString( "perc", Lua.Num( perc ) );
		SetNWString( "eng", Lua.Num( Math.Floor( eng ) ) );
		var zpmm = new[] { zpm1, zpm2, zpm3 };
		for ( var i = 1; i <= 3; i++ )
		{
			SetNWString( "zpm" + i, Lua.Num( Math.Floor( zpmm[i - 1] ) ) );
		}
	}

	public void ZPMsMovement()
	{
		var pos = GetPos();
		var ang = GetAngles();
		var spd = 0.015;
		for ( var n = 0; n < ZPMs.Length; n++ )
		{
			var v = ZPMs[n];
			if ( v.IsValid && v.Dist != v.Dir )
			{
				if ( v.Dist < 0 )
				{
					v.Dist = 0;
				}
				else if ( v.Dist > 1 )
				{
					v.Dist = 1;
				}

				if ( v.Dir < v.Dist )
				{
					v.Dist = v.Dist - spd;
					if ( v.SoundIn == 1 )
					{
						EmitSound( Sounds["SlideIn"], 60, 100 );
						v.SoundIn = 2;
					}
					if ( v.SoundOut == 2 )
					{
						v.SoundOut = 0;
					}
				}
				else if ( v.Dir > v.Dist )
				{
					v.Dist = v.Dist + spd;
					if ( v.SoundOut == 1 )
					{
						EmitSound( Sounds["SlideOut"], 60, 100 );
						v.SoundOut = 2;
					}
					if ( v.SoundIn == 2 )
					{
						v.SoundIn = 0;
					}
				}
				constraint.RemoveAll( v.Ent! );
				v.Ent!.SetAngles( GetAngles() );
				v.Ent.SetPos( pos + GetRight() * ( Positions[n].R ) + GetUp() * ( 41 + 10 * v.Dist ) + GetForward() * ( Positions[n].F ) );
				constraint.Weld( this, v.Ent, 0, 0, Math.Floor( v.Dist ) * 5000, true );
				if ( v.Dir == 0 && v.Dist == 0 )
				{
					HubLink( v.Ent );
				}
				else if ( v.Dir == 1 )
				{
					HubUnlink( v.Ent );
				}
			}
		}
	}

	public void SoundSetup()
	{
		foreach ( var v in ZPMs )
		{
			if ( v.Dir == 0 )
			{
				if ( v.SoundIn == 0 )
				{
					v.SoundIn = 1;
				}
			}
			else if ( v.Dir == 1 )
			{
				if ( v.SoundOut == 0 )
				{
					v.SoundOut = 1;
				}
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
		// if self.HaveRD3 and CAF then CAF.GetAddon("Resource Distribution").Unlink(ent);
		// elseif Environments then ent:Unlink();
		// elseif ( RES_DISTRIB == 2 and Dev_Unlink_All) then Dev_Unlink_All(ent); end
		// GAP: none of the three Resource Distribution variants exists in the shim
	}

	public override void Use( Entity? ply )
	{
		if ( GetWire( "Disable Use", 0.0 ) > 0 ) return;
		var val = false;
		for ( var i = 1; i <= 3; i++ )
		{
			if ( ZPMs != null && ( ZPMs[i - 1].IsValid && ZPMs[i - 1].Dist == 1 ) )
			{
				val = true;
				break;
			}
		}

		if ( val )
		{
			timer.Simple( 1, () =>
			{
				if ( IsValid( this ) && ZPMs != null )
				{
					for ( var i = 1; i <= 3; i++ )
					{
						ZPMs[i - 1].Dir = 0;
					}
				}
			} );
		}
		else
		{
			timer.Simple( 1, () =>
			{
				if ( IsValid( this ) && ZPMs != null )
				{
					for ( var i = 1; i <= 3; i++ )
					{
						ZPMs[i - 1].Dir = 1;
					}
				}
			} );
		}
	}

	public void SetCustomNodeName( string name )
	{
	}

	public void EjectZPM( int num )
	{
		if ( ZPMs[num - 1].Ent != null )
		{
			ZPMs[num - 1].Ent!.UseFn = a => { };
			HubUnlink( ZPMs[num - 1].Ent! );
			var phys = ZPMs[num - 1].Ent!.GetPhysicsObject();
			if ( phys != null && phys.IsValid() )
			{
				constraint.RemoveAll( ZPMs[num - 1].Ent! );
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
			ZPMs[num - 1].Ent!.SetPos( pos + GetRight() * ( Positions[num - 1].R * mul ) + GetUp() * ( 41 + 12 ) + GetForward() * ( Positions[num - 1].F * mul ) );
		}
		ZPMs[num - 1].Ent = null;
		ZPMs[num - 1].IsValid = false;
		ZPMs[num - 1].On = false;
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

		for ( var n = 0; n < ZPMs.Length; n++ )
		{
			if ( ZPMs[n].IsValid )
			{
				EjectZPM( n + 1 );
			}
		}

		IdleSound!.Stop();
	}

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();
		dupeInfo["ZPMs"] = ZPMs;
		var ZPMid = new int[ZPMs.Length];
		for ( var n = 0; n < ZPMs.Length; n++ )
		{
			if ( IsValid( ZPMs[n].Ent ) )
			{
				ZPMid[n] = ZPMs[n].Ent!.EntIndex();
			}
			else
			{
				ZPMid[n] = -1;
			}
		}
		dupeInfo["ZPMid"] = ZPMid;
		duplicator.StoreEntityModifier( this, "ZPMs", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}

	public override void PostEntityPaste( Entity? Player, Entity Ent, object? CreatedEntities )
	{
		var mods = (Dictionary<string, object?>)Ent.EntityMods["ZPMs"]!;
		ZPMs = (ZpmSlot[])mods["ZPMs"]!;
		var ids = (int[])mods["ZPMid"]!;
		var created = (IReadOnlyDictionary<int, Entity>)CreatedEntities!;
		for ( var n = 0; n < ids.Length; n++ )
		{
			var i = n + 1;
			var v = ids[n];
			if ( v != -1 )
			{
				if ( n < ZPMs.Length )
				{
					ZPMs[n].Ent = created[v];
					ZPMs[n].Ent!.SetUseType( SIMPLE_USE );
					ZPMs[n].Ent!.UseFn = a =>
					{
						var constr = constraint.FindConstraint( this, "Weld" );
						if ( constr != null && IsValid( constr.Ent1 ) && constr.Ent1 is IZpmHub hub )
						{
							hub.UseZPM( i );
						}
					};
				}
			}
		}
		StarGate.WireRD.PostEntityPaste( this, Player, Ent, CreatedEntities );
	}

	// if (Environments) then ENT.Link / ENT.Unlink ... end   (GAP: no Environments addon)

	// end

	// if CLIENT then (ZpmHubCl)

	public static void Register( GmodWorld w )
	{
		w.Register( "zpmhub", () => new ZpmHubEntity(), ZpmHubEntity.SpawnFunction );
		w.Register( "zpmhub#cl", () => new ZpmHubCl() );
	}
}

public class ZpmHubCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("zpmhub",SGLanguage.GetMessage("stool_atlantis_hub")); end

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

	static string add = "", perc = "", eng = "", zpm1 = "", zpm2 = "", zpm3 = ""; // the globals of the HUDPaint function

	public ZpmHubCl()
	{
		ZpmSprite = StarGate.MaterialFromVMT(
			"ZpmSprite",
			"\"Sprite\"\n\t{\n\t\t\"$spriteorientation\" \"vp_parallel\"\n\t\t\"$spriteorigin\" \"[ 0.50 0.50 ]\"\n\t\t\"$basetexture\" \"sprites/glow04\"\n\t\t\"$spriterendermode\" 5\n\t}" );

		Zpm_hud = surface.GetTextureID( "VGUI/resources_hud/sga_hub" );

		surface.CreateFont( "zpmheader", new Dictionary<string, object?> { ["font"] = "Arial", ["size"] = 14, ["weight"] = 500, ["antialias"] = true, ["additive"] = false } );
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
		if ( !StarGate.VisualsMisc( "cl_draw_huds", true ) ) { hook.Remove( "HUDPaint", tostring( this ) + "SGAH" ); return; }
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

		hook.Remove( "HUDPaint", tostring( this ) + "SGAH" );
		if ( LocalPlayer().GetEyeTrace().Entity == this && EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", tostring( this ) + "SGAH", a =>
			{
				var w = 0;
				var h = 260;
				surface.SetTexture( Zpm_hud );
				surface.SetDrawColor( new WireColor( 255, 255, 255, 255 ) );
				surface.DrawTexturedRect( ScrW() / 2 - 42 + w, ScrH() / 2 - 50 - h, 360, 360 );

				surface.SetFont( "center2" );
				surface.SetFont( "header" );
				surface.SetFont( "zpmheader" );
				surface.SetFont( "center" );

				draw.DrawText( "SGA HUB", "header", ScrW() / 2 + 58 + w, ScrH() / 2 + 41 - h, new WireColor( 0, 255, 255, 255 ), 0 );
				if ( SGLanguage.GetMessage != null )
				{
					draw.DrawText( SGLanguage.GetMessage( "hud_status" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 65 - h, new WireColor( 209, 238, 238, 255 ), 0 );
					draw.DrawText( SGLanguage.GetMessage( "hud_energy" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 115 - h, new WireColor( 209, 238, 238, 255 ), 0 );
					draw.DrawText( SGLanguage.GetMessage( "hud_capacity" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 165 - h, new WireColor( 209, 238, 238, 255 ), 0 );

					draw.DrawText( SGLanguage.GetMessage( "hud_capacities" ), "zpmheader", ScrW() / 2 + 180 + w, ScrH() / 2 + 45 - h, new WireColor( 209, 238, 238, 255 ), 0 );
				}

				draw.DrawText( "ZPM 1", "center", ScrW() / 2 + 180 + w, ScrH() / 2 + 65 - h, new WireColor( 209, 238, 238, 255 ), 0 );
				draw.DrawText( "ZPM 2", "center", ScrW() / 2 + 180 + w, ScrH() / 2 + 115 - h, new WireColor( 209, 238, 238, 255 ), 0 );
				draw.DrawText( "ZPM 3", "center", ScrW() / 2 + 180 + w, ScrH() / 2 + 165 - h, new WireColor( 209, 238, 238, 255 ), 0 );

				if ( IsValid( this ) )
				{
					add = GetNWString( "add" );
					perc = GetNWString( "perc" );
					eng = GetNWString( "eng" );
					zpm1 = GetNWString( "zpm1" );
					zpm2 = GetNWString( "zpm2" );
					zpm3 = GetNWString( "zpm3" );
				}

				surface.SetFont( "center" );

				var color = new WireColor( 0, 255, 0, 255 );
				if ( add == "Inactive" )
				{
					color = new WireColor( 255, 0, 0, 255 );
				}
				if ( ( tonumber( perc ) ?? 0 ) > 0 ) { perc = string.Format( "{0:F6}", Convert.ToDouble( perc ) ); } // string.format("%f",perc)
				if ( ( tonumber( zpm1 ) ?? 0 ) > 0 ) { zpm1 = StringFormatG( Convert.ToDouble( zpm1 ) ).ToUpperInvariant(); }
				if ( ( tonumber( zpm2 ) ?? 0 ) > 0 ) { zpm2 = StringFormatG( Convert.ToDouble( zpm2 ) ).ToUpperInvariant(); }
				if ( ( tonumber( zpm3 ) ?? 0 ) > 0 ) { zpm3 = StringFormatG( Convert.ToDouble( zpm3 ) ).ToUpperInvariant(); }

				if ( SGLanguage.GetMessage != null )
				{
					draw.SimpleText( SGLanguage.GetMessage( "hud_sts_" + add.ToLowerInvariant() ), "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 85 - h, color, 0 );
				}
				draw.SimpleText( tostring( eng ), "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 135 - h, new WireColor( 255, 255, 255, 255 ), 0 );
				draw.SimpleText( tostring( perc ) + "%", "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 185 - h, new WireColor( 255, 255, 255, 255 ), 0 );

				draw.SimpleText( tostring( zpm1 ) + "%", "center", ScrW() / 2 + 180 + w, ScrH() / 2 + 85 - h, new WireColor( 255, 255, 255, 255 ), 0 );
				draw.SimpleText( tostring( zpm2 ) + "%", "center", ScrW() / 2 + 180 + w, ScrH() / 2 + 135 - h, new WireColor( 255, 255, 255, 255 ), 0 );
				draw.SimpleText( tostring( zpm3 ) + "%", "center", ScrW() / 2 + 180 + w, ScrH() / 2 + 185 - h, new WireColor( 255, 255, 255, 255 ), 0 );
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
		hook.Remove( "HUDPaint", tostring( this ) + "SGAH" );
	}
}
