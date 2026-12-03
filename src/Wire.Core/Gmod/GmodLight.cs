using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

/// <summary>
/// gamemodes/sandbox/entities/entities/gmod_light.lua of GMod's sandbox gamemode (not under sources/: github.com/Facepunch/garrysmod), the lamp of the
/// light tool that CAP makes with <c>ents.Create("gmod_light")</c> (brazier, goauld_ramp). The SERVER and shared part; the CLIENT part is
/// <see cref="GmodLightCl"/>. GAP: NetworkVar values are not networked by the shim (Entity.NetworkVar), so the Set/Get pairs keep them as NW vars,
/// which the client snapshot carries (PartState.Nw).
/// </summary>
public class GmodLight : Entity
{
	// AddCSLuaFile()
	// DEFINE_BASECLASS( "base_gmodentity" )

	public string PrintName = "Light";
	public bool Editable = true;

	public const string MODEL = "models/maxofs2d/light_tubular.mdl"; // local MODEL = Model( "models/maxofs2d/light_tubular.mdl" )

	//
	// Set up our data table
	//
	public override void SetupDataTables()
	{
		NetworkVar( "Bool", 0, "On" ); // { KeyName = "on", Edit = { type = "Boolean", order = 1, title = "#entedit.enabled" } }
		NetworkVar( "Bool", 1, "Toggle" ); // { KeyName = "tg", Edit = { type = "Boolean", order = 2, title = "#tool.light.toggle" } }
		NetworkVar( "Float", 1, "LightSize" ); // { KeyName = "sz", Edit = { type = "Float", order = 3, min = 0, max = 1024, title = "#tool.light.size" } }
		NetworkVar( "Float", 2, "Brightness" ); // { KeyName = "br", Edit = { type = "Int", order = 4, min = 0, max = 6, title = "#tool.light.brightness" } }

		NetworkVar( "Bool", 2, "LightWorld" ); // { KeyName = "world", Edit = { type = "Boolean", order = 5, title = "#tool.light.noworld", category = "#entedit.advanced" } }
		NetworkVar( "Bool", 3, "LightModels" ); // { KeyName = "models", Edit = { type = "Boolean", order = 6, title = "#tool.light.nomodels", category = "#entedit.advanced" } }
	}

	// the accessors self:NetworkVar makes (GAP: kept as NW vars, see the class summary)
	public bool GetOn() => GetNWBool( "On", false );
	public void SetOn( bool b ) => SetNWBool( "On", b );
	public bool GetToggle() => GetNWBool( "Toggle", false );
	public void SetToggle( bool b ) => SetNWBool( "Toggle", b );
	public double GetLightSize() => GetNWFloat( "LightSize", 0 );
	public void SetLightSize( double s ) => SetNWFloat( "LightSize", s );
	public double GetBrightness() => GetNWFloat( "Brightness", 0 );
	public void SetBrightness( double b ) => SetNWFloat( "Brightness", b );
	public bool GetLightWorld() => GetNWBool( "LightWorld", false );
	public void SetLightWorld( bool b ) => SetNWBool( "LightWorld", b );
	public bool GetLightModels() => GetNWBool( "LightModels", false );
	public void SetLightModels( bool b ) => SetNWBool( "LightModels", b );

	public override void Initialize()
	{
		// if ( CLIENT ) then self.PixVis = util.GetPixelVisibleHandle() end  -- GmodLightCl.Initialize

		// if ( SERVER ) then -- Lights are rolling around even though the model isn't round!!
		SetModel( MODEL );
		PhysicsInit( GmodConst.SOLID_VPHYSICS );
		DrawShadow( false );

		var phys = GetPhysicsObject();
		if ( IsValid( phys ) ) phys!.Wake();
		// end
	}

	// function ENT:OnTakeDamage( dmginfo ) self:TakePhysicsDamage( dmginfo ) end  -- React to physics damage (GAP: the engine's physics damage)

	public void Toggle()
	{
		SetOn( !GetOn() );
	}

	// function ENT:GetOverlayText() return self:GetPlayerName() end  -- base_gmodentity's world tip (GAP, see GmodLightCl.Think)
}

/// <summary>The CLIENT part of gmod_light.lua: ENT:Think makes the DynamicLight, ENT:DrawTranslucent draws the glow sprites. Registered as "gmod_light#cl".</summary>
public sealed class GmodLightCl : GmodLight
{
	public PixVis? PixVis;

	public static void Register( GmodWorld w ) => w.Register( "gmod_light#cl", () => new GmodLightCl() );

	public override void Initialize()
	{
		// if ( CLIENT ) then
		PixVis = util.GetPixelVisibleHandle();
		// end
	}

	public override bool Think()
	{
		// self.BaseClass.Think( self )  -- base_gmodentity: AddWorldTip + halo of the looked at entity (GAP: not translated, no world tips)

		// if ( CLIENT ) then
		if ( IsDormant() ) return false;
		if ( !GetOn() ) return false;

		var noworld = GetLightWorld();
		var dlight = DynamicLight( EntIndex() ); // DynamicLight( self:EntIndex(), noworld )  GAP: the shim's DynamicLight lights world and models alike

		if ( dlight != null )
		{
			var c = GetColor();

			var size = GetLightSize();
			var brght = GetBrightness();
			// Clamp for multiplayer
			if ( !game.SinglePlayer() )
			{
				size = math.Clamp( size, 0, 1024 );
				brght = math.Clamp( brght, 0, 6 );
			}

			dlight.Pos = GetPos();
			dlight.r = c.R;
			dlight.g = c.G;
			dlight.b = c.B;
			dlight.Brightness = brght;
			dlight.Decay = size * 5;
			dlight.Size = size;
			dlight.DieTime = CurTime() + 1;

			// dlight.noworld = noworld; dlight.nomodel = self:GetLightModels()  (GAP, see above)
			_ = noworld;
		}
		// end
		return false;
	}

	static readonly MaterialRef matLight = Material( "sprites/light_ignorez" );
	static readonly WireColor tubeCol = new( 255, 255, 255, 255 );

	public void DrawEffects()
	{
		if ( !GetOn() ) return;

		var LightPos = GetPos();

		var Visible = util.PixelVisible( LightPos, 4, PixVis! );
		if ( Visible < 0.1 ) return; // if ( !Visible || Visible < 0.1 ) then return end

		var c = GetColor();
		var up = GetAngles().Up();

		var col = new WireColor( tubeCol.R, tubeCol.G, tubeCol.B, 255 * Visible ); // tubeCol.a = 255 * Visible

		render.SetMaterial( matLight );
		render.DrawSprite( LightPos - up * 2, 8, 8, col );
		render.DrawSprite( LightPos - up * 4, 8, 8, col );
		render.DrawSprite( LightPos - up * 6, 8, 8, col );
		render.DrawSprite( LightPos - up * 5, 64, 64, new WireColor( c.R, c.G, c.B, 64 ) );
	}

	// ENT.WantsTranslucency = true -- If model is opaque, still call DrawTranslucent
	/// <summary>ENT:DrawTranslucent( flags ): BaseClass.DrawTranslucent (base_gmodentity: self:Draw(), the model), then the effects. The client calls Draw.</summary>
	public override void Draw()
	{
		DrawModel(); // BaseClass.DrawTranslucent( self, flags )
		DrawEffects();
	}
}
