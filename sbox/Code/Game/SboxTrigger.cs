using System;
using Sandbox;
using static Wire.Sbox.SboxConvert;

namespace Wire.Sbox;

// gmod_wire_trigger_entity on S&box: a child object with a trigger BoxCollider. Approximate: the collider reports
// every collider that enters (a prop with several colliders reports more than once), and the box follows the parent
// through the object hierarchy rather than Source's SetParent + SetPos.
public sealed partial class SboxGameWorld
{
	public IGameTrigger CreateTrigger( IGameEntity parent, Vec3 localOffset, Vec3 mins, Vec3 maxs )
	{
		if ( parent is not SboxEntity p || !p.IsValid ) return null;
		var go = scene.CreateObject();
		go.Name = "gmod_wire_trigger_entity";
		go.SetParent( p.Go, false );
		var box = go.Components.Create<BoxCollider>();
		box.IsTrigger = true;
		var t = new SboxTrigger( this, go, box );
		t.SetBounds( mins, maxs, localOffset );
		box.OnTriggerEnter = c => t.StartTouch?.Invoke( Touching( c ) );
		box.OnTriggerExit = c => t.EndTouch?.Invoke( Touching( c ) );
		return t;
	}

	/// <summary>Approximate util.Effect: S&amp;box has no Source effect names, so nothing is shown.</summary>
	public void Effect( string name, Vec3 origin ) { }

	/// <summary>
	/// Approximate MakeProp: a fresh object with the model, a model collider and a Rigidbody. Source's prop_physics extras
	/// (ownership, undo, cleanup lists, the spawn effect) have no S&amp;box counterpart here, so owner and effect are ignored.
	/// </summary>
	public IGameEntity SpawnProp( IGamePlayer owner, Vec3 pos, Ang ang, string model, bool effect )
	{
		var m = Model.Load( model );
		if ( m == null ) return null;
		var go = scene.CreateObject();
		go.Name = "prop_physics";
		go.WorldPosition = ToS( pos );
		go.WorldRotation = Rot( ang );
		go.Components.Create<ModelRenderer>().Model = m;
		go.Components.Create<ModelCollider>().Model = m;
		go.Components.Create<Rigidbody>();
		return Wrap( go );
	}

	IGameEntity Touching( Collider c ) => Wrap( c.GameObject.Root );
}

sealed class SboxTrigger : IGameTrigger
{
	readonly SboxGameWorld world;
	readonly GameObject go;
	readonly BoxCollider box;

	public SboxTrigger( SboxGameWorld world, GameObject go, BoxCollider box ) { this.world = world; this.go = go; this.box = box; }

	public bool IsValid => go.IsValid();
	public Action<IGameEntity> StartTouch { get; set; }
	public Action<IGameEntity> EndTouch { get; set; }

	public void SetBounds( Vec3 mins, Vec3 maxs, Vec3 localOffset )
	{
		if ( !IsValid ) return;
		go.LocalPosition = ToS( localOffset );
		box.Center = ToS( SourceMath.Mul( SourceMath.Add( mins, maxs ), 0.5 ) );
		box.Scale = ToS( SourceMath.Sub( maxs, mins ) );
	}

	public void Remove() { if ( IsValid ) go.Destroy(); }
}

partial class SboxEntity
{
	/// <summary>Approximate Entity:Use: presses every IPressable of the object with the player as the source.</summary>
	public void Use( IGamePlayer activator, IGameEntity caller )
	{
		if ( !IsValid ) return;
		var src = (activator as SboxEntity)?.Go?.GetComponent<Player>();
		if ( src == null ) return;
		foreach ( var p in Go.GetComponentsInChildren<Component.IPressable>() )
		{
			var e = new Component.IPressable.Event { Source = src };
			if ( p.CanPress( e ) ) p.Press( e );
		}
	}
}
