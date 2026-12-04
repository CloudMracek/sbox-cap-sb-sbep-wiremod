using System;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;

namespace Wire.Cap.Weapons;

/// <summary>
/// lua/entities/energy_pulse.lua, the <c>if CLIENT then</c> half (aVoN): the glow and the shaft of the bolt and its flyby sounds. The engine layer
/// makes one per networked energy_pulse, calls Draw every frame and Think as the entity thinks; the server class is <see cref="EnergyPulse"/>.
/// </summary>
public class EnergyPulseCl : Entity
{
	// if (StarGate==nil or StarGate.MaterialFromVMT==nil) then return end
	public static readonly MaterialRef Glow = StarGate.MaterialFromVMT(
		"StaffGlow",
		"""
		"UnLitGeneric"
		{
			"$basetexture"		"sprites/light_glow01"
			"$nocull" 1
			"$additive" 1
			"$vertexalpha" 1
			"$vertexcolor" 1
		}
		""" );
	public static readonly MaterialRef Shaft = Material( "effects/ar2ground2" );
	public const string LightSettings = "cl_staff_dynlights_flight";
	// if (SGLanguage!=nil and SGLanguage.GetMessage!=nil) then language.Add("energy_pulse",SGLanguage.GetMessage("energy_pulse_kill")); end
	// GAP: language.Add is the engine layer's job (the death notice text is SGLanguage.GetMessage("energy_pulse_kill")).
	public const int RenderGroup = RENDERGROUP_BOTH;

	public static void Load( GmodWorld w ) => w.Register( "energy_pulse#cl", () => new EnergyPulseCl() );

	double Created, Last;
	protected bool DrawShaft, InstantEffect;
	string[] Sounds = Array.Empty<string>();
	protected double[] Sizes = Array.Empty<double>();
	Vec3? StartPos;

	//################### Init @aVoN
	public override void Initialize()
	{
		Created = CurTime();
		DrawShaft = true;
		InstantEffect = !( GetClass() == "energy_pulse" );
		Sounds = new[] { "pulse_weapon/staff_flyby1.mp3", "pulse_weapon/staff_flyby2.mp3" };
		// Must be overwritten because garry's inheritance scripts interferes...
		var snd = new System.Collections.Generic.List<string>();
		foreach ( var v in Sounds ) snd.Add( v );
		Sounds = snd.ToArray();
		var size = GetNetworkedInt( "Size", 0 );
		Sizes = new double[] { 20 + size * 3, 20 + size * 3, 180 + size * 10 }; // X,Y and shaft-leght!
	}

	//################### Draw the shot @aVoN
	public override void Draw()
	{
		StartPos ??= GetPos(); // Needed for several workarounds
		var start = GetPos();
		var color = GetColor();
		if ( DrawShaft )
		{
			var velo = GetVelocity();
			var dir = -1 * SourceMath.Normalized( velo );
			// Mainly a workaround for servers: The shots appeared to have their trails really late. Seems like the velocity simply was 0
			if ( velo.Length < 400 )
			{
				dir = SourceMath.Normalized( StartPos.Value - GetPos() );
			}
			var length = math.Clamp( ( GetPos() - StartPos.Value ).Length, 0, Sizes[2] );
			render.SetMaterial( Shaft );
			render.DrawBeam(
				GetPos(),
				GetPos() + dir * length,
				Sizes[0],
				1,
				0,
				color
			);
		}
		render.SetMaterial( Glow );
		for ( var i = 1; i <= 2; i++ )
		{
			render.DrawSprite(
				start,
				Sizes[1], Sizes[1],
				color
			);
		}
	}

	//################### Think: Play sounds! @aVoN
	public override bool Think()
	{
		var size = GetNWInt( "Size", 0 );
		Sizes = new double[] { 20 + size * 3, 20 + size * 3, 180 + size * 10 }; // X,Y and shaft-leght!
		// ######################## Flyby-light
		if ( StarGate.VisualsWeapons( LightSettings ) )
		{
			var color = GetColor();
			var r = color.R; var g = color.G; var b = color.B;
			var dlight = DynamicLight( EntIndex() );
			if ( dlight != null )
			{
				dlight.Pos = GetPos();
				dlight.r = r;
				dlight.g = g;
				dlight.b = b;
				dlight.Brightness = 1;
				dlight.Decay = 300;
				dlight.Size = 300;
				dlight.DieTime = CurTime() + 0.5;
			}
		}
		var time = CurTime();
		// ######################## Flyby-noise and screenshake!
		if ( ( time - Created >= 0.1 || InstantEffect ) && time - Last > 0.3 )
		{
			var p = LocalPlayer();
			var pos = GetPos();
			var norm = SourceMath.Normalized( GetVelocity() ); // :GetNormal()
			var dist = p.GetPos() - pos;
			var len = dist.Length;
			var dot_prod = dist.Dot( norm ) / len;
			if ( Math.Abs( dot_prod ) < 0.5 && dot_prod != 0 )
			{
				// Vector math: Get the distance from the player orthogonally to the projectil's velocity vector
				var intensity = Math.Sqrt( 1 - Math.Pow( dot_prod, 2 ) ) * len;
				EmitSound( Sounds[math.random( 1, Sounds.Length ) - 1], 100 * ( 1 - intensity / 2500 ), math.random( 80, 120 ) );
				p.ConCommand( "_StarGate.StaffBlast.ScreenShake " + pos ); // Sadly, util.ScreenShake fails clientside so we need to tell the server that we want screenshake!
				Last = time;
			}
		}
		NextThink( time );
		return true;
	}
}
