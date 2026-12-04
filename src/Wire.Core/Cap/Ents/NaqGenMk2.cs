using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/naq_gen_mk2.lua: shared header, SERVER and CLIENT blocks.</summary>
public class NaqGenMk2Entity : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_gmodentity"
	public string PrintName = "Naquadah Generator Mk2";
	public string Author = "RononDex";
	public string Category = "Stargate Carter Addon Pack";
	public bool AutomaticFrameAdvance = true;

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("energy")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile()

	public double Naquadah, MaxEnergy, Generate, GenMulti, health, Countdown, ActiveTime, Detonation, Energy;
	public bool AllowNuke, Exploded, depleted, Active, Overloaded, Connected;
	static double percent; // global of Think

	public static Entity? SpawnFunction( Entity pl, TraceRes tr )
	{
		var e = ents.Create( "naq_gen_mk2" );
		e.SetPos( tr.HitPos + new Vec3( 0, 0, 60 ) );
		e.SetUseType( SIMPLE_USE );
		e.Spawn();
		e.Activate();
		e.SetVar( "Owner", pl );
		e.Owner = pl;
		return e;
	}

	public override void Initialize()
	{
		SetModel( "models/MarkJaw/naquadah_generator.mdl" );
		SetSolid( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		PhysicsInit( SOLID_VPHYSICS );

		//self:AddResource("Naquadah",500000)
		//self:SupplyResource("Naquadah",500000)
		Naquadah = StarGateCfg.Get( "naq_gen_mk2", "naquadah", 500000.0 );
		MaxEnergy = StarGateCfg.Get( "naq_gen_mk2", "naquadah", 500000.0 );
		AddResource( "energy", StarGateCfg.Get( "naq_gen_mk2", "energy", 75000.0 ) );
		Generate = StarGateCfg.Get( "naq_gen_mk2", "generate", 2000.0 );
		GenMulti = StarGateCfg.Get( "naq_gen_mk2", "multiplier", 25.0 );
		AllowNuke = StarGateCfg.Get( "naq_gen_mk2", "nuke_explode", true );
		CreateWireInputs( "ON/OFF", "Disable Use" );
		CreateWireOutputs( "Active", "Naquadah", "Naquadah %", "Countdown", "Energy" );

		health = 100;
		Countdown = 5;
		ActiveTime = 0;
		Detonation = 60;
		Exploded = false;
		depleted = false;

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.SetMass( 1000 );
			phys.Wake();
		}
		SetUseType( SIMPLE_USE );
	}

	public override bool Think()
	{
		if ( !StarGate.HasResourceDistribution ) return false;

		if ( Active )
		{
			//self.ActiveTime = math.Approach(self.ActiveTime,60,1)
			if ( Naquadah > 0 && GetResource( "energy" ) < GetNetworkCapacity( "energy" ) )
			{
				Detonation = Detonation - 1;
				//self.ActiveTime=math.Clamp(self.ActiveTime+1,1,60);
				var rnd = math.Round( Generate * math.Rand( 0.95, 1.05 ) ); // just for better visual consume
				if ( GetResource( "energy" ) + rnd * GenMulti > GetNetworkCapacity( "energy" ) )
				{
					var en = GetNetworkCapacity( "energy" ) - GetResource( "energy" );
					SupplyResource( "energy", GenMulti );
					rnd = math.Round( en / GenMulti );
				}
				else
				{
					SupplyResource( "energy", rnd * GenMulti );
				}
				if ( Naquadah - rnd < 0 )
				{
					Naquadah = 0;
				}
				else
				{
					Naquadah = Naquadah - rnd;
				}
			}
			else if ( Naquadah > 0 && GetResource( "energy" ) >= GetNetworkCapacity( "energy" ) && !Overloaded && Detonation > 5 )
			{
				//self.ActiveTime=math.Clamp(self.ActiveTime-1,1,54);
				Detonation = math.Clamp( Detonation + 1, 6, 60 );
			}

			if ( Naquadah <= 0 )
			{
				depleted = true;
				if ( !Overloaded )
				{
					Active = false;
					ActiveTime = 0;
					//self.Detonation=-1
					SetSkin( 0 );
				}
			}

			if ( depleted )
			{
				//if (self.HasRD) then StarGate.WireRD.OnRemove(self,true) end;
				AddResource( "energy", 0 );
				SetWire( "Active", 0 );
				SetWire( "Naquadah", 0 );
				SetWire( "Naquadah %", 0 );
				SetWire( "Energy", 0 );
				SetWire( "Countdown", -1 );
				Energy = 0;
				SetSkin( 0 );
			}
			else
			{
				var pc = ( Naquadah / MaxEnergy ) * 100;
				SetWire( "Active", Active );
				SetWire( "Naquadah", Math.Floor( Naquadah ) );
				SetWire( "Naquadah %", pc );
				SetWire( "Countdown", Detonation );
				SetWire( "Energy", GetResource( "energy" ) );
			}
		}
		else if ( !depleted )
		{
			SetWire( "Active", 0 );
			SetWire( "Energy", GetResource( "energy" ) );
			SetWire( "Countdown", Detonation );
			Detonation = math.Clamp( Detonation + 3, 6, 60 );
			//self:SupplyResource("energy",0)
			//self:ConsumeResource("Naquadah",0)
		}

		if ( !depleted )
		{
			if ( Countdown <= 0 )
			{
				if ( Exploded == false )
				{
					Exploded = true;
					Bang();
				}
			}
			if ( Detonation < 6 && !Exploded )
			{
				Overloaded = true;
				if ( GetSkin() < 2 )
				{
					SetSkin( 2 );
				}
				if ( Owner != null )
				{
					Owner.PrintMessage( HUD_PRINTCENTER, "Naquadah Generator overloads in: " + Lua.Num( Countdown ) );
				}
				Countdown = Countdown - 1;
			}
		}

		//local my_capacity = self:GetUnitCapacity("energy");
		//local nw_capacity = self:GetNetworkCapacity("energy");
		//if(my_capacity ~= nw_capacity)then
		if ( StarGate.WireRD.Connected( this ) )
		{
			Connected = true;
		}
		else
		{
			Connected = false;
		}
		percent = ( Naquadah / MaxEnergy ) * 100;
		Output( percent, Naquadah );
		NextThink( CurTime() + 1 );
		return true;
	}

	public void Output( double perc, double eng )
	{
		var add = "Disconnected";
		if ( Connected ) add = "Connected";
		if ( Naquadah <= 0 ) add = "Depleted";
		SetNetworkedString( "add", add );
		SetNWString( "perc", Lua.Num( perc ) );
		SetNWString( "eng", Lua.Num( eng ) );
	}

	public override void Use( Entity? p ) //####### Activate or deactivate @RononDex
	{
		if ( GetWire( "Disable Use", 0.0 ) > 0 ) return;
		if ( depleted ) return;
		if ( !Active )
		{
			Active = true;
			SetSkin( 1 );
			//self.Detonation=10
		}
		else
		{
			if ( !Overloaded )
			{
				Active = false;
				ActiveTime = 0;
				//self.Detonation=60
				SetSkin( 0 );
			}
			else
			{
				p!.ChatPrint( "System's aren't responding! Explosion is imminent" );
			}
		}
	}

	public override void TriggerInput( string k, object? v )
	{
		if ( depleted ) return;
		if ( k == "ON/OFF" )
		{
			if ( ( v == null ? 0 : Convert.ToDouble( v ) ) >= 1 )
			{
				if ( !Active )
				{
					Active = true;
					SetSkin( 1 );
					//self.Detonation=60
				}
				else
				{
					if ( !Overloaded )
					{
						Active = false;
						ActiveTime = 0;
						//self.Detonation=60
						SetSkin( 0 );
					}
				}
			}
		}
	}

	public void Bang()
	{
		if ( AllowNuke && !depleted )
		{
			var e = ents.Create( "sat_blast_wave" );
			e.SetPos( GetPos() + GetUp() * 15 );
			e.Spawn();
			e.Activate();
		}
		else
		{
			var fx = new EffectData();
			fx.SetOrigin( GetPos() );
			util.Effect( "Explosion", fx );
		}
		Remove();
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		health = health - ( dmg.GetDamage() / 10 );

		if ( health < 1 && Exploded == false )
		{
			Exploded = true;
			Bang();
		}
	}

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( "naq_gen_mks", ply, "tool" ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "naq_gen_mks" ) + 1 > GetConVar( "sbox_maxnaq_gen_mks" ).GetInt() )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"stool_naq_gen_mks_limit\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
			ply.AddCount( "naq_gen_mks", this );
			Owner = ply;
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "naq_gen_mk2", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	// if CLIENT then (NaqGenMk2Cl)

	public static void Register( GmodWorld w )
	{
		w.Register( "naq_gen_mk2", () => new NaqGenMk2Entity(), NaqGenMk2Entity.SpawnFunction );
		w.Register( "naq_gen_mk2#cl", () => new NaqGenMk2Cl() );
	}
}

