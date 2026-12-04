using System;
using System.Collections.Generic;
using System.Linq;

namespace Wire.Gmod;

// Client rendering API of GMod the CAP effects and weapon cl_init code call: EFFECT tables, render.*, DynamicLight, ParticleEmitter,
// CreateMaterial / StarGate.MaterialFromVMT, the client convars. GAP: S&box has no immediate mode renderer, no DynamicLight and no
// ParticleEmitter with this API. Every call keeps its GMod name and arguments and is recorded (RenderCall / DLight / Particle lists of
// <see cref="GmodWorld"/>); the engine layer draws what was recorded each frame. Nothing here pretends to draw.

/// <summary>One immediate mode call (render.DrawBeam, render.DrawSprite, Entity:DrawModel) the engine layer replays.</summary>
/// <remarks>Text and Font are the string arguments of draw.SimpleText.</remarks>
public sealed record RenderCall( string Name, MaterialRef? Material, MaterialRef? Override, Vec3 A, Vec3 B, double W, double H, double TexStart, double TexEnd, WireColor Color, Entity? Entity, string? Text = null, string? Font = null, WireColor? Color2 = null, WireColor? Color3 = null, double? Visibility = null );

/// <summary>DynamicLight(index): the light table (dlight.Pos, .r .g .b, .Brightness, .Decay, .Size, .DieTime).</summary>
public sealed class DLight
{
	public int Index;
	public Vec3 Pos;
	public double R, G, B, Brightness = 1, Decay, Size, DieTime;
	/// <summary>dlight.r / .g / .b (the Lua uses both spellings).</summary>
	public double r { get => R; set => R = value; }
	public double g { get => G; set => G = value; }
	public double b { get => B; set => B = value; }
}

/// <summary>The particle ParticleEmitter:Add returns, with the Set* calls of the Lua.</summary>
public sealed partial class Particle
{
	public string Material = "";
	public Vec3 Pos, Velocity;
	public double DieTime, StartAlpha, EndAlpha, StartSize, EndSize, Roll, RollDelta, AirResistance;
	public void SetAirResistance( double a ) => AirResistance = a;
	public double R, G, B;
	public void SetVelocity( Vec3 v ) => Velocity = v;
	public void SetDieTime( double t ) => DieTime = t;
	public void SetStartAlpha( double a ) => StartAlpha = a;
	public void SetEndAlpha( double a ) => EndAlpha = a;
	public void SetStartSize( double s ) => StartSize = s;
	public void SetEndSize( double s ) => EndSize = s;
	public void SetRoll( double r ) => Roll = r;
	public void SetRollDelta( double r ) => RollDelta = r;
	public void SetColor( double r, double g, double b ) { R = r; G = g; B = b; }
	public Vec3 Gravity;
	/// <summary>CLuaParticle:SetGravity(vec).</summary>
	public void SetGravity( Vec3 g ) => Gravity = g;
	public double LifeTime, Bounce;
	public bool Collide;
	readonly double born = GmodWorld.Current.CurTime;
	internal double Born => born;
	/// <summary>CLuaParticle:SetLifeTime(t): the age of the particle.</summary>
	public void SetLifeTime( double t ) => LifeTime = t;
	/// <summary>CLuaParticle:SetCollide(b). GAP: the engine layer collides the particle.</summary>
	public void SetCollide( bool b ) => Collide = b;
	/// <summary>CLuaParticle:SetBounce(b). GAP: the engine layer bounces the particle.</summary>
	public void SetBounce( double b ) => Bounce = b;
	/// <summary>CLuaParticle:GetPos(). GAP: the engine layer moves the particle; here it is where velocity and gravity put it since it was added (no collision, no air resistance).</summary>
	public Vec3 GetPos()
	{
		var t = Math.Max( 0, GmodWorld.Current.CurTime - born );
		return Pos + Velocity * t + Gravity * ( 0.5 * t * t );
	}
}

