// smoke (throwaway scene; a class entry "label:stool" runs that stool with its default convars instead of cap_creator): each class in KQ_CLASSES is spawned through the cap_creator tool in a Scene of its own (never the active play scene),
// a console marker before each, then per class: devices made, models (ok / ERROR / none), missing components, exception. One screenshot of the lot
// (KQ_SHOT) is rendered to F:/ and the scene is destroyed. Substituted by tools/smoke-scene.sh.
var classes = "KQ_CLASSES".Split( ',', StringSplitOptions.RemoveEmptyEntries );
var sb = new System.Text.StringBuilder();
var s = new Scene(); s.Name = "kq_smoke_scene";
try {
using ( s.Push() ) {
  var g = s.CreateObject(); g.Name = "ground"; var bc = g.Components.Create<BoxCollider>(); bc.Scale = new Vector3( 20000, 20000, 20 ); g.WorldPosition = new Vector3( 0, 0, -10 ); g.Tags.Add( "world" );  // SelectionPoint.IsWorld: the tool's trace is a HitWorld (SpawnFunctions return on !tr.HitWorld)
  var lgo = s.CreateObject(); lgo.WorldRotation = Rotation.From( 40, 20, 0 ); var dl = lgo.Components.Create<DirectionalLight>(); dl.LightColor = Color.White * 2.5f; dl.SkyColor = new Color( 0.35f, 0.38f, 0.45f );
  var pl = GameObject.Clone( "prefabs/engine/player.prefab", new Transform( new Vector3( -3000, -3000, 0 ) ) );
  pl.NetworkSpawn( Connection.Local );
  var tgo = s.CreateObject(); var tool = tgo.Components.Create<Wire.Sbox.WireStoolTool>();
  for ( int i = 0; i < 5; i++ ) s.GameTick( 0.02 );
  const int cols = 4; const float gap = 900;
  int n = 0;
  foreach ( var c in classes ) {
    Log.Info( "KQSMOKE " + c );
    var x = ( n % cols ) * gap; var y = ( n / cols ) * gap; n++;
    var before = s.GetAllObjects( true ).Select( o => o.Id ).ToHashSet();
    var bdev = s.GetAllComponents<Wire.Sbox.DeviceEntity>().Select( d => d.GameObject.Id ).ToHashSet();
    string ex = "";
    try {
      var pt = new ToolMode.SelectionPoint { GameObject = g, LocalTransform = g.WorldTransform.ToLocal( new Transform( new Vector3( x, y, 0 ), Rotation.LookAt( Vector3.Up ) * Rotation.FromPitch( 90 ) ) ) };
      var cp = c.Split( ':' ); var sname = cp.Length > 1 ? cp[1] : "cap_creator"; var sset = cp.Length > 2 ? cp[2] : cp.Length > 1 ? "" : "name=" + c;  // "label:stool" runs that stool with its default convars, "label:stool:k=v" sets one
      tool.Run( pt, global::ToolInput.Primary, sset, sname );
      for ( int i = 0; i < 10; i++ ) s.GameTick( 0.02 );
    } catch ( System.Exception e ) { ex = e.GetType().Name + ": " + e.Message.Replace( '|', '/' ).Replace( '\n', ' ' ); }
    var made = s.GetAllObjects( true ).Where( o => !before.Contains( o.Id ) ).ToList();
    var devs = s.GetAllComponents<Wire.Sbox.DeviceEntity>().Where( d => !bdev.Contains( d.GameObject.Id ) ).ToList();
    int ok = 0, err = 0, none = 0; string first = "-";
    foreach ( var d in devs ) {
      var root = d.GameObject;
      var rs = root.Components.GetAll<ModelRenderer>( FindMode.EverythingInSelfAndDescendants ).Cast<Component>().Concat( root.Components.GetAll<SkinnedModelRenderer>( FindMode.EverythingInSelfAndDescendants ) ).ToList();
      var models = rs.Select( r => ( r as ModelRenderer )?.Model ?? ( r as SkinnedModelRenderer )?.Model ).Where( m => m != null ).ToList();
      if ( models.Count == 0 ) none++; else if ( models.Any( m => m.IsError ) ) err++; else ok++;
      if ( first == "-" && models.Count > 0 ) first = models[0].ResourcePath;
    }
    var missing = made.SelectMany( o => o.Components.GetAll( FindMode.EverythingInSelf ) ).Count( co => co.GetType().Name.Contains( "Missing" ) );
    sb.AppendLine( $"{c}|{( devs.Count > 0 ? "yes" : "no" )}|devs={devs.Count} objs={made.Count}|ok={ok} err={err} none={none}|{first}|missing={missing}|{ex}" );
  }
  Log.Info( "KQSMOKE end" );
  for ( int i = 0; i < 30; i++ ) s.GameTick( 0.02 );
  var cgo = s.CreateObject(); var cam = cgo.Components.Create<CameraComponent>(); cam.IsMainCamera = true; cam.FieldOfView = 70; cam.BackgroundColor = new Color( 0.15f, 0.17f, 0.22f ); cam.ZFar = 60000;
  int rows = ( classes.Length + cols - 1 ) / cols; var center = new Vector3( ( Math.Min( classes.Length, cols ) - 1 ) * gap * 0.5f, ( rows - 1 ) * gap * 0.5f, 100 );
  float dist = 900 + Math.Max( Math.Min( classes.Length, cols ), rows ) * gap * 0.9f;
  cgo.WorldPosition = center + new Vector3( -dist * 0.6f, -dist * 0.8f, dist * 0.5f ); cgo.WorldRotation = Rotation.LookAt( center - cgo.WorldPosition );
  var bmp = new Bitmap( 1600, 900 ); cam.RenderToBitmap( bmp ); System.IO.File.WriteAllBytes( "F:/kq_smoke_KQ_SHOT.png", bmp.ToPng() );
}
} catch ( System.Exception e2 ) { sb.AppendLine( "EXSCENE " + e2 ); }
finally { s.Destroy(); }
return sb.ToString();
