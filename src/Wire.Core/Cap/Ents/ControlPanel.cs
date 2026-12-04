using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Ents;

/// <summary>The part of lua/entities/control_panel.lua both realms run (Control Panel, Copyright (C) 2012 by AlexALX): the ENT fields, ENT:ButtonPos and ENT:GetAimingButton.</summary>
public abstract class ControlPanelShared : Entity
{
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	public override string? Type => "anim";
	public string PrintName = "Control Panel";
	public string Author = "AlexALX";
	public string Contact = "";
	public string Purpose = "";
	public string Instructions = "Use this with wiremod.";
	public string Category = "Stargate";
	public bool Spawnable = false;
	public bool AdminSpawnable = false;

	public Dictionary<int, Vec3> ButtonPosGoauld = new()
	{
		[1] = new Vec3( 2.55, -3.3, 12.1 ),
		[2] = new Vec3( 2.55, 3.3, 12.1 ),
		[3] = new Vec3( 2.55, -3.3, 9.1 ),
		[4] = new Vec3( 2.55, 3.3, 9.1 ),
		[5] = new Vec3( 2.55, -3.3, 6.1 ),
		[6] = new Vec3( 2.55, 3.3, 6.1 ),
	};

	public Dictionary<int, Vec3> ButtonPosOri = new()
	{
		[1] = new Vec3( 1.40, -9.97, 3.31 ),
		[2] = new Vec3( 1.36, -8.98, 5.82 ),
		[3] = new Vec3( 1.38, -7.46, 7.76 ),
		[4] = new Vec3( 1.42, -5.17, 9.24 ),
		[5] = new Vec3( 1.46, -2.95, 10.12 ),
		[0] = new Vec3( 2.15, 0.09, 2.25 ),
	};

	public Dictionary<int, Vec3> ButtonPosAncient = new()
	{
		[1] = new Vec3( 1.53, -1.5, 19.38 ),
		[2] = new Vec3( 1.53, 1.5, 19.38 ),
		[3] = new Vec3( 1.53, 0, 15.68 ),
		[4] = new Vec3( 1.53, -1.5, 11.98 ),
		[5] = new Vec3( 1.53, 1.5, 11.98 ),
		[7] = new Vec3( 1.53, -2.5, 4.57 ),
		[8] = new Vec3( 1.53, 0, 4.57 ),
		[9] = new Vec3( 1.53, 2.5, 4.57 ),
		[6] = new Vec3( 1.53, 0, 8.28 ),
	};

	/// <summary>self.ButtonPosVal</summary>
	public Dictionary<int, Vec3>? ButtonPosVal;

	/// <summary>function ENT:ButtonPos(butt) (butt == nil returns the whole table, which is ButtonPosAll here)</summary>
	public Vec3? ButtonPos( int butt )
	{
		var t = ButtonPosAll();
		return t.TryGetValue( butt, out var v ) ? v : null;
	}

	public Dictionary<int, Vec3> ButtonPosAll()
	{
		if ( ButtonPosVal != null )
		{
			return ButtonPosVal;
		}
		if ( GetModel() == "models/zsdaniel/ori-ringpanel/panel.mdl" )
		{
			ButtonPosVal = ButtonPosOri;
			return ButtonPosVal;
		}
		else if ( GetModel() == "models/madman07/ring_panel/ancient_panel.mdl" )
		{
			ButtonPosVal = ButtonPosAncient;
			return ButtonPosVal;
		}
		ButtonPosVal = ButtonPosGoauld;
		return ButtonPosVal;
	}

	/// <summary>function ENT:GetAimingButton(p)</summary>
	public int? GetAimingButton( Entity p )
	{
		var e = this;
		var c = e.ButtonPosAll();
		var t = p.GetEyeTrace();
		var cv = WorldToLocal( t.HitPos );
		int? btn = null;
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
}

/// <summary>lua/entities/control_panel.lua, the <c>if SERVER then</c> block.</summary>
public class ControlPanel : ControlPanelShared
{
	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: the module is always there)

	// AddCSLuaFile()

	public Dictionary<int, string> SoundsGoauld = new()
	{
		[1] = Sound( "button/ring_button1.mp3" ),
		[2] = Sound( "button/ring_button2.mp3" ),
	};

	public Dictionary<int, string> SoundsAncient = new()
	{
		[1] = Sound( "button/ancient_button1.wav" ),
		[2] = Sound( "button/ancient_button2.wav" ),
	};

	public bool CantDial, Snd;
	public Dictionary<int, string> Sounds = new();
	public int[] Buttons = Array.Empty<int>();
	public int SkinOff;

	public override void Initialize()
	{
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		SetNetworkedString( "ADDRESS", "" );
		SetNetworkedBool( "Draw", true );

		CantDial = false;
		Snd = false;
		CreateWireInputs( "Press Button", "Valid", "NoDraw" );
		if ( GetModel() == "models/zsdaniel/ori-ringpanel/panel.mdl" )
		{
			Sounds = SoundsAncient;
			Buttons = new[] { 1, 2, 3, 4, 5, 0 };
			SkinOff = 8;
			CreateWireOutputs( "1", "2", "3", "4", "5", "0", "Button Pressed", "Panel Pressed" );
		}
		else if ( GetModel() == "models/madman07/ring_panel/ancient_panel.mdl" )
		{
			Sounds = SoundsAncient;
			Buttons = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
			SkinOff = 10;
			CreateWireOutputs( "1", "2", "3", "4", "5", "6", "7", "8", "9", "Button Pressed", "Panel Pressed" );
		}
		else
		{
			Sounds = SoundsGoauld;
			Buttons = new[] { 1, 2, 3, 4, 5, 6 };
			SkinOff = 7;
			CreateWireOutputs( "1", "2", "3", "4", "5", "6", "Button Pressed", "Panel Pressed" );
		}
		SetWire( "Button Pressed", -1 );
	}