/// <summary>ParticleEmitter(pos).</summary>
public sealed class ParticleEmitter
{
	readonly Vec3 pos;
	public ParticleEmitter( Vec3 p ) { pos = p; }
	public Particle Add( string material, Vec3 at )
	{
		var p = new Particle { Material = material, Pos = at };
		GmodWorld.Current.RaiseParticle( p );
		return p;
	}
	/// <summary>ParticleEmitter:Finish().</summary>
	public void Finish() { }
}

/// <summary>
/// The EFFECT table (lua/effects/*.lua): <c>Init(data)</c> once, then every frame <c>Think()</c> (false removes the effect) and <c>Render()</c>.
/// <c>self.Entity</c> is the effect itself (the CLuaEffect entity of GMod: it has SetParent, SetModel, SetColor, DrawModel ...).
/// </summary>
public abstract class EffectBase : Entity
{
	/// <summary>self.Entity.</summary>
	public EffectBase Entity => this;
	public virtual void Init( EffectData data ) { }
	
	public virtual void Render() { }
	internal bool EffectAlive = true;

}

public sealed partial class GmodWorld
{
	/// <summary>The engine layer of a client sets this: util.Effect then also runs the EFFECT table of that name (the realm split of GMod).</summary>
	public bool RunClientEffects { get; private set; }
	/// <summary>The engine layer of a client calls it once: the client convars exist and util.Effect runs the EFFECT tables.</summary>
	public void EnableClientEffects() { RunClientEffects = true; Enter(); StarGate.LoadClientInit(); StarGate.LoadClientMenu(); }
	readonly Dictionary<string, Func<EffectBase>> effectClasses = new();
	readonly List<EffectBase> activeEffects = new();
	/// <summary>effects.Register(EFFECT, name): the EFFECT tables the client knows.</summary>
	public void RegisterEffect( string name, Func<EffectBase> factory ) => effectClasses[name.ToLowerInvariant()] = factory; // effect names are case insensitive
	/// <summary>Whether effects.Register made the name (case insensitive).</summary>
	public bool HasEffect( string name ) => effectClasses.ContainsKey( name.ToLowerInvariant() );
	public IReadOnlyList<EffectBase> ActiveEffects => activeEffects;

	/// <summary>The client side of util.Effect(name, data): EFFECT:Init(data).</summary>
	internal void StartClientEffect( string name, EffectData d )
	{
		if ( !RunClientEffects || !effectClasses.TryGetValue( name.ToLowerInvariant(), out var make ) ) return;
		var fx = make();
		fx.World = this;
		fx.ClassName = name;
		fx.Index = -1;
		fx.SetPos( d.Origin );
		fx.Init( d );
		if ( fx.EffectAlive ) activeEffects.Add( fx );
	}

	/// <summary>FrameTime(): the engine layer sets it each frame; the tick interval until then.</summary>
	// On the server FrameTime() is the tick interval; RunEffects sets the client frame time.
	double? clientFrameTime;
	public double FrameTimeValue => clientFrameTime ?? Wire.TickInterval;

	/// <summary>One client frame: Think of each effect (false removes it), then Render.</summary>
	public void RunEffects( double frameTime )
	{
		Enter();
		clientFrameTime = frameTime;
		RunParticleThinks();
		foreach ( var fx in activeEffects.ToArray() )
		{
			if ( !fx.Think() ) { activeEffects.Remove( fx ); continue; }
			fx.Render();
		}
	}

	public readonly List<RenderCall> RenderCalls = new();
	public readonly List<DLight> DynamicLights = new();
	public readonly List<Particle> Particles = new();
	internal MaterialRef? CurrentMaterial, CurrentOverride;
	internal void RaiseRender( RenderCall c ) { RenderCalls.Add( c ); if ( RenderCalls.Count > 4096 ) RenderCalls.RemoveRange( 0, 2048 ); }
	internal void RaiseParticle( Particle p ) { Particles.Add( p ); if ( Particles.Count > 4096 ) Particles.RemoveRange( 0, 2048 ); }
	internal void RaiseDynamicLight( DLight d ) { DynamicLights.Add( d ); if ( DynamicLights.Count > 1024 ) DynamicLights.RemoveRange( 0, 512 ); }

