using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/sodan_obelisk.lua (Madman07, Rafael De Jongh): the shared part, the SERVER block and the CLIENT block.</summary>
public class SodanObeliskEntity : Entity
{
	/*
		Sodan Obelisk
		Copyright (C) 2010 Madman07
	*/

	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Sodan Obelisk";
	public string Author = "RononDex, Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";
	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	/// <summary>ENT.ButtonPos: the keys are 1..6 (numbers) and "PASS".</summary>
	public static readonly Dictionary<object, Vec3> ButtonPos = new()
	{
		[1] = new Vec3( 22.53, -3.98, 94.35 ),
		[2] = new Vec3( 22.53, 4.63, 94.35 ),
		[3] = new Vec3( 22.53, -3.98, 81.5 ),
		[4] = new Vec3( 22.53, 4.63, 81.5 ),
		[5] = new Vec3( 22.53, -3.98, 69.45 ),
		[6] = new Vec3( 22.53, 4.63, 69.45 ),
		["PASS"] = new Vec3( 22.53, 4.63, 43.4 ),
	};

	public static object? GetAimingButton( Entity self, Dictionary<object, Vec3> c, Entity p )
	{
		var e = self;
		var t = p.GetEyeTrace();
		var cv = self.WorldToLocal( t.HitPos );
		object? btn = null;
		double lastd = 5;
		foreach ( var k in c.Keys )
		{
			var da = ( cv - c[k] ).Length;
			if ( da < 1.5 )
			{
				if ( da < lastd )
				{
					lastd = da;
					btn = k;
				}
			}
		}
		return btn;
	}

