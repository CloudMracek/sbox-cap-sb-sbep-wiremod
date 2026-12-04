using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;

namespace Wire.Cap.Ships;

/// <summary>lua/entities/dart_harvester.lua: the CLIENT block (ENT.RenderGroup = RENDERGROUP_BOTH; the dynamic light, the beam and the glow sprites).</summary>
public class DartHarvesterCl : Entity
{
	// Gmod.IsValid(ent): the instance Entity.IsValid() of the base class hides the global of the same name
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	// ENT.RenderGroup = RENDERGROUP_BOTH;   (GAP: RenderGroup is not modelled)
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end   (GAP: the shim always has it)
	public static MaterialRef Beam = StarGate.MaterialCopy( "HarvesterBeam", "models/alyx/emptool_glow" );
	public static MaterialRef LightMaterial = StarGate.MaterialFromVMT(
		"HarvesterSprite",
		"\"UnLitGeneric\"\n\t\t{\n\t\t\t\"$basetexture\"\t\t\"sprites/light_glow01\"\n\t\t\t\"$nocull\" 1\n\t\t\t\"$additive\" 1\n\t\t\t\"$vertexalpha\" 1\n\t\t\t\"$vertexcolor\" 1\n\t\t\t\"$ignorez\"\t1\n\t\t}" );
	public static PixVis PixVis = util.GetPixelVisibleHandle(); // Visibility handler

	public double NextLight;

	//################# Gets the beam normal @aVoN
	public Vec3 GetBeamNormal()
	{
		if ( GetNetworkedBool( "always_down", false ) )
		{
			return Vector( 0, 0, -1000 );
		}
		return GetUp() * 1000;
	}

	//################# Think @Catdaemon
	public override bool Think()
	{
		if ( GetNetworkedBool( "on", false ) )
		{
			if ( !StarGate.VisualsMisc( "cl_harvester_dynlights" ) ) return false;
			if ( NextLight < CurTime() ) // Fixes a crashing bug, which spawns more and more lights all over the time until the clientside "overflowed blubb" message appears
			{
				NextLight = CurTime() + 0.001;
				var dlight = DynamicLight( EntIndex() );
				if ( dlight != null )
				{
					//local trace=util.QuickTrace(self.Entity:GetPos(),self:GetBeamNormal(),self.Entity)
					var trace = StarGate.Trace.New( GetPos(), GetBeamNormal(), this );
					dlight.Pos = trace.HitPos;
					dlight.r = 255;
					dlight.g = 255;
					dlight.b = 255;
					dlight.Brightness = 5;
					dlight.Decay = 500;
					dlight.Size = 500;
					dlight.DieTime = CurTime() + 1;
				}
			}
		}
		return false;
	}

	//################# Draw @Catdaemon
	public override void Draw()
	{
		DrawModel(); // self.BaseClass.Draw(self); -- For the WorldTips
		SetRenderBoundsWS( GetPos(), GetPos() + GetBeamNormal() );
		if ( GetNWBool( "on", false ) )
		{
			var pos = GetPos();
			//local trace = util.QuickTrace(pos,self:GetBeamNormal(),self.Entity)
			var trace = StarGate.Trace.New( pos, GetBeamNormal(), this );
			render.SetMaterial( Beam );
			render.DrawBeam( GetPos(), trace.HitPos, 10, 1, 1, new WireColor( 255, 255, 255, 255 ) );
			for ( var i = 1; i <= 5; i++ )
			{
				render.DrawBeam( GetPos(), trace.HitPos + Vector( math.random( -50, 50 ), math.random( -50, 50 ), math.random( -50, 50 ) ), 5, 1, 1, new WireColor( 255, 255, 200, 255 ) );
			}

			var ViewNormal = GetPos() - EyePos();
			var Distance = ViewNormal.Length;
			ViewNormal = ViewNormal.GetNormalized();
			var color = GetColor();
			var r = color.R; var g = color.G; var b = color.B; // local r,g,b,a = color.r,color.g,color.b,color.a;

			render.SetMaterial( LightMaterial );
			var Visibile = util.PixelVisible( trace.HitPos, 16, PixVis );
			if ( Visibile != 0 )
			{
				var Size = math.Clamp( Distance * Visibile * 2, 64, 512 );

				Distance = math.Clamp( Distance, 32, 800 );
				var Alpha = math.Clamp( ( 1000 - Distance ) * Visibile, 0, 100 );
				var Col = new WireColor( r, g, b, (int)Alpha );
				render.DrawSprite( trace.HitPos, Size * 0.5, Size * 0.5, Col, Visibile );
				for ( var i = 1; i <= 4; i++ )
				{
					render.DrawSprite( trace.HitPos, 16, 16, new WireColor( 255, 255, 255, (int)Alpha ), Visibile );
				}
			}
			render.SetMaterial( LightMaterial );
			Visibile = util.PixelVisible( pos, 16, PixVis );
			if ( Visibile != 0 )
			{
				var Size = math.Clamp( Distance * Visibile * 2, 64, 512 );

				Distance = math.Clamp( Distance, 32, 800 );
				var Alpha = math.Clamp( ( 1000 - Distance ) * Visibile, 0, 100 );
				var Col = new WireColor( r, g, b, (int)Alpha );
				render.DrawSprite( pos, Size * 0.5, Size * 0.5, Col, Visibile );
				for ( var i = 1; i <= 4; i++ )
				{
					render.DrawSprite( pos, 16, 16, new WireColor( 255, 255, 255, (int)Alpha ), Visibile );
				}
			}
		}
	}
}
