using System;
using System.Collections.Generic;
using Wire.Gmod;
using Wire.Space.Caf;
using static Wire.Gmod.Gmod;

namespace Wire.Space;

/// <summary>lua/caf/addons/client/lifesupport.lua: the client "Life Support" addon (the table is called LS in the Lua file): the suit HUD and the LS_umsg1 / LS_umsg2 messages.</summary>
public sealed class LifeSupportClient : CafAddon
{
	public static string Key = "caf.LifeSupportClient";

	/// <summary>The include of caf/addons/client/lifesupport.lua.</summary>
	public static void Include( CAF2 caf )
	{
		var w = GmodWorld.Current.Wire;
		var a = new LifeSupportClient();
		w.Globals[Key] = a;
		a.Chunk( caf );
	}

	CAF2 CAF = null!;

	// local LS = {}

	// local this = LS
	bool status = false; // local status = false

	//Local Stuff
	ConVar Display_temperature = null!; // local Display_temperature = CreateClientConVar( "LS_Display_Temperature", "K", true, false )
	ConVar Display_hud = null!; // local Display_hud = CreateClientConVar( "LS_Display_HUD", "1", true, false )

	//local ls_sb_mode = false
	//Temperate
	const double Temp_Min = 0;
	const double FairTemp_Min = 283;
	const double FairTemp_Max = 308;
	const double Temp_Max = 546;

	//Hook Values

	sealed class LsEnvironment { public double o2 = 0; public double temperature = 0; }
	readonly LsEnvironment ls_environment = new(); // local ls_environment = {} (o2 = 0, temperature = 0)

	sealed class LsSuit { public double o2 = 0; public double coolant = 0; public double energy = 0; }
	readonly LsSuit ls_suit = new(); // local ls_suit = {} (o2 = 0; coolant = 0; energy = 0)

	double ScH; // local ScH = ScrH()
	double MidW; // local MidW = ScrW() / 2

	sealed class Hud1
	{
		public double ScH, MidW, Left, Left2, Right, H1, H2, H3;
		public double[] TH = null!;
		public string Font = "";
	}

	sealed class Hud2
	{
		public double ScH, MidW, Width, Height, Bottom, Top, HalfWidth, Left, Rounding, Top2;
		public string Font = "", Font2 = "", Font3 = "";
	}

	Hud1 hud1_ = null!; // huds[1]
	Hud2 hud2_ = null!; // huds[2]

	sealed class Colors
	{
		public WireColor White = Color( 225, 225, 225, 255 );
		public WireColor Black = Color( 0, 0, 0, 100 );
		public WireColor Cold = Color( 0, 225, 255, 255 );
		public WireColor Hot = Color( 225, 0, 0, 255 );
		public WireColor Warn = Color( 255, 165, 0, 255 );
		public WireColor Grey = Color( 150, 150, 150, 255 );
		public WireColor Green = Color( 0, 225, 0, 255 );
	}
	readonly Colors colors = new(); // local colors = {}

	const double MaxAmounts = 4000;
	const double MaxAmountsDivide = MaxAmounts / 100;

