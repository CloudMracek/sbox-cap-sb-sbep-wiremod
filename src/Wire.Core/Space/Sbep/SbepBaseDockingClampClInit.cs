using System;
using System.Collections.Generic;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Space.Sbep;

/// <summary>sources/spacebuild_sbep lua/entities/sbep_base_docking_clamp/cl_init.lua.</summary>
public partial class SbepBaseDockingClamp
{
	// include('shared.lua')
	// ENT.RenderGroup = RENDERGROUP_OPAQUE
	public int RenderGroup = RENDERGROUP_OPAQUE;

	public MaterialRef? CMat, SMat;
	public double STime;
	/// <summary>self.EfPoints: a table of { x, y, z, sp } by number (it can have holes).</summary>
	public Dictionary<double, Dictionary<string, double>> EfPoints = new();
	public bool? EfError;

	/// <summary>table.getn(t): the border of the table (the count of the entries from 1 on).</summary>
	static int getn( Dictionary<double, Dictionary<string, double>> t ) { var n = 0; while ( t.ContainsKey( n + 1 ) ) n++; return n; }

	/// <summary>function ENT:Initialize() of cl_init.lua (the client side).</summary>
	public void InitializeClient()
	{
		CMat = Material( "cable/blue_elec" );
		SMat = Material( "sprites/light_glow02_add" );
		STime = CurTime();
		EfPoints = new();
	}

	Vec3 EfPos( Dictionary<string, double> p ) => GetPos() + GetRight() * p["x"] + GetForward() * p["y"] + GetUp() * p["z"];

	public override void Draw()
	{

		DrawModel();

		if ( STime > CurTime() + 5 ) return;
		if ( EfPoints != null && getn( EfPoints ) > 0 )
		{
			//print("We have points...")
			var DMode = GetNWInt( "DMode" );

			if ( DMode == 2 || DMode == 3 )
			{
				for ( var x = 1; x <= getn( EfPoints ); x += 1 )
				{
					render.SetMaterial( SMat! );
					var color = Color( 100, 100, 150, 100 );
					render.DrawSprite( EfPos( EfPoints[x] ), 20, 20, color );

					var NP = 0;
					if ( x < getn( EfPoints ) )
					{
						NP = x + 1;
					}
					else
					{
						NP = 1;
					}
					var Sz = 10;
					if ( DMode == 3 ) Sz = 5;

					render.SetMaterial( CMat! );
					double Scroll = 0;
					if ( DMode == 2 )
					{
						Scroll = math.fmod( CurTime() * 5, 128 );
					}
					else
					{
						Scroll = math.fmod( CurTime() * 64, 128 );
					}
					//print(Scroll)
					render.DrawBeam( EfPos( EfPoints[x] ), EfPos( EfPoints[NP] ), Sz, Scroll + 10, Scroll, Color( 255, 255, 255, 255 ) );
				}
			}
			if ( DMode == 3 )
			{
				var LinkLock = GetNetworkedEntity( "LinkLock" );
				if ( LinkLock != null && LinkLock.IsValid() )
				{
					var LL = (SbepBaseDockingClamp)LinkLock;
					for ( var x = 1; x <= getn( EfPoints ); x += 1 )
					{
						render.SetMaterial( SMat! );
						var color = Color( 100, 100, 150, 100 );
						render.DrawSprite( EfPos( EfPoints[x] ), 20, 20, color );

						var NP = (int)EfPoints[x]["sp"];
						if ( NP != 0 )
						{
							render.SetMaterial( CMat! );
							var Scroll = math.fmod( CurTime() * 10, 128 );
							render.DrawBeam( EfPos( EfPoints[x] ), LinkLock.GetPos() + LinkLock.GetRight() * LL.EfPoints[NP]["x"] + LinkLock.GetForward() * LL.EfPoints[NP]["y"] + LinkLock.GetUp() * LL.EfPoints[NP]["z"], 10, Scroll + 10, Scroll, Color( 255, 255, 255, 255 ) );
						}
					}
				}
			}
		}
		else
		{
			if ( EfError != true )
			{
				print( "No effect data" );
				EfError = true;
			}
		}

	}

	/// <summary>function ENT:Think() of cl_init.lua (the client side).</summary>
	public void ThinkClient()
	{
		for ( var i = 1; i <= 10; i++ )
		{
			var Vec = GetNetworkedVector( "EfVec" + Lua.Num( i ) );
			if ( Vec != Vec3.Zero )
			{
				EfPoints[i] = new Dictionary<string, double>();
				EfPoints[i]["x"] = Vec.X;
				EfPoints[i]["y"] = Vec.Y;
				EfPoints[i]["z"] = Vec.Z;
				EfPoints[i]["sp"] = GetNetworkedInt( "EfSp" + Lua.Num( i ) );
			}
		}

		//self.Entity:SetNextThink( CurTime() + 1 )
		//return true
	}
}
