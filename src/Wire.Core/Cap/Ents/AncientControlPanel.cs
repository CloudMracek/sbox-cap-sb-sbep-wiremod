using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>lua/entities/ancient_control_panel.lua (Ancient Console, Copyright (C) 2011 Madman07): the SERVER block.</summary>
public class AncientControlPanel : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Ancient Control Panel";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Ancient Control Panel";

	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	public bool AutomaticFrameAdvance = true;

	public bool Untouchable = true;

	// if SERVER then

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("entweapon")) then return end   (GAP: the modules are always on)

	// AddCSLuaFile();

	public Dictionary<string, string> Sounds = new()
	{
		["PressOne"] = Sound( "dakara/dakara_control_panel.wav" ),
		["PressFew"] = Sound( "dakara/dakara_control_panel2.wav" ),
	};

	/// <summary>ENT.Anims (1 based in the Lua: Anims[1] is "push1")</summary>
	public string[] Anims_ = new[]
	{
		"push1",
		"push2",
		"push3",
		"push4",
		"push5",
		"random",
		"reset",
		"crystalo",
		"crystalc",
	};

	public double CurrentOption;
	public bool OpenCrystal, Busy, AlreadyOpened, AnimRunning;
	public Entity? Player;
	public StargateBase? DialGate;
	public List<StargateBase>? IncomingGates;

	// -----------------------------------INIT----------------------------------

	public override void Initialize()
	{
		util.PrecacheModel( "models/Iziraider/dakara/console.mdl" );
		SetModel( "models/Iziraider/dakara/console.mdl" );

		SetName( "Ancient Control Console" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );

		CurrentOption = 0;

		OpenCrystal = false;
		Busy = false;
		AlreadyOpened = false;
		AnimRunning = false;
	}

	// -----------------------------------USE----------------------------------

	public override void Use( Entity? ply )
	{
		if ( !Busy )
		{
			umsg.Start( "AncientPanel", ply );
			umsg.Entity( this );
			umsg.End();
			Player = ply;
		}
	}

	// function ENT:StartTouch(ent) ... end   (commented out in the Lua, with ENT:ToggleCrystal)

	// -----------------------------------OTHER CRAP----------------------------------

	public int UpdateTransmitState() { return TRANSMIT_ALWAYS; }

	//########## Run the anim that's set in the arguements @RononDex
	public void Anim( string anim, double delay, bool nosound, string? sound )
	{
		timer.Create( anim + EntIndex(), delay, 1, () =>
		{
			if ( IsValid( this ) )
			{
				NextThink( CurTime() );
				if ( !nosound ) //Set false to allow sound
				{
					EmitSound( sound!, 100, math.random( 90, 110 ) ); //create sound as a string in the arguements
				}
				SetPlaybackRate( 1 );
				ResetSequence( LookupSequence( anim ) ); // play the sequence
			}
		} );
	}

	// The first "function ENT:Think()" of the Lua (the AnimRunning one) is overwritten by the second definition below and never runs:
	// function ENT:Think()
	// 	if self.AnimRunning then --run often only if doors are busy
	// 		self:NextThink(CurTime());
	// 		return true
	// 	end
	// end

	public override bool Think()
	{
		concommand.Add( "AP" + EntIndex(), ( ply, cmd, args ) =>
		{
			var power = tonumber( args[0] ) ?? 0;

			AnimRunning = true;

			Anim( Anims_[0], 0, false, Sounds["PressOne"] );
			Anim( Anims_[1], 1.5, false, Sounds["PressOne"] );
			Anim( Anims_[2], 3, false, Sounds["PressOne"] );
			Anim( Anims_[3], 4.5, false, Sounds["PressOne"] );
			Anim( Anims_[4], 6, false, Sounds["PressOne"] );

			Anim( Anims_[5], 7.5 + power / 2, false, Sounds["PressFew"] );
			Anim( Anims_[5], 11.5 + power / 2, false, Sounds["PressFew"] );
			Anim( Anims_[6], 17.5 + power / 2, false, Sounds["PressOne"] );

			timer.Create( "StopAnim" + EntIndex(), 20 + power / 2, 1, () => { AnimRunning = false; } );

			var dakara = FindDakara();
			if ( IsValid( dakara ) )
			{
				timer.Create( "PrepareDakara" + EntIndex(), 5 + power / 2, 1, () =>
				{
					if ( IsValid( dakara ) ) { dakara!.PrepareWeapon( power, tonumber( args[1] ) ?? 0, tonumber( args[2] ) ?? 0, tonumber( args[3] ) ?? 0, tonumber( args[4] ) ?? 0, tonumber( args[5] ) ?? 0 ); }
				} );

				timer.Create( "DialAllGates" + EntIndex(), power / 2, 1, () =>
				{
					if ( IsValid( this ) ) { DiallAllGates( dakara! ); }
				} );
			}
		} );
		return false;
	}

	public void DiallAllGates( DakaraBuildingEntity dakara )
	{
		DialGate = dakara.FindGate();
		if ( IsValid( DialGate ) )
		{
			IncomingGates = dakara.FindAllGate();
			DialGate!.Target = DialGate;

			DialGate.AbortDialling();
			foreach ( var v in IncomingGates ?? new List<StargateBase>() )
			{
				v.AbortDialling();
			}

			timer.Create( "DialFrom" + EntIndex(), 2, 1, () =>
			{
				var action = DialGate!.Sequence.New();
				action = DialGate.Sequence.Dial( false, true, false, false );
				action = action + DialGate.Sequence.OpenGate(); // OpenGate(true): the argument is not read
				DialGate.RunActions( action );
			} );

			timer.Create( "DialTo" + EntIndex(), 2.3, 1, () =>
			{
				foreach ( var v in IncomingGates ?? new List<StargateBase>() )
				{
					v.Outbound = true; // fix lighting up dhds
					var action = v.Sequence.New();
					action = v.Sequence.Dial( true, true, false, false );
					action = action + v.Sequence.OpenGate();
					v.RunActions( action );
				}
			} );

			timer.Create( "Autoclose" + EntIndex(), 15, 1, () =>
			{
				if ( IsValid( DialGate ) )
				{
					DialGate!.EmergencyShutdown(); // different methods or gates wont close, hope it will work
					DialGate.AbortDialling();
					DialGate.DeactivateStargate( true );
					foreach ( var v in IncomingGates ?? new List<StargateBase>() )
					{
						if ( IsValid( v ) )
						{
							v.EmergencyShutdown();
							v.AbortDialling();
							v.DeactivateStargate( true );
						}
					}
				}
			} );
		}
	}

	public DakaraBuildingEntity? FindDakara()
	{
		DakaraBuildingEntity? gate = null;
		double dist = 10000000;
		var pos = GetPos();
		foreach ( var v in ents.FindByClass( "dakara_building" ) )
		{
			var sg_dist = ( pos - v.GetPos() ).Length;
			if ( dist >= sg_dist )
			{
				dist = sg_dist;
				gate = v as DakaraBuildingEntity;
			}
		}
		return gate;
	}

	// end

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "ancient_control_panel", () => new AncientControlPanel() );
		w.Register( "ancient_control_panel#cl", () => new AncientControlPanelCl() );
		vgui.Register( "AncientEntry", AncientControlPanelCl.VGUIInit );
		usermessage.Hook( "AncientPanel", AncientControlPanelCl.AncientPanel );
	}
}

