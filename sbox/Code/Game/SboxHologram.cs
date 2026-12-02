using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

// hologram.lua on S&box. Approximate throughout: S&box has no Source clip planes, per-bone scale, per-player
// visibility, bone-merge or sequence-driven pose parameters on a plain ModelRenderer, so those are remembered
// (or ignored) rather than rendered; positions, models, parenting, scale, shadows and visibility-of-all work.
public sealed partial class SboxGameWorld
{
	/// <summary>A non-solid ModelRenderer object named gmod_wire_hologram; the owner is not tracked by the engine.</summary>
	public IGameEntity CreateHologram( IGamePlayer owner, Vec3 pos, Ang ang, string model )
	{
		var go = scene.CreateObject();
		go.Name = "gmod_wire_hologram";
		go.WorldPosition = ToS( pos );
		go.WorldRotation = Rot( ang );
		var r = go.Components.Create<ModelRenderer>();
		var m = Model.Load( model );
		if ( m != null ) r.Model = m;
		return Wrap( go );
	}

	/// <summary>Approximate: the model must load; there is no PlayerSpawnObject hook to consult.</summary>
	public bool CanModel( IGamePlayer ply, string model, double skin )
		=> !string.IsNullOrEmpty( model ) && Model.Load( model ) is { IsError: false };
}

partial class SboxEntity
{
	public void SetPos( Vec3 pos ) { if ( IsValid ) Go.WorldPosition = ToS( pos ); }
	public void SetLocalPos( Vec3 pos ) { if ( IsValid ) Go.LocalPosition = ToS( pos ); }
	public void SetLocalAngles( Ang ang ) { if ( IsValid ) Go.LocalRotation = Rot( ang ); }
	/// <summary>
	/// Entity:SetModel(path): a GMod path ("models/x/y.mdl") loads its converted model (AssetManifest, gmod/models/x/y.vmdl);
	/// an S&amp;box path loads as is. GetModel returns the path given here, as in GMod. A model that does not load is the
	/// error model, as in GMod (warned once per path, so a missing conversion shows in the console).
	/// </summary>
	public void SetModel( string model )
	{
		if ( Renderer is not { } r || string.IsNullOrEmpty( model ) ) return;
		gmodModel = model;
		var path = Wire.Menu.AssetManifest.Resolve( model ) ?? model;
		var m = Model.Load( path );
		if ( m == null ) return;
		if ( m.IsError && warnedModels.Add( model ) ) Log.Warning( $"SetModel: no converted model for {model}" );
		r.Model = m;
		// PhysicsInit(SOLID_VPHYSICS) after SetModel collides with the new model's mesh
		if ( !m.IsError && m.Physics?.Parts.Count > 0 && Get<ModelCollider>() is { } mc ) mc.Model = m;
	}
	static readonly HashSet<string> warnedModels = new( StringComparer.OrdinalIgnoreCase );
	/// <summary>The path SetModel was given (GMod's GetModel returns it unchanged).</summary>
	string gmodModel;
	public void SetParent( IGameEntity parent )
	{
		if ( !IsValid ) return;
		Go.SetParent( (parent as SboxEntity)?.Go is { IsValid: true } p ? p : null, true );
	}
	/// <summary>Approximate: parents to the object; S&amp;box bone following needs a bone merge, not done.</summary>
	public void FollowBone( IGameEntity parent, int bone ) => SetParent( parent );
	/// <summary>Approximate: attachments are not looked up; the offset is kept as-is.</summary>
	public void SetParentAttachment( string attachment ) { }
	/// <summary>Approximate: bone merge is not available, so the effect flags are ignored.</summary>
	public void AddEffects( int flags ) { }
	public void RemoveEffects( int flags ) { }
	public void DrawShadow( bool enable )
	{
		if ( Renderer is { } r ) r.RenderType = enable ? ModelRenderer.ShadowRenderType.On : ModelRenderer.ShadowRenderType.Off;
	}
	/// <summary>Approximate: no shading toggle; remembered nowhere.</summary>
	public void SetDisableShading( bool disable ) { }
	public void SetInvertModel( bool enable ) { }
	public (Vec3 Pos, Ang Ang)? GetBoneMatrix( int bone )
	{
		if ( Go.Components.Get<SkinnedModelRenderer>() is not { } sr || bone < 0 ) return null;
		return (sr.Model is { } bm && bone < bm.BoneCount && sr.TryGetBoneTransform( bm.GetBoneName( bone ), out var tx )) ? (ToW( tx.Position ), ToW( tx.Rotation )) : null;
	}
	/// <summary>Per-axis model scale on the object.</summary>
	public void HoloSetScale( Vec3 scale ) { if ( IsValid ) Go.LocalScale = ToS( scale ); }
	/// <summary>Approximate: per-bone scale is not supported.</summary>
	public void HoloSetBoneScale( int bone, Vec3 scale ) { }
	/// <summary>Approximate: clip planes are not supported.</summary>
	public void HoloClip( int index, bool? enabled, Vec3 origin, Vec3 normal, int localEntity ) { }
	/// <summary>Approximate: S&amp;box renders per scene, not per player; per-player visibility is ignored.</summary>
	public void HoloSetVisible( IGamePlayer ply, bool visible ) { }
	/// <summary>Approximate: no player-colour proxy.</summary>
	public void HoloSetPlayerColor( Vec3 color ) { }

	SkinnedModelRenderer Skinned => IsValid ? Go.Components.Get<SkinnedModelRenderer>() : null;
	/// <summary>Approximate: sequences exist only on a SkinnedModelRenderer; a plain model reports none.</summary>
	public int LookupSequence( string name ) => Skinned?.Model is { } m ? m.AnimationNames.ToList().IndexOf( name ) : -1;
	public void ResetSequence( object sequence )
	{
		if ( Skinned is not { } s ) return;
		var name = sequence is string n ? n : s.Model?.AnimationNames.ElementAtOrDefault( Convert.ToInt32( sequence ) );
		if ( name != null ) s.Sequence.Name = name;
	}
	public void SetCycle( double cycle ) { if ( Skinned is { } s ) s.Sequence.TimeNormalized = (float)cycle; }
	public double GetCycle() => Skinned?.Sequence.TimeNormalized ?? 0;
	public void SetPlaybackRate( double rate ) { if ( Skinned is { } s ) s.PlaybackRate = (float)rate; }
	public IReadOnlyList<string> GetSequenceList() => Skinned?.Model?.AnimationNames.ToList() ?? new List<string>();
	public double SequenceDuration() => Skinned?.Sequence.Duration ?? 0;
	/// <summary>Approximate: ground speed is not exposed.</summary>
	public double GetSequenceGroundSpeed( object sequence ) => 0;

	// Pose parameters map to animgraph parameters; not exposed on a plain renderer, so they are remembered only.
	readonly Dictionary<string, double> poseValues = new();
	public void SetPoseParameter( string name, double value ) => poseValues[name] = value;
	public int LookupPoseParameter( string name ) => poseValues.Keys.ToList().IndexOf( name );
	public double GetPoseParameter( int index ) => index >= 0 && index < poseValues.Count ? poseValues.Values.ElementAt( index ) : 0;
	public int GetNumPoseParameters() => poseValues.Count;
	public string GetPoseParameterName( int index ) => index >= 0 && index < poseValues.Count ? poseValues.Keys.ElementAt( index ) : "";
	public (double Min, double Max) GetPoseParameterRange( int index ) => (0, 1);
	public void ClearPoseParameters() => poseValues.Clear();
}
