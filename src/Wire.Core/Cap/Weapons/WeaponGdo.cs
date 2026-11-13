#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>One entry of SWEP.VElements / SWEP.WElements (SWEP Construction Kit).</summary>
public sealed class SwepElement
{
	public string type = "";
	public string model = "", bone = "", rel = "";
	public Vec3 pos, size;
	public Ang angle;
	public WireColor color = new( 255, 255, 255, 255 );
	public bool surpresslightning;
	public string material = "";
	public int? skin;
	public Dictionary<int, int>? bodygroup = new();
	public bool hide;
	public string sprite = "";
	public bool nocull, additive, vertexalpha, vertexcolor, ignorez;
	public ClientModel? modelEnt;
	public string? createdModel, createdSprite;
	public MaterialRef? spriteMaterial;
	public Action<WeaponGdo>? draw_func;

	/// <summary>The copy table.FullCopy makes: Vectors and Angles are new values, the entity reference is kept.</summary>
	public SwepElement FullCopy() => new()
	{
		type = type, model = model, bone = bone, rel = rel, pos = new Vec3( pos.X, pos.Y, pos.Z ), size = new Vec3( size.X, size.Y, size.Z ),
		angle = new Ang( angle.P, angle.Y, angle.R ), color = color, surpresslightning = surpresslightning, material = material, skin = skin,
		bodygroup = bodygroup == null ? null : new Dictionary<int, int>( bodygroup ), hide = hide, sprite = sprite, nocull = nocull, additive = additive,
		vertexalpha = vertexalpha, vertexcolor = vertexcolor, ignorez = ignorez, modelEnt = modelEnt, createdModel = createdModel,
		createdSprite = createdSprite, spriteMaterial = spriteMaterial, draw_func = draw_func,
	};
}

/// <summary>One entry of SWEP.ViewModelBoneMods.</summary>
public sealed class SwepBoneMod
{
	public Vec3 scale = new( 1, 1, 1 ), pos = Vec3.Zero;
	public Ang angle = new( 0, 0, 0 );
}

