using System;
using System.Collections.Generic;
using Wire.Cap.Stargate;
using Wire.Entities;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.SgcMonitor;

using Matrix = Wire.Gmod.Matrix;
using RenderTarget = Wire.Gmod.RenderTarget;

/// <summary>lua/entities/sgc_monitor/cl_init.lua: the CLIENT half of the SGC computer monitor, registered as "sgc_monitor#cl". The screens are in <see cref="SgcMonitorBase"/>.</summary>
public class SgcMonitorCl : SgcMonitorBase
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// include("shared.lua")

	//Lite lib from Wiremod GPU

	/// <summary>ENT.material: one material on the class table, so shared by every monitor.</summary>
	public static readonly MaterialRef material = CreateMaterial( "4:3DialComp", "UnlitGeneric", new Dictionary<string, object?>
	{
		["$vertexcolor"] = 1.0,
		["$vertexalpha"] = 0.0,
		["$nolod"] = 1.0,
	} );
	/*
	local mat_pngrt = CreateMaterial("PngRT", "UnlitGeneric", {
		["$basetexture"] = "", ["$ignorez"] = 1,
		["$vertexcolor"] = 1, ["$vertexalpha"] = 1,
		["$nolod"] = 1,
	})
	function draw.PngToRT(tex)
		local m_type = type(tex)
		tex = tex:GetTexture("$basetexture")
		mat_pngrt:SetTexture("$basetexture", tex)
		return mat_pngrt
	end*/

	public int XRes, YRes;
	public Vec3 SPos;
	public Ang SAng;
	public double SScale;
	public RenderTarget? RT;

	public void ScreenInit( int x, int y, Vec3 pos, Ang ang, double scale )
	{
		XRes = x;
		YRes = y;
		SPos = pos;
		SAng = ang;
		SScale = scale;
		//self.RT = GetRenderTarget("SGC_Mon"..math.random(1,1000), self.XRes, self.YRes)
		//self.material:SetTexture("$basetexture", self.RT)
	}
	public void ScreenChange( Vec3 pos, Ang ang, double scale )
	{
		SPos = pos;
		SAng = ang;
		SScale = scale;
	}

	public void DrawRT( double x, double y, double w, double h, double s )
	{
		// if not self.Screen then return end: ENT:Screen is always defined below
		render.PushRenderTarget( RT, 0, 0, 512, 512 ); // 512 or self.XRes, 512 or self.YRes
		render.Clear( 0, 0, 0, 0 );
		cam.Start2D();
		try
		{
			Screen(); // pcall(self.Screen,self)
		}
		catch ( Exception err )
		{
			surface.SetAlphaMultiplier( 1 );
			ErrorNoHalt( err.Message + "\n" );
		}
		cam.End2D();
		render.PopRenderTarget();
	}

	public void DrawScreen( double x, double y, double w, double h, double s )
	{
		// if not self.Screen then return end: ENT:Screen is always defined below
		material.SetTexture( "$basetexture", RT! );
		cam.Start3D2D( LocalToWorld( SPos ), LocalToWorldAngles( SAng ), SScale );
		surface.SetDrawColor( 0, 0, 0, 255 );
		surface.DrawRect( x, y, w, h );
		render.ClearStencil();
		render.SetStencilEnable( true );
		render.SetStencilTestMask( 1 ); render.SetStencilWriteMask( 1 ); render.SetStencilReferenceValue( 1 );
		render.SetStencilPassOperation( STENCIL_REPLACE );
		render.SetStencilFailOperation( STENCIL_KEEP );
		render.SetStencilZFailOperation( STENCIL_KEEP );
		render.SetStencilCompareFunction( STENCIL_ALWAYS );
		surface.SetDrawColor( 0, 0, 0, 255 );
		surface.DrawRect( x, y, w, h );
		render.SetStencilCompareFunction( STENCIL_EQUAL );
		surface.SetDrawColor( 255, 255, 255, 255 );
		surface.SetMaterial( material );
		double w2 = XRes, h2 = YRes; // local w,h = self.XRes,self.YRes
		surface.DrawTexturedRectRotated( ( w2 + ( 512 - w2 ) ) / 2, ( h2 + ( 512 - h2 ) ) / 2, 512 * s, 512 * s, 0 );
		render.SetStencilEnable( false );
		render.SetStencilTestMask( 0 ); render.SetStencilWriteMask( 0 ); render.SetStencilReferenceValue( 0 );
		cam.End3D2D();
	}

	// -------------------------------------

	static Dictionary<string, object?> Font( string font, int size, int weight, bool antialias ) => new() { ["font"] = font, ["size"] = (double)size, ["weight"] = (double)weight, ["antialias"] = antialias, ["additive"] = false };

	static readonly int Select = surface.GetTextureID( "glebqip/select" );
	static readonly int EnergyStar = surface.GetTextureID( "glebqip/energystar" );
	static readonly int SGC = surface.GetTextureID( "glebqip/sgc" );

	static readonly int SelfDestructCode = surface.GetTextureID( "glebqip/active_screen_1/sd_code" );
	static readonly int SelfDestructStandby = surface.GetTextureID( "glebqip/active_screen_1/sd_standby" );

	/// <summary>RT_SGC_Mon = RT_SGC_Mon or GetRTManager("SGC_Mon", 512, 512, 100)</summary>
	public static RT_Manager? RT_SGC_Mon;

	static SgcMonitorCl()
	{
		surface.CreateFont( "SGC_SG1", Font( "Stargate Address Glyphs Concept", 35, 400, true ) );
		surface.CreateFont( "SGC_ABS", Font( "Stargate Address Glyphs Concept", 19, 400, true ) );
		surface.CreateFont( "SGC_ABS1", Font( "Stargate Address Glyphs Concept", 15, 400, true ) );

		surface.CreateFont( "SGC_Symb", Font( "Stargate Address Glyphs Concept", 90, 400, true ) );
		surface.CreateFont( "Marlett_9", Font( "Marlett", 9, 800, true ) );
		surface.CreateFont( "Marlett_10", Font( "Marlett", 10, 800, true ) );
		surface.CreateFont( "Marlett_11", Font( "Marlett", 11, 800, true ) );
		surface.CreateFont( "Marlett_12", Font( "Marlett", 12, 800, true ) );
		surface.CreateFont( "Marlett_15", Font( "Marlett", 15, 800, true ) );
		surface.CreateFont( "Marlett_16", Font( "Marlett", 16, 800, true ) );
		surface.CreateFont( "Marlett_18", Font( "Marlett", 18, 800, true ) );
		surface.CreateFont( "Marlett_21", Font( "Marlett", 21, 800, true ) );
		surface.CreateFont( "Marlett_22", Font( "Marlett", 22, 800, true ) );
		surface.CreateFont( "Marlett_25", Font( "Marlett", 25, 800, true ) );
		surface.CreateFont( "Marlett_27", Font( "Marlett", 27, 800, true ) );
		surface.CreateFont( "Marlett_29", Font( "Marlett", 29, 800, true ) );
		surface.CreateFont( "Marlett_35", Font( "Marlett", 35, 800, true ) );
		surface.CreateFont( "Marlett_40", Font( "Marlett", 40, 800, true ) );
		surface.CreateFont( "Marlett_45", Font( "Marlett", 45, 800, true ) );
		surface.CreateFont( "Marlett_50", Font( "Marlett", 50, 800, true ) );
		surface.CreateFont( "Marlett_61", Font( "Marlett", 61, 800, true ) );
		surface.CreateFont( "Marlett_Open", Font( "Marlett", 46, 800, true ) );
		surface.CreateFont( "Marlett_Err", Font( "Marlett", 19, 800, true ) );
		surface.CreateFont( "Marlett_Error", Font( "Marlett", 56, 800, true ) );
		surface.CreateFont( "NOSignal", Font( "Arial Black", 30, 800, false ) );

		RT_SGC_Mon ??= RT_Manager.GetRTManager( "SGC_Mon", 512, 512, 100 );
	}

	// ENT.Category / ENT.PrintName
	public SgcMonitorCl()
	{
		if ( SGLanguage.GetMessage != null )
		{
			Category = SGLanguage.GetMessage( "entity_main_cat" );
			PrintName = SGLanguage.GetMessage( "sgc_computer" );
		}
	}

	/// <summary>ENT.CusModelRS: model to {RS, PFixX, PFixZ}.</summary>
	public readonly Dictionary<string, double[]> CusModelRS = new()
	{
		["models/blacknecro/tv_plasma_4_3.mdl"] = new[] { 0.11 },
		["models/cheeze/pcb/pcb5.mdl"] = new[] { 0.078, -0.25 },
		["models/cheeze/pcb/pcb6.mdl"] = new[] { 0.117, -0.35 },
		["models/cheeze/pcb/pcb8.mdl"] = new[] { 0.156, -0.45 },
		["models/props/cs_assault/billboard.mdl"] = new[] { 0.28, -0.7 },
		["models/props/cs_militia/reload_bullet_tray.mdl"] = new[] { 0.0121 },
		["models/props/cs_office/computer_monitor.mdl"] = new[] { 0.041 },
		["models/props/cs_office/tv_plasma.mdl"] = new[] { 0.08, -0.15 },
		["models/props_lab/monitor01b.mdl"] = new[] { 0.0182, 0, -0.25 },
	};

	public WireColor MainColor, ChevBoxesColor, SecondColor;
	public double NoSignalXDir, NoSignalYDir, NoSignalX, NoSignalY;
	public CSoundPatch? IDCSound, ScrollSND;
	public bool Scrolling;

	public override void Initialize()
	{
		RT = RT_SGC_Mon!.GetRT();
		LoadScreens();

		WireMonitor? monitor = null;
		// if WireGPU_Monitors then
		monitor = WireMonitors.Get( GetModel() );
		var model = GetModel().Replace( "//", "/" ); // wtf? why sometiems with two slashes
		if ( monitor != null && model != "models/props_lab/monitor01a.mdl" )
		{
			CusModelRS.TryGetValue( model, out var CusData );
			CusData ??= Array.Empty<double>();
			var RS = CusData.Length > 0 ? CusData[0] : monitor.RS;
			var PFixX = CusData.Length > 1 ? CusData[1] : 0;
			var PFixZ = CusData.Length > 2 ? CusData[2] : 0;
			ScreenInit( 512, 384, monitor.Offset + monitor.Rot.Forward() * ( -512.0 / 2 * RS ) + monitor.Rot.Right() * ( -384.0 / 2 * RS ) + monitor.Rot.Right() * PFixX + monitor.Rot.Up() * PFixZ, monitor.Rot, RS );
		}
		else
		{
			ScreenInit( 512, 384, new Vec3( 11.75, -512.0 / 2 * 0.04, 384.0 / 2 * 0.04 + 3.9 ), new Ang( 0, 90, 85.5 ), 0.04 );
		}
		/*
		--Colors:Movie
		self.MainColor = Color(30, 120, 240)
		self.ChevBoxesColor = self.MainColor
		self.SecondColor = Color(229, 238, 179)
		--Colors:First series
		self.MainColor = Color(40, 167, 240)
		self.ChevBoxesColor = self.MainColor
		self.SecondColor = Color(200, 200, 200)
		*/
		//Colors:
		MainColor = new WireColor( 30, 180, 200 );
		ChevBoxesColor = MainColor;
		SecondColor = new WireColor( 200, 200, 182 );
		//self.SecondColor = Color(208, 208, 144)

		NoSignalXDir = 1;
		NoSignalYDir = 1;
		NoSignalX = 0;
		NoSignalY = 0;
		IDCSound = CreateSound( this, "glebqip/idc_loop.wav" );
		IDCSound!.SetSoundLevel( 55 );
		ScrollSND = CreateSound( this, "glebqip/scroll.wav" );
		ScrollSND!.SetSoundLevel( 55 );
		Scrolling = false;
	}

	/// <summary>self.HookBinds: hook name to name to func.</summary>
	public Dictionary<string, Dictionary<string, Action<Entity, string, object?, object?>>>? HookBinds;

	public void SolveHook( string name, object? old, object? @new )
	{
		if ( HookBinds == null || !HookBinds.TryGetValue( name, out var list ) ) return;
		foreach ( var func in new List<Action<Entity, string, object?, object?>>( list.Values ) )
		{
			func( this, name, old, @new );
		}
	}

	public override void BindNW2Hook( string hookname, string name, Action<Entity, string, object?, object?> func )
	{
		HookBinds ??= new();
		if ( !HookBinds.ContainsKey( hookname ) )
		{
			SetNWVarProxy( hookname, ( self, n, old, @new ) => ( (SgcMonitorCl)self ).SolveHook( n, old, @new ) ); // self:SetNWVarProxy(hookname,self.SolveHook)
			HookBinds[hookname] = new(); //create table with funcs
		}
		//table.insert(self.HookBinds[hookname],func)
		HookBinds[hookname][name] = func;
	}

	public bool CanRender;

	public override void Draw()
	{
		DrawModel();
		DrawScreen( 0, -10, 512, 410, 0.96 );
		CanRender = true;
		// return true
	}

	//hi garrysmod.com, i am so lazy: draw.OutlinedBox is SgcDraw.OutlinedBox (ShimSgcMonitor.cs)
	static (double, double) AnimFromToXY( double srcx, double srcy, double targetx, double targety, double state )
	{
		return (Lerp( state, srcx, targetx ), Lerp( state, srcy, targety ));
	}

	public double? SDOpTimer, SDClTimer, SDEnTimer, SDStTimer;
	public double? StartTime, StartTime2;
	public int? CurrScreen, ColorType;
	public bool DSound;
	public double? DestructTime;
	Matrix mat = new(); // mat = Matrix() (a global in the Lua)

	/// <summary>#self.Screens: the border of the sparse table.</summary>
	int ScreensLen()
	{
		var n = 0;
		while ( Screens.ContainsKey( n + 1 ) ) n++;
		return n;
	}

	public new void Screen()
	{
		if ( !GetNW2Bool( "On", false ) ) return;
		if ( !GetNW2Bool( "ServerConnected", false ) || !IsValid( Server ) )
		{
			NoSignalX = NoSignalX + 30 * FrameTime() * NoSignalXDir;
			if ( NoSignalX + 210 > 512 ) NoSignalXDir = -1; else if ( NoSignalX < 0 ) NoSignalXDir = 1;
			NoSignalY = NoSignalY + 30 * FrameTime() * NoSignalYDir;
			if ( NoSignalY + 130 > 384 ) NoSignalYDir = -1; else if ( NoSignalY < 0 ) NoSignalYDir = 1;

			var x = NoSignalX; var y = NoSignalY;
			//self.NoSignalX = self.NoSignalX + 10*FrameTime()
			surface.SetDrawColor( 200, 200, 220 );
			surface.DrawRect( x + 0, y + 0, 210, 30 );
			draw.SimpleText( "NO SIGNAL", "NOSignal", x + 105, y + 15, new WireColor( 0, 0, 0 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			for ( var i = 0; i <= 2; i++ )
			{
				surface.SetDrawColor( i == 0 ? 255 : 0, i == 1 ? 255 : 0, i == 2 ? 255 : 0 );
				surface.DrawRect( x + 70 * i, y + 30, 70, 100 );
			}
			//draw.SimpleText("POST PLACEHOLDER", "Marlett_21", 0,0, color, TEXT_ALIGN_LEFT, TEXT_ALIGN_TOP)
		}
		else if ( GetNW2Int( "CurrScreen", 0 ) > 0 )
		{
			Screens[GetNW2Int( "CurrScreen", 0 )].Draw( MainColor, SecondColor, ChevBoxesColor );
			surface.SetAlphaMultiplier( 1 );
			var code = GetNW2String( "SDCode", "" );
			if ( GetNW2Int( "CurrScreen", 0 ) != 7 && Server!.GetNW2Bool( "SelfDestruct", false ) && CurTime() % 1 > 0.5 )
			{
				surface.SetDrawColor( 255, 255, 255 );
				surface.DrawRect( 46, 106, 420, 172 );
				surface.SetDrawColor( 200, 40, 40 );
				surface.DrawRect( 52, 112, 408, 160 );
				surface.SetDrawColor( 45, 165, 235 );
				surface.DrawRect( 58, 118, 396, 148 );
				draw.SimpleText( "DESTRUCT", "Marlett_61", 256, 165, new WireColor( 200, 40, 40 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( "SEQUENCE ACTIVATED", "Marlett_35", 256, 212, new WireColor( 200, 40, 40 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				draw.SimpleText( "CODE 2165132146", "Marlett_21", 256, 236, new WireColor( 200, 40, 40 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
			}

			if ( SDOpTimer != null || SDClTimer != null && CurTime() - SDClTimer.Value <= 0.17 )
			{
				mat = new Matrix();
				double anim;
				if ( SDOpTimer != null )
				{
					anim = 1 - math.Clamp( ( CurTime() - SDOpTimer.Value ) * 6, 0, 1 );
				}
				else
				{
					anim = math.Clamp( ( CurTime() - SDClTimer!.Value ) * 6, 0, 1 );
				}
				var (x, y) = AnimFromToXY( 256, 166, 556, 466, anim );
				double? sd2t = SDEnTimer != null ? CurTime() - SDEnTimer.Value : null;
				mat.Translate( new Vec3( x, y, 0 ) );
				mat.Scale( new Vec3( 1 - anim, 1 - anim, 1 - anim ) );
				mat.Translate( new Vec3( 0, 0, 0 ) );
				var color = new WireColor( 200, 200, 182 );
				if ( GetNW2Int( "SDState", 0 ) == -2 )
				{
					color = new WireColor( 114, 55, 37, 255 );
				}
				cam.PushModelMatrix( mat );
				surface.SetDrawColor( 0, 0, 0 );
				surface.DrawRect( -163, -70, 327, 140 );
				for ( var i = 1; i <= code.Length; i++ )
				{
					draw.SimpleText( "X", "Marlett_35", -143 + i * 32, -32, color, TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				}
				surface.SetDrawColor( color );
				if ( sd2t != null && sd2t < 0.20 )
				{
					var anim2 = sd2t.Value * 5;
					surface.DrawRect( -127, -50, 256 * anim2, 36 );
				}
				else if ( sd2t != null && sd2t < 0.60 && sd2t.Value % 0.2 > 0.1 )
				{
					surface.DrawRect( -127, -50, 256, 36 );
				}
				else if ( GetNW2Int( "SDState", 0 ) == -2 )
				{
					surface.DrawRect( -127, -50, 256, 36 );
					draw.SimpleText( "Entered code is not valid", "Marlett_21", -143, 45, new WireColor( 200, 100, 100 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );

				}
				surface.SetDrawColor( MainColor );
				surface.SetTexture( SelfDestructCode );
				surface.DrawTexturedRectRotated( 0, 0, 512, 256, 0 );
				cam.PopModelMatrix();
			}
			if ( SDStTimer != null )
			{
				mat = new Matrix();
				double anim = 0;
				anim = 1 - math.Clamp( ( CurTime() - SDStTimer.Value ) * 6, 0, 1 );
				var (x, y) = AnimFromToXY( 256, 166, 556, 466, anim );
				mat.Translate( new Vec3( x, y, 0 ) );
				mat.Scale( new Vec3( 1 - anim, 1 - anim, 1 - anim ) );
				mat.Translate( new Vec3( 0, 0, 0 ) );
				cam.PushModelMatrix( mat );
				surface.SetDrawColor( 0, 0, 0 );
				surface.DrawRect( -163, -70, 327, 140 );
				surface.SetDrawColor( new WireColor( 114, 55, 37, 255 ) );
				surface.SetTexture( SelfDestructStandby );
				surface.DrawTexturedRectRotated( 0, 0, 512, 256, 0 );
				draw.SimpleText( GetNW2String( "SDName", "" ), "Marlett_22", 0, -23, new WireColor( 114, 55, 37, 255 ), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER );
				cam.PopModelMatrix();
			}

			var menu = GetNW2Int( "MenuChoosed", 0 );
			var scroll = GetNW2Int( "MenuScroll", 0 );
			if ( menu > 0 )
			{
				surface.SetDrawColor( 0, 0, 0 );
				surface.DrawRect( 292, 168, 9, 79 );
				surface.SetDrawColor( MainColor );
				double maxscroll = Math.Max( 0, ScreensLen() - 8 );
				var scrollsize = Math.Floor( 75 / ( maxscroll + 1 ) );
				surface.DrawRect( 293, 171 + ( 75 - scrollsize ) / maxscroll * scroll, 7, scrollsize );

				surface.SetTexture( Select );
				surface.DrawTexturedRectRotated( 256, 192, 256, 256, 0 );

				surface.SetDrawColor( SecondColor );
				surface.DrawRect( 156, 149 + ( menu - scroll ) * 12, 132, 11 );
				for ( var i = 1 + scroll; i <= Math.Min( 8 + scroll, ScreensLen() ); i++ )
				{
					if ( Screens.TryGetValue( i, out var scr ) )
					{
						draw.SimpleText( scr.Name, "Marlett_15", 157, 154 + ( i - scroll ) * 12, menu == i ? new WireColor( 0, 0, 0 ) : SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
					}
					else
					{
						draw.SimpleText( "*RESERVED*", "Marlett_15", 157, 154 + ( i - scroll ) * 12, menu == i ? new WireColor( 0, 0, 0 ) : SecondColor, TEXT_ALIGN_LEFT, TEXT_ALIGN_CENTER );
					}
				}
			}
		}
		else if ( Server!.GetNW2Bool( "On", false ) )
		{
			var LoadState = Server!.GetNW2Int( "LoadState", -1 );
			if ( LoadState == -2 )
			{
				for ( var i = 0; i <= 7; i++ )
				{
					var r = i % 4 < 2 ? 255 : 0;
					var g = i % 8 < 4 ? 255 : 0;
					var b = i % 2 == 0 ? 255 : 0;
					surface.SetDrawColor( r, g, b );
					surface.DrawRect( 512 / 8 * i, 1, 64, 384 - 130 - 1 );
					surface.SetDrawColor( r / 2.0, g / 2.0, b / 2.0 );
					for ( var i1 = 1; i1 <= 4; i1++ )
					{
						surface.SetDrawColor( r / 5.0 * i1, g / 5.0 * i1, b / 5.0 * i1 );
						surface.DrawRect( 512 / 8 * i, 334 - 20 * i1, 64, 20 );
					}
					surface.SetDrawColor( 255 - i * 36.4, 255 - i * 36.4, 255 - i * 36.4 );
					surface.DrawRect( 512 / 8 * i, 334, 64, 49 );

					//surface.SetDrawColor(0,0,0,130)
					//surface.DrawRect(256-75,192-13,150,26)
					//draw.SimpleText("NO SIGNAL", "NOSignal", 256,192, Color(255,255,255), TEXT_ALIGN_CENTER, TEXT_ALIGN_CENTER)
				}
			}
			if ( LoadState > 1 )
			{
				surface.SetDrawColor( 255, 255, 255 );
				surface.SetTexture( EnergyStar );
				surface.DrawTexturedRectRotated( 512 - 75, 45, 256, 128, 0 );
				surface.SetTexture( SGC );
				surface.DrawTexturedRectRotated( 34, 25, 64, 64, 0 );
				draw.SimpleText( "Stargate command BIOS", "Marlett_21", 60, 5, new WireColor( 200, 200, 200 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_TOP );
				draw.SimpleText( "Copyright (C) 1990-99", "Marlett_21", 60, 25, new WireColor( 200, 200, 200 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_TOP );

				if ( LoadState > 2 ) draw.SimpleText( "Processor: Intel Pentium MMX 233 MHz", "Marlett_21", 10, 20 * 3, new WireColor( 200, 200, 200 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_TOP );
				if ( LoadState > 3 )
				{
					var time = Math.Min( 25000, ( CurTime() - StartTime!.Value ) * 25000 / 3 );
					draw.SimpleText( Wire.Gates.G.Fmt( "Memory test: %d %s", time, time == 25000 ? "OK" : "" ), "Marlett_21", 10, 20 * 4, new WireColor( 200, 200, 200 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_TOP );
				}
				if ( LoadState > 4 )
				{
					var time = Math.Min( 0x25A80000, ( CurTime() - StartTime2!.Value ) * 0x25A80000 / 2 );
					// the first letter of "Сhecking" is a Cyrillic С in the original
					draw.SimpleText( Wire.Gates.G.Fmt( "Сhecking resources: 0x%X %s", time, time == 0x25A80000 ? "OK" : "" ), "Marlett_21", 10, 20 * 5, new WireColor( 200, 200, 200 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_TOP );
				}
				if ( LoadState > 5 ) draw.SimpleText( "Booting" + new string( '.', (int)( CurTime() % 0.5 * 6 + 0.5 ) ), "Marlett_21", 10, 20 * 7, new WireColor( 200, 200, 200 ), TEXT_ALIGN_LEFT, TEXT_ALIGN_TOP ); // string.rep truncates the count
			}
		}

		surface.SetAlphaMultiplier( 1 );
	}

	public override bool Think()
	{
		Server = GetNW2Entity( "Server" );
		if ( CurrScreen == 2 && ( (ScreenAddressBook)Screens[2] ).Scrooling != null || CurrScreen == 5 && ( (ScreenGalaxyMap)Screens[5] ).Scrooling != null )
		{
			ScrollSND!.Play();
		}
		else
		{
			ScrollSND!.Stop();
		}

		// self.Screens[5].State is nil (galaxy_map.lua has no State), so nil ~= 2 stops the sound whatever the screen is
		if ( CurrScreen != 5 || true )
		{
			IDCSound!.Stop();
		}
		else
		{
			IDCSound!.Play();
			IDCSound.ChangeVolume( 0.4 );
		}
		//Reload screen scripts on change
		if ( RequestScreenReload )
		{
			RequestScreenReload = false;
			LoadScreens();
		}

		if ( IsValid( Server ) )
		{
			// if self.ColorType ~= IsMovie and 0 or Local and 1 or 2 then: ((ColorType ~= IsMovie) and 0) or ..., a number is never equal to a boolean and 0 is true in Lua, so this is always true
			if ( true )
			{
				ColorType = Server!.GetNW2Bool( "IsMovie" ) ? 0 : Server.GetNW2Bool( "Local" ) ? 1 : 2; // the original's  "and 0 or" chain: IsMovie and 0 is 0 (true in Lua), so Local and 1 or 2 is reached only when IsMovie is false
				if ( ColorType == 0 )
				{
					//Colors:Movie
					MainColor = new WireColor( 30, 120, 240 );
					ChevBoxesColor = MainColor;
					SecondColor = new WireColor( 229, 238, 179 );
				}
				else if ( ColorType == 1 )
				{
					//Colors:First series
					MainColor = new WireColor( 40, 167, 240 );
					ChevBoxesColor = MainColor;
					SecondColor = new WireColor( 200, 200, 200 );
				}
				else
				{
					//Colors:Fifth race
					MainColor = new WireColor( 30, 180, 200 );
					ChevBoxesColor = MainColor;
					SecondColor = new WireColor( 200, 200, 182 );
				}
			}

			if ( CurrScreen != GetNW2Int( "CurrScreen", 0 ) )
			{
				CurrScreen = GetNW2Int( "CurrScreen", 0 );
				if ( Screens.TryGetValue( CurrScreen.Value, out var cs ) )
				{
					cs.Initialize( true );
				}
			}
			if ( GetNW2Int( "CurrScreen", 0 ) > 0 )
			{
				foreach ( var (k, v) in new List<KeyValuePair<int, SgcMonitorScreen>>( Screens ) )
				{
					v.Think( CurrScreen == k );
				}
			}
			var LoadState = Server!.GetNW2Int( "LoadState", -1 );
			if ( LoadState > 0 )
			{
				if ( LoadState > 3 )
				{
					if ( StartTime == null )
					{
						StartTime = CurTime();
					}
				}
				else
				{
					StartTime = null;
					StartTime2 = null;
				}
				if ( LoadState > 4 && StartTime2 == null )
				{
					StartTime2 = CurTime();
				}
			}
			var SDState = GetNW2Int( "SDState", 0 );
			if ( SDState == 1 && SDOpTimer == null )
			{
				SDOpTimer = CurTime(); //(1-math.Clamp((CurTime()-(self.SDClTimer or CurTime()))*6,0,1))
				SDClTimer = null;
			}
			if ( ( SDState == -1 || SDState == 0 || SDState == 3 ) && SDClTimer == null && SDOpTimer != null )
			{
				SDClTimer = CurTime(); //(1-math.Clamp((CurTime()-(self.SDOpTimer or CurTime()))*6,0,1))
				SDOpTimer = null;
			}
			if ( SDClTimer != null && CurTime() - SDClTimer.Value > 0.2 )
			{
				SDClTimer = null;
			}
			if ( SDState == 2 && SDEnTimer == null )
			{
				SDEnTimer = CurTime();
			}
			else if ( SDState != 2 && SDEnTimer != null )
			{
				SDEnTimer = null;
			}
			if ( SDState == -1 && SDStTimer == null && SDOpTimer == null && SDEnTimer == null )
			{
				SDStTimer = CurTime();
			}
			else if ( SDState != -1 && SDStTimer != null )
			{
				SDStTimer = null;
			}
			var timer = Server.GetNW2Int( "SDTimer", 0 );
			if ( Server.GetNW2Bool( "SelfDestruct", false ) && timer != DestructTime )
			{
				if ( DSound ) EmitSound( "glebqip/self_destruct_beep3.wav", 65, 100, 0.2 );
				DSound = Lua.Mod( timer, 1 ) < 0.5;
				DestructTime = timer;
			}
		}

		if ( CanRender ) DrawRT( 0, -10, 512, 410, 0.96 );
		CanRender = false;
		return false;
	}

	public override void OnRemove()
	{
		ScrollSND!.Stop();
		IDCSound!.Stop();
		var RT = this.RT;
		timer.Simple( 0.1, () =>
		{
			if ( IsValid( this ) ) return;
			RT_SGC_Mon!.FreeRT( RT );
		} );
	}
}