	void Chunk( CAF2 CAF )
	{
		this.CAF = CAF;

		Display_temperature = CreateClientConVar( "LS_Display_Temperature", "K", true, false );
		Display_hud = CreateClientConVar( "LS_Display_HUD", "1", true, false );

		//local ls_sb_mode = false
		surface.CreateFont( "LS3HudHeader", new() { ["font"] = "Verdana", ["size"] = 18.0, ["weight"] = 500.0 } );
		surface.CreateFont( "LS3HudSubtitle", new() { ["font"] = "Verdana", ["size"] = 15.0, ["weight"] = 500.0 } );
		surface.CreateFont( "LS3HudSubSubtitle", new() { ["font"] = "Verdana", ["size"] = 12.0, ["weight"] = 500.0 } );

		ScH = ScrH();
		MidW = ScrW() / 2;

		//Hud 1
		var hud1 = new Hud1();
		hud1.ScH = ScH;
		hud1.MidW = MidW;
		hud1.Left = hud1.MidW - 80; //70
		hud1.Left2 = hud1.MidW - 90; //80
		hud1.Right = hud1.MidW + 80; //70
		hud1.H1 = hud1.ScH / 8;
		hud1.H2 = hud1.ScH - hud1.H1;
		hud1.H3 = hud1.H1 - 5;
		hud1.TH = new[] { hud1.H2 + 5, hud1.H2 + 20, hud1.H2 + 35, hud1.H2 + 50 };
		hud1.Font = "LS3HudHeader";
		hud1_ = hud1; // huds[1] = hud1
		//Hud2
		var hud2 = new Hud2();
		hud2.ScH = ScH;
		hud2.MidW = MidW;
		hud2.Width = 224;
		hud2.Height = 128;
		hud2.Bottom = hud2.ScH - 32;
		hud2.Top = hud2.Bottom - hud2.Height;
		hud2.HalfWidth = math.Round( hud2.Width / 2 );
		hud2.Left = hud2.MidW - hud2.HalfWidth;
		hud2.Rounding = 8;
		hud2.Top2 = hud2.ScH + 8;
		hud2.Font = "LS3HudHeader";
		hud2.Font2 = "LS3HudSubtitle";
		hud2.Font3 = "LS3HudSubSubtitle";
		hud2_ = hud2; // huds[2] = hud2

		usermessage.Hook( "LS_umsg1", LS_umsg_hook1 );
		usermessage.Hook( "LS_umsg2", LS_umsg_hook2 );

		CAF.RegisterAddon( "Life Support", this, 2 ); // CAF.RegisterAddon("Life Support", LS, "2")
	}

	static string tostring( double v ) => Lua.Num( v );