	public object? GetAimingButton( Entity p ) => GetAimingButton( this, ButtonPos, p );

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("devices")) then return end   (GAP: the modules are always on)
	// AddCSLuaFile();

	public Dictionary<object, string> Sounds = new()
	{
		[1] = "button/ancient_button1.wav",
		[2] = "button/ancient_button2.wav",
		["Transport"] = "tech/sodan_oblisk.wav",
	};

	public double Range;
	public bool CantDial;
	public List<int> DialAdress = new();
	public string Password = "";
	public bool Paired;
	public Entity? Target;

	public SodanObeliskEntity() { WantsTouch = true; }

	//-----------------------------------INIT----------------------------------

	public override void Initialize()
	{

		SetModel( "models/ZsDaniel/ancient-obelisk/obelisk.mdl" );

		SetName( "Sodan Obelisk" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		Range = 600;
		CantDial = false;
		DialAdress = new();
		Password = "";

		SetNetworkedString( "pass", "" );
		SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );

	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_sod_obelisk_max" ).GetInt();
		if ( ply.GetCount( "CAP_sod_obelisk" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_sod_obelisk\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360

		var ent = ents.Create( "sodan_obelisk" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos );
		ent.Spawn();
		ent.Activate();

		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.EnableMotion( false );

		ply.AddCount( "CAP_sod_obelisk", ent );
		return ent;
	}

	//-----------------------------------USE----------------------------------

	public override void Use( Entity? ply )
	{
		if ( IsValid( ply ) && ply!.IsPlayer() )
		{
			if ( Paired && IsValid( Target ) )
			{

				var button = GetAimingButton( ply );
				if ( button != null )
				{
					if ( button is string s && s == "PASS" )
					{
						if ( ply == Owner )
						{
							EmitSound( Sounds[2] );
							umsg.Start( "ObeliskShowPassWindow", ply );
							umsg.Entity( this );
							umsg.End();
							ply["ObeliskNameEnt"] = this;
						}
					}
					else
					{
						PressButton( (int)button, ply );
					}
				}

			}
		}
	}

	//-----------------------------------BUTTON----------------------------------

	public void PressButton( int button, Entity ply )
	{

		CantDial = true;

		if ( DialAdress.Contains( button ) ) return;

		DialAdress.Add( button );
		SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );

		var adr = string.Join( "", DialAdress );

		if ( adr == Password )
		{

			EmitSound( Sounds[2] );

			timer.Create( EntIndex() + "Dial", 2, 1, () =>
			{
				if ( IsValid( this ) )
				{
					DialAdress = new();
					CantDial = false;
					SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );
				}
			} );

			timer.Destroy( EntIndex() + "Counting" );

			Teleport();

		}
		else
		{

			if ( DialAdress.Count == 0 )
			{
				timer.Create( EntIndex() + "Counting", 3, 1, () =>
				{
					if ( IsValid( this ) )
					{
						DialAdress = new();
						CantDial = false;
						SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );
					}
				} );
			}
			else
			{
				if ( timer.Exists( EntIndex() + "Counting" ) ) timer.Destroy( EntIndex() + "Counting" );
				timer.Create( EntIndex() + "Counting", 3, 1, () =>
				{
					if ( IsValid( this ) )
					{
						DialAdress = new();
						CantDial = false;
						SetNetworkedString( "ADDRESS", string.Join( ",", DialAdress ) );
					}
				} );
			}

			timer.Create( EntIndex() + "Skin", 0.5, 1, () =>
			{
				CantDial = false;
			} );

			EmitSound( Sounds[1] );

		}

	}

	//-----------------------------------PAIR----------------------------------

	public override void Touch( Entity ent )
	{
		if ( ent.GetClass() == "sodan_obelisk" )
		{
			if ( !Paired )
			{
				var fx = new EffectData();
				fx.SetEntity( this );
				util.Effect( "propspawn", fx );
				Target = ent;
				Paired = true;
			}
		}
	}

	//-----------------------------------PASS----------------------------------

	public static void SetObeliskPassword( Entity ply, string cmd, string[] args )
	{
		if ( ply["ObeliskNameEnt"] is SodanObeliskEntity ObeliskNameEnt )
		{
			if ( args.Length > 0 )
			{
				ObeliskNameEnt.Password = args[0];
				ObeliskNameEnt.SetNetworkedString( "pass", args[0] );
				if ( ObeliskNameEnt.Paired && IsValid( ObeliskNameEnt.Target ) )
				{
					var tgt = (SodanObeliskEntity)ObeliskNameEnt.Target!;
					tgt.Password = args[0];
					tgt.SetNetworkedString( "pass", args[0] );
				}
			}
			ply["ObeliskNameEnt"] = null;
		}
	}

	//-----------------------------------TELEPORT----------------------------------

	public void Teleport()
	{

		if ( IsValid( this ) && IsValid( Target ) )
		{

			var pos = GetPos();

			var oldpos = new Vec3( 0, 0, 5 );
			var newpos = new Vec3( 0, 0, 5 );

			EmitSound( Sounds["Transport"], 100, math.random( 90, 110 ) );
			Target!.EmitSound( Sounds["Transport"], 100, math.random( 90, 110 ) );

			var deltayaw = GetAngles().Y - Target.GetAngles().Y;

			void IsPlayerNPC( SodanObeliskEntity self, Entity v )
			{
				if ( IsValid( v ) && ( v.IsPlayer() || v.IsNPC() ) )
				{

					var dist = ( pos - v.GetPos() ).Length;
					if ( dist < self.Range )
					{

						timer.Create( "Transport" + v.EntIndex(), 0.5, 1, () =>
						{
							if ( !IsValid( self ) ) return;
							if ( !IsValid( v ) ) return;

							oldpos = self.WorldToLocal( v.GetPos() ) + new Vec3( 0, 0, 5 );
							newpos = self.Target!.LocalToWorld( oldpos );

							v.SetPos( newpos );
							if ( !v.IsNPC() )
							{
								v.SetEyeAngles( v.GetAimVector().Angle() - Angle( 0, deltayaw, 0 ) );
							}
							else
							{
								v.SetAngles( v.GetAimVector().Angle() - Angle( 0, deltayaw, 0 ) );
							}

							var fx3 = new EffectData();
							fx3.SetOrigin( v.GetShootPos() + v.GetAimVector() * 10 );
							fx3.SetEntity( v );
							util.Effect( "arthur_cloak", fx3, true );
						} );

						var fx = new EffectData();
						fx.SetOrigin( v.GetShootPos() + v.GetAimVector() * 10 );
						fx.SetEntity( v );
						util.Effect( "arthur_cloak", fx, true );

						var fx2 = new EffectData();
						fx2.SetEntity( v );
						util.Effect( "arthur_cloak_light", fx2, true );

					}

				}
			}

			foreach ( var v in ents.FindByClass( "player*" ) )
			{
				IsPlayerNPC( this, v );
			}

			foreach ( var v in ents.FindByClass( "npc*" ) )
			{
				IsPlayerNPC( this, v );
			}
		}
	}

	public override void OnRemove()
	{

		if ( timer.Exists( EntIndex() + "Dial" ) ) timer.Destroy( EntIndex() + "CloseGates" );
		if ( timer.Exists( "Transport*" ) ) timer.Destroy( "Transport*" );
		if ( timer.Exists( EntIndex() + "Counting" ) ) timer.Destroy( EntIndex() + "TeleportEffect" );
		if ( timer.Exists( EntIndex() + "Skin" ) ) timer.Destroy( EntIndex() + "DialGates" );

		if ( IsValid( this ) ) Remove();
	}

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		dupeInfo["Password"] = Password;
		dupeInfo["Target"] = Target;
		dupeInfo["Paired"] = Paired;

		duplicator.StoreEntityModifier( this, "SodanTrDupeInfo", dupeInfo );
	}
	// duplicator.RegisterEntityModifier( "SodanTrDupeInfo" , function() end)  see Register

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		if ( IsValid( ply ) )
		{
			var PropLimit = GetConVar( "CAP_sod_obelisk_max" ).GetInt();
			if ( ply!.GetCount( "CAP_sod_obelisk" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_sod_obelisk\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		var dupeInfo = (Dictionary<string, object?>)Ent.EntityMods["SodanTrDupeInfo"]!;

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end   (self.Entity is this entity)

		Password = (string)dupeInfo["Password"]!;
		Target = (Entity?)dupeInfo["Target"];
		Paired = dupeInfo["Paired"] is true;

		if ( Paired && IsValid( Target ) )
		{
			var tgt = (SodanObeliskEntity)Target!;
			tgt.Target = this;
			tgt.Paired = true;
		}

		SetNetworkedString( "pass", Password );

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_sod_obelisk", this );
		}

	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "sodan_obelisk", StarGate.CAP_GmodDuplicator, "Data" ) end

	// end

	public static void Register( GmodWorld w )
	{
		Gmod.Gmod.CreateConVar( "CAP_sod_obelisk_max", "4" ); // convars.lua {"Sodan Obelisk", "sod_obelisk", 4}
		duplicator.RegisterEntityModifier( "SodanTrDupeInfo", ( _, _, _ ) => { } );
		concommand.Add( "setobeliskpass", SetObeliskPassword );
		w.Register( "sodan_obelisk", () => new SodanObeliskEntity(), SodanObeliskEntity.SpawnFunction );
		w.Register( "sodan_obelisk#cl", () => new SodanObeliskCl() );

		// CLIENT: the vgui controls and the usermessage
		vgui.Register( "ObeliskPassButton", () => new ObeliskPassButton(), "Button" );
		vgui.Register( "ObeliskPassEntry", () => new ObeliskPassEntry(), "DFrame" );
		usermessage.Hook( "ObeliskShowPassWindow", SodanObeliskCl.ObeliskShowPassWindow );
	}
}

