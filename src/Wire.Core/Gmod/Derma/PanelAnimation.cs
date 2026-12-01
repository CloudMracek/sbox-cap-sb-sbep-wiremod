using System;
using System.Collections.Generic;
using static Wire.Gmod.Gmod;

namespace Wire.Gmod;

// ======================================================================================================================================
// garrysmod/lua/includes/extensions/client/panel/animation.lua (GMod)
// The engine calls self:AnimationThink() each frame before PANEL:Think (VguiEngine.ThinkTree).
// ======================================================================================================================================

/// <summary>The table NewAnimation returns: EndTime, StartTime, Ease, OnEnd, and the fields Think and the animations below put on it.</summary>
public sealed class PanelAnim
{
	public double EndTime, StartTime, Ease;
	public Action<PanelAnim, Panel>? OnEnd;
	/// <summary>anim.Think = function( anim, panel, fraction ).</summary>
	public Action<PanelAnim, Panel, double>? Think;

	// the fields of MoveTo / SizeTo / ColorTo / AlphaTo / MoveBy / LerpPositions (nil until set)
	public Vec3? StartPos, Pos, StartSize, Size;
	public bool SizeX, SizeY;
	public WireColor? StartColor, Color;
	public double? StartAlpha, Alpha;
	public double Speed;
	public bool UseGravity;
}

public static partial class math
{
	/// <summary>math.TimeFraction( Start, End, Current ) (includes/extensions/math.lua): ( Current - Start ) / ( End - Start ).</summary>
	public static double TimeFraction( double Start, double End, double Current ) => ( Current - Start ) / ( End - Start );
}

public partial class Panel
{
	/// <summary>self.Term / self.m_AnimList / self.m_AnimQueue / self.AnimationThink / self.LerpAnim (nil until set).</summary>
	public double? Term;
	public List<PanelAnim>? m_AnimList;
	public bool m_AnimQueue;
	public Action<Panel>? AnimationThink;
	public PanelAnim? LerpAnim;

	//[[---------------------------------------------------------
	//	Name: SetTerm
	//	Desc: Kill the panel at this time
	//-----------------------------------------------------------]]
	public void SetTerm( double term )
	{
		Term = SysTime() + term;
		SetAnimationEnabled( true );
	}

	//[[---------------------------------------------------------
	//	Name: AnimationThinkInternal
	//-----------------------------------------------------------]]
	public void AnimationThinkInternal()
	{
		var systime = SysTime();

		if ( Term != null && Term <= systime ) { Remove(); return; }
		if ( m_AnimList == null ) return; // -- This can happen if we only have term

		foreach ( var anim in m_AnimList.ToArray() )
		{
			if ( systime >= anim.StartTime )
			{
				var Fraction = math.TimeFraction( anim.StartTime, anim.EndTime, systime );
				Fraction = math.Clamp( Fraction, 0, 1 );

				if ( anim.Think != null )
				{
					var Frac = Math.Pow( Fraction, anim.Ease );

					// -- Ease of -1 == ease in out
					if ( anim.Ease < 0 )
					{
						Frac = Math.Pow( Fraction, 1.0 - ( ( Fraction - 0.5 ) ) );
					}
					else if ( anim.Ease > 0 && anim.Ease < 1 )
					{
						Frac = 1 - Math.Pow( 1 - Fraction, 1 / anim.Ease );
					}

					anim.Think( anim, this, Frac );
				}

				if ( Fraction == 1 )
				{
					if ( anim.OnEnd != null ) anim.OnEnd( anim, this );

					m_AnimList?.Remove( anim );
				}
			}
		}
	}

	//[[---------------------------------------------------------
	//	Name: SetAnimationEnabled
	//	Desc: Enables animations on a panel
	//-----------------------------------------------------------]]
	public void SetAnimationEnabled( bool b )
	{
		if ( !b )
		{
			AnimationThink = null;
			return;
		}

		if ( AnimationThink != null ) return;

		AnimationThink = p => p.AnimationThinkInternal();
	}

	public void Stop()
	{
		m_AnimList = new();
	}

	public void Queue()
	{
		m_AnimQueue = true;
	}

	public double AnimTail()
	{
		var last = SysTime();

		foreach ( var anim in m_AnimList! )
		{
			last = Math.Max( last, anim.EndTime );
		}

		return last;
	}