/// <summary>
/// lua/weapons/weapon_gdo.lua (GDO, Rothon): sends the IDC through the stargate to the iris_computer (or the iris itself when there is none).
/// One class for the shared part, the SERVER block, the CLIENT block (cl_init part, instance methods and static members) and the
/// SWEP Construction Kit by Clavus.
/// </summary>
public class WeaponGdo : Swep
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("base")) then return end

	// if SERVER then
	// AddCSLuaFile()
	public double Weight = 5;
	public bool AutoSwitchTo = false;
	public bool AutoSwitchFrom = false;
	// end

	public double timeClicked = 0;
	public Dictionary<string, SwepElement>? VElements;
	public Dictionary<string, SwepElement>? WElements;
	public Dictionary<string, SwepBoneMod>? ViewModelBoneMods;
	public bool? ShowViewModel;
	public List<string>? vRenderOrder, wRenderOrder;
	/// <summary>self.gate: the gate the GDO was fired in front of.</summary>
	public Entity? gate;
	public bool Stand;
	public WireColor? ColorDisplay;

	public WeaponGdo()
	{
		//------------------------------------------------
		//Author Info
		//------------------------------------------------
		Author = "Rothon";
		Contact = "steven@facklerfamily.org";
		Purpose = "Sends IDC through stargates";
		Instructions = "Right click to set, Left click to send";
		// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then
		PrintName = SGLanguage.GetMessage( "weapon_misc_gdo" );
		Category = SGLanguage.GetMessage( "weapon_misc_cat" );
		// end
		//------------------------------------------------

		// cl_init.lua part
		Slot = 4;

		// First person Model
		ViewModel = "models/Madman07/GDO/GDO_v.mdl";
		ViewModelFOV = 80;
		// Third Person Model
		WorldModel = "models/Madman07/GDO/GDO_w.mdl";
		// Weapon Details
		Primary.ClipSize = -1; // SWEP.Primary.Clipsize (the engine reads ClipSize; the default is -1 as well)
		Primary.DefaultClip = -1;
		Primary.Automatic = false;
		Primary.Ammo = "none";
		Primary.Delay = 3;
		Secondary.ClipSize = -1; // SWEP.Secondary.Clipsize
		Secondary.DefaultClip = -1;
		Secondary.Automatic = false;
		Secondary.Ammo = "none";
		timeClicked = 0;
		HoldType = "slam";

		WElements = new()
		{
			["World_weapon_model"] = new SwepElement
			{
				type = "Model", model = "models/Madman07/GDO/GDO_w.mdl", bone = "ValveBiped.Bip01_L_Forearm", rel = "", pos = Vector( 6, 0, 0 ),
				angle = new Ang( 0, 0, 0 ), size = Vector( 1.799, 1.799, 1.799 ), color = GmodLib.Color( 255, 255, 255, 255 ), surpresslightning = false,
				material = "", skin = 0, bodygroup = new(),
			},
		};
	}

	/// <summary>The file level part: list.Set("CAP.Weapon", ...) and the CLIENT block statics, run once per world.</summary>
	public static void Load( GmodWorld w, Func<Swep> make )
	{
		w.Enter();
		var swep = make();
		list.Set( "CAP.Weapon", swep.PrintName ?? "", swep );
	}

	// if SERVER then

	public override void OnDrop()
	{
		SetNWBool( "WorldNoDraw", false );
		// return true;
	}

	public override void Equip( Entity newOwner )
	{
		SetNWBool( "WorldNoDraw", true );
		// return true;
	}

	// end

	// SWEP.gate = nil

	static string Digits( string s ) => new string( s.Where( c => c >= '1' && c <= '9' ).ToArray() ); // :gsub("[^1-9]","")

	static void SendCode( WeaponGdo EntTable )
	{
		if ( CLIENT ) return;
		if ( !IsValid( EntTable.Owner ) ) return;
		var code = Digits( EntTable.Owner!.GetInfo( "cl_weapon_gdo_iriscode" ) );
		if ( !IsValid( EntTable.gate ) || !IsValid( EntTable.gate!.Stargate!.Target ) ) return;
		var gate_pos = EntTable.gate.Stargate.Target!.GetPos();
		var iris_comp = EntTable.FindEnt( gate_pos, true ) as IrisComputer;

		if ( IsValid( iris_comp ) )
		{
			var answer = iris_comp!.RecieveIrisCode( code );
			var answ = iris_comp.GDOText;
			if ( answer == 1 )
			{
				if ( answ != null && answ != "" )
					EntTable.SetNetworkedString( "gdo_textdisplay", answ );
				else
					EntTable.SetNetworkedString( "gdo_textdisplay", "OPEN" );
			}
			else if ( answer == 0 )
			{
				if ( answ != null && answ != "" )
					EntTable.SetNetworkedString( "gdo_textdisplay", answ );
				else
					EntTable.SetNWString( "gdo_textdisplay", "WRONG" );
			}
			else if ( answer == -1 )
			{
				EntTable.SetNWString( "gdo_textdisplay", "BUSY" );
			}
			else if ( answer == -2 )
			{
				EntTable.SetNWString( "gdo_textdisplay", "ERROR" );
			}
			else
			{
				if ( answ != null && answ != "" )
					EntTable.SetNetworkedString( "gdo_textdisplay", answ );
				else
					EntTable.SetNWString( "gdo_textdisplay", "STAND-BY" );
				EntTable.Stand = true;
				var id = EntTable.EntIndex();
				timer.Create( "GDOTimer" + id, 0.5, 0, () =>
				{
					if ( !IsValid( EntTable ) ) { timer.Remove( "GDOTimer" ); return; }
					var ent = EntTable;
					var cod = iris_comp.GDOStatus;
					if ( IsValid( iris_comp ) )
					{
						if ( cod == -1 )
						{
							if ( iris_comp.GDOText != null && iris_comp.GDOText != "" )
								EntTable.SetNWString( "gdo_textdisplay", iris_comp.GDOText );
							else
								EntTable.SetNWString( "gdo_textdisplay", "WRONG" );
							timer.Remove( "GDOTimer" + id );
							timer.Simple( 5, () => { if ( IsValid( ent ) ) { ent.Stand = false; ent.SetNWString( "gdo_textdisplay", "GDO" ); } } );
						}
						else if ( iris_comp.GDOText != null && iris_comp.GDOText != "" )
						{
							EntTable.SetNWString( "gdo_textdisplay", iris_comp.GDOText );
						}
					}
					else
					{
						ent.SetNWString( "gdo_textdisplay", "GDO" );
						ent.Stand = false;
						timer.Remove( "GDOTimer" + id );
					}
					if ( IsValid( ent ) && IsValid( ent.Owner ) && ent.Stand && IsValid( ent.gate ) && IsValid( ent.gate!.Stargate!.Target ) && ent.gate.Stargate.IsOpen )
					{
						if ( !ent.gate.Stargate.Target!.Stargate!.IsBlocked( 1, 1 ) && answer != 3 )
						{
							if ( IsValid( iris_comp ) && iris_comp.GDOText != null && iris_comp.GDOText != "" )
								ent.SetNWString( "gdo_textdisplay", iris_comp.GDOText );
							else
								ent.SetNWString( "gdo_textdisplay", "OPEN" );
							timer.Remove( "GDOTimer" + id );
							timer.Simple( 5, () => { if ( IsValid( ent ) ) { ent.SetNWString( "gdo_textdisplay", "GDO" ); ent.Stand = false; } } );
						}
					}
					else
					{
						ent.SetNWString( "gdo_textdisplay", "GDO" );
						ent.Stand = false;
						timer.Remove( "GDOTimer" + id );
					}
				} );
			}
		}
		else
		{
			var self = EntTable;

			self.Stand = true;
			self.gate!.Stargate!.TriggerInput( "Transmit", code );

			var id = self.EntIndex();

			timer.Create( "GDOTimer2" + id, 0.5, 0, () =>
			{
				if ( !IsValid( self ) || !IsValid( self.gate ) || !IsValid( self.gate!.Stargate!.Target ) ) return;
				var Iris = StarGate.GetIris( self.gate.Stargate.Target! );
				if ( IsValid( Iris ) )
				{
					if ( Iris!.Stargate!.IsBusy() )
						self.SetNWString( "gdo_textdisplay", "BUSY" );
					else if ( Iris.Stargate.IsActivated )
						self.SetNWString( "gdo_textdisplay", "CLOSED" );
					else if ( !Iris.Stargate.IsActivated )
						self.SetNWString( "gdo_textdisplay", "OPEN" );
				}
				else
				{
					self.SetNWString( "gdo_textdisplay", "ERROR" );
				}
			} );

			timer.Simple( self.Primary.Delay + 8, () =>
			{
				timer.Remove( "GDOTimer2" + id );
				if ( !IsValid( self ) ) return;
				self.SetNWString( "gdo_textdisplay", "GDO" );
				self.Stand = false;
				if ( self.gate != null )
				{
					self.gate.Stargate!.TriggerInput( "Transmit", "" );
				}
			} );
		}
	}

	public override void Reload()
	{
	}

	public override bool Think()
	{
		return false;
	}

	public override bool? PrimaryAttack()
	{
		if ( CLIENT || !IsValid( Owner ) || GetNetworkedString( "gdo_textdisplay", "GDO" ) != "GDO" ) return null;
		var pos = Owner!.GetPos();
		gate = FindEnt( pos, false );
		if ( gate != null && gate.Stargate!.IsOpen )
		{
			Weapon.SetNextPrimaryFire( CurTime() + Primary.Delay + 1 );
			Owner.SetAnimation( ACT_VM_PRIMARYATTACK );
			Weapon.SendWeaponAnim( ACT_VM_PRIMARYATTACK );
			timer.Simple( Primary.Delay + 1, () => { if ( IsValid( this ) ) SendCode( this ); } );
			timer.Simple( 2, () => { if ( IsValid( this ) ) SetNWString( "gdo_textdisplay", Digits( Owner!.GetInfo( "cl_weapon_gdo_iriscode" ) ) ); } );
			timer.Simple( Primary.Delay + 5, () => { if ( IsValid( this ) && !Stand ) SetNWString( "gdo_textdisplay", "GDO" ); } );
		}
		return null;
	}

	public override bool? SecondaryAttack()
	{
		if ( CLIENT ) return null;
		umsg.Start( "gdo_openpanel", Owner );
		umsg.End();
		return null;
	}

	public Entity? FindEnt( Vec3 pos, bool find_pc ) // modified from avon's dhd function
	{
		Entity? nearest = null;
		double entDist = 2000; // max distance to ent
		var foundEnts = new List<Entity>();
		if ( find_pc )
		{
			foreach ( var v in ents.FindByClass( "iris_computer" ) )
			{
				foundEnts.Add( v );
			}
		}
		else
		{
			foreach ( var v in ents.FindByClass( "stargate_*" ) )
			{
				if ( v.Stargate is { IsStargate: true } ) foundEnts.Add( v );
			}
		}

		foreach ( var v in foundEnts )
		{
			var foundEnt_dist = ( pos - v.GetPos() ).Length;
			if ( entDist >= foundEnt_dist )
			{
				entDist = foundEnt_dist;
				nearest = v;
			}
		}
		return nearest;
	}

	// if CLIENT then

	static MaterialRef matScreen = null!;
	static Wire.Gmod.RenderTarget RTTexture = null!;
	static int bg;

	/// <summary>The CLIENT block of the file at load: the screen material and render target, the font, the convar, the menu and its usermessage hook.</summary>
	public static void LoadClient( GmodWorld w )
	{
		w.Enter();
		matScreen = Material( "Madman07/GDO/screen" );
		RTTexture = GetRenderTarget( "GDO_Screen", 256, 128 );

		bg = surface.GetTextureID( "Madman07/GDO/screen_bg" );
		var font = new Dictionary<string, object?>
		{
			["font"] = "Quiver",
			["size"] = 70.0,
			["weight"] = 1000.0,
			["antialias"] = true,
			["additive"] = false,
		};
		surface.CreateFont( "Quiver", font );

		// cl_init.lua
		WepSelectIcon = surface.GetTextureID( "VGUI/weapons/gdo_inventory" );

		// Inventory Icon
		if ( FileExists( "materials/VGUI/weapons/gdo_inventory.vmt" ) )
		{
			WepSelectIcon = surface.GetTextureID( "VGUI/weapons/gdo_inventory" );
		}

		CreateClientConVar( "cl_weapon_gdo_iriscode", 0, true, true );

		vgui.Register( "ShowIrisMenu", VGUI_Init );
		usermessage.Hook( "gdo_openpanel", gdo_menuhook );
	}

	// SWEP.Slot = 4; SWEP.Slotpos = 1; SWEP.Drawammo = false; SWEP.Drawcrosshair = false
	// GMod reads Slot, SlotPos, DrawAmmo and DrawCrosshair: only the first of these four names is the engine's, the others are plain fields.
	public int Slotpos = 1;
	public bool Drawammo = false, Drawcrosshair = false;
	public static int WepSelectIcon;

	public void RenderScreen()
	{
		var NewRT = RTTexture;
		var oldW = ScrW();
		var oldH = ScrH();
		var ply = LocalPlayer();
		var col = ColorDisplay;

		matScreen.SetTexture( "$basetexture", NewRT );

		var OldRT = render.GetRenderTarget();
		render.SetRenderTarget( NewRT );
		render.SetViewPort( 0, 0, 256, 128 );

		cam.Start2D();

		render.Clear( 50, 50, 100, 0 );

		surface.SetDrawColor( 255, 255, 255, 255 );
		surface.SetTexture( bg );
		surface.DrawTexturedRect( 0, 0, 256, 128 );

		surface.SetFont( "Quiver" );

		var gdo_answer = GetNetworkedString( "gdo_textdisplay", "" );

		var ( w, h ) = surface.GetTextSize( gdo_answer );
		var x = ( 256 - w ) / 2;
		var y = ( 128 - h ) / 2;

		surface.SetTextColor( 0, 0, 0, 255 );
		surface.SetTextPos( x + 3, y + 3 );
		surface.DrawText( gdo_answer );

		surface.SetTextColor( 255, 255, 255, 255 );
		surface.SetTextPos( x, y );
		surface.DrawText( gdo_answer );

		cam.End2D();

		render.SetRenderTarget( OldRT );
		render.SetViewPort( 0, 0, oldW, oldH );
	}

	//################### Positions the viewmodel correctly @aVoN
	public static (Vec3, Ang) GetViewModelPosition( Vec3 p, Ang a )
	{
		var v = SourceMath.AngleVectors( a );
		p = p - 5 * v.Up - 6 * v.Forward + 6 * v.Right;
		a = SourceMath.RotateAroundAxis( a, v.Right, 30 );
		a = SourceMath.RotateAroundAxis( a, SourceMath.AngleVectors( a ).Up, 5 );
		return (p, a);
	}

	/// <summary>The last menu the usermessage opened (the engine layer shows its panel tree).</summary>
	public static Panel? Menu;

	// local VGUI = {}; function VGUI:Init()
	static void VGUI_Init( Panel self )
	{
		var DermaPanel = vgui.Create( "DFrame" );
		Menu = DermaPanel;
		DermaPanel.SetPos( ScrW() / 2 - 200, ScrH() / 2 - 50 );
		DermaPanel.SetSize( 400, 100 );
		DermaPanel.SetTitle( "GDO Menu" );
		DermaPanel.SetVisible( true );
		DermaPanel.SetDraggable( false );
		DermaPanel.ShowCloseButton( true );
		DermaPanel.MakePopup();
		DermaPanel.Paint = () =>
		{
			surface.SetDrawColor( 80, 80, 80, 185 );
			surface.DrawRect( 0, 0, DermaPanel.GetWide(), DermaPanel.GetTall() );
		};

		var image = vgui.Create( "TGAImage", DermaPanel );
		image.SetSize( 10, 10 );
		image.SetPos( 10, 10 );
		image.LoadTGAImage( "materials/gui/cap_logo.tga", "MOD" );

		var code = vgui.Create( "DTextEntry", DermaPanel );
		code.SetText( Digits( GetConVarString( "cl_weapon_gdo_iriscode" ) ) );
		code.SetPos( 15, 40 );
		code.SetSize( 200, 20 );
		code.SetToolTip( "Type the IDC here (Numbers only!)." ); // SetTooltip
		code.OnTextChanged = ( TextEntry ) =>
		{
			var pos = TextEntry.GetCaretPos();
			var len = TextEntry.GetValueString().Length;
			var letters = Digits( TextEntry.GetValueString() );
			TextEntry.SetText( letters );
			TextEntry.SetCaretPos( (int)math.Clamp( pos - ( len - letters.Length ), 0, letters.Length ) ); // Reset the caretpos!
		};

		var MenuButtonCreate = vgui.Create( "DButton" );
		MenuButtonCreate.SetParent( DermaPanel );
		MenuButtonCreate.SetText( "Save and Exit" );
		MenuButtonCreate.SetPos( 275, 40 );
		MenuButtonCreate.SetSize( 80, 25 );
		MenuButtonCreate.DoClick = ( btn ) =>
		{
			LocalPlayer().ConCommand( "cl_weapon_gdo_iriscode " + code.GetValueString() + "\n" );
			DermaPanel.Remove();
		};
	}

	/// <summary>The global e of gdo_menuhook (<c>e = um:ReadEntity()</c>).</summary>
	public static Entity? e;

	static void gdo_menuhook( UserMessage um )
	{
		var Window = vgui.Create( "ShowIrisMenu" );
		Window.SetMouseInputEnabled( true );
		Window.SetVisible( true );
		e = um.ReadEntity();
		if ( !IsValid( e ) ) return;
	}

	/*
	********************************************************
		SWEP Construction Kit base code
			Created by Clavus
		Available for public use, thread at:
		   facepunch.com/threads/1032378
	********************************************************
	*/

	public override void Initialize()
	{
		// other initialize code goes here

		SetNWString( "gdo_textdisplay", "GDO" );
		Stand = false;

		SetWeaponHoldType( HoldType );

		if ( CLIENT ) InitializeClient();
	}

	/// <summary>The "if CLIENT then" block of Initialize (the engine layer calls it on the client's instance; the shim consts say SERVER).</summary>
	public void InitializeClient()
	{
		// Create a new table for every weapon instance
		VElements = FullCopy( VElements );
		WElements = FullCopy( WElements );
		ViewModelBoneMods = FullCopy( ViewModelBoneMods );

		CreateModels( VElements ); // create viewmodels
		CreateModels( WElements ); // create worldmodels

		// init view model bone build function
		if ( IsValid( Owner ) )
		{
			var vm = Owner!.GetViewModel();
			if ( IsValid( vm ) )
			{
				ResetBonePositions( vm! );

				// Init viewmodel visibility
				if ( ShowViewModel == null || ShowViewModel == true )
				{
					vm!.SetColor( GmodLib.Color( 255, 255, 255, 255 ) );
				}
				else
				{
					// we set the alpha to 1 instead of 0 because else ViewModelDrawn stops being called
					vm!.SetColor( GmodLib.Color( 255, 255, 255, 1 ) );
					// ^ stopped working in GMod 13 because you have to do Entity:SetRenderMode(1) for translucency to kick in
					// however for some reason the view model resets to render mode 0 every frame so we just apply a debug material to prevent it from drawing
					vm.SetMaterial( "Debug/hsv" );
				}
			}
		}
	}

	public override bool Holster()
	{
		if ( CLIENT && IsValid( Owner ) )
		{
			var vm = Owner!.GetViewModel();
			if ( IsValid( vm ) )
			{
				ResetBonePositions( vm! );
			}
		}

		return true;
	}

	public override void OnRemove()
	{
		Holster();
		/* may come in handy later
		if self.gate then
			self.gate:TriggerInput("Transmit","")
		end
		*/
	}

	// if CLIENT then

	// SWEP.vRenderOrder = nil
	public void ViewModelDrawn()
	{
		var vm = Owner!.GetViewModel();
		if ( !IsValid( vm ) ) return;

		if ( VElements == null ) return;

		UpdateBonePositions( vm! );

		if ( vRenderOrder == null )
		{
			// we build a render order because sprites need to be drawn after models
			vRenderOrder = new();

			foreach ( var (k, v) in VElements )
			{
				if ( v.type == "Model" )
				{
					vRenderOrder.Insert( 0, k );
				}
				else if ( v.type == "Sprite" || v.type == "Quad" )
				{
					vRenderOrder.Add( k );
				}
			}
		}

		foreach ( var name in vRenderOrder.ToArray() )
		{
			if ( !VElements.TryGetValue( name, out var v ) ) { vRenderOrder = null; break; }
			if ( v.hide ) continue;

			var model = v.modelEnt;
			var sprite = v.spriteMaterial;

			if ( v.bone == null ) continue;

			var po = GetBoneOrientation( VElements, v, vm! );

			if ( po == null ) continue;
			var pos = po.Value.Pos; var ang = po.Value.Ang;

			DrawElement( v, model, sprite, pos, ang );
		}
	}

	/// <summary>The body shared by the element loops of ViewModelDrawn and DrawWorldModel (the Lua repeats it in both).</summary>
	void DrawElement( SwepElement v, ClientModel? model, MaterialRef? sprite, Vec3 pos, Ang ang )
	{
		if ( v.type == "Model" && model != null && model.IsValid() )
		{
			var d = SourceMath.AngleVectors( ang );
			model.SetPos( pos + d.Forward * v.pos.X + d.Right * v.pos.Y + d.Up * v.pos.Z );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, v.angle.Y );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Right, v.angle.P );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Forward, v.angle.R );

			model.SetAngles( ang );
			//model:SetModelScale(v.size)
			var matrix = Matrix();
			matrix.Scale( v.size );
			model.EnableMatrix( "RenderMultiply", matrix );

			if ( v.material == "" )
			{
				model.SetMaterial( "" );
			}
			else if ( model.GetMaterial() != v.material )
			{
				model.SetMaterial( v.material );
			}

			if ( v.skin != null && v.skin != model.GetSkin() )
			{
				model.SetSkin( v.skin.Value );
			}

			if ( v.bodygroup != null )
			{
				foreach ( var (k, bv) in v.bodygroup )
				{
					if ( model.GetBodygroup( k ) != bv )
					{
						model.SetBodygroup( k, bv );
					}
				}
			}

			if ( v.surpresslightning )
			{
				render.SuppressEngineLighting( true );
			}

			render.SetColorModulation( v.color.R / 255, v.color.G / 255, v.color.B / 255 );
			render.SetBlend( v.color.A / 255 );
			model.DrawModel();
			render.SetBlend( 1 );
			render.SetColorModulation( 1, 1, 1 );

			if ( v.surpresslightning )
			{
				render.SuppressEngineLighting( false );
			}
		}
		else if ( v.type == "Sprite" && sprite != null )
		{
			var d = SourceMath.AngleVectors( ang );
			var drawpos = pos + d.Forward * v.pos.X + d.Right * v.pos.Y + d.Up * v.pos.Z;
			render.SetMaterial( sprite );
			render.DrawSprite( drawpos, v.size.X, v.size.Y, v.color );
		}
		else if ( v.type == "Quad" && v.draw_func != null )
		{
			var d = SourceMath.AngleVectors( ang );
			var drawpos = pos + d.Forward * v.pos.X + d.Right * v.pos.Y + d.Up * v.pos.Z;
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, v.angle.Y );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Right, v.angle.P );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Forward, v.angle.R );

			cam.Start3D2D( drawpos, ang, v.size.X ); // cam.Start3D2D(drawpos, ang, v.size): the scale argument is a number in GMod, the x of the size is used
			v.draw_func( this );
			cam.End3D2D();
		}
	}

	// SWEP.wRenderOrder = nil
	public void DrawWorldModel()
	{
		if ( !GetNWBool( "WorldNoDraw" ) )
		{
			DrawModel();
		}

		if ( WElements == null ) return;

		if ( wRenderOrder == null )
		{
			wRenderOrder = new();

			foreach ( var (k, v) in WElements )
			{
				if ( v.type == "Model" )
				{
					wRenderOrder.Insert( 0, k );
				}
				else if ( v.type == "Sprite" || v.type == "Quad" )
				{
					wRenderOrder.Add( k );
				}
			}
		}

		Entity bone_ent;
		if ( IsValid( Owner ) )
		{
			bone_ent = Owner!;
		}
		else
		{
			// when the weapon is dropped
			bone_ent = this;
		}

		foreach ( var name in wRenderOrder.ToArray() )
		{
			if ( !WElements.TryGetValue( name, out var v ) ) { wRenderOrder = null; break; }
			if ( v.hide ) continue;

			(Vec3 Pos, Ang Ang)? po;

			if ( v.bone != null )
			{
				po = GetBoneOrientation( WElements, v, bone_ent );
			}
			else
			{
				po = GetBoneOrientation( WElements, v, bone_ent, "ValveBiped.Bip01_R_Hand" );
			}

			if ( po == null ) continue;

			var model = v.modelEnt;
			var sprite = v.spriteMaterial;

			DrawElement( v, model, sprite, po.Value.Pos, po.Value.Ang );
		}
	}

	public (Vec3 Pos, Ang Ang)? GetBoneOrientation( Dictionary<string, SwepElement> basetab, SwepElement tab, Entity ent, string? bone_override = null )
	{
		Vec3 pos; Ang ang;
		if ( tab.rel != null && tab.rel != "" )
		{
			if ( !basetab.TryGetValue( tab.rel, out var v ) ) return null;

			// Technically, if there exists an element with the same name as a bone
			// you can get in an infinite loop. Let's just hope nobody's that stupid.
			var po = GetBoneOrientation( basetab, v, ent );

			if ( po == null ) return null;
			pos = po.Value.Pos; ang = po.Value.Ang;

			var d = SourceMath.AngleVectors( ang );
			pos = pos + d.Forward * v.pos.X + d.Right * v.pos.Y + d.Up * v.pos.Z;
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, v.angle.Y );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Right, v.angle.P );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Forward, v.angle.R );
		}
		else
		{
			var bone = ent.LookupBone( bone_override ?? tab.bone );

			if ( bone == null ) return null;

			pos = Vector( 0, 0, 0 ); ang = new Ang( 0, 0, 0 );
			var m = ent.GetBoneMatrix( bone.Value );
			if ( m != null )
			{
				pos = m.Value.Pos; ang = m.Value.Ang; // m:GetTranslation(), m:GetAngles()
			}

			if ( IsValid( Owner ) && Owner!.IsPlayer() &&
				ent == Owner.GetViewModel() && ViewModelFlip )
			{
				ang = ang with { R = -ang.R }; // Fixes mirrored models
			}
		}

		return (pos, ang);
	}

	public void CreateModels( Dictionary<string, SwepElement>? tab )
	{
		if ( tab == null ) return;

		// Create the clientside models here because Garry says we can't do it in the render hook
		foreach ( var (k, v) in tab )
		{
			if ( v.type == "Model" && v.model != null && v.model != "" && ( !( v.modelEnt != null && v.modelEnt.IsValid() ) || v.createdModel != v.model ) &&
					FindMdl( v.model ) && FileExists( v.model ) )
			{
				v.modelEnt = ClientsideModel( v.model, RENDER_GROUP_VIEW_MODEL_OPAQUE );
				if ( v.modelEnt != null && v.modelEnt.IsValid() )
				{
					v.modelEnt.SetPos( GetPos() );
					v.modelEnt.SetAngles( GetAngles() );
					v.modelEnt.SetParent( this );
					v.modelEnt.SetNoDraw( true );
					v.createdModel = v.model;
				}
				else
				{
					v.modelEnt = null;
				}
			}
			else if ( v.type == "Sprite" && v.sprite != null && v.sprite != "" && ( v.spriteMaterial == null || v.createdSprite != v.sprite )
				&& FileExists( "materials/" + v.sprite + ".vmt" ) )
			{
				var name = v.sprite + "-";
				var pars = new Dictionary<string, object?> { ["$basetexture"] = v.sprite };
				// make sure we create a unique name based on the selected options
				var tocheck = new (string Name, bool Value)[] { ("nocull", v.nocull), ("additive", v.additive), ("vertexalpha", v.vertexalpha), ("vertexcolor", v.vertexcolor), ("ignorez", v.ignorez) };
				foreach ( var (j, on) in tocheck )
				{
					if ( on )
					{
						pars["$" + j] = 1.0;
						name = name + "1";
					}
					else
					{
						name = name + "0";
					}
				}

				v.createdSprite = v.sprite;
				v.spriteMaterial = CreateMaterial( name, "UnlitGeneric", pars );
			}
		}
	}

	/// <summary>string.find(v.model, ".mdl"): the dot is a pattern wildcard.</summary>
	static bool FindMdl( string s )
	{
		for ( var i = 0; i + 4 <= s.Length; i++ )
			if ( s.Substring( i + 1, 3 ) == "mdl" ) return true;
		return false;
	}

	static Dictionary<string, SwepBoneMod>? allbones;
	const bool hasGarryFixedBoneScalingYet = false;

	public void UpdateBonePositions( Entity vm )
	{
		if ( ViewModelBoneMods != null )
		{
			// if (!vm:GetBoneCount()) then return end: a number is never false in Lua

			// !! WORKAROUND !! //
			// We need to check all model names :/
			var loopthrough = ViewModelBoneMods;
			if ( !hasGarryFixedBoneScalingYet )
			{
				allbones = new();
				for ( var i = 0; i <= vm.GetBoneCount(); i++ )
				{
					var bonename = vm.GetBoneName( i );
					if ( ViewModelBoneMods.TryGetValue( bonename, out var bm ) )
					{
						allbones[bonename] = bm;
					}
					else
					{
						allbones[bonename] = new SwepBoneMod
						{
							scale = Vector( 1, 1, 1 ),
							pos = Vector( 0, 0, 0 ),
							angle = new Ang( 0, 0, 0 ),
						};
					}
				}

				loopthrough = allbones;
			}
			// !! ----------- !! //

			foreach ( var (k, v) in loopthrough.ToArray() )
			{
				var bone = vm.LookupBone( k );
				if ( bone == null ) continue;

				// !! WORKAROUND !! //
				var s = Vector( v.scale.X, v.scale.Y, v.scale.Z );
				var p = Vector( v.pos.X, v.pos.Y, v.pos.Z );
				var ms = Vector( 1, 1, 1 );
				if ( !hasGarryFixedBoneScalingYet )
				{
					var cur = vm.GetBoneParent( bone.Value );
					while ( cur >= 0 )
					{
						var pscale = loopthrough[vm.GetBoneName( cur )].scale;
						ms = new Vec3( ms.X * pscale.X, ms.Y * pscale.Y, ms.Z * pscale.Z );
						cur = vm.GetBoneParent( cur );
					}
				}

				s = new Vec3( s.X * ms.X, s.Y * ms.Y, s.Z * ms.Z );
				// !! ----------- !! //

				if ( vm.GetManipulateBoneScale( bone.Value ) != s )
				{
					vm.ManipulateBoneScale( bone.Value, s );
				}
				if ( vm.GetManipulateBoneAngles( bone.Value ) != v.angle )
				{
					vm.ManipulateBoneAngles( bone.Value, v.angle );
				}
				if ( vm.GetManipulateBonePosition( bone.Value ) != p )
				{
					vm.ManipulateBonePosition( bone.Value, p );
				}
			}
		}
		else
		{
			ResetBonePositions( vm );
		}
	}

	public void ResetBonePositions( Entity vm )
	{
		// if (!vm:GetBoneCount()) then return end: a number is never false in Lua
		for ( var i = 0; i <= vm.GetBoneCount(); i++ )
		{
			vm.ManipulateBoneScale( i, Vector( 1, 1, 1 ) );
			vm.ManipulateBoneAngles( i, new Ang( 0, 0, 0 ) );
			vm.ManipulateBonePosition( i, Vector( 0, 0, 0 ) );
		}
	}

	/**************************
		Global utility code
	**************************/

	// Fully copies the table, meaning all tables inside this table are copied too and so on (normal table.Copy copies only their reference).
	// Does not copy entities of course, only copies their reference.
	// WARNING: do not use on tables that contain themselves somewhere down the line or you'll get an infinite loop
	// function table.FullCopy( tab ): the tables of this SWEP are typed, so one overload per table.
	public static Dictionary<string, SwepElement>? FullCopy( Dictionary<string, SwepElement>? tab )
	{
		if ( tab == null ) return null;

		var res = new Dictionary<string, SwepElement>();
		foreach ( var (k, v) in tab )
		{
			res[k] = v.FullCopy(); // type(v) == "table"
		}

		return res;
	}

	public static Dictionary<string, SwepBoneMod>? FullCopy( Dictionary<string, SwepBoneMod>? tab )
	{
		if ( tab == null ) return null;

		var res = new Dictionary<string, SwepBoneMod>();
		foreach ( var (k, v) in tab )
		{
			res[k] = new SwepBoneMod
			{
				scale = new Vec3( v.scale.X, v.scale.Y, v.scale.Z ), // type(v) == "Vector"
				pos = new Vec3( v.pos.X, v.pos.Y, v.pos.Z ),
				angle = new Ang( v.angle.P, v.angle.Y, v.angle.R ), // type(v) == "Angle"
			};
		}

		return res;
	}

	// end
}
