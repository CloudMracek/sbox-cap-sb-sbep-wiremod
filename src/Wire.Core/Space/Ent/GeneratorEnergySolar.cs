using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Ent;

/// <summary>
/// lua/entities/generator_energy_solar/shared.lua and init.lua: the Solar Panel. cl_init.lua only includes shared.lua.
/// </summary>
public class GeneratorEnergySolar : BaseRd3Entity
{
	// shared.lua
	// ENT.Type = "anim"
	// ENT.Base = "base_rd3_entity"
	// ENT.PrintName = "Solar Panel"
	static GeneratorEnergySolar()
	{
		list.Set( "LSEntOverlayText", "generator_energy_solar", new Dictionary<string, object?> { ["HasOOO"] = true, ["genresnames"] = new List<object?> { "energy" } } );
	}
	public GeneratorEnergySolar() { PrintName = "Solar Panel"; }

	// AddCSLuaFile("cl_init.lua")
	// AddCSLuaFile("shared.lua")

	// include('shared.lua')

	//Was 15, reduced by popular request.
	const double Energy_Increment = 8;

	public int damaged;
	public string? WireDebugName;

	protected override bool DefinesTurn => true;

	public override void Initialize()
	{
		base.Initialize(); // self.BaseClass.Initialize(self)
		damaged = 0;
		if ( WireAddon )
		{
			WireDebugName = PrintName;
			Outputs = Wire_CreateOutputs( this, new[] { "Out" } );
		}
	}

	public override void TurnOn( Entity? caller = null )
	{
		if ( (Active == 0) )
		{
			Active = 1;
			SetOOO( 1 );
		}
	}

	public override void TurnOff( Entity? caller = null )
	{
		if ( (Active == 1) )
		{
			Active = 0;
			SetOOO( 0 );
			if ( WireAddon ) Wire_TriggerOutput( this, "Out", 0 );
		}
	}

	public override void SetActive( double? value, Entity? caller = null ) //disable use, lol
	{
	}

	public virtual void Damage()
	{
		if ( (damaged == 0) ) damaged = 1;
	}

	public override void Repair()
	{
		base.Repair(); // self.BaseClass.Repair(self)
		SetColor( new WireColor( 255, 255, 255, 255 ) );
		damaged = 0;
	}

	public virtual void Destruct()
	{
		if ( LSAddon != null )
		{
			LSAddon.Destruct( this, true );
		}
	}

	public virtual void Extract_Energy( double? mul = null )
	{
		mul = mul ?? 0;
		if ( mul == 0 )
		{
			return;
		}
		double inc = 0;
		var SBa = GetAddon( "Spacebuild" ) as SB;
		if ( SBa != null && SBa.GetStatus() )
		{
			if ( !T( this["environment"] ) ) return;
			inc = math.ceil( Energy_Increment / ((N( SB.Call( this["environment"], "GetAtmosphere" ) )) + 1) );
		}
		else
		{
			inc = math.ceil( Energy_Increment / 2 );
		}
		if ( (damaged == 1) ) inc = math.ceil( inc / 2 );
		if ( (inc > 0) )
		{
			inc = math.ceil( inc * GetMultiplier() * mul.Value );
			SupplyResource( "energy", inc );
		}
		if ( WireAddon ) Wire_TriggerOutput( this, "Out", inc );
	}


	public virtual void GenEnergy()
	{
		double waterlevel = 0;
		if ( true ) // if CAF then
		{
			waterlevel = this.WaterLevel2();
		}
		else
		{
			waterlevel = WaterLevel();
		}
		if ( (waterlevel > 1) )
		{
			TurnOff();
		}
		else
		{
			var entpos = GetPos();
			TraceRes trace;
			var lit = false;
			var sb = (SB)GetAddon( "Spacebuild" )!;
			var SunAngle2 = sb.SunAngle ?? new Vec3( 0, 0, 1 ); // local SunAngle2 = SunAngle or Vector(0, 0, 1) (the global SunAngle of the addon)
			// local SunAngle
			if ( sb.TrueSun != null && Wire.Gmod.table.Count( sb.TrueSun ) > 0 ) // TrueSun and table.Count(TrueSun) > 0
			{
				double output = 0;
				foreach ( var k_SUN_POS in sb.TrueSun.ToArray() ) // for k, SUN_POS in pairs(TrueSun)
				{
					var SUN_POS = (Vec3)k_SUN_POS!;
					/*SunAngle = (entpos - v)
						SunAngle:Normalize()
						local startpos = (entpos - (SunAngle * 4096))
						trace.start = startpos
						trace.endpos = entpos --+ Vector(0,0,30)
						local tr = util.TraceLine( trace )
						if (tr.Hit) then
							if (tr.Entity == self) then
								self:TurnOn()
								self:Extract_Energy()
								return
							end
						else
							self:TurnOn()
							self:Extract_Energy()
							return
						end*/
					trace = util.QuickTrace( SUN_POS, entpos - SUN_POS, null );
					if ( trace.Hit )
					{
						if ( trace.Entity == this )
						{
							var v = GetUp() + trace.HitNormal;
							var n = v.X * v.Y * v.Z;
							if ( n > 0 )
							{
								output = output + n;
								//solar panel produces energy
							}
						}
						else
						{
							var n = math.Clamp( 1 - SUN_POS.Distance( trace.HitPos ) / SUN_POS.Distance( entpos ), 0, 1 );
							output = output + n;
							//solar panel is being blocked
						}
					}
					if ( output >= 1 )
					{
						break;
					}
				}
				if ( output > 1 )
				{
					output = 1;
				}
				if ( output > 0 )
				{
					TurnOn();
					Extract_Energy( output );
					return;
				}
			}
			{
				var SUN_POS = (entpos - (SunAngle2 * 4096));
				/*trace.start = startpos
				  trace.endpos = entpos --+ Vector(0,0,30)
				  local tr = util.TraceLine( trace )
				  if (tr.Hit) then
					  if (tr.Entity == self) then
						  self:TurnOn()
						  self:Extract_Energy(1)
						  return
					  end
				  else
					  self:TurnOn()
					  self:Extract_Energy()
					  return
				  end*/
				trace = util.QuickTrace( SUN_POS, entpos - SUN_POS, null );
				if ( trace.Hit )
				{
					if ( trace.Entity == this )
					{
						var v = GetUp() + trace.HitNormal;
						var n = v.X * v.Y * v.Z;
						if ( n > 0 )
						{
							TurnOn();
							Extract_Energy( n );
							return;
						}
					}
					else
					{
						var n = math.Clamp( 1 - SUN_POS.Distance( trace.HitPos ) / SUN_POS.Distance( entpos ), 0, 1 );
						if ( n > 0 )
						{
							TurnOn();
							Extract_Energy( n );
							return;
						}
						//solar panel is being blocked
					}
				}
				TurnOff(); //No Sunbeams in sight so turn Off
			}
		}
	}

	public override bool Think()
	{
		base.Think(); // self.BaseClass.Think(self)
		GenEnergy();
		NextThink( CurTime() + 1 );
		return true;
	}

	public override bool HasMethod( string name ) => name is "Damage" or "Repair" or "Destruct" or "Extract_Energy" or "GenEnergy" || base.HasMethod( name );

	public override object? Call( string name, params object?[] args )
	{
		switch ( name )
		{
			case "Damage": Damage(); return null;
			case "Destruct": Destruct(); return null;
			case "Extract_Energy": Extract_Energy( args.Length > 0 && args[0] is double d ? d : null ); return null;
			case "GenEnergy": GenEnergy(); return null;
		}
		return base.Call( name, args );
	}
}
