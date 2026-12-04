using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.ArthurMantle;

/*
	Arthurs Mantle
	Copyright (C) 2010 Madman07
	Secret Code added by AlexALX
*/

/// <summary>lua/entities/arthur_mantle/cl_init.lua: the CLIENT half of the Arthurs Mantle (properties in <see cref="ArthurMantle"/>).</summary>
public sealed class ArthurMantleCl : ArthurMantle
{
	// include("shared.lua");

	public ArthurMantleCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "entity_arthurs_mantle" );
		}
	}

	public string AFont = "Anquietas";
	public string SFont = "Stargate Address Glyphs Concept";

	/// <summary>The file level code of cl_init.lua: the fonts, the two hooks and the cl_data.lua read.</summary>
	internal static void Hooks()
	{
		var font = new Dictionary<string, object?>
		{
			["font"] = "Anquietas",
			["size"] = 35,
			["weight"] = 400,
			["antialias"] = true,
			["additive"] = true,
		};
		surface.CreateFont( "AncientsC", font );

		font = new Dictionary<string, object?>
		{
			["font"] = "Roboto",
			["size"] = ScreenScale( 70 ),
			["weight"] = 400,
			["antialias"] = true,
			["additive"] = true,
		};
		surface.CreateFont( "MantleErr", font );

		font = new Dictionary<string, object?>
		{
			["font"] = "Stargate Address Glyphs Concept",
			["size"] = 35,
			["weight"] = 400,
			["antialias"] = true,
			["additive"] = true,
		};
		surface.CreateFont( "GlyphsC", font );

		// the commented out hook.Add("Think","StarGate.ArthurCloaking.Think") of the Lua (replaced by the PrePlayerDraw hook) is not translated

		font = new Dictionary<string, object?>
		{
			["font"] = "Stargate Address Glyphs Concept",
			["size"] = ScreenScale( 35 ),
			["weight"] = 400,
			["antialias"] = true,
			["additive"] = true,
		};
		surface.CreateFont( "Glyphs", font );

		// New much better way without overriding alpha on players @ AlexALX
		hook.Add( "PrePlayerDraw", "StarGate.ArthurCloak", a =>
		{
			var p = a[0] as Entity;
			if ( !IsValid( p ) ) return null;
			var cloaked_self = LocalPlayer().GetNetworkedBool( "ArthurCloaked", false );
			var sodan_self = LocalPlayer().GetNetworkedBool( "pCloaked", false );

			// p:GetNWBool("ArthurCloaked",NULL): NULL (nothing set yet) is not the same as false
			var cloakedSet = p!.HasNW( "ArthurCloaked" ); // If a player hasn't cloaked himself yet, we do not want to override color at all (It conflicted on my server
			var sodanSet = p.HasNW( "pCloaked" ); // sodan thing
			var cloaked = p.GetNWBool( "ArthurCloaked", false );
			var sodan_cloaked = p.GetNWBool( "pCloaked", false );
			if ( cloakedSet || sodanSet )
			{
				if ( !cloakedSet ) cloaked = false;
				if ( !sodanSet ) sodan_cloaked = false;
				var cloak = false;
				if ( cloaked_self && !sodan_self )
				{
					if ( sodan_cloaked ) cloak = true;
				}
				else if ( sodan_self && !cloaked_self )
				{
					if ( cloaked ) cloak = true;
				}
				else if ( !sodan_self && !cloaked_self )
				{
					if ( cloaked || sodan_cloaked ) cloak = true;
				}
				if ( cloak ) return true; // cloak
			}
			return null;
		} );

		font = new Dictionary<string, object?>
		{
			["font"] = "Anquietas",
			["size"] = ScreenScale( 35 ),
			["weight"] = 400,
			["antialias"] = true,
			["additive"] = true,
		};
		surface.CreateFont( "Ancients", font );

		// Stops making players "recognizeable" if they are cloaked (E.g. by looking at them - Before you e.g. saw "Catdaemon - Health 100" if you lookaed at a cloaked player. Now, you dont see anything if he is cloaked
		hook.Add( "HUDDrawTargetID", "StarGate.ArthurCloak", a =>
		{
			var tr = util.GetPlayerTrace( LocalPlayer() );
			var trace = util.TraceLine( tr );
			if ( !trace.Hit ) return null;
			if ( !trace.HitNonWorld ) return null;

			if ( trace.Entity!.IsPlayer() )
			{
				if ( !LocalPlayer().GetNetworkedBool( "ArthurCloaked", false ) && trace.Entity.GetNWBool( "ArthurCloaked", false ) ) return false;
			}
			return null;
		} );

		// the commented out util.TraceLine override ("HACKY HACKY") of the Lua is not translated

		LoadData();
	}

	static Dictionary<int, List<string>> datatable = new();

	public override bool Think()
	{

		var cloak = LocalPlayer().GetNetworkedBool( "ArthurCloaked", false );
		if ( cloak && GetSkin() == 1 )
		{
			SetSkin( 0 );
		}
		else if ( !cloak && GetSkin() == 0 )
		{
			SetSkin( 1 );
		}

		NextThink( CurTime() + 0.5 );
		return true;
	}

	static bool? validfont;
	static bool checkfont( ArthurMantleCl self )
	{
		if ( validfont != null ) return validfont.Value;
		surface.SetFont( "AncientsC" );
		var w = surface.GetTextSize( "SoMe TeXt HerE 12-12 %$" ).W;
		surface.SetFont( "GlyphsC" );
		var w2 = surface.GetTextSize( "SOMETEXTHERE0123#*xyz" ).W;
		if ( w == 321 && ( w2 == 716 || w2 == 733 && !system.IsWindows() ) )
		{
			validfont = true;
		}
		if ( self.AFont != self.TFont ) validfont = false;
		if ( self.SFont != self.GFont ) validfont = false;
		if ( validfont == null ) validfont = false;
		return validfont.Value;
	}

	static bool checkdata = false;

	/// <summary>The block of cl_init.lua that reads entities/arthur_mantle/cl_data.lua (a util.Compress()ed file of nine pieces, each with a CRC).</summary>
	static void LoadData()
	{
		datatable = new();
		checkdata = false;
		gmfile.AddLua( ArthurMantleClData.Path, System.Text.Encoding.Latin1.GetString( ArthurMantleClData.Read() ) ); // the file of the addon (the bytes, one per char)
		if ( gmfile.Exists( "entities/arthur_mantle/cl_data.lua", "LUA" ) )
		{
			var str = util.Decompress( gmfile.Read( "entities/arthur_mantle/cl_data.lua", "LUA" ) ?? "" ) ?? "";
			var str_exp = gmstring.Explode( "||\n\n||", str );
			var tbl = new Dictionary<int, List<string>>();
			for ( var k = 1; k <= str_exp.Count; k++ )
			{
				var piece = (string?)str_exp[k - 1];
				if ( piece != null && piece != "" )
				{
					var tmp = gmstring.Explode( "|\n|", piece );
					if ( tmp.Count > 2 )
					{
						var t = (int)( double.TryParse( util.Decompress( (string)tmp[0]! ) ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n ) ? n : 0 );
						tbl[t] = new List<string>();
						for ( var l = 2; l <= tmp.Count - 1; l++ )
						{
							tbl[t].Add( util.Decompress( (string)tmp[l - 1]! ) ?? "" );
						}
						if ( util.CRC( string.Concat( tbl[t] ) ) != (string)tmp[tmp.Count - 1]! )
						{
							tbl.Remove( t );
							break;
						}
					}
				}
			}
			if ( tbl.Count == 9 )
			{
				datatable = tbl;
				checkdata = true;
			}
		}
	}

	/// <summary>datatable[t][i] (Lua tables count from 1).</summary>
	static string D( int t, int i ) => datatable[t][i - 1];

	public override void Draw()
	{

		DrawModel();

		if ( LocalPlayer().GetNetworkedBool( "ArthurCloaked", false ) )
		{

			var pos = GetPos() + GetUp() * 50;
			for ( var i = 0; i <= 1; i++ )
			{
				var ang = GetAngles();
				ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, 90 );
				ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Forward, 90 );
				if ( i == 1 )
				{
					ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Right, 180 );
				}

				var Col = Color( math.Rand( 200, 255 ), math.Rand( 50, 75 ), math.Rand( 25, 50 ), math.Rand( 150, 200 ) );
				if ( !checkdata || !checkfont( this ) )
				{
					cam.Start3D2D( pos, ang, 0.05 );
					draw.DrawText( !checkdata ? "DATA ERROR" : "FONT ERROR", "MantleErr", 0, 600, Col, TEXT_ALIGN_CENTER );
					cam.End3D2D();
				}
				else
				{
					cam.Start3D2D( pos, ang, 0.05 );
					if ( GetNWInt( "Step", 0 ) == 1 )
					{
						draw.DrawText( D( 1, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 1, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 1, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 1, 4 ), "Ancients", 0, 300, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 1, 5 ), "Ancients", 0, 400, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( GetNWString( "Phase", "error" ), "Ancients", 0, 500, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 1, 6 ), "Ancients", 0, 600, Col, TEXT_ALIGN_CENTER );
					}
					else if ( GetNWInt( "Step", 0 ) == 2 )
					{
						draw.DrawText( D( 2, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 2, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 2, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 2, 4 ), "Ancients", 0, 300, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( GetNWString( "Phase", "error" ), "Ancients", 0, 400, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 2, 5 ), "Ancients", 0, 500, Col, TEXT_ALIGN_CENTER );
					}
					else if ( GetNWInt( "Step", 0 ) == 3 )
					{
						draw.DrawText( D( 3, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 3, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 3, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 3, 4 ), "Ancients", 0, 300, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 3, 5 ), "Ancients", 0, 400, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 3, 6 ), "Ancients", 0, 500, Col, TEXT_ALIGN_CENTER );
					}
					else if ( GetNWInt( "Step", 0 ) == 4 )
					{
						draw.DrawText( D( 4, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 4, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 4, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 4, 4 ), "Ancients", 0, 300, Col, TEXT_ALIGN_CENTER );
						var adr = GetNWString( "Scr", "ERROR" );
						if ( adr == "ERROR" )
						{
							draw.DrawText( adr, "MantleErr", 0, 400, Col, TEXT_ALIGN_CENTER );
						}
						else
						{
							draw.DrawText( adr, "Glyphs", 0, 400, Col, TEXT_ALIGN_CENTER );
						}
						draw.DrawText( D( 4, 5 ), "Ancients", 0, 500, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 4, 6 ), "Ancients", 0, 600, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 4, 7 ), "Ancients", 0, 700, Col, TEXT_ALIGN_CENTER );
					}
					else if ( GetNWInt( "Step", 0 ) == 5 )
					{
						draw.DrawText( D( 5, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 5, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 5, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 5, 4 ), "Ancients", 0, 300, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 5, 5 ), "Ancients", 0, 400, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 5, 6 ), "Ancients", 0, 500, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 5, 7 ), "Ancients", 0, 600, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 5, 8 ), "Ancients", 0, 700, Col, TEXT_ALIGN_CENTER );
					}
					else if ( GetNWInt( "Step", 0 ) == 6 )
					{
						draw.DrawText( D( 6, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 6, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 6, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 6, 4 ), "Ancients", 0, 300, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 6, 5 ), "Ancients", 0, 400, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 6, 6 ), "Ancients", 0, 500, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 6, 7 ), "Ancients", 0, 600, Col, TEXT_ALIGN_CENTER );
					}
					else if ( GetNWInt( "Step", 0 ) == 7 )
					{
						draw.DrawText( D( 7, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 7, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 7, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 7, 4 ), "Ancients", 0, 300, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 7, 5 ), "Ancients", 0, 400, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 7, 6 ), "Ancients", 0, 500, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 7, 7 ), "Ancients", 0, 600, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 7, 8 ), "Ancients", 0, 700, Col, TEXT_ALIGN_CENTER );
					}
					else if ( GetNWInt( "Step", 0 ) == 8 )
					{
						draw.DrawText( D( 8, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 8, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 8, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 8, 4 ), "Ancients", 0, 300, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 8, 5 ), "Ancients", 0, 400, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 8, 6 ), "Ancients", 0, 500, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 8, 7 ), "Ancients", 0, 600, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 8, 8 ), "Ancients", 0, 700, Col, TEXT_ALIGN_CENTER );
					}
					else
					{
						draw.DrawText( D( 0, 1 ), "Ancients", 0, 0, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 0, 2 ), "Ancients", 0, 100, Col, TEXT_ALIGN_CENTER );
						draw.DrawText( D( 0, 3 ), "Ancients", 0, 200, Col, TEXT_ALIGN_CENTER );
						var hi = 300;
						if ( GetNWString( "Phase", "" ) == "" )
						{
							draw.DrawText( D( 0, 4 ) + D( 0, 5 ), "Ancients", 0, hi, Col, TEXT_ALIGN_CENTER );
						}
						else
						{
							draw.DrawText( D( 0, 4 ) + " Secret code", "Ancients", 0, hi, Col, TEXT_ALIGN_CENTER );
							draw.DrawText( "is " + GetNWString( "Phase", "error" ) + " " + D( 0, 5 ), "Ancients", 0, hi + 100, Col, TEXT_ALIGN_CENTER );
						}
						draw.DrawText( D( 0, 6 ), "Ancients", 0, hi + 200, Col, TEXT_ALIGN_CENTER );
						Col = Color( 255, math.Rand( 20, 30 ), math.Rand( 20, 30 ), math.Rand( 150, 200 ) );
						draw.DrawText( D( 0, 7 ), "Glyphs", 0, hi + 300, Col, TEXT_ALIGN_CENTER );
					}
					cam.End3D2D();
				}
			}

		}

	}
}
