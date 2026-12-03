// smoke: remove what spawn.cs made.
int n = 0;
foreach (var go in Game.ActiveScene.GetAllObjects(true).Where(g => g.Tags.Has("kqsmoke")).ToList()) { go.Destroy(); n++; }
return "removed " + n;
