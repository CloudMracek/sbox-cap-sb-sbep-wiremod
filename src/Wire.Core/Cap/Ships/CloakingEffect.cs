using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Gmod
{
	public partial class Entity
	{
		/// <summary>ent.CurrentCloak: the running cloaking effect of the entity (nil when none).</summary>
		public EffectBase? CurrentCloak;
	}
}

namespace Wire.Cap.Ships
{
	/// <summary>
	/// lua/effects/cloaking.lua (Cloaking Effect for GarrysMod10, Copyright (C) 2007 aVoN): the shader and the fade of a cloaking entity, plus the
	/// animations of the Puddle Jumper (RononDex). <c>self.Draw</c> of the Lua is DrawFlag here: Entity.Draw() is a method of the shim.
	/// </summary>
	public sealed class CloakingEffect : EffectBase
	{
		static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

		// if (StarGate==nil or StarGate.MaterialCopy==nil) then return end
		// EFFECT.Material = StarGate.MaterialCopy("CloakingMuzzle","models/shadertest/predator");
		public static readonly MaterialRef Material_ = StarGate.MaterialCopy( "CloakingMuzzle", "models/shadertest/predator" );
		public MaterialRef Material = Material_;

		static Dictionary<Entity, List<Entity>> Friends = new();

		/// <summary>The file level part: net.Receive("Stargate.Cloak.Friends") and effects.Register, once per world.</summary>
		public static void Load( GmodWorld w )
		{
			w.RegisterEffect( "cloaking", () => new CloakingEffect() );
			net.Receive( "Stargate.Cloak.Friends", len =>
			{
				var tbl = new Dictionary<Entity, List<Entity>>();
				foreach ( var (k, v) in Friends )
				{
					if ( IsValid( k ) ) tbl[k] = v;
				}
				Friends = tbl;
				var ent = net.ReadEntity();
				if ( !IsValid( ent ) ) return;
				var friends = net.ReadTable();
				Friends[ent!] = friends as List<Entity> ?? ( friends as System.Collections.IEnumerable )?.Cast<object?>().OfType<Entity>().ToList() ?? new List<Entity>();
			} );
		}

		public bool Engage;
		public double LifeTime, Created;
		public bool UseShader, NoShader, PermaDraw, DrawFlag, HasBeenDrawn, StartAnim;
		public WireColor Color;
		public Entity? Parent;
		/// <summary>self.Entity.NextUse = {TogglePods = CurTime(), ToggleDoor = CurTime(), ToggleBulk = CurTime(), ToggleWeps = CurTime(),}</summary>
		public Dictionary<string, double> NextUse = new();
		public int WepSeq, DoorSeq, BulkSeq, PodSeq;

		//################### Init @aVoN
		public override void Init( EffectData data )
		{
			var e = data.GetEntity();
			if ( e == LocalPlayer() ) return; // Do not draw this on me. Looks ugly
			if ( !IsValid( e ) ) return;
			var mdl = e!.GetModel();
			if ( !( mdl != null && mdl != "" && mdl != "models/error.mdl" ) ) return;
			var scale = data.GetScale();
			//###################Define, what we are currently doing: Engage cloak or disengage?
			var time = CurTime();
			if ( scale > 0 )
			{
				Engage = true;
			}
			else if ( scale < 0 )
			{
				Engage = false;
			}
			else return;
			LifeTime = Math.Abs( scale );
			Created = time;
			//################### Use shaders (Config)?
			if ( LifeTime > 1 )
			{
				UseShader = StarGate.VisualsMisc( "cl_cloaking_shader" );
			}
			else
			{
				UseShader = StarGate.VisualsMisc( "cl_cloaking_hitshader" );
			}
			//################### Disable shaders entity based?
			if ( e.GetClass() == "prop_ragdoll" || e.IsPlayer() || e.IsNPC() )
			{
				NoShader = true;
			}
			//################### Old effect still running? - Tell the old effect our data instead of creating a new effect instead
			if ( IsValid( e.CurrentCloak ) )
			{
				var cur = (CloakingEffect)e.CurrentCloak!;
				cur.UseShader = UseShader;
				if ( cur.PermaDraw ) // Permadraw
				{
					if ( Engage )
					{
						if ( LifeTime <= 1 && ( cur.LifeTime <= 1 || ( cur.LifeTime + cur.Created < time ) ) )
						{
							// Never mind, just a hit effect. Draw this!
							cur.LifeTime = LifeTime;
							cur.Created = time;
						}
						return; // KEEP OLD
					}
					cur.Remove();
				}
				else // Normal draw
				{
					if ( cur.LifeTime == LifeTime )
					{
						if ( cur.Engage == Engage )
						{
							cur.Created = time;
							return; // KEEP OLD
						}
						Created = 2 * time - cur.LifeTime - cur.Created; // Make it start fading where the other effect stopped before
						cur.Remove();
					}
					else if ( LifeTime > cur.LifeTime )
					{
						cur.Remove();
					}
					else return; // KEEP OLD
				}
			}
			var color = e.GetNetworkedVector( "cloak_color", new Vec3( 255, 255, 255 ) );
			var alpha = e.GetNWInt( "alpha", 255 );
			var pos = e.GetPos();
			Color = GmodLib.Color( color.X, color.Y, color.Z, alpha );
			Entity.SetModel( mdl );
			Entity.SetPos( pos );
			Entity.SetMaterial( e.GetMaterial() );
			Entity.SetAngles( e.GetAngles() );
			Entity.SetSkin( e.GetSkin() );
			Entity.SetParent( e );
			Entity.SetRenderMode( RENDERMODE_TRANSALPHA );
			double start_alpha = 1;
			if ( Engage && LifeTime > 1 ) start_alpha = 255; // Only 255 alpha, when it's not a short flicker (less than 1 sec) or when it engages the field (aka starts cloaking)
			Entity.SetColor( GmodLib.Color( Color.R, Color.G, Color.B, start_alpha ) );
			Parent = e;
			NextUse = new() { ["TogglePods"] = CurTime(), ["ToggleDoor"] = CurTime(), ["ToggleBulk"] = CurTime(), ["ToggleWeps"] = CurTime() }; // Jumper Settings
			e.CurrentCloak = this;

			DrawFlag = true;
		}