	public override void Use( Entity? ply )
	{
		if ( IsValid( ply ) && ply!.IsPlayer() )
		{
			if ( !CantDial )
			{
				var button = GetAimingButton( ply );
				if ( button != null ) PressButton( button.Value );
				else
				{
					SetWire( "Panel Pressed", true );
					timer.Simple( 0.25, () => { if ( IsValid( this ) ) SetWire( "Panel Pressed", false ); } );
				}
			}
		}
	}

	public void PressButton( double button )
	{
		if ( !Buttons.Any( b => b == button ) || CantDial ) return;

		CantDial = true;
		SetNetworkedString( "ADDRESS", tostring( button ) );

		SetWire( tostring( button ), 1 );
		SetWire( "Button Pressed", button );
		var delay = 0.25;
		if ( GetWire( "Valid", 0 ) > 0 )
		{
			Snd = true;
			delay = 0.5;
		}
		else
		{
			Snd = false;
		}
		if ( SkinOff == 8 && Snd )
		{
			Fire( "skin", 7 );
		}
		else
		{
			if ( button == 0 )
			{
				Fire( "skin", 6 );
			}
			else
			{
				Fire( "skin", button );
			}
		}
		timer.Create( EntIndex() + "Skin", delay, 1, () =>
		{
			if ( IsValid( this ) )
			{
				Fire( "skin", SkinOff );
				CantDial = false;
				SetNetworkedString( "ADDRESS", "" );
				SetWire( tostring( button ), 0 );
				SetWire( "Button Pressed", -1 );
			}
		} );
		if ( Snd )
		{
			EmitSound( Sounds[1] );
		}
		else
		{
			EmitSound( Sounds[2] );
		}
	}

	public override void TriggerInput( string name, object? value )
	{
		var v = Convert.ToDouble( value ?? 0 );
		if ( name == "Press Button" )
		{
			if ( v > 0 )
			{
				PressButton( v );
			}
			else if ( v < 0 )
			{
				PressButton( 0 );
			}
		}
		else if ( name == "NoDraw" )
		{
			if ( v > 0 )
			{
				SetNetworkedBool( "Draw", false );
			}
			else
			{
				SetNWBool( "Draw", true );
			}
		}
	}

	public static void Register( GmodWorld w )
	{
		w.Enter();
		w.Register( "control_panel", () => new ControlPanel() );
		w.Register( "control_panel#cl", () => new ControlPanelCl() );
	}
}

/// <summary>lua/entities/control_panel.lua, the <c>if CLIENT then</c> block.</summary>
public class ControlPanelCl : ControlPanelShared
{
	// ENT.RenderGroup = RENDERGROUP_OPAQUE (GAP: RenderGroup is not modelled)

	public Vec3 MiddleGoauld = new( 2.55, 0, 12.1 );
	public Vec3 MiddleOri = new( 2.15, 0.09, 2.25 );
	public Vec3 MiddleAncient = new( 1.53, 0, 11.98 );

	/// <summary>self.MiddleVal</summary>
	public Vec3? MiddleVal;

	public Vec3 Middle()
	{
		if ( MiddleVal != null ) return MiddleVal.Value;
		if ( GetModel() == "models/zsdaniel/ori-ringpanel/panel.mdl" )
		{
			MiddleVal = MiddleOri;
			return MiddleVal.Value;
		}
		else if ( GetModel() == "models/madman07/ring_panel/ancient_panel.mdl" )
		{
			MiddleVal = MiddleAncient;
			return MiddleVal.Value;
		}
		MiddleVal = MiddleGoauld;
		return MiddleVal.Value;
	}

	public override void Draw()
	{
		DrawModel();
		if ( !GetNetworkedBool( "Draw", true ) ) return;
		var address = GetNWString( "ADDRESS", "" );
		var eye = WorldToLocal( LocalPlayer().GetEyeTrace().HitPos );
		var len = ( eye - Middle() ).Length;

		if ( len <= 20 || address != "" )
		{
			double restalpha = 0;
			if ( len <= 20 ) restalpha = 50;

			var ang = GetAngles();
			ang = ang.RotateAroundAxis( ang.Up(), -90 );
			ang = ang.RotateAroundAxis( ang.Up(), 180 );
			ang = ang.RotateAroundAxis( ang.Forward(), 90 );

			int? button = null;
			button = GetAimingButton( LocalPlayer() );
			var btns = ButtonPosAll();
			foreach ( var (k, v) in btns )
			{
				var pos = LocalToWorld( v );

				var alpha = restalpha;
				if ( address == tostring( k ) || button == k )
				{
					alpha = 200;
				}
				var a = new WireColor( 255, 255, 255, (int)alpha );

				var txt = tostring( k );

				cam.Start3D2D( pos, ang, 0.1 );
				draw.SimpleText( txt, "OldDefaultSmall", 0, 0, a, 1, 1 );
				cam.End3D2D();
			}
		}
	}
}
