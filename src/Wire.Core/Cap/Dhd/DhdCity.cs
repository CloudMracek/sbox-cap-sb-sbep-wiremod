using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Dhd;

/*
	DHD Code
	Copyright (C) 2011 Madman07
*/

/// <summary>lua/entities/dhd_city.lua (server part and shared header, the client part is <see cref="DhdCityCl"/>).</summary>
public sealed class DhdCity : DhdBase
{
	// list.Set("CAP.Entity", ENT.PrintName, ENT);  (DhdClasses.Register)

	/// <summary>The shared header of dhd_city.lua, run by the server and the client class.</summary>
	internal static void Header( DhdBaseCommon e )
	{
		//################# Include
		// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end   (GAP: see DhdClasses.Register)
		// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end

		// ENT.Type = "anim"; ENT.Base = "dhd_base"
		e.PrintName = "DHD (City)";
		e.Author = "aVoN, Madman07, ZsDaniel, Rafael De Jongh, AlexALX";
		e.Category = "Stargate Carter Addon Pack: Gates and Rings";
		e.WireDebugName = "DHD (City)";

		e.IsDHD = true;
		e.IsGroupDHD = true;
		e.IsDHDAtl = true;
		e.IsCityDHD = true;

		e.Color = new Dictionary<string, string> { ["chevron"] = "200 1 1" };

		// The directionvectors, relativly from the EntPos to to the chevrons pos
		e.ChevronPositionsGroup2 = new Dictionary<string, Vec3>
		{
		["*"] = new Vec3( -9.13, 20.55, 37.84 ), // Both changed for galaxy and universe, using crystal for it
		["@"] = new Vec3( -4.07, 20.52, 37.85 ), // # is included with DIAL
		["0"] = new Vec3( 14.292, 2.177, 37.8 ), // Random dialing
		["IRIS"] = new Vec3( 9.45, -22.05, 35.56 ), // Toggle iris, crystal
		["1"] = new Vec3( 8.403, -11.959, 37.8 ),
		["2"] = new Vec3( 8.403, -8.425, 37.8 ),
		["3"] = new Vec3( 8.403, -4.893, 37.8 ),
		["4"] = new Vec3( 8.403, -1.358, 37.8 ),
		["5"] = new Vec3( 8.403, 2.177, 37.8 ),
		["6"] = new Vec3( 8.403, 5.711, 37.8 ),
		["7"] = new Vec3( 8.403, 9.246, 37.8 ),
		["8"] = new Vec3( 8.403, 12.784, 37.8 ),
		["9"] = new Vec3( 8.403, 16.314, 37.8 ),
		["A"] = new Vec3( -7.7, -4.893, 37.8 ),
		["B"] = new Vec3( -7.7, -1.358, 37.8 ),
		["C"] = new Vec3( -7.7, 2.177, 37.8 ),
		["D"] = new Vec3( -7.7, 5.711, 37.8 ),
		["E"] = new Vec3( -7.7, 9.246, 37.8 ),
		["F"] = new Vec3( -2.488, -8.425, 37.8 ),
		["G"] = new Vec3( -2.488, -4.893, 37.8 ),
		["H"] = new Vec3( -2.488, -1.358, 37.8 ),
		["I"] = new Vec3( -2.488, 2.177, 37.8 ),
		["J"] = new Vec3( -2.488, 5.711, 37.8 ),
		["K"] = new Vec3( -2.488, 9.246, 37.8 ),
		["L"] = new Vec3( -2.488, 12.784, 37.8 ),
		["M"] = new Vec3( 3.467, -11.959, 37.8 ),
		["N"] = new Vec3( 3.467, -8.425, 37.8 ),
		["O"] = new Vec3( 3.467, -4.893, 37.8 ),
		["P"] = new Vec3( 3.467, -1.358, 37.8 ),
		["Q"] = new Vec3( 3.467, 5.711, 37.8 ),
		["R"] = new Vec3( 3.467, 9.246, 37.8 ),
		["S"] = new Vec3( 3.467, 12.784, 37.8 ),
		["T"] = new Vec3( 3.467, 16.314, 37.8 ),
		["U"] = new Vec3( 14.292, -8.425, 37.8 ),
		["V"] = new Vec3( 14.292, -4.893, 37.8 ),
		["W"] = new Vec3( 14.292, -1.358, 37.8 ),
		["X"] = new Vec3( 14.292, 5.711, 37.8 ),
		["Y"] = new Vec3( 14.292, 9.246, 37.8 ),
		["Z"] = new Vec3( 14.292, 12.784, 37.8 ),
		["DIAL"] = new Vec3( 3.467, 2.177, 37.8 ), // The middle button + #
		};

		e.ChevronPositionsGalaxy2 = new Dictionary<string, Vec3>
		{
		["!"] = new Vec3( -9.13, 20.55, 37.84 ), // Both changed for galaxy and universe, using lights for it
		["@"] = new Vec3( -4.07, 20.52, 37.85 ), // # is included with DIAL
		["*"] = new Vec3( 14.292, 2.177, 37.8 ), // Random dialing
		["IRIS"] = new Vec3( 9.45, -22.05, 35.56 ), // Toggle iris, crystal
		["1"] = new Vec3( 8.403, -11.959, 37.8 ),
		["2"] = new Vec3( 8.403, -8.425, 37.8 ),
		["3"] = new Vec3( 8.403, -4.893, 37.8 ),
		["4"] = new Vec3( 8.403, -1.358, 37.8 ),
		["5"] = new Vec3( 8.403, 2.177, 37.8 ),
		["6"] = new Vec3( 8.403, 5.711, 37.8 ),
		["7"] = new Vec3( 8.403, 9.246, 37.8 ),
		["8"] = new Vec3( 8.403, 12.784, 37.8 ),
		["9"] = new Vec3( 8.403, 16.314, 37.8 ),
		["A"] = new Vec3( -7.7, -4.893, 37.8 ),
		["B"] = new Vec3( -7.7, -1.358, 37.8 ),
		["C"] = new Vec3( -7.7, 2.177, 37.8 ),
		["D"] = new Vec3( -7.7, 5.711, 37.8 ),
		["E"] = new Vec3( -7.7, 9.246, 37.8 ),
		["F"] = new Vec3( -2.488, -8.425, 37.8 ),
		["G"] = new Vec3( -2.488, -4.893, 37.8 ),
		["H"] = new Vec3( -2.488, -1.358, 37.8 ),
		["I"] = new Vec3( -2.488, 2.177, 37.8 ),
		["J"] = new Vec3( -2.488, 5.711, 37.8 ),
		["K"] = new Vec3( -2.488, 9.246, 37.8 ),
		["L"] = new Vec3( -2.488, 12.784, 37.8 ),
		["M"] = new Vec3( 3.467, -11.959, 37.8 ),
		["N"] = new Vec3( 3.467, -8.425, 37.8 ),
		["O"] = new Vec3( 3.467, -4.893, 37.8 ),
		["P"] = new Vec3( 3.467, -1.358, 37.8 ),
		["Q"] = new Vec3( 3.467, 5.711, 37.8 ),
		["R"] = new Vec3( 3.467, 9.246, 37.8 ),
		["S"] = new Vec3( 3.467, 12.784, 37.8 ),
		["T"] = new Vec3( 3.467, 16.314, 37.8 ),
		["U"] = new Vec3( 14.292, -8.425, 37.8 ),
		["V"] = new Vec3( 14.292, -4.893, 37.8 ),
		["W"] = new Vec3( 14.292, -1.358, 37.8 ),
		["X"] = new Vec3( 14.292, 5.711, 37.8 ),
		["Y"] = new Vec3( 14.292, 9.246, 37.8 ),
		["Z"] = new Vec3( 14.292, 12.784, 37.8 ),
		["DIAL"] = new Vec3( 3.467, 2.177, 37.8 ), // The middle button + #
		};
	}