		/// <summary>self.Parent.CloakData: the CloakData of the jumper (cl_init.lua of puddle_jumper).</summary>
		PuddleJumperCl.CloakDataTable? CloakData => ( Parent as PuddleJumperCl )?.CloakDataSelf;

		//################### The Functions below are to do with the Jumper, I.E it's animations @ Liam0102(RononDex)
		public void ToggleJumperWeps( bool instant = false )
		{
			var e = Entity;
			var cd = CloakData!;

			if ( NextUse["ToggleWeps"] < CurTime() )
			{
				if ( cd.WepPods )
				{
					WepSeq = e.LookupSequence( "wepo" );
				}
				else
				{
					WepSeq = e.LookupSequence( "wepc" );
				}
				e.ResetSequence( WepSeq );
				e.SetPlaybackRate( 1 );
				NextUse["ToggleWeps"] = CurTime() + 1;
			}
		}

		public void ToggleJumperDoor( bool instant = false )
		{
			var e = Entity;
			var cd = CloakData!;

			if ( NextUse["ToggleDoor"] < CurTime() )
			{
				if ( cd.Door )
				{
					if ( cd.BulkHead )
					{
						DoorSeq = e.LookupSequence( "bodoorc" );
					}
					else
					{
						DoorSeq = e.LookupSequence( "bcdoorc" );
					}
				}
				else
				{
					if ( cd.BulkHead )
					{
						DoorSeq = e.LookupSequence( "bodooro" );
					}
					else
					{
						DoorSeq = e.LookupSequence( "bcdooro" );
					}
				}
				e.ResetSequence( DoorSeq );
				e.SetPlaybackRate( 0.675 );
				NextUse["ToggleWeps"] = CurTime() + 1;
			}
		}

		public void ToggleJumperBulkHead( bool instant = false )
		{
			var e = Entity;
			var cd = CloakData!;

			if ( NextUse["ToggleBulk"] < CurTime() )
			{
				if ( cd.BulkHead )
				{
					if ( cd.Door )
					{
						BulkSeq = e.LookupSequence( "dobulkc" );
					}
					else
					{
						BulkSeq = e.LookupSequence( "dcbulkc" );
					}
				}
				else
				{
					if ( cd.Door )
					{
						BulkSeq = e.LookupSequence( "dobulko" );
					}
					else
					{
						BulkSeq = e.LookupSequence( "dcbulko" );
					}
				}
				e.ResetSequence( BulkSeq );
				e.SetPlaybackRate( 0.8 );
				NextUse["ToggleWeps"] = CurTime() + 1;
			}
		}

		public void ToggleJumperPods( bool instant = false )
		{
			var e = Entity;
			var cd = CloakData!;

			if ( NextUse["TogglePods"] < CurTime() )
			{
				if ( cd.Pods )
				{
					PodSeq = e.LookupSequence( "epodo" );
				}
				else
				{
					PodSeq = e.LookupSequence( "epodc" );
				}
				e.ResetSequence( PodSeq );
				e.SetPlaybackRate( 0.9 );
				NextUse["TogglePods"] = CurTime() + 1;
			}
		}

