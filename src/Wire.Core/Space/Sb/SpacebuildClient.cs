using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;

namespace Wire.Space;

/// <summary>lua/caf/addons/client/spacebuild.lua: the client "Spacebuild" addon (the table is called SB in the Lua file): the planet colour/bloom and the sun effects.</summary>
public sealed class SbClient : CafAddon
{
	public static string Key = "caf.SbClient";

	/// <summary>The include of caf/addons/client/spacebuild.lua.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var a = new SbClient();
		w.Globals[Key] = a;
		a.Chunk( caf );
	}

	CAF2 CAF = null!;

	// local SB = {}

	bool status = false; // local status = false

	//Local functions
	// used for sun effects
	sealed class Star
	{
		public Entity? Ent;
		public string name = "";
		public Vec3 Position;
		public double Radius;
		public double BeamRadius;
	}
	readonly Dictionary<int, Star> stars = new(); // local stars = {}

	// Used for planet effects
	sealed class Planet
	{
		public Entity? ent;
		public string name = "";
		public Vec3 position;
		public double radius;
		public bool color;
		public double AddColor_r, AddColor_g, AddColor_b, MulColor_r, MulColor_g, MulColor_b, Brightness, Contrast, CColor;
		public bool bloom;
		public double Col_r, Col_g, Col_b, SizeX, SizeY, Passes, Darken, Multiply, BColor;
	}
	readonly Dictionary<int, Planet> planets = new(); //Clients hasn't been updated yet
	// enabled?
	bool Color_Enabled = false;
	bool Bloom_Enabled = false;

	// Color Variables.
	readonly Dictionary<string, double> ColorModify = new()
	{
		["$pp_colour_addr"] = 0,
		["$pp_colour_addg"] = 0,
		["$pp_colour_addb"] = 0,
		["$pp_colour_brightness"] = 0,
		["$pp_colour_contrast"] = 0,
		["$pp_colour_colour"] = 0,
		["$pp_colour_mulr"] = 0,
		["$pp_colour_mulg"] = 0,
		["$pp_colour_mulb"] = 0,
	};

	// Bloom Variables
	sealed class BloomCol { public double r = 0, g = 0, b = 0; }
	sealed class BloomT
	{
		public double darken = 0;
		public double multiply = 0;
		public double sizex = 0;
		public double sizey = 0;
		public double passes = 0;
		public double color = 0;
		public BloomCol col = new();
	}
	readonly BloomT Bloom = new();

	// the functions that are handed around as values keep one delegate each
	Func<object?[], object?> RenderFn = null!, DrawSunEffectsFn = null!;
	CafFunc Space_Affect_ClFn = null!;

	void Chunk( CAF2 CAF )
	{
		this.CAF = CAF;

		list.Set( "PlayerOptionsModel", "MedicMarine", "models/player/samzanemesis/MarineMedic.mdl" );
		list.Set( "PlayerOptionsModel", "SpecialMarine", "models/player/samzanemesis/MarineSpecial.mdl" );
		list.Set( "PlayerOptionsModel", "OfficerMarine", "models/player/samzanemesis/MarineOfficer.mdl" );
		list.Set( "PlayerOptionsModel", "TechMarine", "models/player/samzanemesis/MarineTech.mdl" );

		RenderFn = a => { Render(); return null; };
		DrawSunEffectsFn = a => { DrawSunEffects(); return null; };
		Space_Affect_ClFn = a => { Space_Affect_Cl(); return null; };

		usermessage.Hook( "AddPlanet", recPlanet );
		usermessage.Hook( "AddStar", recvSun );

		CAF.RegisterAddon( "Spacebuild", this, 1 ); // CAF.RegisterAddon("Spacebuild", SB, "1")
	}

	// Color receive message
	void SetColor( Planet planet )
	{
		// don't support colormod?
		if ( !render.SupportsPixelShaders_2_0() ) return;
		// enabled?
		Color_Enabled = planet.color;
		if ( !Color_Enabled ) return;
		// read attributes
		ColorModify["$pp_colour_addr"] = planet.AddColor_r;
		ColorModify["$pp_colour_addg"] = planet.AddColor_g;
		ColorModify["$pp_colour_addb"] = planet.AddColor_b;
		ColorModify["$pp_colour_brightness"] = planet.Brightness;
		ColorModify["$pp_colour_contrast"] = planet.Contrast;
		ColorModify["$pp_colour_colour"] = planet.CColor;
		ColorModify["$pp_colour_mulr"] = planet.AddColor_r;
		ColorModify["$pp_colour_mulg"] = planet.AddColor_g;
		ColorModify["$pp_colour_mulb"] = planet.AddColor_b;
	}

	// Bloom receive message
	void SetBloom( Planet planet )
	{
		// don't support bloom?
		if ( !render.SupportsPixelShaders_2_0() ) return;
		// enabled?
		Bloom_Enabled = planet.bloom;
		if ( !Bloom_Enabled ) return;
		// read attributes
		Bloom.darken = planet.Darken;
		Bloom.multiply = planet.Multiply;
		Bloom.sizex = planet.SizeX;
		Bloom.sizey = planet.SizeY;
		Bloom.passes = planet.Passes;
		Bloom.color = planet.BColor;
		Bloom.col.r = planet.Col_r;
		Bloom.col.g = planet.Col_g;
		Bloom.col.b = planet.Col_b;
	}

	// render.
	void Render()
	{
		if ( Color_Enabled )
		{
			// draw colormod.
			DrawColorModify( ColorModify );
		}
		if ( Bloom_Enabled )
		{
			// draw bloom.
			//DrawBloom( darken, multiply, sizex, sizey, passes, color, colr, colg, colb )
			DrawBloom(
				Bloom.darken,
				Bloom.multiply,
				Bloom.sizex,
				Bloom.sizey,
				Bloom.passes,
				Bloom.color,
				Bloom.col.r,
				Bloom.col.g,
				Bloom.col.b
			);
		}
	}

	void DrawSunEffects()
	{
		// no pixel shaders? no sun effects!
		if ( !render.SupportsPixelShaders_2_0() ) return;
		// render each star.
		foreach ( var (ent, Sun) in stars )
		{
			// calculate brightness.
			var entpos = Sun.Position; //Sun.ent:LocalToWorld( Vector(0,0,0) )
			var normVec = entpos - EyePos();
			normVec = normVec / normVec.Length; // normVec:Normalize()
			var dot = math.Clamp( SourceMath.AngleVectors( EyeAngles() ).Forward.Dot( normVec ), -1, 1 );
			dot = math.abs( dot );
			//local dist = Vector( entpos - EyePos() ):Length();
			var dist = entpos.Distance( EyePos() ) / 1.5;
			// draw sunbeams.
			var sunpos = EyePos() + normVec * (dist * 0.5);
			var scrpos = sunpos.ToScreen();
			if ( dist <= Sun.BeamRadius && dot > 0 )
			{
				var frac = (1 - ((1 / (Sun.BeamRadius)) * dist)) * dot;
				// draw sun.
				//DrawSunbeams( darken, multiply, sunsize, sunx, suny )
				DrawSunbeams(
					0.95,
					frac,
					0.255,
					scrpos.x / ScrW(),
					scrpos.y / ScrH()
				);
			}
			// can the sun see us?
			var trace = new Trace
			{
				start = entpos,
				endpos = EyePos(),
				filter = new() { LocalPlayer() },
			};
			var tr = util.TraceLine( trace );
			// draw!
			if ( dist <= Sun.Radius && dot > 0 && tr.Fraction >= 1 )
			{
				// calculate brightness.
				var frac = (1 - ((1 / Sun.Radius) * dist)) * dot;
				// draw bloom.
				DrawBloom(
					0.428,
					3 * frac,
					15 * frac, 15 * frac,
					5,
					0,
					1,
					1,
					1
				);
				//[[DrawBloom(
				//	0,
				//	0.75 * frac,
				//	3 * frac, 3 * frac,
				//	2,
				//	3,
				//	1,
				//	1,
				//	1
				//);]]
				// draw color.
				var tab = new Dictionary<string, double>
				{
					["$pp_colour_addr"] = 0.35 * frac,
					["$pp_colour_addg"] = 0.15 * frac,
					["$pp_colour_addb"] = 0.05 * frac,
					["$pp_colour_brightness"] = 0.8 * frac,
					["$pp_colour_contrast"] = 1 + (0.15 * frac),
					["$pp_colour_colour"] = 1,
					["$pp_colour_mulr"] = 0,
					["$pp_colour_mulg"] = 0,
					["$pp_colour_mulb"] = 0,
				};
				// draw colormod.
				DrawColorModify( tab );
			}
		}

	}

	void recPlanet( UserMessage msg )
	{
		var ent = msg.ReadShort();
		var hash = new Planet();
		hash.ent = ents.GetByIndex( ent );
		hash.name = msg.ReadString();
		hash.position = msg.ReadVector();
		hash.radius = msg.ReadFloat();
		if ( msg.ReadBool() )
		{
			hash.color = true;
			hash.AddColor_r = msg.ReadShort();
			hash.AddColor_g = msg.ReadShort();
			hash.AddColor_b = msg.ReadShort();
			hash.MulColor_r = msg.ReadShort();
			hash.MulColor_g = msg.ReadShort();
			hash.MulColor_b = msg.ReadShort();
			hash.Brightness = msg.ReadFloat();
			hash.Contrast = msg.ReadFloat();
			hash.CColor = msg.ReadFloat();
		}
		else
		{
			hash.color = false;
		}
		if ( msg.ReadBool() )
		{
			hash.bloom = true;
			hash.Col_r = msg.ReadShort();
			hash.Col_g = msg.ReadShort();
			hash.Col_b = msg.ReadShort();
			hash.SizeX = msg.ReadFloat();
			hash.SizeY = msg.ReadFloat();
			hash.Passes = msg.ReadFloat();
			hash.Darken = msg.ReadFloat();
			hash.Multiply = msg.ReadFloat();
			hash.BColor = msg.ReadFloat();
		}
		else
		{
			hash.bloom = false;
		}
		planets[ent] = hash;
	}

	// receive sun information
	void recvSun( UserMessage msg )
	{
		var ent = msg.ReadShort();
		var tmpname = msg.ReadString();
		var position = msg.ReadVector();
		var radius = msg.ReadFloat();
		stars[ent] = new Star
		{
			Ent = ents.GetByIndex( ent ),
			name = tmpname,
			Position = position,
			Radius = radius, // * 2
			BeamRadius = radius * 1.5, //*3
		};
	}

	//End Local Functions



	//The Class
	/*
		The Constructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Construct()
	{
		hook.Add( "RenderScreenspaceEffects", "VFX_Render", RenderFn );
		hook.Add( "RenderScreenspaceEffects", "SunEffects", DrawSunEffectsFn );
		CAF.AddHook( "think2", Space_Affect_ClFn );
		status = true;
		return (true, null);
	}

	/*
		The Destructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Destruct()
	{
		hook.Remove( "RenderScreenspaceEffects", "VFX_Render" );
		hook.Remove( "RenderScreenspaceEffects", "SunEffects" );
		CAF.RemoveHook( "think2", Space_Affect_ClFn );
		status = false;
		return (true, null);
	}

	//Custom Functions
	public void Space_Affect_Cl()
	{
		if ( planets.Count <= 0 ) return;
		var ply = LocalPlayer();
		if ( !(ply != null && ply.IsValid() && ply.Alive()) ) return;
		var plypos = ply.LocalToWorld( Vec3.Zero );
		foreach ( var (ent, p) in planets )
		{
			var ppos = p.position; //:LocalToWorld( Vector(0,0,0) )
			if ( plypos.Distance( ppos ) < p.radius )
			{
				if ( ply["planet"] == null || !Equals( ply["planet"], ent ) )
				{
					ply.ChatPrint( "Entering " + p.name );
					SetBloom( p );
					SetColor( p );
					ply["planet"] = ent;
				}
				return;
			}
		}
		if ( ply["planet"] != null )
		{
			Color_Enabled = false;
			Bloom_Enabled = false;
			ply["planet"] = null;
		}
	}
	//End

	/*
		Get the Boolean Status from this Addon Class
	*/
	public override bool GetStatus()
	{
		return status;
	}

	/*
		Get the Version of this Custom Addon Class
	*/
	public override (double Version, string Str) GetVersion()
	{
		return (3.1, CAF.GetLangVar( "Beta" ));
	}

	/*
		Get any custom options this Custom Addon Class might have
	*/
	public override Dictionary<string, CafExtraOption> GetExtraOptions()
	{
		return new();
	}

	/*
		Gets a menu from this Custom Addon Class
	*/
	public override bool HasGetMenu => true;
	public override Dictionary<string, Dictionary<string, object?>> GetMenu( string? menutype = null, string? menuname = null ) //Name is nil for main menu, String for others
	{
		var data = new Dictionary<string, Dictionary<string, object?>>();
		return data;
	}

	/*
		Get the Custom String Status from this Addon Class
	*/
	public override string GetCustomStatus()
	{
		return ""; // return (nil)
	}

	/*
		Returns a table containing the Description of this addon
	*/
	public override List<string>? GetDescription()
	{
		return new()
		{
			"Spacebuild Addon",
			"",
			"Prviously a Gamemode",
			"",
		};
	}
}
