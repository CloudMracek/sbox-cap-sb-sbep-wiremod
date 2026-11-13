using Sandbox;
using Sandbox.UI;
using Wire.Menu;

namespace Wire.Sbox;

/// <summary>A small rendered preview of the S&amp;box model that stands in for an original Wire model (see <see cref="ModelMap"/>).</summary>
public sealed class ModelPreview : ScenePanel
{
	string built;

	public ModelPreview()
	{
		RenderOnce = true;
	}

	/// <summary>Shows the stand-in of this original model path.</summary>
	public void Show( string original )
	{
		if ( built == original ) return;
		built = original;
		var map = ModelMap.Resolve( original );
		var scene = RenderScene;
		using ( scene.Push() )
		{
			foreach ( var go in scene.Children.ToArray() ) go.Destroy();
			var model = Model.Load( map.Path );
			var cam = new GameObject( true, "Camera" );
			var camera = cam.AddComponent<CameraComponent>();
			camera.BackgroundColor = Color.Transparent;
			camera.FieldOfView = 35;
			camera.ZNear = 1;
			camera.ZFar = 2000;

			var sun = new GameObject( true, "Sun" );
			sun.WorldRotation = Rotation.From( 50, 150, 0 );
			var light = sun.AddComponent<DirectionalLight>();
			light.LightColor = new Color( 1f, 0.96f, 0.9f ) * 1.6f;
			light.SkyColor = new Color( 0.45f, 0.48f, 0.55f );

			var body = new GameObject( true, "Model" );
			body.WorldRotation = Rotation.From( 0, 35, 0 );
			var renderer = body.AddComponent<ModelRenderer>();
			renderer.Model = model;

			var bounds = model.Bounds;
			var size = bounds.Size.Length;
			if ( size < 1 ) size = 1;
			body.WorldPosition = -bounds.Center;
			cam.WorldPosition = new Vector3( -size * 1.9f, size * 0.7f, size * 0.9f );
			cam.WorldRotation = Rotation.LookAt( -cam.WorldPosition );
		}
		RenderNextFrame();
	}
}