	object? lifesupport_HUDPaint( params object?[] args )
	{
		if ( GetConVarString( "cl_hudversion" ) == "" )
		{
			var ls_sb_mode = false;
			if ( CAF.GetAddon( "Spacebuild" ) != null && CAF.GetAddon( "Spacebuild" )!.GetStatus() )
			{
				ls_sb_mode = true;
			}
			var ply = LocalPlayer();
			if ( ply == null || !ply.Alive() ) return null;
			var hud_to_use = Display_hud.GetInt();
			if ( hud_to_use != 0 )
			{
				if ( !ls_sb_mode )
				{
					if ( ply.WaterLevel() > 2 )
					{
						var Air = ls_suit.o2 / MaxAmountsDivide;
						var valcol = colors.White;
						if ( Air < 4 ) valcol = colors.Warn;
						var hud = hud1_;
						var air_time_left = math.floor( ls_suit.o2 / 5 );
						draw.RoundedBox( 8, hud.Left2, hud.H2, 180, 20, colors.Black );
						draw.DrawText( CAF.GetLangVar( "Air" ) + ":", hud.Font, hud.Left, hud.H2 + 5, colors.White, 0 );
						draw.DrawText( tostring( Air ) + "% (" + tostring( air_time_left ) + "s)", hud.Font, hud.Right, hud.H2 + 5, valcol, 2 );
					}
				}
				else
				{
					if ( ply.WaterLevel() > 2 || ls_environment.o2 < 5 || (ls_environment.temperature > 0 && !(ls_environment.temperature >= FairTemp_Min && ls_environment.temperature <= FairTemp_Max)) || (ply["LSHudOn"] != null && Lua.RawEq( ply["LSHudOn"], true )) )
					{
						if ( hud_to_use == 2 )
						{
							var hud = hud2_;
							/*
								Draw Left Side
							*/
							draw.RoundedBox( hud.Rounding, hud.Left, hud.Top, hud.HalfWidth, hud.Height, colors.Black );
							surface.SetFont( hud.Font );
							var (width, height) = surface.GetTextSize( CAF.GetLangVar( "Suit" ) );
							var top = hud.Top;
							draw.DrawText( CAF.GetLangVar( "Suit" ), hud.Font, hud.Left + 64 - math.floor( width / 2 ), top, colors.White, 0 );
							top = top + 16;

							//Oxygen
							//top = top + 2
							draw.DrawText( CAF.GetLangVar( "Air" ), hud.Font2, hud.Left + 16, top, colors.White, 0 );
							top = top + 16; //18

							var Air = ls_suit.o2 / MaxAmountsDivide;
							top = top + 4;

							draw.RoundedBox( 0, hud.Left + 16, top, 8, 10, colors.Hot ); // 0 -> 10
							draw.RoundedBox( 0, hud.Left + 24, top, 12, 10, colors.Warn ); // 10 -> 25
							draw.RoundedBox( 0, hud.Left + 36, top, 60, 10, colors.Green ); // 25 -> 100

							surface.SetFont( hud.Font3 );
							var air_text = tostring( Air ) + "%";
							(width, height) = surface.GetTextSize( air_text );
							draw.DrawText( air_text, hud.Font3, hud.Left + 16 + 40 - math.floor( width / 2 ), top, colors.White, 0 ); // top +6
							//													=((8 + 12 + 60)/2)

							if ( Air > 100 )
							{
								Air = 100;
							}
							var air_pos = hud.Left + 16 + math.Round( Air * 0.8 ); //1.6
							draw.RoundedBox( 0, air_pos, top - 2, 1, 10, colors.Grey );

							draw.RoundedBox( 2, air_pos - 3, top - 4, 6, 6, colors.Grey );
							top = top + 8;
							draw.RoundedBox( 2, air_pos - 3, top, 6, 6, colors.Grey );

							top = top + 4;

							//Energy
							//top = top + 2
							draw.DrawText( CAF.GetLangVar( "Energy" ), hud.Font2, hud.Left + 16, top, colors.White, 0 );
							top = top + 16;

							var Energy = ls_suit.energy / MaxAmountsDivide;
							top = top + 4;

							draw.RoundedBox( 0, hud.Left + 16, top, 8, 10, colors.Hot ); // 0 -> 10
							draw.RoundedBox( 0, hud.Left + 24, top, 12, 10, colors.Warn ); // 10 -> 25
							draw.RoundedBox( 0, hud.Left + 36, top, 60, 10, colors.Green ); // 25 -> 100

							surface.SetFont( hud.Font3 );
							var energy_text = tostring( Energy ) + "%";
							(width, height) = surface.GetTextSize( energy_text );
							draw.DrawText( energy_text, hud.Font3, hud.Left + 16 + 40 - math.floor( width / 2 ), top, colors.White, 0 );

							if ( Energy > 100 )
							{
								Energy = 100;
							}
							var energy_pos = hud.Left + 16 + math.Round( Energy * 0.8 );
							draw.RoundedBox( 0, energy_pos, top, 1, 10, colors.Grey );

							draw.RoundedBox( 2, energy_pos - 3, top - 4, 6, 6, colors.Grey );
							top = top + 8;
							draw.RoundedBox( 2, energy_pos - 3, top, 6, 6, colors.Grey );

							top = top + 4;

							//Coolant

							//top = top + 2
							draw.DrawText( CAF.GetLangVar( "Coolant" ), hud.Font2, hud.Left + 16, top, colors.White, 0 );
							top = top + 16;

							var Coolant = ls_suit.coolant / MaxAmountsDivide;
							top = top + 4;

							draw.RoundedBox( 0, hud.Left + 16, top, 33, 10, colors.Hot ); // 0 -> 10
							draw.RoundedBox( 0, hud.Left + 24, top, 12, 10, colors.Warn ); // 10 -> 25
							draw.RoundedBox( 0, hud.Left + 36, top, 60, 10, colors.Green ); // 25 -> 100

							surface.SetFont( hud.Font3 );
							var coolant_text = tostring( Coolant ) + "%";
							(width, height) = surface.GetTextSize( coolant_text );
							draw.DrawText( coolant_text, hud.Font3, hud.Left + 16 + 40 - math.floor( width / 2 ), top, colors.White, 0 );

							if ( Coolant > 100 )
							{
								Coolant = 100;
							}
							var coolant_pos = hud.Left + 16 + math.Round( Coolant * 0.8 );
							draw.RoundedBox( 0, coolant_pos, top, 1, 10, colors.Grey );

							draw.RoundedBox( 2, coolant_pos - 3, top - 4, 6, 6, colors.Grey );
							top = top + 8;
							draw.RoundedBox( 2, coolant_pos - 3, top, 6, 6, colors.Grey );

							top = top + 4;

							/*
								Draw Right Side
							*/
							top = hud.Top;
							draw.RoundedBox( hud.Rounding, hud.Left + hud.HalfWidth, hud.Top, hud.HalfWidth, hud.Height, colors.Black );
							surface.SetFont( hud.Font );
							(width, height) = surface.GetTextSize( CAF.GetLangVar( "Environment" ) );
							draw.DrawText( CAF.GetLangVar( "Environment" ), hud.Font, hud.Left + hud.HalfWidth + 64 - math.floor( width / 2 ), top, colors.White, 0 );
							top = top + 16;

							//Temperature
							//top = top + 2
							draw.DrawText( CAF.GetLangVar( "Temperature" ), hud.Font2, hud.Left + hud.HalfWidth + 16, top, colors.White, 0 );
							top = top + 16; //18

							top = top + 4;

							draw.RoundedBox( 0, hud.Left + hud.HalfWidth + 16, top, 32, 10, colors.Cold ); // 0 -> 273
							draw.RoundedBox( 0, hud.Left + hud.HalfWidth + 16 + 32, top, 3, 10, colors.Warn ); // 273 -> 283
							draw.RoundedBox( 0, hud.Left + hud.HalfWidth + 16 + 32 + 3, top, 6, 10, colors.Green ); // 283 -> 308
							draw.RoundedBox( 0, hud.Left + hud.HalfWidth + 16 + 32 + 3 + 6, top, 3, 10, colors.Warn ); // 308 ->318
							draw.RoundedBox( 0, hud.Left + hud.HalfWidth + 16 + 32 + 3 + 6 + 3, top, 20, 10, colors.Hot ); // 318 ->546


							surface.SetFont( hud.Font3 );
							//local air_text = tostring(Air).."%"
							//width, height = surface.GetTextSize(air_text)
							//draw.DrawText( air_text, hud.Font3, hud.Left + hud.HalfWidth + 16 + 40 - math.floor(width/2) , top , colors.White,	0 ) -- top +6
							//													=((8 + 12 + 60)/2)

							var temp = ls_environment.temperature;
							temp = temp - 136.5;
							if ( temp > 444.6 )
							{
								temp = 444.6;
							}
							else if ( temp < 0 )
							{
								temp = 0;
							}
							var temp2 = (temp / 273) * 100;
							var temp_pos = hud.Left + hud.HalfWidth + 16 + math.Round( temp2 * 0.8 ); //1.6
							draw.RoundedBox( 0, temp_pos, top - 2, 1, 10, colors.Grey );

							draw.RoundedBox( 2, temp_pos - 3, top - 4, 6, 6, colors.Grey );
							top = top + 8;
							draw.RoundedBox( 2, temp_pos - 3, top, 6, 6, colors.Grey );

							top = top + 4;

							//Pressure
							//top = top + 2
							draw.DrawText( CAF.GetLangVar( "Pressure" ), hud.Font2, hud.Left + hud.HalfWidth + 16, top, colors.White, 0 );
							top = top + 16;

							Energy = ls_suit.energy / MaxAmountsDivide; // local Energy = ...: a new local in the Lua (the same value)
							top = top + 4;

							draw.RoundedBox( 0, hud.Left + 16 + hud.HalfWidth, top, 8, 10, colors.Hot ); // 0 -> 10
							draw.RoundedBox( 0, hud.Left + 24 + hud.HalfWidth, top, 12, 10, colors.Warn ); // 10 -> 25
							draw.RoundedBox( 0, hud.Left + 36 + hud.HalfWidth, top, 60, 10, colors.Green ); // 25 -> 100

							surface.SetFont( hud.Font3 );
							energy_text = tostring( Energy ) + "%";
							(width, height) = surface.GetTextSize( energy_text );
							draw.DrawText( energy_text, hud.Font3, hud.Left + hud.HalfWidth + 16 + 40 - math.floor( width / 2 ), top, colors.White, 0 );

							if ( Energy > 100 )
							{
								Energy = 100;
							}
							energy_pos = hud.Left + hud.HalfWidth + 16 + math.Round( Energy * 0.8 );
							draw.RoundedBox( 0, energy_pos, top, 1, 10, colors.Grey );

							draw.RoundedBox( 2, energy_pos - 3, top - 4, 6, 6, colors.Grey );
							top = top + 8;
							draw.RoundedBox( 2, energy_pos - 3, top, 6, 6, colors.Grey );

							top = top + 4;

							//Habitable

							//top = top + 2
							draw.DrawText( CAF.GetLangVar( "Habitable" ), hud.Font2, hud.Left + hud.HalfWidth + 16, top, colors.White, 0 );
							top = top + 16;

							var o2 = ls_environment.o2;
							top = top + 4;

							draw.RoundedBox( 0, hud.Left + 16 + hud.HalfWidth, top, 4, 10, colors.Hot ); // 0 -> 5
							draw.RoundedBox( 0, hud.Left + 20 + hud.HalfWidth, top, 8, 10, colors.Warn ); // 5 -> 15
							draw.RoundedBox( 0, hud.Left + 28 + hud.HalfWidth, top, 68, 10, colors.Green ); // 15 -> 100

							surface.SetFont( hud.Font3 );
							//local coolant_text = tostring(Coolant).."%"
							//width, height = surface.GetTextSize(coolant_text)
							//draw.DrawText( coolant_text, hud.Font3, hud.Left + hud.HalfWidth + 16 + 40 - math.floor(width/2) , top , colors.White,	0 )

							if ( o2 > 100 )
							{
								o2 = 100;
							}
							var hab_pos = hud.Left + hud.HalfWidth + 16 + math.Round( o2 * 0.8 );
							draw.RoundedBox( 0, hab_pos, top, 1, 10, colors.Grey );

							draw.RoundedBox( 2, hab_pos - 3, top - 4, 6, 6, colors.Grey );
							top = top + 8;
							draw.RoundedBox( 2, hab_pos - 3, top, 6, 6, colors.Grey );

							top = top + 4;
						}
						else
						{
							var hud = hud1_;
							var Temp = ls_environment.temperature;
							var Air = ls_suit.o2 / MaxAmountsDivide;
							var Coolant = ls_suit.coolant / MaxAmountsDivide;
							var Energy = ls_suit.energy / MaxAmountsDivide;
							var ValCol = new[] { colors.White, colors.White, colors.White, colors.White };
							if ( Temp < FairTemp_Min ) ValCol[0] = colors.Cold;
							else if ( Temp > FairTemp_Max ) ValCol[0] = colors.Hot;
							if ( Air < 4 ) ValCol[1] = colors.Warn;
							if ( Coolant < 4 ) ValCol[2] = colors.Warn;
							if ( Energy < 4 ) ValCol[3] = colors.Warn;
							draw.RoundedBox( 8, hud.Left2, hud.H2, 180, hud.H3, colors.Black );
							var d_temp = Temp;
							var d_temp_type = "K";
							if ( Display_temperature.GetString().ToUpperInvariant() == "C" )
							{
								d_temp = Temp - 273;
								d_temp_type = "C";
							}
							else if ( Display_temperature.GetString().ToUpperInvariant() == "F" )
							{
								d_temp = (Temp * (9.0 / 5)) - 459.67;
								d_temp_type = "F";
							}
							var air_time_left = math.floor( ls_suit.o2 / 5 );
							var energy_time_left = math.floor( ls_suit.energy / 5 );
							var coolant_time_left = math.floor( ls_suit.coolant / 5 );
							draw.DrawText( CAF.GetLangVar( "Temperature" ) + ":", hud.Font, hud.Left, hud.TH[0], colors.White, 0 );
							draw.DrawText( tostring( d_temp ) + " " + d_temp_type, hud.Font, hud.Right, hud.TH[0], ValCol[0], 2 );
							draw.DrawText( CAF.GetLangVar( "Air" ) + ":", hud.Font, hud.Left, hud.TH[1], colors.White, 0 );
							draw.DrawText( tostring( Air ) + "% (" + tostring( air_time_left ) + "s)", hud.Font, hud.Right, hud.TH[1], ValCol[1], 2 );
							draw.DrawText( CAF.GetLangVar( "Coolant" ) + ":", hud.Font, hud.Left, hud.TH[2], colors.White, 0 );
							draw.DrawText( tostring( Coolant ) + "% (" + tostring( coolant_time_left ) + "s)", hud.Font, hud.Right, hud.TH[2], ValCol[2], 2 );
							draw.DrawText( CAF.GetLangVar( "Energy" ) + ":", hud.Font, hud.Left, hud.TH[3], colors.White, 0 );
							draw.DrawText( tostring( Energy ) + "% (" + tostring( energy_time_left ) + "s)", hud.Font, hud.Right, hud.TH[3], ValCol[3], 2 );
						}
					}
				}
			}
		}
		return null;
	}

