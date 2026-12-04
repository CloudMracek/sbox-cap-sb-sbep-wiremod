#pragma warning disable CS0162 // the CLIENT / SERVER consts of the shim keep the "if CLIENT" blocks of the Lua; the engine layer runs the client ones
using System;
using System.Collections.Generic;
using System.Linq;
using Wire.Gmod;
using static Wire.Gmod.Gmod;
using static Wire.Gmod.GmodConst;
using GmodLib = Wire.Gmod.Gmod;

namespace Wire.Cap.Weapons;

/// <summary>
/// The "SWEP Construction Kit base code" (Clavus, facepunch.com/threads/1032378) that goauld_dhd, lsd, sg_adrenaline and v_virus copy into their Lua files:
/// from SWEP:Initialize's client block to the end of the file (CreateModels, ViewModelDrawn, DrawWorldModel, UpdateBonePositions, ResetBonePositions, ...).
/// The C# is the one of weapon_gdo.lua (same kit), kept once instead of four times; each weapon overrides Initialize / OnRemove where its Lua differs
/// (the diff of the kits: lsd adds the scanner sound, weapon_gdo the GDO text display; goauld_dhd, sg_adrenaline and v_virus are identical).
/// </summary>
public abstract class SwepConstructionKit : Swep
{
	static bool IsValid( Entity? e ) => Wire.Gmod.Gmod.IsValid( e );

	public Dictionary<string, SwepElement>? VElements;
	public Dictionary<string, SwepElement>? WElements;
	public Dictionary<string, SwepBoneMod>? ViewModelBoneMods;
	public bool? ShowViewModel;
	public List<string>? vRenderOrder, wRenderOrder;

	/// <summary>The "if CLIENT then" block of Initialize (the engine layer calls it on the client's instance; the shim consts say SERVER).</summary>
	public void InitializeClient()
	{
		// Create a new table for every weapon instance
		VElements = FullCopy( VElements );
		WElements = FullCopy( WElements );
		ViewModelBoneMods = FullCopy( ViewModelBoneMods );

		CreateModels( VElements ); // create viewmodels
		CreateModels( WElements ); // create worldmodels

		// init view model bone build function
		if ( IsValid( Owner ) )
		{
			var vm = Owner!.GetViewModel();
			if ( IsValid( vm ) )
			{
				ResetBonePositions( vm! );

				// Init viewmodel visibility
				if ( ShowViewModel == null || ShowViewModel == true )
				{
					vm!.SetColor( GmodLib.Color( 255, 255, 255, 255 ) );
				}
				else
				{
					// we set the alpha to 1 instead of 0 because else ViewModelDrawn stops being called
					vm!.SetColor( GmodLib.Color( 255, 255, 255, 1 ) );
					// ^ stopped working in GMod 13 because you have to do Entity:SetRenderMode(1) for translucency to kick in
					// however for some reason the view model resets to render mode 0 every frame so we just apply a debug material to prevent it from drawing
					vm.SetMaterial( "Debug/hsv" );
				}
			}
		}
	}

	public override bool Holster()
	{
		if ( CLIENT && IsValid( Owner ) )
		{
			var vm = Owner!.GetViewModel();
			if ( IsValid( vm ) )
			{
				ResetBonePositions( vm! );
			}
		}

		return true;
	}
	public override void OnRemove()
	{
		Holster();
	}

	// if CLIENT then

	// SWEP.vRenderOrder = nil
	public void ViewModelDrawn()
	{
		var vm = Owner!.GetViewModel();
		if ( !IsValid( vm ) ) return;

		if ( VElements == null ) return;

		UpdateBonePositions( vm! );

		if ( vRenderOrder == null )
		{
			// we build a render order because sprites need to be drawn after models
			vRenderOrder = new();

			foreach ( var (k, v) in VElements )
			{
				if ( v.type == "Model" )
				{
					vRenderOrder.Insert( 0, k );
				}
				else if ( v.type == "Sprite" || v.type == "Quad" )
				{
					vRenderOrder.Add( k );
				}
			}
		}

		foreach ( var name in vRenderOrder.ToArray() )
		{
			if ( !VElements.TryGetValue( name, out var v ) ) { vRenderOrder = null; break; }
			if ( v.hide ) continue;

			var model = v.modelEnt;
			var sprite = v.spriteMaterial;

			if ( v.bone == null ) continue;

			var po = GetBoneOrientation( VElements, v, vm! );

			if ( po == null ) continue;
			var pos = po.Value.Pos; var ang = po.Value.Ang;

			DrawElement( v, model, sprite, pos, ang );
		}
	}