	//################# Gets the button, a player is aiming at @aVoN
	/// <summary>ENT:GetCurrentButton(p,multi) of dhd_city.lua, shared by the server and the client class: btn without multi, btns with it.</summary>
	internal static (string? btn, List<DhdButton>? btns) GetCurrentButton( DhdBaseCommon self, Entity p, double? multi )
	{
		var e = self;
		if ( self.GetNetworkedBool( "SG_GROUP_SYSTEM" ) )
		{
			self.ChevronPositions2 = self.ChevronPositionsGroup2;
		}
		else
		{
			self.ChevronPositions2 = self.ChevronPositionsGalaxy2;
		}
		var c = self.ChevronPositions2!;
		var t = p.GetEyeTrace();
		// damn you garry... GetEyeTrace in gmod13 return always same value when some menu is open
		// if (CLIENT and gui.MousePos()!=0) then end   (the Lua block is empty)
		var cv = e.WorldToLocal( t.HitPos );
		cv = SourceMath.Normalized( cv );
		string? btn = null; // Possible chevron;
		List<DhdButton>? btns = null;
		if ( multi != null )
		{
			btns = new List<DhdButton>();
		}
		double lastd = 1337; // Last distance
		foreach ( var (k, v) in c )
		{
			var da = Math.Acos( v.Dot( cv ) / v.Length ) * ( 180 / Math.PI ); // The differangle
			if ( k == "DIAL" && multi == null )
			{
				if ( da < 5 )
				{
					btn = k;
					break;
				}
			}
			else
			{
				if ( multi != null )
				{
					if ( da < multi )
					{
						btns!.Add( new DhdButton( k, da ) );
					}
				}
				else
				{
					if ( da < 5 )
					{
						if ( da < lastd )
						{
							lastd = da;
							btn = k;
						}
					}
				}
			}
		}
		return (btn, btns);
	}

