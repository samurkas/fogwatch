using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools
{
    /// Any texture dropped into Resources/UI becomes a 9-sliced UI sprite automatically.
    public class FenerImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/UI/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            if (!assetPath.Contains("star"))
            {
                // rounded corners + bottom "depth" edge stay crisp when stretched
                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                s.spriteBorder = new Vector4(16, 20, 16, 16);
                s.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(s);
            }
        }
    }
}
