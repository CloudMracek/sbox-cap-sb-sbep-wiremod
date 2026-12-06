using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Cap.Stargate;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.GateExtras;

/// <summary>lua/entities/destiny_console/shared.lua, lua/entities/destiny_console/init.lua (Madman07, assassin21): the Destiny console, SERVER block and the shared button table.</summary>
public class DestinyConsoleEntity : Entity
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ---- shared.lua ----
	// if (StarGate!=nil and StarGate.LifeSupportAndWire!=nil) then StarGate.LifeSupportAndWire(ENT); end
	// ENT.Type = "anim"; ENT.Base = "base_anim"
	public string PrintName = "Destiny Console";
	public string Author = "assassin21, aVoN, Madman07, Rafael De Jongh";
	public string Category = "Stargate Carter Addon Pack";
	public string WireDebugName = "Destiny Console";

	// list.Set("CAP.Entity", ENT.PrintName, ENT);

	public static readonly Dictionary<int, Vec3> ButtonPos = new()
	{
		[1] = new Vec3( 7.5, -38.4, 33.9 ),
		[2] = new Vec3( 6.1, -35.6, 33.9 ),
		[3] = new Vec3( 4.8, -32.9, 33.9 ),
		[4] = new Vec3( 3.5, -30.3, 33.9 ),
		[5] = new Vec3( 9.5, -37.8, 33.9 ),
		[6] = new Vec3( 8.1, -35.1, 33.9 ),
		[7] = new Vec3( 6.8, -32.4, 33.9 ),
		[8] = new Vec3( 5.4, -29.7, 33.9 ),

		[9] = new Vec3( 10.8, -35.3, 33.9 ), // A
		[10] = new Vec3( 8.7, -31.2, 33.9 ),
		[11] = new Vec3( -1.8, -21.7, 34.2 ),
		[12] = new Vec3( -0.5, -20.7, 34.2 ),

		[13] = new Vec3( -0.2, 27.6, 33.9 ), // S
		[14] = new Vec3( 2.6, 26.4, 33.9 ),
		[15] = new Vec3( 5.5, 25.2, 33.9 ),
		[16] = new Vec3( 8.3, 24.0, 33.9 ),

		[17] = new Vec3( 7.4, 32.8, 33.8 ), // DHD

		[18] = new Vec3( -7.8, -1.4, 43.7 ), // Settings
	};

	public int? GetAimingButton( Entity p ) => AimingButton( this, p );

	/// <summary>ENT:GetAimingButton(p) of shared.lua with the entity as an argument: the server's class and the client's mirror (<see cref="DestinyConsoleCl"/>) both run it.</summary>
	public static int? AimingButton( Entity e, Entity p )
	{
		var c = ButtonPos;
		var t = p.GetEyeTrace();
		var cv = e.WorldToLocal( t.HitPos );
		int? btn = null;
		double lastd = 5;
		foreach ( var k in c.Keys )
		{
			var da = ( cv - c[k] ).Length;
			if ( da < 2 )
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

	// ---- init.lua ----
	/*
		Destiny Console
		Copyright (C) 2010 Madman07
	*/

	// if (StarGate==nil or StarGate.CheckModule==nil or not StarGate.CheckModule("extra")) then return end   (GAP: see GateExtrasClasses.Register)

	// AddCSLuaFile("cl_init.lua"); AddCSLuaFile("shared.lua"); include("shared.lua");

	public Dictionary<string, string> Sounds = new()
	{
		["Butt1"] = "button/button_press1.wav",
		["Butt2"] = "button/button_press2.wav",
		["Butt3"] = "button/button_press3.wav",
		["Butt4"] = "button/button_press4.wav",
		["Alarm"] = "alarm/destiny_alarm.wav",
		["Siren"] = "alarm/destiny_siren.wav",
	};

	public string[] ButtModels =
	{
		"models/Iziraider/destiny_dhd/butt_1.mdl",
		"models/Iziraider/destiny_dhd/butt_2.mdl",
		"models/Iziraider/destiny_dhd/butt_3.mdl",
		"models/Iziraider/destiny_dhd/butt_4.mdl",
		"models/Iziraider/destiny_dhd/butt_5.mdl",
		"models/Iziraider/destiny_dhd/butt_6.mdl",
		"models/Iziraider/destiny_dhd/butt_7.mdl",
		"models/Iziraider/destiny_dhd/butt_8.mdl",

		"models/Iziraider/destiny_dhd/butt_A.mdl",
		"models/Iziraider/destiny_dhd/butt_B.mdl",

		"models/Iziraider/destiny_dhd/butt_s1.mdl",
		"models/Iziraider/destiny_dhd/butt_s2.mdl",

		"models/Iziraider/destiny_dhd/butt_k1.mdl",
		"models/Iziraider/destiny_dhd/butt_k2.mdl",
		"models/Iziraider/destiny_dhd/butt_k3.mdl",
		"models/Iziraider/destiny_dhd/butt_k4.mdl",

		"models/Iziraider/destiny_dhd/butt_dhd.mdl",
	};

	//-----------------------------------INIT----------------------------------

	// util.AddNetworkString("destiny_console");

	public double Range, DHDRange;
	public Dictionary<int, double> Toggle = new();
	public Dictionary<int, string> LetKey = new();
	public string ScreenTextA = "", ScreenTextB = "", ScreenTextC = "", ScreenTextD = "", ScreenTextE = "", ScreenTextF = "", ScreenTextG = "", ScreenTextH = "";
	public bool Light;
	public new bool Busy;
	public int WireDisplay;
	public Dictionary<int, Entity> Buttons = new();
	public Entity? Screen;
	public Entity? LockedGate;
	public bool HaveCore;
	public Entity? Core;
	public bool RT;
	public CSoundPatch? SNDAlarm, SNDAlarm2;

	public override void Initialize()
	{
		SetName( "Destiny Console" );
		SetModel( "models/Iziraider/destiny_dhd/body.mdl" );
		PhysicsInit( SOLID_VPHYSICS );
		SetMoveType( MOVETYPE_VPHYSICS );
		SetSolid( SOLID_VPHYSICS );
		SetUseType( SIMPLE_USE );
		Range = StarGateCfg.Get( "mobile_dhd", "range", 3000.0 );
		DHDRange = Range;
		SetNetworkedInt( "DHDRange", (int)DHDRange );

		CreateWireOutputs( "1", "2", "3", "4", "5", "6", "7", "8", "A", "B" );
		CreateWireInputs( "Alarm [NORMAL]", "A [NORMAL]", "B [NORMAL]", "C [NORMAL]", "D [NORMAL]", "E [NORMAL]", "F [NORMAL]", "G [NORMAL]", "H [NORMAL]",
			"Name A [STRING]", "Name B [STRING]", "Name C [STRING]", "Name D [STRING]", "Name E [STRING]", "Name F [STRING]", "Name G [STRING]", "Name H [STRING]" );

		Toggle = new() { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 0, [6] = 0, [7] = 0, [8] = 0 };

		LetKey = new() { [1] = "A", [2] = "B" };

		SetNetworkedString( "Buttons", string.Join( ",", Toggle.OrderBy( kv => kv.Key ).Select( kv => kv.Value.ToString( System.Globalization.CultureInfo.InvariantCulture ) ) ) );

		ScreenTextA = "ValueA";
		ScreenTextB = "ValueB";
		ScreenTextC = "ValueC";
		ScreenTextD = "ValueD";
		ScreenTextE = "ValueE";
		ScreenTextF = "ValueF";
		ScreenTextG = "ValueG";
		ScreenTextH = "ValueH";

		SetNetworkedString( "NameA", ScreenTextA );
		SetNetworkedString( "NameB", ScreenTextB );
		SetNetworkedString( "NameC", ScreenTextC );
		SetNetworkedString( "NameD", ScreenTextD );
		SetNetworkedString( "NameE", ScreenTextE );
		SetNetworkedString( "NameF", ScreenTextF );
		SetNetworkedString( "NameG", ScreenTextG );
		SetNetworkedString( "NameH", ScreenTextH );

		SetNetworkedInt( "ValueA", 0 );
		SetNetworkedInt( "ValueB", 0 );
		SetNetworkedInt( "ValueC", 0 );
		SetNetworkedInt( "ValueD", 0 );
		SetNetworkedInt( "ValueE", 0 );
		SetNetworkedInt( "ValueF", 0 );
		SetNetworkedInt( "ValueG", 0 );
		SetNetworkedInt( "ValueH", 0 );

		Light = false;
		Busy = false;
		WireDisplay = 1;

		SetNetworkedInt( "Wire", WireDisplay );
		SpawnButtons();
		SetNetworkedEntity( "Screen", Screen );
		LockedGate = null; // NULL
	}

	public void SpawnButtons()
	{
		Buttons = new();
		var pos = GetPos();
		var ang = GetAngles();
		for ( var i = 1; i <= ButtModels.Length; i++ )
		{
			var e = ents.Create( "prop_dynamic" );
			e.SetModel( ButtModels[i - 1] );
			e.SetParent( this );
			e.SetDerive( this ); // Derive Material/Color from "Parent"
			e.DrawShadow( false );
			e.SetAngles( ang );
			e.SetPos( pos );
			e.Spawn();
			e.Activate();
			Buttons[i] = e;
			e.SetDerive( this ); // Derive Material/Color from "Parent"
		}

		Screen = ents.Create( "prop_dynamic" );
		Screen.SetModel( "models/Iziraider/destiny_dhd/screen.mdl" );
		Screen.SetParent( this );
		Screen.DrawShadow( false );
		Screen.SetAngles( ang );
		Screen.SetPos( pos + new Vec3( 0, 0, 0.05 ) );
		Screen.Spawn();
		Screen.Activate();
		Screen.SetSkin( 0 );
	}

	//-----------------------------------SPAWN----------------------------------

	public static Entity? SpawnFunction( Entity ply, TraceRes tr )
	{
		if ( !tr.Hit ) return null;

		var PropLimit = GetConVar( "CAP_destcon_max" ).GetInt();
		if ( ply.GetCount( "CAP_destcon" ) + 1 > PropLimit )
		{
			ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dest_console\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
			return null;
		}

		var ang = SourceMath.VectorAngles( ply.GetAimVector() ); ang = new Ang( 0, Lua.Mod( ang.Y + 180, 360 ), 0 ); // ang.p = 0; ang.r = 0; ang.y = (ang.y+180) % 360;

		var ent = ents.Create( "destiny_console" );
		ent.SetAngles( ang );
		ent.SetPos( tr.HitPos + new Vec3( 0, 0, 5 ) );
		ent.Spawn();
		ent.Activate();
		ent.Owner = ply;

		var phys = ent.GetPhysicsObject();
		if ( phys != null && phys.IsValid() ) phys.EnableMotion( false );

		ply.AddCount( "CAPdestcon", ent ); // (sic: the Lua counts "CAPdestcon", the limit check above reads "CAP_destcon")
		return ent;
	}

	//-----------------------------------WIRE----------------------------------

	public override void Touch( Entity ent )
	{
		if ( !IsValid( LockedGate ) )
		{
			if ( ent.GetClass().Contains( "stargate" ) )
			{
				var gate = StarGate.FindGate( this, Range );
				if ( IsValid( gate ) && gate == ent && gate is StargateBase sg && !IsValid( sg.LockedDestC ) )
				{
					LockedGate = gate;
					SetNWEntity( "LockedGate", gate );
					sg.LockedDestC = this;
					sg.SetNWEntity( "LockedDestC", this );
					var ed = new EffectData();
					ed.SetEntity( this );
					util.Effect( "propspawn", ed, true, true );
				}
			}
		}
	}

	public override void OnRemove()
	{
		if ( IsValid( LockedGate ) && LockedGate is StargateBase sg )
		{
			sg.LockedDestC = null;
			sg.SetNWEntity( "LockedDestC", null );
		}
	}

	void SetScreenText( string variable, string value )
	{
		switch ( variable )
		{
			case "Name A": ScreenTextA = value; break;
			case "Name B": ScreenTextB = value; break;
			case "Name C": ScreenTextC = value; break;
			case "Name D": ScreenTextD = value; break;
			case "Name E": ScreenTextE = value; break;
			case "Name F": ScreenTextF = value; break;
			case "Name G": ScreenTextG = value; break;
			case "Name H": ScreenTextH = value; break;
		}
		SetNetworkedString( "Name" + variable.Substring( 5 ), value );
	}

	public override void TriggerInput( string variable, object? v )
	{
		if ( variable.StartsWith( "Name " ) ) SetScreenText( variable, v as string ?? "" );
		else if ( variable.Length == 1 && variable[0] >= 'A' && variable[0] <= 'H' ) SetNetworkedInt( "Value" + variable, (int)Convert.ToDouble( v ?? 0.0 ) );
		else if ( variable == "Alarm" )
		{
			var value = Convert.ToDouble( v ?? 0.0 );
			if ( value == 1 )
			{
				if ( SNDAlarm2 != null )
				{
					SNDAlarm2.Stop();
				}
				SNDAlarm = CreateSound( this, Sounds["Alarm"] );
				SNDAlarm!.Play();
				SNDAlarm.ChangeVolume( 100, 0.1 );
			}
			else if ( value > 1 )
			{
				if ( SNDAlarm != null )
				{
					SNDAlarm.Stop();
				}
				SNDAlarm2 = CreateSound( this, Sounds["Siren"] );
				SNDAlarm2!.Play();
				SNDAlarm2.ChangeVolume( 100, 0.1 );
			}
			else
			{
				if ( SNDAlarm != null )
				{
					SNDAlarm.Stop();
				}
				if ( SNDAlarm2 != null )
				{
					SNDAlarm2.Stop();
				}
			}
		}
	}

	//-----------------------------------USE----------------------------------

	public void FlashButton( int btn )
	{
		var button = Buttons[btn];
		button.SetSkin( 1 );
		timer.Create( EntIndex() + "Console_Btn" + btn, 0.5, 1, () =>
		{
			if ( IsValid( button ) )
			{
				button.SetSkin( 0 );
			}
		} );
	}

	string ScreenText( string v ) => v switch { "A" => ScreenTextA, "B" => ScreenTextB, "C" => ScreenTextC, "D" => ScreenTextD, "E" => ScreenTextE, "F" => ScreenTextF, "G" => ScreenTextG, _ => ScreenTextH };

	public override void Use( Entity? ply )
	{
		var button = GetAimingButton( ply! );
		if ( button != null && !Busy )
		{
			var btn = button.Value;
			if ( btn == 18 ) //settings
			{
				Busy = true;
				umsg.Start( "DestConsole", ply );
				umsg.Entity( this );
				var vars = new[] { "A", "B", "C", "D", "E", "F", "G", "H" };
				foreach ( var v in vars )
				{
					umsg.String( ScreenText( v ) );
				}
				umsg.End();
			}
			else if ( btn == 17 )
			{
				Busy = true;
				timer.Create( EntIndex() + "Busy", 0.5, 1, () => { Busy = false; } );
				EmitSound( Sounds["Butt1"], 100, math.random( 98, 102 ) );
				if ( HaveCore )
				{
					var shield = StarGate.FindShield( this );
					if ( IsValid( shield ) ) { shield!.Use( ply ); }
				}
				else
				{
					OpenMenu( ply );
				}
				FlashButton( btn );
			}
			else if ( btn > 12 && btn < 17 )
			{
				Busy = true;
				timer.Create( EntIndex() + "Busy", 0.5, 1, () => { Busy = false; } );

				EmitSound( Sounds["Butt3"], 100, math.random( 98, 102 ) );

				var (number, KinoEnt) = StarGate.FindKino( ply! );
				var kino = btn - 12 <= KinoEnt.Count ? KinoEnt[btn - 12 - 1] : null;
				if ( IsValid( kino ) ) UpdateRenderTarget( kino! );

				WireDisplay = 3;
				SetNetworkedInt( "Wire", WireDisplay );
				Screen!.SetSkin( 1 );
				FlashButton( btn );
			}
			else if ( btn > 8 && btn < 11 )
			{
				Busy = true;
				timer.Create( EntIndex() + "Busy", 0.5, 1, () => { Busy = false; } );

				EmitSound( Sounds["Butt4"], 100, math.random( 98, 102 ) );
				Wire_TriggerOutput( this, LetKey[btn - 8], 1 );
				FlashButton( btn );

				timer.Create( EntIndex() + "Console" + btn, 0.2, 1, () =>
				{
					Wire_TriggerOutput( this, LetKey[btn - 8], 0 );
				} );
			}
			else if ( btn > 10 && btn < 13 )
			{
				Busy = true;
				timer.Create( EntIndex() + "Busy", 0.5, 1, () => { Busy = false; } );

				EmitSound( Sounds["Butt3"], 100, math.random( 98, 102 ) );
				RT = false;
				WireDisplay = btn - 10;
				SetNetworkedInt( "Wire", WireDisplay );
				Screen!.SetSkin( 0 );
				FlashButton( btn );
			}
			else
			{
				Busy = true;
				timer.Create( EntIndex() + "Busy", 0.5, 1, () => { Busy = false; } );

				EmitSound( Sounds["Butt2"], 100, math.random( 98, 102 ) );
				Toggle[btn] = btn - Toggle[btn];
				if ( Toggle[btn] == 0 )
				{
					Wire_TriggerOutput( this, btn.ToString(), 0 );
					Buttons[btn].SetSkin( 0 );
				}
				else
				{
					Wire_TriggerOutput( this, btn.ToString(), 1 );
					Buttons[btn].SetSkin( 1 );
				}
			}

			var rand = math.Rand( 1, 4 );
			if ( rand == 1 ) EmitSound( Sounds["Butt1"], 100, math.random( 90, 110 ) );
			else if ( rand == 2 ) EmitSound( Sounds["Butt2"], 100, math.random( 90, 110 ) );
			else if ( rand == 3 ) EmitSound( Sounds["Butt3"], 100, math.random( 90, 110 ) );
			else if ( rand == 4 ) EmitSound( Sounds["Butt4"], 100, math.random( 90, 110 ) );

			SetNetworkedString( "Buttons", string.Join( ",", Toggle.OrderBy( kv => kv.Key ).Select( kv => kv.Value.ToString( System.Globalization.CultureInfo.InvariantCulture ) ) ) );
		}
	}

	//-----------------------------------OTHER CRAP----------------------------------

	/// <summary>net.Receive("destiny_console", ...)</summary>
	static void Receive( int length, Entity? player )
	{
		var self = net.ReadEntity() as DestinyConsoleEntity;
		if ( IsValid( self ) )
		{
			if ( util.tobool( net.ReadBit() ) )
			{
				var vars = new[] { "A", "B", "C", "D", "E", "F", "G", "H" };
				foreach ( var v in vars )
				{
					var val = net.ReadString();
					if ( val != "" )
					{
						self!.SetScreenText( "Name " + v, val );
					}
				}
			}
			self!.Busy = false;
		}
	}

	public override bool Think()
	{
		var ply = StarGate.FindPlayer( GetPos(), 400 );

		if ( ply )
		{
			if ( !Light )
			{
				Light = true;
				SetSkin( 1 );
				if ( HaveCore ) Core!.SetSkin( 1 );
				SetNetworkedInt( "Wire", WireDisplay );
			}
		}
		else
		{
			if ( Light )
			{
				Light = false;
				SetSkin( 0 );
				if ( HaveCore ) Core!.SetSkin( 0 );
				SetNetworkedInt( "Wire", 0 );
			}
		}

		NextThink( CurTime() + 0.5 );
		return true;
	}

	public void OpenMenu( Entity? p )
	{
		if ( !IsValid( p ) ) return;
		Entity? e;
		if ( IsValid( LockedGate ) )
		{
			e = LockedGate;
		}
		else
		{
			e = StarGate.FindGate( this, Range );
		}
		if ( !IsValid( e ) ) return;
		if ( hook.Call( "StarGate.Player.CanDialGate", p, e ) is false ) return; // GAMEMODE dropped (the shim's hook.Call has no gamemode argument)
		net.Start( "StarGate.VGUI.Menu" );
		net.WriteEntity( e );
		net.WriteInt( 2, 8 );
		net.WriteBit( true );
		net.Send( p );
	}

	//-----------------------------------DUPLICATOR----------------------------------

	public override void PreEntityCopy()
	{
		var dupeInfo = new Dictionary<string, object?>();

		//if self.HaveCore then return end // dupe it by clicking on apple core u dumb

		if ( IsValid( this ) )
		{
			dupeInfo["EntID"] = EntIndex();
		}

		if ( IsValid( LockedGate ) )
		{
			dupeInfo["LockedGate"] = LockedGate!.EntIndex();
		}

		dupeInfo["ScreenTextA"] = ScreenTextA;
		dupeInfo["ScreenTextB"] = ScreenTextB;
		dupeInfo["ScreenTextC"] = ScreenTextC;
		dupeInfo["ScreenTextD"] = ScreenTextD;
		dupeInfo["ScreenTextE"] = ScreenTextE;
		dupeInfo["ScreenTextF"] = ScreenTextF;
		dupeInfo["ScreenTextG"] = ScreenTextG;
		dupeInfo["ScreenTextH"] = ScreenTextH;

		duplicator.StoreEntityModifier( this, "DestConDupeInfo", dupeInfo );
		StarGate.WireRD.PreEntityCopy( this );
	}
	//duplicator.RegisterEntityModifier( "DestConDupeInfo" , function() end)

	public override void PostEntityPaste( Entity? ply, Entity Ent, object? CreatedEntities )
	{
		if ( StarGate.NotSpawnable( Ent.GetClass(), ply ) ) { Remove(); return; }
		var PropLimit = GetConVar( "CAP_destcon_max" ).GetInt();
		if ( IsValid( ply ) )
		{
			if ( ply!.GetCount( "CAP_destcon" ) + 1 > PropLimit )
			{
				ply.SendLua( "GAMEMODE:AddNotify(SGLanguage.GetMessage(\"entity_limit_dest_console\"), NOTIFY_ERROR, 5); surface.PlaySound( \"buttons/button2.wav\" )" );
				Remove();
				return;
			}
		}

		if ( Ent.EntityMods == null ) { Remove(); return; }

		var dupeInfo = Ent.EntityMods["DestConDupeInfo"] as Dictionary<string, object?>;
		if ( dupeInfo == null ) return; // the Lua errors on the nil table here

		// if dupeInfo.EntID then self.Entity = CreatedEntities[ dupeInfo.EntID ] end
		// (GAP: self.Entity is this entity itself in the shim, the paste hands it over already)

		var created = CreatedEntities as Dictionary<int, Entity>;
		if ( dupeInfo.TryGetValue( "LockedGate", out var lg ) && lg is int id && created != null && created.TryGetValue( id, out var cg ) && cg is StargateBase csg )
		{
			LockedGate = cg;
			SetNWEntity( "LockedGate", LockedGate );
			csg.LockedDestC = this;
			cg.SetNWEntity( "LockedDestC", this );
		}

		string S( string k ) => dupeInfo.TryGetValue( k, out var o ) ? (string)o! : "";
		ScreenTextA = S( "ScreenTextA" );
		ScreenTextB = S( "ScreenTextB" );
		ScreenTextC = S( "ScreenTextC" );
		ScreenTextD = S( "ScreenTextD" );
		ScreenTextE = S( "ScreenTextE" );
		ScreenTextF = S( "ScreenTextF" );
		ScreenTextG = S( "ScreenTextG" );
		ScreenTextH = S( "ScreenTextH" );

		SetNetworkedString( "NameA", S( "ScreenTextA" ) );
		SetNetworkedString( "NameB", S( "ScreenTextB" ) );
		SetNetworkedString( "NameC", S( "ScreenTextC" ) );
		SetNetworkedString( "NameD", S( "ScreenTextD" ) );
		SetNetworkedString( "NameE", S( "ScreenTextE" ) );
		SetNetworkedString( "NameF", S( "ScreenTextF" ) );
		SetNetworkedString( "NameG", S( "ScreenTextG" ) );
		SetNetworkedString( "NameH", S( "ScreenTextH" ) );

		if ( IsValid( ply ) )
		{
			Owner = ply;
			ply!.AddCount( "CAP_destcon", this );
		}

		StarGate.WireRD.PostEntityPaste( this, ply, Ent, CreatedEntities );
	}

	// if (StarGate and StarGate.CAP_GmodDuplicator) then duplicator.RegisterEntityClass( "destiny_console", StarGate.CAP_GmodDuplicator, "Data" ) end

	/// <summary>The file body at load: scripted_ents.Register of "destiny_console" and net.Receive.</summary>
	public static void Register( GmodWorld w )
	{
		w.Register( "destiny_console", () => new DestinyConsoleEntity(), DestinyConsoleEntity.SpawnFunction );
		net.Receive( "destiny_console", Receive );
	}
}
