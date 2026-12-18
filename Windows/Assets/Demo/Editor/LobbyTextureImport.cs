using UnityEditor;
using UnityEngine;
namespace NightShift.Editor {
    sealed class LobbyTextureImport : AssetPostprocessor {
        void OnPreprocessTexture(){
            if(!assetPath.StartsWith("Assets/Demo/Resources/NightShift/Lobby/"))return;
            var t=(TextureImporter)assetImporter;
            bool contact=assetPath.EndsWith("Underbody.png");
            t.npotScale=TextureImporterNPOTScale.None;
            t.sRGBTexture=assetPath.EndsWith("Diffuse.jpg");
            t.wrapMode=contact?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            t.maxTextureSize=assetPath.Contains("/Concrete/")?4096:2048;
            t.anisoLevel=16;t.mipmapEnabled=true;
            t.filterMode=FilterMode.Trilinear;
            t.textureCompression=TextureImporterCompression.CompressedHQ;
            if(contact)t.textureCompression=TextureImporterCompression.Uncompressed;
        }
    }
}
