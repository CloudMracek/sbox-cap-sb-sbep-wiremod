#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/entities/malp.lua, the "if CLIENT then" block: the keyboard scheme, the MALPData usermessage, the think that switches the keyboard on while the
/// local player controls a MALP and the full screen HUD (taken from MadJawa's malp code by RononDex). GAP: the client's entity is this mirror class
/// ("malp#cl"), the server's is <see cref="Malp"/>; the HUD of the local player reads the mirror.
/// </summary>
public class MalpCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public static string PrintName = "MALP";
	public static string Category = "Stargate Carter Addon Pack";

	const double MAXDIST = 5000;
	// local KBD: a file local of the client's Lua state, so one per world (a static was shared by every world)
	static StarGateKeyBoard KBD { get => (StarGateKeyBoard)GmodWorld.Current.Wire.Globals["malp#cl.KBD"]; set => GmodWorld.Current.Wire.Globals["malp#cl.KBD"] = value; }

	public StarGateKeyBoard? KBDI;
	public bool SignalLost;
	public double gravity, habitat, atmosphere, temp, o2;

	// FONT = "MALP_Font"
	const string FONT = "MALP_Font";
	static MaterialRef mat = null!;
	static Dictionary<string, int> TEXTURES = new();
	static int[] Signal = Array.Empty<int>();

	/// <summary>The file level part of the CLIENT block, run once per world.</summary>
	public static void Load( GmodWorld w )
	{
		w.Enter();
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		Category = SGLanguage.GetMessage( "entity_main_cat" ) ?? Category;
		// ENT.PrintName = SGLanguage.GetMessage("entity_malp");
		// end

		// if (StarGate==nil or StarGate.MaterialCopy==nil or StarGate.KeyBoard==nil) then return end

		KBD = new StarGateKeyBoard().New( "MALP" );
		//Navigation
		KBD.SetDefaultKey( "FWD", StarGateKeyBoard.BINDS.GetValueOrDefault( "+forward" ) ?? "W" );
		KBD.SetDefaultKey( "LEFT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveleft" ) ?? "A" );
		KBD.SetDefaultKey( "RIGHT", StarGateKeyBoard.BINDS.GetValueOrDefault( "+moveright" ) ?? "D" );
		KBD.SetDefaultKey( "BACK", StarGateKeyBoard.BINDS.GetValueOrDefault( "+back" ) ?? "S" );
		KBD.SetDefaultKey( "VIEW", "1" );

		KBD.SetDefaultKey( "CAMUP", "UPARROW" );
		KBD.SetDefaultKey( "CAMDOWN", "DOWNARROW" );
		KBD.SetDefaultKey( "CAMLEFT", "LEFTARROW" );
		KBD.SetDefaultKey( "CAMRIGHT", "RIGHTARROW" );
		KBD.SetDefaultKey( "RESETCAM", "R" );

		w.Register( "malp#cl", () => new MalpCl() );

		usermessage.Hook( "MALPData", SetData );

		/* The following is taken from MadJawa's malp code,
		but edited to work with mine. It is not a complete copy and paste
		but most credit should go to Madjawa
		*/
		//################# Renders the fullscreen MALP view @MadJawa, RononDex
		mat = StarGate.MaterialCopy( "MalpBlur", "pp/blurscreen" );
		TEXTURES = new()
		{
			["Overlay"] = surface.GetTextureID( "VGUI/malp/malpoverlay" ),
			["Input"] = surface.GetTextureID( "VGUI/malp/malpoverlayinput" ),
			["Square"] = surface.GetTextureID( "VGUI/malp/malpoverlaysquare" ),
			["Dots"] = surface.GetTextureID( "VGUI/malp/malpoverlaydots" ),
		};
		Signal = new[]
		{
			surface.GetTextureID( "VGUI/malp/malpoverlaysignal0" ),
			surface.GetTextureID( "VGUI/malp/malpoverlaysignal1" ),
		};
		var fnt = new Dictionary<string, object?>
		{
			["font"] = "Old Republic",
			["size"] = Math.Ceiling( 0.023 * ScrH() + 3.85 ),
			["weight"] = 500.0,
			["antialias"] = true,
			["additive"] = true,
		};
		surface.CreateFont( FONT, fnt );

		hook.Add( "HUDPaint", "RenderMALPHud", a => { RenderMALPHud(); return null; } );
	}

	public override void Draw() { DrawModel(); }

	public override void Initialize()
	{
		KBDI = KBDI ?? KBD.CreateInstance( this );
		gravity = 0;
		habitat = 0;
		atmosphere = 0;
		temp = 0;
		o2 = 0;
	}

	static void SetData( UserMessage um )
	{
		var p = LocalPlayer();
		var ent = (MalpCl)um.ReadEntity()!;
		ent.SignalLost = um.ReadBool();
		ent.gravity = um.ReadFloat();
		ent.habitat = um.ReadShort();
		ent.atmosphere = um.ReadShort();
		ent.temp = um.ReadShort();
		ent.o2 = um.ReadFloat();
	}

	public override bool Think()
	{
		var p = LocalPlayer();
		var control = p.GetNetworkedBool( "ControllingMALP", false );

		if ( control )
		{
			KBDI!.SetActive( true );
		}
		else
		{
			KBDI!.SetActive( false );
		}
		return false;
	}

	static void RenderMALPHud()
	{
		if ( !IsValid( LocalPlayer() ) ) return;
		var p = LocalPlayer();
		var malp = p.GetNWEntity( "MALP" );
		var pos = p.GetPos();
		var time = CurTime();
		double w = ScrW(), h = ScrH();
		var fpv = p.GetNWBool( "FirstPerson" );
		if ( fpv )
		{
			if ( IsValid( malp ) && malp is MalpCl m )
			{
				var dist = (pos - m.GetPos()).Length;

				// this is the distance at which we start losing the signal
				var badDist = 5000 - 350;

				if ( dist > badDist )
				{
					if ( m.SignalLost )
					{
						// FIXME: make a better effect (tv static or something)
						var n = dist - badDist;
						if ( m.SignalLost ) n = badDist;

						mat.SetFloat( "$blur", (n / 20) * (Math.Sin( time ) + 3) );
						render.UpdateScreenEffectTexture();
						surface.SetMaterial( mat );
						surface.SetDrawColor( 255, 255, 255, 255 );
						surface.DrawTexturedRect( 0, 0, w, h );

						surface.SetDrawColor( 0, 0, 0, Math.Clamp( n * 3 / 4, 0, 255 ) );
						surface.DrawRect( -1, -1, w + 1, h + 1 );
					}
				}

				// drawing various MALP HUD parts
				surface.SetDrawColor( 255, 255, 255, 255 );
				surface.SetTexture( TEXTURES["Overlay"] );
				surface.DrawTexturedRect( 0, 0, w, h );

				// multiplicator used to scale the MALP HUD to all resolutions
				double widthMul = w / 1280, heightMul = h / 1024;
				double width = 512 * widthMul, height = 256 * heightMul;

				surface.SetDrawColor( 255, 255, 255, Math.Abs( Math.Sin( 3 * time ) * 255 ) );
				surface.SetTexture( TEXTURES["Input"] );
				surface.DrawTexturedRect( 0, h - height, width, height );

				surface.SetDrawColor( 255, 255, 255, Math.Clamp( 4 * Math.Sin( 2 * time ) * 255, 0, 255 ) );
				surface.SetTexture( TEXTURES["Square"] );
				surface.DrawTexturedRect( 0, h - height, width, height );

				surface.SetDrawColor( 255, 255, 255, 255 );
				surface.SetTexture( TEXTURES["Dots"] );
				surface.DrawTexturedRect( 0, h - height, width, height );

				double alpha = 255;
				var signal = 2;
				if ( dist > MAXDIST || m.SignalLost )
				{
					if ( m.SignalLost )
					{
						alpha = Math.Abs( Math.Sin( 2 * time ) * 255 );
						signal = 1;
					}
				}

				// drawing Signal Lost or Uplinked depending on the distance
				surface.SetDrawColor( 255, 255, 255, alpha );
				surface.SetTexture( Signal[signal - 1] );
				surface.DrawTexturedRect( w / 2 - (512 * widthMul / 2), h - (128 * heightMul), 512 * widthMul, 128 * heightMul );

				// If SB isn't installed, it'll show default values. I think it's better than having nothing in the corner

				object habitable = m.habitat;
				object mgravity = math.Round( m.gravity, 2 );
				object pressure = m.atmosphere;
				object temperature = m.temp;

				if ( (double)habitable == 1 ) habitable = "Yes"; else habitable = "No";
				if ( (double)pressure == 1 ) pressure = "Yes"; else pressure = "No";
				pressure = pressure + " (" + math.Round( m.o2, 2 ) + "% O2)";

				// too far: don't show the information
				if ( dist > MAXDIST || m.SignalLost )
				{
					if ( m.SignalLost ) // Too far away and no active gate connecting the signals
					{
						habitable = "-";
						mgravity = "-";
						pressure = "-";
						temperature = "-";
					}
				}

				draw.SimpleText( "Habitable: " + habitable, FONT, 955 * widthMul, 862 * heightMul, color_white );
				draw.SimpleText( "Gravity: " + mgravity + " G", FONT, 955 * widthMul, 891 * heightMul, color_white );
				draw.SimpleText( "Atmosphere: " + pressure, FONT, 955 * widthMul, 920 * heightMul, color_white );
				draw.SimpleText( "Temperature: " + temperature + " K", FONT, 955 * widthMul, 949 * heightMul, color_white );
			}
		}
	}
}