	void LS_umsg_hook1( UserMessage um )
	{
		ls_environment.o2 = um.ReadFloat();
		ls_suit.o2 = um.ReadShort();
		ls_environment.temperature = um.ReadShort();
		ls_suit.coolant = um.ReadShort();
		ls_suit.energy = um.ReadShort();
	}

	void LS_umsg_hook2( UserMessage um )
	{
		ls_suit.o2 = um.ReadShort();
	}

	//The Class
	/*
		The Constructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Construct()
	{
		hook.Add( "HUDPaint", "LS_Core_HUDPaint", lifesupport_HUDPaint );
		status = true;
		// lifesupport_think is never defined in the Lua file (a nil global): CAF.AddHook("think3", nil) returns false
		CAF.AddHook( "think3", null );
		var RD = (RdClient)CAF.GetAddon( "Resource Distribution" )!;
		RD.AddProperResourceName( "energy", CAF.GetLangVar( "Energy" ) );
		RD.AddProperResourceName( "water", CAF.GetLangVar( "Water" ) );
		RD.AddProperResourceName( "nitrogen", CAF.GetLangVar( "Nitrogen" ) );
		RD.AddProperResourceName( "hydrogen", CAF.GetLangVar( "Hydrogen" ) );
		RD.AddProperResourceName( "oxygen", CAF.GetLangVar( "Oxygen" ) );
		RD.AddProperResourceName( "carbon dioxide", CAF.GetLangVar( "Carbon Dioxide" ) );
		RD.AddProperResourceName( "steam", CAF.GetLangVar( "Steam" ) );
		RD.AddProperResourceName( "heavy water", CAF.GetLangVar( "Heavy Water" ) );
		RD.AddProperResourceName( "liquid nitrogen", CAF.GetLangVar( "Liquid Nitrogen" ) );
		return (true, null);
		//return false , CAF.GetLangVar("No Implementation yet")
	}

	/*
		The Destructor for this Custom Addon Class
	*/
	public override (bool Ok, string? Msg) __Destruct()
	{
		hook.Remove( "HUDPaint", "LS_Core_HUDPaint" );
		CAF.RemoveHook( "think3", null ); // lifesupport_think is nil
		status = false;
		return (true, null);
		//return false , CAF.GetLangVar("No Implementation yet")
	}

