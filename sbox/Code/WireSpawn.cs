using Sandbox;

namespace Wire.Sbox;

/// <summary>Shared spawn code for small wire devices: a scaled dev box with physics, optionally welded.</summary>
public static class WireSpawn
{
	public const string DefaultModel = "models/dev/box.vmdl";

	/// <summary>Creates the object disabled; the caller adds its components, then NetworkSpawn enables it.</summary>
	public static GameObject Device( string name, Transform transform, ToolMode.SelectionPoint weldTo, bool noWeld, string model = DefaultModel, float scale = 0.2f )
	{
		var go = new GameObject( false, name );
		go.Tags.Add( "removable" );
		go.WorldTransform = transform.WithScale( scale );

		var mdl = Model.Load( model );
		go.AddComponent<ModelRenderer>().Model = mdl;
		go.AddComponent<ModelCollider>().Model = mdl;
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