	/// <summary>Player:GetViewModel(): the engine layer answers for the viewmodel entity of the local player.</summary>
	public Func<Entity, Entity?>? ViewModelProvider;
	/// <summary>file.Read(path, "GAME").</summary>
	public Func<string, string?>? FileRead;
	/// <summary>CreateClientConVar(name, default): the value a client's GetInfo answers until the player changes it.</summary>
	public readonly Dictionary<string, string> ClientConVarDefaults = new();
}

public static partial class render
{
	/// <summary>render.SetMaterial(mat).</summary>
	public static void SetMaterial( MaterialRef m ) => GmodWorld.Current.CurrentMaterial = m;
	/// <summary>render.MaterialOverride(mat): nil clears it.</summary>
	public static void MaterialOverride( MaterialRef? m ) => GmodWorld.Current.CurrentOverride = m;
	/// <summary>render.DrawBeam(start, end, width, textureStart, textureEnd, color).</summary>
	public static void DrawBeam( Vec3 start, Vec3 end, double width, double texStart, double texEnd, WireColor color )
	{
		var w = GmodWorld.Current;
		w.RaiseRender( new RenderCall( "DrawBeam", w.CurrentMaterial, w.CurrentOverride, start, end, width, 0, texStart, texEnd, color, null ) );
		ClientDraw.Log( $"render.DrawBeam({w.CurrentMaterial?.Name})" );
	}
	/// <summary>render.DrawSprite(pos, width, height): the color is optional in GMod, white.</summary>
	public static void DrawSprite( Vec3 pos, double width, double height ) => DrawSprite( pos, width, height, Gmod.color_white );
	/// <summary>render.DrawSprite(pos, width, height, color [, visibility]): the pixel visibility is handed on to the engine layer.</summary>
	public static void DrawSprite( Vec3 pos, double width, double height, WireColor color, double? visibility = null )
	{
		var w = GmodWorld.Current;
		w.RaiseRender( new RenderCall( "DrawSprite", w.CurrentMaterial, w.CurrentOverride, pos, Vec3.Zero, width, height, 0, 0, color, null, Visibility: visibility ) );
		ClientDraw.Log( $"render.DrawSprite({w.CurrentMaterial?.Name})" );
	}
}

public partial class Entity
{
	Vec3 renderMins, renderMaxs;
	/// <summary>Entity:SetRenderBounds(mins, maxs).</summary>
	public void SetRenderBounds( Vec3 mins, Vec3 maxs ) { renderMins = mins; renderMaxs = maxs; }
	/// <summary>Entity:SetRenderBoundsWS(mins, maxs).</summary>
	public void SetRenderBoundsWS( Vec3 mins, Vec3 maxs ) { renderMins = mins - GetPos(); renderMaxs = maxs - GetPos(); }
	public (Vec3 Mins, Vec3 Maxs) RenderBounds => (renderMins, renderMaxs);

	/// <summary>ENT:Draw(): every client frame for a visible entity; the base_anim default draws the model.</summary>
	public virtual void Draw() => DrawModel();
	/// <summary>Entity:DrawModel(): drawn by the engine layer with the material override of the moment.</summary>
	public void DrawModel()
	{
		var w = World;
		w.RaiseRender( new RenderCall( "DrawModel", null, w.CurrentOverride, GetPos(), Vec3.Zero, 0, 0, 0, 0, GetColor(), this ) );
	}
	/// <summary>
	/// Entity:GetAttachment(id): { Pos, Ang }, null when the model has none. The engine entity answers for its own model; an entity without
	/// one (a scripted prop) answers from the attachment table of the original model (<see cref="ModelAttachments"/>, ShimRailgun.cs).
	/// </summary>
	public AttachmentPose? GetAttachment( int id ) => Backing?.GetAttachment( id ) ?? ScriptedAttachment( id );
	/// <summary>Player:GetViewModel().</summary>
	public Entity? GetViewModel() => World.ViewModelProvider?.Invoke( this );
}

