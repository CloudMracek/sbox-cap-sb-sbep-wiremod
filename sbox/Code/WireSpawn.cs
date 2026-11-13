using Sandbox;
using Wire.Menu;

namespace Wire.Sbox;

/// <summary>Shared spawn code for small wire devices: a scaled dev box with physics, optionally welded.</summary>
public static class WireSpawn
{
	public const string DefaultModel = "models/dev/box.vmdl";

	/// <summary>How much bigger than a small wire device a CAP device is when only a dev shape stands in for it.</summary>
	static float CapScale( Wire.Entities.CapKind? k ) => k switch
	{
		Wire.Entities.CapKind.Gate => 6f,
		Wire.Entities.CapKind.Dhd => 2.5f,
		Wire.Entities.CapKind.Rings or Wire.Entities.CapKind.AtlTransporter => 3f,
		Wire.Entities.CapKind.Shield or Wire.Entities.CapKind.Iris => 3f,
		Wire.Entities.CapKind.Turret or Wire.Entities.CapKind.Ramp or Wire.Entities.CapKind.Door => 2f,
		null => 1f,
		_ => 1.5f,
	};

	/// <summary>Creates the object disabled; the caller adds its components, then NetworkSpawn enables it.</summary>
	public static GameObject Device( string name, Transform transform, ToolMode.SelectionPoint weldTo, bool noWeld, string model = DefaultModel, float scale = 0.2f, Wire.Menu.SboxModel shape = default, Wire.Entities.CapKind? capKind = null )
	{
		var go = new GameObject( false, name );
		go.Tags.Add( "removable" );
		go.WorldTransform = transform.WithScale( scale );

		var mdl = Model.Load( model );
		if ( mdl == null || mdl.IsError )
		{
			// A converted model that is missing or broken: the dev shape of the original, sized by what the device is.
			var fb = shape.Path != null ? shape : new Wire.Menu.SboxModel( DefaultModel, scale );
			mdl = Model.Load( fb.Path );
			if ( mdl == null || mdl.IsError ) mdl = Model.Load( DefaultModel );
			go.WorldTransform = transform.WithScale( fb.Scale * CapScale( capKind ) );
		}
		go.AddComponent<ModelRenderer>().Model = mdl;
		if ( mdl.Physics?.Parts.Count > 0 ) go.AddComponent<ModelCollider>().Model = mdl;
		else
		{
			// No physics in the model (dev models, unconverted originals): a box from its bounds keeps it solid, grabbable and traceable.
			var b = mdl.Bounds;
			var size = Vector3.Max( b.Size, new Vector3( 2 ) );
			var box = go.AddComponent<BoxCollider>();
			box.Scale = size;
			box.Center = b.Center;
		}
		go.AddComponent<Rigidbody>();

		if ( !noWeld && weldTo.IsValid() )
		{
			var joint = go.AddComponent<FixedJoint>();
			joint.Attachment = Joint.AttachmentMode.LocalFrames;
			joint.LocalFrame2 = weldTo.GameObject.WorldTransform.WithScale( 1 ).ToLocal( transform );
			joint.LocalFrame1 = new Transform();
			joint.AngularFrequency = 0;
			joint.LinearFrequency = 0;
			joint.Body = weldTo.GameObject;
			joint.EnableCollision = false;
		}
		return go;
	}
}