/// <summary>lua/entities/sodan_obelisk.lua, the <c>if CLIENT then</c> block.</summary>
public class SodanObeliskCl : Entity
{
	public string Category = "Stargate Carter Addon Pack";
	public string PrintName = "Sodan Obelisk";

	public SodanObeliskCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "entity_sodan_obelisk" );
		}
	}

	/// <summary>The client's ENT.ButtonPos: the PASS button is [7].</summary>
	public static readonly Dictionary<object, Vec3> ButtonPos = new()
	{
		[1] = new Vec3( 22.53, -3.98, 94.35 ),
		[2] = new Vec3( 22.53, 4.63, 94.35 ),
		[3] = new Vec3( 22.53, -3.98, 81.5 ),
		[4] = new Vec3( 22.53, 4.63, 81.5 ),
		[5] = new Vec3( 22.53, -3.98, 69.45 ),
		[6] = new Vec3( 22.53, 4.63, 69.45 ),
		[7] = new Vec3( 22.53, 4.63, 43.4 ),
	};

	public object? GetAimingButton( Entity p ) => SodanObeliskEntity.GetAimingButton( this, ButtonPos, p );

	public override void Draw()
	{
		DrawModel();

		var address = StarGateCfg.TrimExplode( GetNetworkedString( "ADDRESS" ), "," );
		var eye = WorldToLocal( LocalPlayer().GetEyeTrace().HitPos );
		var len = ( eye - new Vec3( 22.53, -3.98, 69.45 ) ).Length;

		if ( len <= 50 || address[0] != "" )
		{

			double restalpha = 0;
			if ( len <= 50 ) { restalpha = 100; }

			var ang = GetAngles();
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, -90 );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, 180 );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Forward, 90 );

			object? button = 0;
			button = GetAimingButton( LocalPlayer() );

			for ( var i = 1; i <= 7; i++ )
			{

				var pos = LocalToWorld( ButtonPos[i] );

				var alpha = restalpha;
				if ( address.Contains( i.ToString() ) || ( button is int b && b == i ) )
				{
					alpha = 200;
				}
				var a = new WireColor( 255, 255, 255, (int)alpha );

				var txt = i.ToString();
				if ( i == 7 ) { txt = "PASS"; }

				cam.Start3D2D( pos, ang, 0.1 );
				draw.SimpleText( txt, "DHD_font", 0, 0, a, 1, 1 );
				cam.End3D2D();

			}

		}

	}

	public static void ObeliskShowPassWindow( UserMessage um )
	{
		var Window = vgui.Create( "ObeliskPassEntry" );
		Window.SetKeyBoardInputEnabled( true );
		Window.SetMouseInputEnabled( true );
		Window.SetPos( ( ScrW() / 2 - 350 ) / 2, ScrH() / 2 - 75 );
		Window.SetVisible( true );
		var e = um.ReadEntity();
		if ( !IsValid( e ) ) return;
		( (ObeliskPassEntry)Window ).TextEntry.SetText( e!.GetNWString( "pass" ) );
	}
}