public static partial class Gmod
{
	/// <summary>DynamicLight(index).</summary>
	public static DLight DynamicLight( int index )
	{
		var d = new DLight { Index = index };
		GmodWorld.Current.RaiseDynamicLight( d );
		return d;
	}
	/// <summary>DynamicLight("5light"): GAP, the engine takes a number; a string that is no number reads as 0 (apple_core passes self:EntIndex().."light"), measured nowhere, stated here.</summary>
	public static DLight DynamicLight( string index ) => DynamicLight( double.TryParse( index, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n ) ? (int)n : 0 );
	/// <summary>FrameTime().</summary>
	public static double FrameTime() => GmodWorld.Current.FrameTimeValue;
	/// <summary>ParticleEmitter(pos).</summary>
	public static ParticleEmitter ParticleEmitter( Vec3 pos ) => new( pos );
	/// <summary>CreateClientConVar(name, default, save, userinfo).</summary>
	public static void CreateClientConVar( string name, double def, bool save, bool userinfo ) => GmodWorld.Current.ClientConVarDefaults[name] = Lua.Num( def );
	/// <summary>CreateMaterial(name, shader, params): a material with the parameters of the VMT.</summary>
	public static MaterialRef CreateMaterial( string name, string shader, Dictionary<string, object?> pars ) => new() { Name = name, Shader = shader, Params = pars };
}

public static partial class util
{
	/// <summary>
	/// util.KeyValuesToTable(text): the Valve KeyValues text as nested tables (keys lower case as GMod returns them). Sections become
	/// dictionaries, values strings; a number-looking value stays a string here, the callers compare no types.
	/// </summary>
	public static Dictionary<string, object?> KeyValuesToTable( string text )
	{
		var pos = 0;
		var t = ParseKeyValues( text, ref pos, false );
		// the root section's name is dropped: util.KeyValuesToTable("\"material\"{...}") is the table of its children
		if ( t.Count == 1 && t.Values.First() is Dictionary<string, object?> root ) return root;
		return t;
	}

	static Dictionary<string, object?> ParseKeyValues( string s, ref int i, bool inner )
	{
		var t = new Dictionary<string, object?>();
		while ( true )
		{
			var key = KvToken( s, ref i );
			if ( key == null ) return t;
			if ( key == "}" ) { if ( inner ) return t; continue; }
			var val = KvToken( s, ref i );
			if ( val == null ) return t;
			if ( val == "{" ) t[key.ToLowerInvariant()] = ParseKeyValues( s, ref i, true );
			else t[key.ToLowerInvariant()] = val;
		}
	}

	static string? KvToken( string s, ref int i )
	{
		while ( i < s.Length )
		{
			if ( char.IsWhiteSpace( s[i] ) ) { i++; continue; }
			if ( s[i] == '/' && i + 1 < s.Length && s[i + 1] == '/' ) { while ( i < s.Length && s[i] != '\n' ) i++; continue; }
			break;
		}
		if ( i >= s.Length ) return null;
		if ( s[i] == '{' || s[i] == '}' ) return s[i++].ToString();
		if ( s[i] == '"' )
		{
			var j = s.IndexOf( '"', i + 1 );
			if ( j < 0 ) j = s.Length;
			var tok = s.Substring( i + 1, j - i - 1 );
			i = Math.Min( j + 1, s.Length );
			return tok;
		}
		var st = i;
		while ( i < s.Length && !char.IsWhiteSpace( s[i] ) && s[i] != '{' && s[i] != '}' ) i++;
		return s.Substring( st, i - st );
	}
}


/// <summary>language.Add(key, text): GAP, the engine layer's localisation table; the calls are kept here.</summary>
public static class language
{
	public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> Strings = new();
	public static void Add( string key, string text ) => Strings[key] = text;
	/// <summary>language.GetPhrase(phrase): the text added for the phrase, the phrase itself when there is none (GAP: GMod's own .properties phrases are not loaded).</summary>
	public static string GetPhrase( string phrase ) => Strings.TryGetValue( phrase, out var t ) ? t : phrase;
}

/// <summary>killicon.Add(class, material, color): GAP, the engine layer draws the kill feed; the calls are kept here.</summary>
public static class killicon
{
	public static readonly Dictionary<string, (string Material, WireColor Color)> Icons = new();
	public static void Add( string cls, string material, WireColor color ) => Icons[cls] = (material, color);
}
