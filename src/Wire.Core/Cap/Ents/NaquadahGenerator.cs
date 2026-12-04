using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/naquadah_generator.lua (RononDex): shared header, SERVER and CLIENT blocks.</summary>
public class NaquadahGeneratorEntity : Entity
{
	/*
		Naquadah Generator for GarrysMod10, based on aVoN's ZPM
		Copyright (C) 2007 RononDex

		This program is free software: you can redistribute it and/or modify
		it under the terms of the GNU General Public License as published by
		the Free Software Foundation, either version 3 of the License, or
		(at your option) any later version.

		This program is distributed in the hope that it will be useful,
		but WITHOUT ANY WARRANTY; without even the implied warranty of
		MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
		GNU General Public License for more details.

		You should have received a copy of the GNU General Public License
		along with this program.  If not, see <http://www.gnu.org/licenses/>.
	*/

	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Naquadah Generator";
	public string Author = "RononDex";
	public string Contact = "";
	public string WireDebugName = "Naquadah Generator";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	// if SERVER then

	//################# HEADER #################
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("energy")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();
	//################# SENT CODE ###############

	public double MaxEnergy, Energy, Generate, GenMulti, health;
	public bool On, enabled, depleted, Connected;
	public double Flow;
	public int CloseAnim, OpenSeq;
	static double percent; // global of Think

