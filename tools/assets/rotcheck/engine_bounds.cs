// run_csharp in the S&box editor: Model.Load each path listed in F:/rotcheck_models.txt (one gmod/models/...vmdl per line) and write
// path|render mins|render maxs|physics mins|physics maxs to F:/rotcheck_bounds.txt. Read-only.
var paths = System.IO.File.ReadAllLines("F:/rotcheck_models.txt");
var sb = new System.Text.StringBuilder();
int n = 0;
foreach (var p in paths)
{
    cancellationToken.ThrowIfCancellationRequested();
    var m = Model.Load(p);
    if (m == null || m.IsError) { sb.AppendLine(p + "|ERR"); continue; }
    var b = m.Bounds;
    var pb = m.PhysicsBounds;
    sb.AppendLine($"{p}|{b.Mins.x:F2},{b.Mins.y:F2},{b.Mins.z:F2}|{b.Maxs.x:F2},{b.Maxs.y:F2},{b.Maxs.z:F2}|{pb.Mins.x:F2},{pb.Mins.y:F2},{pb.Mins.z:F2}|{pb.Maxs.x:F2},{pb.Maxs.y:F2},{pb.Maxs.z:F2}");
    if (++n % 50 == 0) await Task.Yield();
}
System.IO.File.WriteAllText("F:/rotcheck_bounds.txt", sb.ToString());
return n;
