namespace Wire.Gmod;

public sealed partial class MaterialRef
{
	/// <summary>IMaterial:SetTexture(name, texture) with a texture taken from GetTexture.</summary>
	public void SetTexture( string name, TextureRef? texture ) => Params[name] = texture;
}