	//################# Init
	public override void Initialize()
	{
		SetModel( "models/naquada-reactor.mdl" );
		SetMaterial( "materials/models/reactor-skin-off" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		MaxEnergy = StarGateCfg.Get( "naq_gen_mk1", "naquadah", 12000.0 );
		Energy = StarGateCfg.Get( "naq_gen_mk1", "naquadah", 12000.0 );
		AddResource( "energy", StarGateCfg.Get( "naq_gen_mk1", "energy", 10000.0 ) );
		Generate = StarGateCfg.Get( "naq_gen_mk1", "generate", 130.0 );
		GenMulti = StarGateCfg.Get( "naq_gen_mk1", "multiplier", 20.0 );
		CreateWireInputs( "ON/OFF", "Disable Use" );
		CreateWireOutputs( "Active", "Naquadah", "Naquadah %", "Energy" );
		health = 100;
		Off();
		On = false;

		var phys = GetPhysicsObject();
		if ( phys != null && phys.IsValid() )
		{
			phys.Wake();
			phys.SetMass( 10 );
		}
		SetUseType( SIMPLE_USE );
	}

	//############### Makes it spawn
	public static Entity? SpawnFunction( Entity pl, TraceRes tr )
	{
		if ( !tr.HitWorld ) return null;
		var e = ents.Create( "naquadah_generator" );
		e.SetPos( tr.HitPos + new Vec3( 0, 0, 50 ) );
		e.SetUseType( SIMPLE_USE );
		e.Spawn();
		return e;
	}

	//################# Think
	public override bool Think()
	{
		if ( depleted || !StarGate.HasResourceDistribution ) return false;
		//if not self.On then return end;

		if ( On )
		{
			if ( Energy > 0 && GetResource( "energy" ) < GetNetworkCapacity( "energy" ) )
			{
				var rnd = math.Round( Generate * math.Rand( 0.95, 1.05 ) ); // just for better visual consume
				if ( GetResource( "energy" ) + rnd * GenMulti > GetNetworkCapacity( "energy" ) )
				{
					var en = GetNetworkCapacity( "energy" ) - GetResource( "energy" );
					SupplyResource( "energy", en );
					rnd = math.Round( en / GenMulti );
				}
				else
				{
					SupplyResource( "energy", rnd * GenMulti );
				}
				if ( Energy - rnd < 0 )
				{
					Energy = 0;
				}
				else
				{
					Energy = Energy - rnd;
				}
			}
			var Naquadah = Energy;

			// No Naquadah available anymore - We are dead!
			if ( Naquadah <= 0 )
			{
				SetMaterial( "materials/models/reactor-skin-off" );
				depleted = true;
				enabled = false;
				//self:SetOverlayText("Naquadah Generator\nDepleted"); // Why not work anymore?!
				Off();
			}
			if ( depleted )
			{
				//if (self.HasRD) then StarGate.WireRD.OnRemove(self,true) end;
				AddResource( "energy", 0 );
				SetWire( "Active", -1 );
				SetWire( "Naquadah", 0 );
				SetWire( "Naquadah %", 0 );
				SetWire( "Energy", 0 );
				Energy = 0;
				Off();
			}
			else
			{
				var pc = ( Energy / MaxEnergy ) * 100;
				SetWire( "Naquadah", Math.Floor( Naquadah ) );
				SetWire( "Naquadah %", pc );
				SetWire( "Energy", GetResource( "energy" ) );
			}
		}
		else if ( !depleted )
		{
			SetWire( "Energy", GetResource( "energy" ) );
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
		Flow = 0;

		percent = ( Energy / MaxEnergy ) * 100;
		Output( percent, Energy );
		NextThink( CurTime() + 1 );
		return true;
	}

	public void Output( double perc, double eng )
	{
		var add = "Disconnected";
		if ( Connected ) add = "Connected";
		if ( Energy <= 0 ) add = "Depleted";
		SetWire( "Active", enabled );
		SetNetworkedString( "add", add );
		SetNWString( "perc", Lua.Num( perc ) );
		SetNWString( "eng", Lua.Num( Math.Floor( eng ) ) );
	}

	public void Off()
	{
		CloseAnim = LookupSequence( "open" ); // For some reason the anims are the wrong way round
		On = false;
		enabled = false;
		SetSequence( CloseAnim );
	}

	public void SetOn()
	{
		OpenSeq = LookupSequence( "close" );
		On = true;
		enabled = true;
		ResetSequence( OpenSeq );
	}

	public override void OnTakeDamage( Wire.Gmod.DamageInfo dmg )
	{
		health = health - dmg.GetDamage();

		if ( health < 1 )
		{
			Boom();
		}
	}

	public void Boom()
	{
		var fx = new EffectData();
		fx.SetOrigin( GetPos() );
		util.Effect( "Explosion", fx );
		Remove();
		StarGate.WireRD.OnRemove( this );
	}

	public override void TriggerInput( string k, object? v )
	{
		if ( depleted ) return;
		if ( k == "ON/OFF" )
		{
			if ( ( v == null ? 0 : Convert.ToDouble( v ) ) >= 1 )
			{
				if ( enabled )
				{
					Off();
				}
				else
				{
					SetOn();
				}
			}
		}
	}

	public override void Use( Entity? p )
	{
		if ( GetWire( "Disable Use", 0.0 ) > 0 ) return;
		if ( depleted ) return;
		if ( enabled )
		{
			Off();
		}
		else
		{
			SetOn();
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
		}
		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "naquadah_generator", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	// if CLIENT then (NaquadahGeneratorCl)

	public static void Register( GmodWorld w )
	{
		w.Register( "naquadah_generator", () => new NaquadahGeneratorEntity(), NaquadahGeneratorEntity.SpawnFunction );
		w.Register( "naquadah_generator#cl", () => new NaquadahGeneratorCl() );
	}
}

public class NaquadahGeneratorCl : Entity
{
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("naquadah_generator",SGLanguage.GetMessage("naq_gen_mk1")); end

	public int Zpm_hud = surface.GetTextureID( "VGUI/resources_hud/mk1" );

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
		hook.Remove( "HUDPaint", tostring( this ) + "MK1" );
		if ( !StarGate.VisualsMisc( "cl_draw_huds", true ) ) return;
		if ( LocalPlayer().GetEyeTrace().Entity == this && EyePos().Distance( GetPos() ) < 1024 )
		{
			hook.Add( "HUDPaint", tostring( this ) + "MK1", a =>
			{
				var w = 0;
				var h = 260;
				surface.SetTexture( Zpm_hud );
				surface.SetDrawColor( new WireColor( 255, 255, 255, 255 ) );
				surface.DrawTexturedRect( ScrW() / 2 + 6 + w, ScrH() / 2 - 50 - h, 180, 360 );

				surface.SetFont( "center2" );
				surface.SetFont( "header" );

				draw.DrawText( "NGEN MK1", "header", ScrW() / 2 + 54 + w, ScrH() / 2 + 41 - h, new WireColor( 0, 255, 255, 255 ), 0 );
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
				} else
				{
					add = "";
					perc = "0";
					eng = "";
				}

				surface.SetFont( "center" );

				var color = new WireColor( 0, 255, 0, 255 );
				if ( add == "Disconnected" || add == "Depleted" )
				{
					color = new WireColor( 255, 0, 0, 255 );
				}
				if ( ( tonumber( perc ) ?? 0 ) > 0 )
				{
					perc = string.Format( "{0:F2}", Convert.ToDouble( perc ) ); // string.format("%4.2f",perc)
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
		hook.Remove( "HUDPaint", tostring( this ) + "MK1" );
	}
}
