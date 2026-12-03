// smoke: the registered classes, one per line with their group (cap = in the CAP catalog; the others by prefix).
var cap = Wire.Entities.CapCatalog.Entries.Select(e => e.Class).ToHashSet();
return string.Join("\n", Wire.Entities.EntityRegistry.Names.OrderBy(n => n).Select(n => (cap.Contains(n) ? "cap" : n.StartsWith("gmod_wire_") ? "wire" : n.Contains("sbep") ? "sbep" : "sb") + "|" + n));