/// <summary>vgui.Register( "ObeliskPassButton", PANEL, "Button" ).</summary>
public class ObeliskPassButton : DButton
{
	public ObeliskPassButton()
	{
		DoClick = self =>
		{
			var panel2 = (ObeliskPassEntry)self.GetParent()!;
			LocalPlayer().ConCommand( "setobeliskpass " + panel2.TextEntry.GetValueString() );
			panel2.Remove();
		};
	}
}

/// <summary>vgui.Register( "ObeliskPassEntry", PANEL, "DFrame" ).</summary>
public class ObeliskPassEntry : DFrame
{
	public Panel Logo = null!, L1 = null!, Button = null!;
	public Panel TextEntry = null!;

	public override void Init()
	{
		SetSize( 500, 80 );
		SetName( "Password" );
		MakePopup();
		SetSizable( false );
		SetDraggable( false );
		SetTitle( "" );
		Logo = vgui.Create( "DImage", this );
		Logo.SetPos( 8, 10 );
		Logo.SetImage( "gui/cap_logo" );
		Logo.SetSize( 16, 16 );
		TextEntry = vgui.Create( "DTextEntry", this );
		TextEntry.SetText( "" );
		TextEntry.OnTextChanged = ( TextEntry ) =>
		{
			var pos = TextEntry.GetCaretPos();
			var len = TextEntry.GetValueString().Length;
			var letters = System.Text.RegularExpressions.Regex.Replace( TextEntry.GetValueString(), "[^1-6]", "" ).Select( c => c.ToString() ).ToList();
			var text = ""; // Wipe
			foreach ( var v in letters )
			{
				if ( !text.Contains( v ) )
				{
					text = text + v;
				}
			}
			TextEntry.SetText( text );
			TextEntry.SetCaretPos( (int)math.Clamp( pos - ( len - letters.Count ), 0, text.Length ) ); // Reset the caretpos!
		};

		L1 = vgui.Create( "DLabel", this );
		L1.SetText( SGLanguage.GetMessage( "sodan_obelisk_menu" ) );
		L1.SetFont( "OldDefaultSmall" );

		Button = vgui.Create( "ObeliskPassButton", this );
		Button.SetText( "OK" );

		Button.SetPos( 425, 39 );
		TextEntry.SetSize( 405, TextEntry.GetTall() );
		TextEntry.SetPos( 10, 40 );
		L1.SetPos( 30, 3 );
		L1.SetSize( 500, 30 );
	}

	public override bool PaintPanel( double w, double h )
	{
		draw.RoundedBox( 10, 0, 0, w, h, new WireColor( 16, 16, 16, 160 ) );
		return true;
	}
}
