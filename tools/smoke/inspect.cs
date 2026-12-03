// smoke: what each spawned object looks like a moment later: still alive, model, error model, components.
var sb = new System.Text.StringBuilder();
foreach (var d in Game.ActiveScene.GetAllComponents<Wire.Sbox.DeviceEntity>().Where(d => d.GameObject.Tags.Has("kqsmoke")))
{
    var go = d.GameObject;
    // includeDisabled: a root the Lua hides (SetNoDraw, alpha 0/1, RENDERMODE_NONE) keeps its model on a disabled renderer (GateClientSystem.Root)
    var mr = go.GetComponent<ModelRenderer>(true);
    var smr = go.GetComponent<SkinnedModelRenderer>(true);
    var m = mr?.Model ?? smr?.Model;
    var hidden = mr != null && !mr.Enabled;
    var comps = string.Join(",", go.Components.GetAll().Select(c => c.GetType().Name).Where(t => t != "DeviceEntity").Distinct());
    var kids = go.Children.Count;
    sb.AppendLine($"{d.ClassKey}|{d.Device?.GetType().Name}|{(d.Device != null ? "yes" : "no")}|{m?.ResourcePath}|{(m == null ? "none" : m.IsError ? "ERROR" : hidden ? "hidden" : "ok")}|{comps}|kids={kids}");
}
return sb.ToString();