		public void CheckJumper()
		{
			if ( Parent!.GetClass() == "puddle_jumper" )
			{
				if ( CloakData!.Cloaked )
				{
					if ( IsValid( Entity ) )
					{
						if ( !StartAnim )
						{
							var cd = CloakData;
							var e = Entity;
							if ( cd.Pods )
							{
								e.ResetSequence( e.LookupSequence( "epodc" ) );
							}
							else if ( cd.WepPods )
							{
								e.ResetSequence( e.LookupSequence( "wepc" ) );
							}
							else if ( cd.Door )
							{
								if ( cd.BulkHead )
								{
									e.ResetSequence( e.LookupSequence( "bodoorc" ) );
								}
								else
								{
									e.ResetSequence( e.LookupSequence( "bcdoorc" ) );
								}
							}
							else if ( cd.BulkHead )
							{
								if ( !cd.Door )
								{
									e.ResetSequence( e.LookupSequence( "dcbulkc" ) );
								}

								//elseif(cd.BulkHead) then
								//	if(cd.Door) then
								//		e:ResetSequence(e:LookupSequence("dobulkc"));
								//	else
								//		e:ResetSequence(e:LookupSequence("dcbulkc"));
								//	end
							}
							StartAnim = true;
						}
					}
				}
			}
		}

		//################### Think @aVoN
		public override bool Think()
		{
			DrawFlag = Created + LifeTime > CurTime();
			if ( !IsValid( Parent ) ) return false; // We aren't valid - Stop us!

			CheckJumper();

			var draw = DrawFlag || PermaDraw; // Should we draw?
			if ( draw && !HasBeenDrawn ) // We shall draw but we haven't been drawn yet. Force a draw (mostly for "VisibleForOwner")
			{
				Render( true );
				return true;
			}
			if ( !draw ) Render( true ); // We shall not draw anymore - so we died! Anyway, run the drawhook atleast one time (force) so the color etc is getting reset
			return draw;
		}

		//################### Render the effect @aVoN
		public override void Render() => Render( false );

		public void Render( bool draw_anyway )
		{
			if ( !IsValid( Parent ) )
			{
				DrawFlag = false;
				PermaDraw = false;
				return; // FIXME: Add some drawstuff in here...
			}
			if ( !( DrawFlag || PermaDraw || draw_anyway ) ) return;
			HasBeenDrawn = true;
			// Must be calced everytime (gay server->client delay)
			var color = Parent!.GetNWVector( "cloak_color", new Vec3( 255, 255, 255 ) );
			var alpha = Parent.GetNWInt( "alpha", 255 );
			Color = GmodLib.Color( color.X, color.Y, color.Z, alpha );
			var multiply = ( Created + LifeTime - CurTime() ) / LifeTime;
			double refract = 0; // Dummy
			//################### Lifetime <= 1 means: do a sinus fade effec instead of a linear 255->0 or 0->255
			if ( LifeTime <= 1 )
			{
				multiply = Math.Sin( Math.PI * ( 1 - multiply ) ) / 3;
				refract = multiply;
			}
			else
			{
				refract = Math.Sin( Math.PI * ( 1 - Math.Pow( multiply, 2 ) ) );
				if ( !Engage ) multiply = 1 - multiply; // We are fading out
				refract = refract * Math.Exp( -3 * multiply ); // Add a bit damping to the effect!
			}
			double min_alpha = 1;
			var alpha2 = Color.A * multiply;
			//################### To show this only to the Owner, we need to do this...
			var immune = Parent.GetNWEntity( "cloak_player" );
			if ( immune != null )
			{
				if ( immune == LocalPlayer() || ( CPPI && Friends.TryGetValue( immune, out var fr ) && fr.Contains( LocalPlayer() ) ) )
				{
					min_alpha = 130;
					if ( Engage ) PermaDraw = true;
				}
			}
			alpha2 = math.Clamp( alpha2, min_alpha, Color.A ); // Avoids some ugly sideeffects if your uncloaking from "Visible for owner" mode
			if ( NoShader )
			{
				Parent.SetColor( GmodLib.Color( Color.R, Color.G, Color.B, alpha2 ) );
			}
			else
			{
				// Permanently setting of the color
				Entity.DrawModel();
				Entity.AutomaticFrameAdvance = true;
				Entity.SetColor( GmodLib.Color( Color.R, Color.G, Color.B, alpha2 ) );
				if ( !DrawFlag ) return;
				//################### Refract is always limited to time. But not the "always-drawing" above for the owner
				if ( !UseShader || Material == null ) return;
				Material.SetFloat( "$refractamount", refract );
				render.UpdateScreenEffectTexture();
				render.MaterialOverride( Material );
				Entity.DrawModel();
				render.MaterialOverride( null );
			}
		}
	}
}