	//[[---------------------------------------------------------
	//	Name: NewAnimation
	//	Desc: Creates a new animation
	//-----------------------------------------------------------]]
	public PanelAnim NewAnimation( double length, double? delay = null, double? ease = null, Action<PanelAnim, Panel>? callback = null )
	{
		if ( delay == null ) delay = 0;
		if ( ease == null ) ease = -1;

		if ( m_AnimQueue )
		{
			delay = delay + AnimTail();
			m_AnimQueue = false;
		}
		else
		{
			delay = delay + SysTime();
		}

		var anim = new PanelAnim
		{
			EndTime = delay.Value + length,
			StartTime = delay.Value,
			Ease = ease.Value,
			OnEnd = callback,
		};

		SetAnimationEnabled( true );
		if ( m_AnimList == null ) m_AnimList = new();

		m_AnimList.Add( anim );

		return anim;
	}

	static void MoveThink( PanelAnim anim, Panel panel, double fraction )
	{
		if ( anim.StartPos == null ) anim.StartPos = new Vec3( panel.X, panel.Y, 0 );
		var pos = SourceMath.LerpVector( fraction, anim.StartPos.Value, anim.Pos!.Value );
		panel.SetPos( pos.X, pos.Y );
	}

	//[[---------------------------------------------------------
	//	Name: MoveTo
	//-----------------------------------------------------------]]
	public void MoveTo( double x, double y, double length, double? delay = null, double? ease = null, Action<PanelAnim, Panel>? callback = null )
	{
		if ( X == x && Y == y ) return;

		var anim = NewAnimation( length, delay, ease, callback );
		anim.Pos = new Vec3( x, y, 0 );
		anim.Think = MoveThink;
	}

	static void SizeThink( PanelAnim anim, Panel panel, double fraction )
	{
		if ( anim.StartSize == null ) { var (w, h) = panel.GetSize(); anim.StartSize = new Vec3( w, h, 0 ); }

		var size = SourceMath.LerpVector( fraction, anim.StartSize.Value, anim.Size!.Value );

		if ( anim.SizeX && anim.SizeY )
		{
			panel.SetSize( size.X, size.Y );
		}
		else if ( anim.SizeX )
		{
			panel.SetWide( size.X );
		}
		else
		{
			panel.SetTall( size.Y );
		}

		if ( panel.GetDock() > 0 )
		{
			panel.InvalidateParent();
		}
	}

	//[[---------------------------------------------------------
	//	Name: SizeTo
	//-----------------------------------------------------------]]
	public PanelAnim SizeTo( double w, double h, double length, double? delay = null, double? ease = null, Action<PanelAnim, Panel>? callback = null )
	{
		var anim = NewAnimation( length, delay, ease, callback );

		anim.SizeX = w != -1;
		anim.SizeY = h != -1;

		if ( !anim.SizeX ) w = GetWide();
		if ( !anim.SizeY ) h = GetTall();

		anim.Size = new Vec3( w, h, 0 );

		anim.Think = SizeThink;
		return anim;
	}

	//[[---------------------------------------------------------
	//	Name: SlideUp
	//-----------------------------------------------------------]]
	public void SlideUp( double length )
	{
		var height = GetTall();
		var anim = SizeTo( -1, 0, length );
		anim.OnEnd = ( _, _ ) =>
		{
			SetVisible( false );
			SetTall( height );
		};
	}

	//[[---------------------------------------------------------
	//	Name: SlideDown
	//-----------------------------------------------------------]]
	public void SlideDown( double length )
	{
		var height = GetTall();
		SetVisible( true );
		SetTall( 0 );

		var anim = SizeTo( -1, height, length );
	}

	static void ColorThink( PanelAnim anim, Panel panel, double fraction )
	{
		if ( anim.StartColor == null ) anim.StartColor = panel.GetColor();

		var s = anim.StartColor.Value;
		var c = anim.Color!.Value;
		panel.SetColor( new WireColor( Lerp( fraction, s.R, c.R ),
						Lerp( fraction, s.G, c.G ),
						Lerp( fraction, s.B, c.B ),
						Lerp( fraction, s.A, c.A ) ) );
	}

	//[[---------------------------------------------------------
	//	Name: ColorTo
	//-----------------------------------------------------------]]
	public void ColorTo( WireColor col, double length, double? delay = null, Action<PanelAnim, Panel>? callback = null )
	{
		// -- We can only use this on specific panel types!
		// if ( !self.SetColor ) then return end
		// if ( !self.GetColor ) then return end
		// GAP: every shim Panel has SetColor / GetColor (in GMod only the Label based and Lua controls that define them); the check always passes.

		var anim = NewAnimation( length, delay, null, callback );
		anim.Color = col;
		anim.Think = ColorThink;
	}

