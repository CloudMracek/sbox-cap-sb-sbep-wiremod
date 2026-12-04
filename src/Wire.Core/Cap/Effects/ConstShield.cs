using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Effects;

/// <summary>lua/effects/const_shield.lua (Goauld Iris Buble, Copyright (C) 2010 Madman07): the glowing bubble of a construction door shield.</summary>
public sealed class ConstShield : EffectBase
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static MaterialRef Material1 = Material( " " );

	public static void Load( GmodWorld w )
	{
		Material1 = StarGate.MaterialFromVMT(
			"ShieldBubbleGlow",
			"""
			"UnLitGeneric"
			{
				"$basetexture" "models/props_combine/portalball001b_sheet"
			 	"$model" 1
				"$nocull" "1"
				"$additive" "1"

				"Proxies"
				{
					"TextureScroll"
					{
						"texturescrollvar" "$basetexturetransform"
						"texturescrollrate" -.1
						"texturescrollangle" 60
					}
				}
			}
			""" );
		w.RegisterEffect( "const_shield", () => new ConstShield() );
	}

	Entity? Parent;
	bool Grow;
	double Multiply, Created;
	Vec3 Color;
	string DoorModel = "";
	bool AlphaOver;

	public override void Init( EffectData data )
	{
		var e = data.GetEntity();
		if ( !e!.IsValid() ) return;
		Parent = e;
		Grow = true;
		Multiply = 0;
		Created = CurTime();
		Color = Parent.GetNetworkedVector( "DoorColor" );
		DoorModel = Parent.GetNWString( "DoorModel" );
		Entity.SetModel( DoorModel ); // Model(self.DoorModel)
		Entity.SetPos( e.GetPos() );
		Entity.SetColor( GmodLib.Color( Color.X * 255, Color.Y * 255, Color.Z * 255, 1 ) );
		if ( DoorModel == "models/Madman07/shields/goauld_iris.mdl" ) AlphaOver = true;
		else AlphaOver = false; // self.AlphaOver = falsee (a typo of the Lua: the global "falsee" is nil, which is as false as false)
	}

	public override bool Think()
	{
		if ( !IsValid( Parent ) )
		{
			Remove();
			return false;
		}
		if ( Parent!.GetNWBool( "StopBuble" ) && Grow )
		{
			Grow = false;
			Multiply = 0.5;
			Created = CurTime() + 0.5;
		}
		if ( Grow ) return true;
		else
		{
			if ( Multiply <= 0 )
			{
				Remove();
				return false;
			}
			else return true;
		}
	}

	public override void Render()
	{
		if ( !IsValid( Parent ) || !IsValid( Entity ) ) return;
		Entity.SetPos( Parent!.GetPos() );
		if ( Grow )
		{
			if ( Multiply < 0.5 ) Multiply = ( CurTime() - Created );
			else Multiply = 0.5;
		}
		else
		{
			Multiply = ( Created - CurTime() );
		}
		if ( Multiply >= 0 )
		{
			double factor = 3.5;
			if ( AlphaOver ) factor = 2;
			var alpha = math.Clamp( math.Clamp( math.sin( Multiply * math.pi ) * 1.3, 0, 1 ) * 70, 1, 70 );
			Entity.SetColor( GmodLib.Color( Color.X * 255, Color.Y * 255, Color.Z * 255, alpha * factor ) );
			render.MaterialOverride( Material1 );
			Entity.SetAngles( Parent.GetAngles() );
			Entity.DrawModel();
			render.MaterialOverride( null );
		}
	}
}