/// <summary>lua/entities/ancient_control_panel.lua, the <c>if CLIENT then</c> block.</summary>
public class AncientControlPanelCl : Entity
{
	public override string? Type => "anim";
	public string Base = "base_anim";
	public string PrintName = "Ancient Control Panel";
	public string Author = "Madman07";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Ancient Control Panel";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;
	public bool AutomaticFrameAdvance = true;
	public bool Untouchable = true;

	public AncientControlPanelCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			language.Add( "ancient_control_panel", SGLanguage.GetMessage( "ancient_control_panel" ) );
		}
	}

	public override void Draw()
	{
		DrawModel();
	}

	// local VGUI = {}
	// function VGUI:Init()
	public static void VGUIInit( Panel self )
	{
		var DermaPanel = vgui.Create( "DFrame" );
		DermaPanel.SetPos( ScrW() / 2 - 163.5, ScrH() / 2 - 227.5 );
		DermaPanel.SetSize( 400, 250 );
		DermaPanel.SetTitle( SGLanguage.GetMessage( "dakara_panel" ) );
		DermaPanel.SetVisible( true );
		DermaPanel.SetDraggable( false );
		DermaPanel.ShowCloseButton( true );
		DermaPanel.MakePopup();
		DermaPanel.Paint = () =>
		{
			surface.SetDrawColor( 80, 80, 80, 185 );
			surface.DrawRect( 0, 0, DermaPanel.GetWide(), DermaPanel.GetTall() );
		};

		var NumSliderThingy2 = vgui.Create( "DNumSlider", DermaPanel );
		NumSliderThingy2.SetPos( 25, 120 );
		NumSliderThingy2.SetSize( 360, 50 );
		NumSliderThingy2.SetText( SGLanguage.GetMessage( "dakara_power_d" ) );
		NumSliderThingy2.SetMin( -5 );
		NumSliderThingy2.SetMax( 5 );
		NumSliderThingy2.SetValue( 0 );
		NumSliderThingy2.SetDecimals( 2 );
		NumSliderThingy2.SetToolTip( SGLanguage.GetMessage( "dakara_power" ) );

		var CheckBoxThing1 = vgui.Create( "DCheckBoxLabel", DermaPanel );
		CheckBoxThing1.SetPos( 25, 30 );
		CheckBoxThing1.SetText( SGLanguage.GetMessage( "dakara_menu_01" ) );
		CheckBoxThing1.SetValue( 1 );
		CheckBoxThing1.SizeToContents();
		CheckBoxThing1.SetToolTip( SGLanguage.GetMessage( "dakara_menu_02" ) );
		var immunity = 0;

		var CheckBoxThing2 = vgui.Create( "DCheckBoxLabel", DermaPanel );
		CheckBoxThing2.SetPos( 25, 50 );
		CheckBoxThing2.SetText( SGLanguage.GetMessage( "dakara_menu_03" ) );
		CheckBoxThing2.SetValue( 0 );
		CheckBoxThing2.SizeToContents();
		CheckBoxThing2.SetToolTip( SGLanguage.GetMessage( "dakara_menu_04" ) );
		var phaseshifting = 0;

		var CheckBoxThing3 = vgui.Create( "DCheckBoxLabel", DermaPanel );
		CheckBoxThing3.SetPos( 25, 70 );
		CheckBoxThing3.SetText( SGLanguage.GetMessage( "dakara_menu_05" ) );
		CheckBoxThing3.SetValue( 0 );
		CheckBoxThing3.SizeToContents();
		CheckBoxThing3.SetToolTip( SGLanguage.GetMessage( "dakara_menu_06" ) );
		var drawbubble = 0;

		var CheckBoxThing4 = vgui.Create( "DCheckBoxLabel", DermaPanel );
		CheckBoxThing4.SetPos( 200, 30 );
		CheckBoxThing4.SetText( SGLanguage.GetMessage( "dakara_menu_07" ) );
		CheckBoxThing4.SetValue( 0 );
		CheckBoxThing4.SizeToContents();
		CheckBoxThing4.SetToolTip( SGLanguage.GetMessage( "dakara_menu_08" ) );
		var passing = 0;

		var CheckBoxThing5 = vgui.Create( "DCheckBoxLabel", DermaPanel );
		CheckBoxThing5.SetPos( 200, 50 );
		CheckBoxThing5.SetText( SGLanguage.GetMessage( "dakara_menu_09" ) );
		CheckBoxThing5.SetValue( 0 );
		CheckBoxThing5.SizeToContents();
		CheckBoxThing5.SetToolTip( SGLanguage.GetMessage( "dakara_menu_10" ) );
		var containment = 0;

		var MenuButtonClose = vgui.Create( "DButton" );
		MenuButtonClose.SetParent( DermaPanel );
		MenuButtonClose.SetText( SGLanguage.GetMessage( "dakara_menu_11" ) );
		MenuButtonClose.SetPos( 25, 180 );
		MenuButtonClose.SetSize( 75, 25 );
		MenuButtonClose.DoClick = _ =>
		{
			DermaPanel.Remove();
		};

		var MenuButtonCreate = vgui.Create( "DButton" );
		MenuButtonCreate.SetParent( DermaPanel );
		MenuButtonCreate.SetText( SGLanguage.GetMessage( "dakara_menu_12" ) );
		MenuButtonCreate.SetPos( 125, 180 );
		MenuButtonCreate.SetSize( 75, 25 );
		MenuButtonCreate.DoClick = _ =>
		{
			var d_ply = 0;
			var d_prp = 0;
			var d_veh = 0;
			var d_rep = 0;
			var d_npc = 0;

			var power = NumSliderThingy2.GetValue() + 5;
			if ( CheckBoxThing1.GetChecked() ) { d_ply = 1; }
			if ( CheckBoxThing2.GetChecked() ) { d_prp = 1; }
			if ( CheckBoxThing3.GetChecked() ) { d_veh = 1; }
			if ( CheckBoxThing4.GetChecked() ) { d_rep = 1; }
			if ( CheckBoxThing5.GetChecked() ) { d_npc = 1; }

			LocalPlayer().ConCommand( "AP" + e!.EntIndex() + " " + power + " " + d_ply + " " + d_prp + " " + d_veh + " " + d_rep + " " + d_npc );
			DermaPanel.Remove();
		};
	}
	// vgui.Register( "AncientEntry", VGUI )   -- AncientControlPanel.Register

	/// <summary>The global e of the Lua file (AncientPanel assigns it, the create button reads it).</summary>
	static Entity? e;

	public static void AncientPanel( UserMessage um )
	{
		var Window = vgui.Create( "AncientEntry" );
		Window.SetMouseInputEnabled( true );
		Window.SetVisible( true );
		e = um.ReadEntity();
		if ( !IsValid( e ) ) return;
	}
	// usermessage.Hook("AncientPanel", AncientPanel)   -- AncientControlPanel.Register
}