	public override string? GetCurrentButton( Entity p ) => GetCurrentButton( this, p, null ).btn;
	public override List<DhdButton> GetCurrentButton( Entity p, double multi ) => GetCurrentButton( this, p, multi ).btns!;

	public DhdCity()
	{
		Header( this );

		// if SERVER then
		// AddCSLuaFile();

		PlorkSound = "stargate/dhd_atlantis.mp3";
		LockSound = "stargate/chevron_lock_atlantis_incoming.mp3";
		Model = "models/ZsDaniel/atlantis_console/dhd.mdl";

		var models = new List<string>();
		// make code shorter
		for ( var i = 1; i <= 37; i++ )
		{
			models.Add( "models/ZsDaniel/atlantis_console/buttons/b" + i + ".mdl" );
		}
		models.Add( "" ); // empty ones...
		models.Add( "" );
		ChevronModel = models.ToArray();

		// the Lua keys 1 and "1" (0 and "0") are the same string key here
		ChevronNumber = new Dictionary<string, int>
		{
			["A"] = 1,
			["B"] = 2,
			["C"] = 3,
			["D"] = 4,
			["E"] = 5,
			["F"] = 6,
			["G"] = 7,
			["H"] = 8,
			["I"] = 9,
			["J"] = 10,
			["K"] = 11,
			["L"] = 12,
			["M"] = 13,
			["N"] = 14,
			["O"] = 15,
			["P"] = 16,
			["DIAL"] = 37,
			["Q"] = 17,
			["R"] = 18,
			["S"] = 19,
			["T"] = 20,
			["1"] = 21,
			["2"] = 22,
			["3"] = 23,
			["4"] = 24,
			["5"] = 25,
			["6"] = 26,
			["7"] = 27,
			["8"] = 28,
			["9"] = 29,
			["U"] = 30,
			["V"] = 31,
			["W"] = 32,
			["0"] = 33,
			["!"] = 33,
			["X"] = 34,
			["Y"] = 35,
			["Z"] = 36,
			["@"] = 0,
			["#"] = 0,
			["*"] = 0,
		};
	}

	//################# SpawnFunction
	public static Entity? SpawnFunction( Entity p, TraceRes tr )
	{
		if ( !tr.Hit ) return null;
		var pos = tr.HitPos;
		var e = (DhdBase)ents.Create( "dhd_city" );
		e.SetPos( pos );
		e.Spawn();
		e.Activate();
		// e:SetAngles(ang);  -- the original has no local "ang" here (nil global), so SetAngles raises the Lua error and the DHD stays spawned
		throw new InvalidOperationException( "bad argument #1 to 'SetAngles' (Angle expected, got nil)" );
	}

	public override void LightThink()
	{
		if ( !IsValid( this ) ) return;
		var ply = StarGate.FindPlayer( GetPos(), 300 );

		if ( ply && !( Light ) && GetNWBool( "HasEnergy", false ) )
		{
			Light = true;
			SetSkin( 1 );
		}
		else if ( !ply && Light || Light && !GetNWBool( "HasEnergy", false ) )
		{
			Light = false;
			SetSkin( 0 );
		}
	}

	public override void EnergyThink()
	{
		if ( !IsValid( this ) ) return;

		var e = FindGate();
		if ( IsValid( e ) && e!.CheckEnergy( true, true ) || ButtonsMode )
		{
			SetNWBool( "HasEnergy", true );
		}
		else
		{
			SetNWBool( "HasEnergy", false );
		}
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "dhd_city", StarGate.CAP_GmodDuplicator, "Data" ) end
	// -- GAP: the Gmod duplicator class registration is the engine layer's
}

/// <summary>lua/entities/dhd_city.lua, the client branch (else -- CLIENT).</summary>
public sealed class DhdCityCl : DhdBaseCl
{
	public DhdCityCl()
	{
		DhdCity.Header( this );
	}

	public override string? GetCurrentButton( Entity p ) => DhdCity.GetCurrentButton( this, p, null ).btn;
	public override List<DhdButton> GetCurrentButton( Entity p, double multi ) => DhdCity.GetCurrentButton( this, p, multi ).btns!;

	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
	public new string Category = SGLanguage.GetMessage( "stargate_category" );
	public new string PrintName = SGLanguage.GetMessage( "dhd_city" );
}