	/*
		Get the required Addons for this Addon Class
	*/
	public override List<string> GetRequiredAddons()
	{
		return new() { "Resource Distribution" };
	}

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


	bool? isuptodatecheck; // local isuptodatecheck;
	/*
		Update check
	*/
	public void IsUpToDate( Action<bool> callBackfn )
	{
		if ( !CAF.HasInternet )
		{
			return;
		}
		if ( isuptodatecheck != null )
		{
			callBackfn( isuptodatecheck.Value );
			return;
		}
		//[[http.Get("http://www.snakesvx.net/versions/ls.txt","",
		//	function(html,size)
		//		local version = tonumber(html);
		//		if(version) then
		//			local latest = version;
		//			if(latest > LS.GetVersion()) then
		//				isuptodatecheck = false;
		//				callBackfn(false)
		//			else
		//				isuptodatecheck = true;
		//				callBackfn(true)
		//			end
		//		end
		//	end
		//);]]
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
		if ( menutype == null )
		{
			//Create Info Menu
			data["Info"] = new();
			var tmp = data["Info"];
			tmp["Wiki Home"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)tmp["Wiki Home"]!)["localurl"] = "test/test.html";
			((Dictionary<string, object?>)tmp["Wiki Home"]!)["interneturl"] = "http://www.snakesvx.net/index.php/module_Wiki/title_Garrysmod_Info_Life_Support";

			//Create Help Menu
			data["Help"] = new();
			tmp = data["Help"];
			tmp["Wiki Home"] = new Dictionary<string, object?>();
			((Dictionary<string, object?>)tmp["Wiki Home"]!)["localurl"] = "test/test.html";
			((Dictionary<string, object?>)tmp["Wiki Home"]!)["interneturl"] = "http://www.snakesvx.net/index.php/module_Wiki/title_Garrysmod_Info_Life_Support";

		}
		return data;
	}

	/*
		Get the Custom String Status from this Addon Class
	*/
	public override string GetCustomStatus()
	{
		return ""; // return ; --CAF.GetLangVar("Not Implemented Yet")  (nil)
	}

	public override bool HasAddResourcesToSend => true;
	public override void AddResourcesToSend()
	{

	}

	/*
		Returns a table containing the Description of this addon
	*/
	public override List<string>? GetDescription()
	{
		return new()
		{
			"Life Support 3",
			"",
			"",
		};
	}
}