public class NaqGenMk2Cl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("naq_gen_mk2",SGLanguage.GetMessage("naq_gen_mk2")); end

	public int Zpm_hud = surface.GetTextureID( "VGUI/resources_hud/mk2" );

	static string add = "", perc = "", eng = ""; // the globals of the HUDPaint function

	public override void Initialize()
	{
		SetNetworkedString( "add", "Disconnected" );
		SetNWString( "perc", "0" );
		SetNWString( "eng", "0" );
	}

	public override void Draw()
	{
		DrawModel();
		hook.Remove( "HUDPaint", tostring( this ) + "MK2" );
		var ent = this;
		if ( !StarGate.VisualsMisc( "cl_draw_huds", true ) ) return;
		if ( LocalPlayer().GetEyeTrace().Entity == this && EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", tostring( this ) + "MK2", a =>
			{

				if ( !IsValid( ent ) )
				{
					hook.Remove( "HUDPaint", tostring( ent ) + "MK2" );
					return null;
				}

				var w = 0;
				var h = 260;
				surface.SetTexture( Zpm_hud );
				surface.SetDrawColor( new WireColor( 255, 255, 255, 255 ) );
				surface.DrawTexturedRect( ScrW() / 2 + 6 + w, ScrH() / 2 - 50 - h, 180, 360 );

				surface.SetFont( "center2" );
				surface.SetFont( "header" );

				draw.DrawText( "NGEN MK2", "header", ScrW() / 2 + 54 + w, ScrH() / 2 + 41 - h, new WireColor( 0, 255, 255, 255 ), 0 );
				if ( SGLanguage.GetMessage != null )
				{
					draw.DrawText( SGLanguage.GetMessage( "hud_status" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 65 - h, new WireColor( 209, 238, 238, 255 ), 0 );
					draw.DrawText( SGLanguage.GetMessage( "hud_naquadah" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 115 - h, new WireColor( 209, 238, 238, 255 ), 0 );
					draw.DrawText( SGLanguage.GetMessage( "hud_capacity" ), "center2", ScrW() / 2 + 40 + w, ScrH() / 2 + 165 - h, new WireColor( 209, 238, 238, 255 ), 0 );
				}

				if ( IsValid( this ) )
				{
					add = GetNetworkedString( "add" );
					perc = GetNWString( "perc" );
					eng = GetNWString( "eng" );
				}

				surface.SetFont( "center" );

				var color = new WireColor( 0, 255, 0, 255 );
				if ( add == "Disconnected" || add == "Depleted" )
				{
					color = new WireColor( 255, 0, 0, 255 );
				}
				if ( ( tonumber( perc ) ?? 0 ) > 0 )
				{
					perc = string.Format( "{0:F6}", Convert.ToDouble( perc ) ); // string.format("%f",perc)
				}

				if ( SGLanguage.GetMessage != null )
				{
					draw.SimpleText( SGLanguage.GetMessage( "hud_sts_" + add.ToLowerInvariant() ), "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 85 - h, color, 0 );
				}
				draw.SimpleText( tostring( eng ), "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 135 - h, new WireColor( 255, 255, 255, 255 ), 0 );
				draw.SimpleText( tostring( perc ) + "%", "center", ScrW() / 2 + 40 + w, ScrH() / 2 + 185 - h, new WireColor( 255, 255, 255, 255 ), 0 );
				return null;
			} );
		}
	}

	public override void OnRemove()
	{
		hook.Remove( "HUDPaint", tostring( this ) + "MK2" );
	}
}