	static void AlphaThink( PanelAnim anim, Panel panel, double fraction )
	{
		if ( anim.StartAlpha == null ) anim.StartAlpha = panel.GetAlpha();

		panel.SetAlpha( Lerp( fraction, anim.StartAlpha.Value, anim.Alpha!.Value ) );
	}

	//[[---------------------------------------------------------
	//	Name: AlphaTo
	//-----------------------------------------------------------]]
	public void AlphaTo( double alpha, double length, double? delay = null, Action<PanelAnim, Panel>? callback = null )
	{
		var anim = NewAnimation( length, delay, null, callback );
		anim.Alpha = alpha;
		anim.Think = AlphaThink;
	}

	static void MoveByThink( PanelAnim anim, Panel panel, double fraction )
	{
		if ( anim.StartPos == null )
		{
			anim.StartPos = new Vec3( panel.X, panel.Y, 0 );
			anim.Pos = anim.StartPos.Value + anim.Pos!.Value;
		}

		var pos = SourceMath.LerpVector( fraction, anim.StartPos.Value, anim.Pos!.Value );
		panel.SetPos( pos.X, pos.Y );
	}

	//[[---------------------------------------------------------
	//	Name: MoveBy
	//-----------------------------------------------------------]]
	public void MoveBy( double x, double y, double length, double? delay = null, double? ease = null, Action<PanelAnim, Panel>? callback = null )
	{
		var anim = NewAnimation( length, delay, ease, callback );
		anim.Pos = new Vec3( x, y, 0 );
		anim.Think = MoveByThink;
	}

	/// <summary>panel.TargetPos (LerpPositions; nil until set).</summary>
	public Vec3? TargetPos;
	/// <summary>self.SetPosReal / self.GetPosReal: the SetPos / GetPos LerpPositions moved aside (nil until then).</summary>
	public Action<Panel, double, double>? SetPosReal;
	public Func<Panel, (double X, double Y)>? GetPosReal;

	// -- This code is bad and will run forever, never reaching the targetpos.
	static void LerpPositions( PanelAnim anim, Panel panel )
	{
		if ( panel.TargetPos == null ) return;

		var Speed = FrameTime() * 100 * anim.Speed;
		var Pos = new Vec3( panel.X, panel.Y, 0 );
		var Distance = panel.TargetPos.Value - Pos;
		var Length = Distance.Length;

		if ( anim.UseGravity && Length > 1 )
		{
			Speed = Speed * ( Length * 0.1 );
		}
		else
		{
			Speed = Speed * 10;
		}

		if ( Length < Speed )
		{
			panel.SetPosReal!( panel, panel.TargetPos.Value.X, panel.TargetPos.Value.Y );
			panel.TargetPos = null;
			return;
		}

		if ( Length != 0 ) Distance = Distance / Length; // Distance:Normalize()
		Distance = Pos + ( Distance * Speed );

		panel.SetPosReal!( panel, Distance.X, Distance.Y );
	}

	static void NewSetPos( Panel self, double x, double y )
	{
		self.TargetPos = new Vec3( x, y, 0 );
	}

	static (double X, double Y) NewGetPos( Panel self )
	{
		return (self.TargetPos!.Value.X, self.TargetPos.Value.Y);
	}

	/// <summary>The engine Panel:SetPos / GetPos (what self.SetPos / self.GetPos are before a script replaces them).</summary>
	static readonly Action<Panel, double, double> EngineSetPos = ( p, x, y ) => { p.X = x; p.Y = y; };
	static readonly Func<Panel, (double X, double Y)> EngineGetPos = p => (p.X, p.Y);

	//[[---------------------------------------------------------
	//	Name: LerpPositions
	//-----------------------------------------------------------]]
	public void LerpPositions( double speed, bool usegravity )
	{
		if ( SetPosReal != null ) return;

		var (px, py) = GetPos();
		NewSetPos( this, px, py );

		SetPosReal = SetPosFn ?? EngineSetPos;
		SetPosFn = NewSetPos;
		GetPosReal = GetPosFn ?? EngineGetPos;
		GetPosFn = NewGetPos;

		LerpAnim = NewAnimation( 86400 );
		LerpAnim.Speed = speed;
		LerpAnim.UseGravity = usegravity;
		LerpAnim.Think = ( anim, panel, _ ) => LerpPositions( anim, panel );
	}

	//
	// DisableLerp
	//
	public void DisableLerp()
	{
		LerpAnim = null;
		SetPosFn = SetPosReal;
		GetPosFn = GetPosReal;
	}
}
