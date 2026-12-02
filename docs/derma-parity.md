# Derma / vgui shim parity

The Derma controls are translated 1:1 from garrysmod/lua/vgui (Facepunch/garrysmod fabaf5d). Below them GMod runs C++ that is not Lua: vgui2 (VguiEngine, PanelEngine, Panel in ShimShieldCoreClient.cs), the surface library (ShimClientKit.cs) and the font system (DermaHost.cs in the engine layer). This file lists what that layer does, where it comes from, and what could not be confirmed without play mode in GMod.

Sources: Source SDK 2013 public vgui_controls (src/vgui2/vgui_controls/Panel.cpp, Label.cpp, EditablePanel.cpp, TextEntry.cpp). GMod's own panel code (and vgui_surfacelib, the font rasteriser) is not public. Where the SDK is the only evidence the item says "SDK 2013".

## Confirmed and implemented

- Default size. `Panel::Panel()` calls `Init(0, 0, 64, 24)` (SDK 2013 Panel.cpp), so vgui.Create("Panel") is 64x24 at 0,0. The shim had 0x0.
- Realm globals. `SERVER` / `CLIENT` (ShimSwep.cs) are now read from the world the code runs in: the client world of GateClient (GmodWorld.IsClient) is CLIENT, any other world is SERVER. Before this, `CLIENT` was a const false, so every `if CLIENT then` block of a shared file was dead even when the client world ran it (WeaponGdo, Zat, Staff, OriStaff, GravPlate, the RD3/CAF tools, SBEP, Inputs). DhdBaseShared keeps its own CLIENT property (overridden by DhdBaseCl), SgLanguageLib its own flag.
- Default fonts. derma/init.lua creates DermaDefault, DermaDefaultBold and DermaLarge before any addon runs. DermaInitLua.CreateFonts translates that block, including its `system.IsLinux()` branch (DejaVu Sans 14 on Linux, Tahoma 13 elsewhere; system.IsLinux is false, the host stands for a Windows client). surface's static constructor runs it.
- Font sizes given as integers (`size = 30` in surface.CreateFont) are read; they used to fall back to 16 because only doubles were accepted.
- Text width. surface.GetTextSize asks the engine layer (DermaHost.Measure: Graphics.MeasureText with the font's family, size and weight), rounded up to whole pixels. The estimate of 0.5 x size per character is left only for the headless tests.
- Font flags drawn: italic, underline, strikeout, outline, shadow, blursize (DermaHost.Text).
- Input inheritance. In `Panel::SetParent` a child that is not a popup takes the parent's keyboard and mouse input state (SDK 2013 Panel.cpp: "most of the time KBInput == parents kbinput"). The shim now does the same. Confirmed from SDK 2013 only.
- OnChildAdded fires for children added after the panel's Init. vgui.Create sets the parent before Init and marks the panel ready after it. Evidence: DScrollPanel:Init (vgui/dscrollpanel.lua) calls `vgui.Create("Panel", self)` before `self.pnlCanvas` exists, while its OnChildAdded reads self.pnlCanvas. GMod must not call OnChildAdded during Init, or every DScrollPanel would error.

## UNCONFIRMED (needs GMod play mode to compare)

Each item names the Lua it stands for and what the shim does instead.

- Font tall. `surface.GetTextSize(text)` returns height = size x lines. Source's vgui_surfacelib sets the font tall from `size`, with the ascent and descent of the face, and that code is not public. A real GMod height can differ by a pixel or two per font.
- Missing font family. `surface.CreateFont(name, { font = "Tahoma" })`: S&box draws with the family name. Tahoma and DejaVu Sans do not ship with S&box, so S&box picks its own fallback face. Metrics then follow that face, not Tahoma.
- Unknown font name. `surface.SetFont("NoSuchFont")` then drawing: the shim draws with the DermaDefault table. GMod's behaviour for an unknown name (fallback face or nothing drawn) is not confirmed.
- Shadow and outline. `shadow = true` and `outline = true` in CreateFont are drawn as a 1 px black offset and a 1 px black stroke. The real offsets and colours come from vgui_surfacelib, which is not public.
- Not drawn (GAP): `additive`, `scanlines`, `rotary`, `symbol`, `antialias = false`. They are kept in the font table and are visible in DermaHost.Text's comment. S&box text has no per-font scanline or rotary pass.
- 3D2D text. `cam.Start3D2D(pos, ang, scale)` + `draw.SimpleText(...)` (the DHD glyphs, stargate/client/*.lua) is drawn as a camera-facing HUD label at the projected position (GateClientSystem.Text3D2D), in the font's size. The original draws on the plane given by `ang`. Planned: a world TextRenderer with Billboard None, oriented from `ang` and scaled by `scale`, BlendMode additive for `additive` fonts. Not done, because the orientation and mirroring of the quad cannot be checked without play mode.
- SizeToChildren. `Panel:SizeToChildren(w, h)` sizes to the far edge of the visible children. Whether GMod adds the panel's DockPadding or the children's DockMargin is not documented. The shim adds neither (PanelEngine.cs).
- Popup focus. `Panel:MakePopup()` asks for keyboard focus. The shim settles the request on the next read of vgui.GetKeyboardFocus, so a panel that disables keyboard input in the same frame does not get it. The exact frame GMod moves focus in is not confirmed.
- Mouse focus. Clicking a panel moves keyboard focus to the first ancestor that accepts keyboard input, or to a text entry. Popups come to the front on click (VguiEngine.MousePressed). The code that does this in Source is vgui2's input system (vgui_dll), which is not in SDK 2013: Panel::OnMousePressed there is empty. This is shim behaviour, not checked against any source.
- Wheel. `PANEL:OnMouseWheeled(delta)` gets +1 for a notch up. It bubbles to the parents until one returns true (DScrollPanel relies on this). One S&box wheel event is one notch, whatever its magnitude. GMod can send larger deltas on fast scrolling.

## Clock and shared state found on the way

- SysTime. The panels had their own stopwatch, separate from the world's SysTime (WireWorld.SysTime, the one E2's systime() reads). GMod has one SysTime per Lua state, so Gmod.SysTime() now reads the world's clock. Outside a world it uses the same Stopwatch base. RealTime() is still SysTime() (GAP, no real-time frame clock).
- sql.* store. It was one in-memory database per thread, so a client CAF started earlier on the same thread (cl_caf_autostart: `CAF2.SaveVar("CAF_LANGUAGE", GetConVar("gmod_language"):GetString())`) left "en" for every later server. The server then translated `CAF.GetLangVar(...)`, which a fresh server never does: it loads "english", and the tables are keyed "en". Each world now has its own store. GAP: GMod's client writes cl.db and its server sv.db; here the client and server CAF of one world share the store. This was the cause of SpaceCafToolTests.ResourceDistributionOffDisablesTheStools failing now and then.
- CAF stool loader. tool_manifest.lua sets up each stool through the global TOOL (CAFToolSetup.TOOL, open .. close), once, in one Lua state. Tools loaded on parallel threads overwrote each other's TOOL (NullReference / Dictionary corruption in a 400-load stress test). ToolManifest.Load now loads one stool at a time.