	/// <summary>The body shared by the element loops of ViewModelDrawn and DrawWorldModel (the Lua repeats it in both).</summary>
	void DrawElement( SwepElement v, ClientModel? model, MaterialRef? sprite, Vec3 pos, Ang ang )
	{
		if ( v.type == "Model" && model != null && model.IsValid() )
		{
			var d = SourceMath.AngleVectors( ang );
			model.SetPos( pos + d.Forward * v.pos.X + d.Right * v.pos.Y + d.Up * v.pos.Z );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, v.angle.Y );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Right, v.angle.P );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Forward, v.angle.R );

			model.SetAngles( ang );
			//model:SetModelScale(v.size)
			var matrix = Matrix();
			matrix.Scale( v.size );
			model.EnableMatrix( "RenderMultiply", matrix );

			if ( v.material == "" )
			{
				model.SetMaterial( "" );
			}
			else if ( model.GetMaterial() != v.material )
			{
				model.SetMaterial( v.material );
			}

			if ( v.skin != null && v.skin != model.GetSkin() )
			{
				model.SetSkin( v.skin.Value );
			}

			if ( v.bodygroup != null )
			{
				foreach ( var (k, bv) in v.bodygroup )
				{
					if ( model.GetBodygroup( k ) != bv )
					{
						model.SetBodygroup( k, bv );
					}
				}
			}

			if ( v.surpresslightning )
			{
				render.SuppressEngineLighting( true );
			}

			render.SetColorModulation( v.color.R / 255, v.color.G / 255, v.color.B / 255 );
			render.SetBlend( v.color.A / 255 );
			model.DrawModel();
			render.SetBlend( 1 );
			render.SetColorModulation( 1, 1, 1 );

			if ( v.surpresslightning )
			{
				render.SuppressEngineLighting( false );
			}
		}
		else if ( v.type == "Sprite" && sprite != null )
		{
			var d = SourceMath.AngleVectors( ang );
			var drawpos = pos + d.Forward * v.pos.X + d.Right * v.pos.Y + d.Up * v.pos.Z;
			render.SetMaterial( sprite );
			render.DrawSprite( drawpos, v.size.X, v.size.Y, v.color );
		}
		else if ( v.type == "Quad" && v.draw_func != null )
		{
			var d = SourceMath.AngleVectors( ang );
			var drawpos = pos + d.Forward * v.pos.X + d.Right * v.pos.Y + d.Up * v.pos.Z;
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, v.angle.Y );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Right, v.angle.P );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Forward, v.angle.R );

			cam.Start3D2D( drawpos, ang, v.size.X ); // cam.Start3D2D(drawpos, ang, v.size): the scale argument is a number in GMod, the x of the size is used
			v.draw_func( this );
			cam.End3D2D();
		}
	}

	// SWEP.wRenderOrder = nil
	public void DrawWorldModel()
	{
		if ( !GetNWBool( "WorldNoDraw" ) )
		{
			DrawModel();
		}

		if ( WElements == null ) return;

		if ( wRenderOrder == null )
		{
			wRenderOrder = new();

			foreach ( var (k, v) in WElements )
			{
				if ( v.type == "Model" )
				{
					wRenderOrder.Insert( 0, k );
				}
				else if ( v.type == "Sprite" || v.type == "Quad" )
				{
					wRenderOrder.Add( k );
				}
			}
		}

		Entity bone_ent;
		if ( IsValid( Owner ) )
		{
			bone_ent = Owner!;
		}
		else
		{
			// when the weapon is dropped
			bone_ent = this;
		}

		foreach ( var name in wRenderOrder.ToArray() )
		{
			if ( !WElements.TryGetValue( name, out var v ) ) { wRenderOrder = null; break; }
			if ( v.hide ) continue;

			(Vec3 Pos, Ang Ang)? po;

			if ( v.bone != null )
			{
				po = GetBoneOrientation( WElements, v, bone_ent );
			}
			else
			{
				po = GetBoneOrientation( WElements, v, bone_ent, "ValveBiped.Bip01_R_Hand" );
			}

			if ( po == null ) continue;

			var model = v.modelEnt;
			var sprite = v.spriteMaterial;

			DrawElement( v, model, sprite, po.Value.Pos, po.Value.Ang );
		}
	}

	public (Vec3 Pos, Ang Ang)? GetBoneOrientation( Dictionary<string, SwepElement> basetab, SwepElement tab, Entity ent, string? bone_override = null )
	{
		Vec3 pos; Ang ang;
		if ( tab.rel != null && tab.rel != "" )
		{
			if ( !basetab.TryGetValue( tab.rel, out var v ) ) return null;

			// Technically, if there exists an element with the same name as a bone
			// you can get in an infinite loop. Let's just hope nobody's that stupid.
			var po = GetBoneOrientation( basetab, v, ent );

			if ( po == null ) return null;
			pos = po.Value.Pos; ang = po.Value.Ang;

			var d = SourceMath.AngleVectors( ang );
			pos = pos + d.Forward * v.pos.X + d.Right * v.pos.Y + d.Up * v.pos.Z;
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Up, v.angle.Y );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Right, v.angle.P );
			ang = SourceMath.RotateAroundAxis( ang, SourceMath.AngleVectors( ang ).Forward, v.angle.R );
		}
		else
		{
			var bone = ent.LookupBone( bone_override ?? tab.bone );

			if ( bone == null ) return null;

			pos = Vector( 0, 0, 0 ); ang = new Ang( 0, 0, 0 );
			var m = ent.GetBoneMatrix( bone.Value );
			if ( m != null )
			{
				pos = m.Value.Pos; ang = m.Value.Ang; // m:GetTranslation(), m:GetAngles()
			}

			if ( IsValid( Owner ) && Owner!.IsPlayer() &&
				ent == Owner.GetViewModel() && ViewModelFlip )
			{
				ang = ang with { R = -ang.R }; // Fixes mirrored models
			}
		}

		return (pos, ang);
	}

	public void CreateModels( Dictionary<string, SwepElement>? tab )
	{
		if ( tab == null ) return;

		// Create the clientside models here because Garry says we can't do it in the render hook
		foreach ( var (k, v) in tab )
		{
			if ( v.type == "Model" && v.model != null && v.model != "" && ( !( v.modelEnt != null && v.modelEnt.IsValid() ) || v.createdModel != v.model ) &&
					FindMdl( v.model ) && FileExists( v.model ) )
			{
				v.modelEnt = ClientsideModel( v.model, RENDER_GROUP_VIEW_MODEL_OPAQUE );
				if ( v.modelEnt != null && v.modelEnt.IsValid() )
				{
					v.modelEnt.SetPos( GetPos() );
					v.modelEnt.SetAngles( GetAngles() );
					v.modelEnt.SetParent( this );
					v.modelEnt.SetNoDraw( true );
					v.createdModel = v.model;
				}
				else
				{
					v.modelEnt = null;
				}
			}
			else if ( v.type == "Sprite" && v.sprite != null && v.sprite != "" && ( v.spriteMaterial == null || v.createdSprite != v.sprite )
				&& FileExists( "materials/" + v.sprite + ".vmt" ) )
			{
				var name = v.sprite + "-";
				var pars = new Dictionary<string, object?> { ["$basetexture"] = v.sprite };
				// make sure we create a unique name based on the selected options
				var tocheck = new (string Name, bool Value)[] { ("nocull", v.nocull), ("additive", v.additive), ("vertexalpha", v.vertexalpha), ("vertexcolor", v.vertexcolor), ("ignorez", v.ignorez) };
				foreach ( var (j, on) in tocheck )
				{
					if ( on )
					{
						pars["$" + j] = 1.0;
						name = name + "1";
					}
					else
					{
						name = name + "0";
					}
				}

				v.createdSprite = v.sprite;
				v.spriteMaterial = CreateMaterial( name, "UnlitGeneric", pars );
			}
		}
	}

	/// <summary>string.find(v.model, ".mdl"): the dot is a pattern wildcard.</summary>
	static bool FindMdl( string s )
	{
		for ( var i = 0; i + 4 <= s.Length; i++ )
			if ( s.Substring( i + 1, 3 ) == "mdl" ) return true;
		return false;
	}

	static Dictionary<string, SwepBoneMod>? allbones;
	const bool hasGarryFixedBoneScalingYet = false;

	public void UpdateBonePositions( Entity vm )
	{
		if ( ViewModelBoneMods != null )
		{
			// if (!vm:GetBoneCount()) then return end: a number is never false in Lua

			// !! WORKAROUND !! //
			// We need to check all model names :/
			var loopthrough = ViewModelBoneMods;
			if ( !hasGarryFixedBoneScalingYet )
			{
				allbones = new();
				for ( var i = 0; i <= vm.GetBoneCount(); i++ )
				{
					var bonename = vm.GetBoneName( i );
					if ( ViewModelBoneMods.TryGetValue( bonename, out var bm ) )
					{
						allbones[bonename] = bm;
					}
					else
					{
						allbones[bonename] = new SwepBoneMod
						{
							scale = Vector( 1, 1, 1 ),
							pos = Vector( 0, 0, 0 ),
							angle = new Ang( 0, 0, 0 ),
						};
					}
				}

				loopthrough = allbones;
			}
			// !! ----------- !! //

			foreach ( var (k, v) in loopthrough.ToArray() )
			{
				var bone = vm.LookupBone( k );
				if ( bone == null ) continue;

				// !! WORKAROUND !! //
				var s = Vector( v.scale.X, v.scale.Y, v.scale.Z );
				var p = Vector( v.pos.X, v.pos.Y, v.pos.Z );
				var ms = Vector( 1, 1, 1 );
				if ( !hasGarryFixedBoneScalingYet )
				{
					var cur = vm.GetBoneParent( bone.Value );
					while ( cur >= 0 )
					{
						var pscale = loopthrough[vm.GetBoneName( cur )].scale;
						ms = new Vec3( ms.X * pscale.X, ms.Y * pscale.Y, ms.Z * pscale.Z );
						cur = vm.GetBoneParent( cur );
					}
				}

				s = new Vec3( s.X * ms.X, s.Y * ms.Y, s.Z * ms.Z );
				// !! ----------- !! //

				if ( vm.GetManipulateBoneScale( bone.Value ) != s )
				{
					vm.ManipulateBoneScale( bone.Value, s );
				}
				if ( vm.GetManipulateBoneAngles( bone.Value ) != v.angle )
				{
					vm.ManipulateBoneAngles( bone.Value, v.angle );
				}
				if ( vm.GetManipulateBonePosition( bone.Value ) != p )
				{
					vm.ManipulateBonePosition( bone.Value, p );
				}
			}
		}
		else
		{
			ResetBonePositions( vm );
		}
	}

	public void ResetBonePositions( Entity vm )
	{
		// if (!vm:GetBoneCount()) then return end: a number is never false in Lua
		for ( var i = 0; i <= vm.GetBoneCount(); i++ )
		{
			vm.ManipulateBoneScale( i, Vector( 1, 1, 1 ) );
			vm.ManipulateBoneAngles( i, new Ang( 0, 0, 0 ) );
			vm.ManipulateBonePosition( i, Vector( 0, 0, 0 ) );
		}
	}

	/**************************
		Global utility code
	**************************/

	// Fully copies the table, meaning all tables inside this table are copied too and so on (normal table.Copy copies only their reference).
	// Does not copy entities of course, only copies their reference.
	// WARNING: do not use on tables that contain themselves somewhere down the line or you'll get an infinite loop
	// function table.FullCopy( tab ): the tables of this SWEP are typed, so one overload per table.
	public static Dictionary<string, SwepElement>? FullCopy( Dictionary<string, SwepElement>? tab )
	{
		if ( tab == null ) return null;

		var res = new Dictionary<string, SwepElement>();
		foreach ( var (k, v) in tab )
		{
			res[k] = v.FullCopy(); // type(v) == "table"
		}

		return res;
	}

	public static Dictionary<string, SwepBoneMod>? FullCopy( Dictionary<string, SwepBoneMod>? tab )
	{
		if ( tab == null ) return null;

		var res = new Dictionary<string, SwepBoneMod>();
		foreach ( var (k, v) in tab )
		{
			res[k] = new SwepBoneMod
			{
				scale = new Vec3( v.scale.X, v.scale.Y, v.scale.Z ), // type(v) == "Vector"
				pos = new Vec3( v.pos.X, v.pos.Y, v.pos.Z ),
				angle = new Ang( v.angle.P, v.angle.Y, v.angle.R ), // type(v) == "Angle"
			};
		}

		return res;
	}

	// end
}
