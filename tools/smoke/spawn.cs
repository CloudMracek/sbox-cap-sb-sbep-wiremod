// smoke: spawn the classes named in KQ_CLASSES (comma separated, substituted by tools/smoke.sh) the way a script does (ScriptedDevices.Stand),
// one marker line in the console before each so the console errors can be attributed. Objects are tagged "kqsmoke" for the cleanup.
var classes = "KQ_CLASSES".Split(',', StringSplitOptions.RemoveEmptyEntries);
var pl = Game.ActiveScene.GetAllComponents<Sandbox.PlayerController>().FirstOrDefault();
var o = pl != null ? pl.WorldPosition : Vector3.Zero;
var sb = new System.Text.StringBuilder();
int n = 0;
// only what this script makes is tagged, so the cleanup never touches what someone else spawned
var before = Game.ActiveScene.GetAllComponents<Wire.Sbox.DeviceEntity>().Select(d => d.GameObject.Id).ToHashSet();
foreach (var c in classes)
{
    Log.Info("KQSMOKE " + c);
    var x = o.x + 600 + (n % 12) * 400; var y = o.y + (n / 12) * 400; var z = o.z + 20;
    n++;
    string line;
    try
    {
        var dev = Wire.Sbox.ScriptedDevices.Stand(c, new Wire.Vec3(x, y, z), new Wire.Ang(0, 0, 0));
        line = dev == null ? $"{c}|?|no|||" : $"{c}|{dev.GetType().Name}|yes|||";
    }
    catch (Exception e) { line = $"{c}|?|EXC {e.GetType().Name}: {e.Message.Replace('|', '/').Replace('\n', ' ')}|||"; }
    sb.AppendLine(line);
}
foreach (var d in Game.ActiveScene.GetAllComponents<Wire.Sbox.DeviceEntity>().Where(d => !before.Contains(d.GameObject.Id))) d.GameObject.Tags.Add("kqsmoke");
Log.Info("KQSMOKE end");
return sb.ToString();
