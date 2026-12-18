#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
namespace NightShift.Editor{
 public class ShearInspection:AssetPostprocessor{
    const string Root="Assets/Demo/Resources/NightShift/Shear02/";
    void OnPreprocessTexture(){
        if(!assetPath.StartsWith(Root))return;
        var t=(TextureImporter)assetImporter;
        if(assetPath.EndsWith("Shop.hdr")){
            t.textureShape=TextureImporterShape.TextureCube;t.generateCubemap=TextureImporterGenerateCubemap.Cylindrical;
            var settings=new TextureImporterSettings();t.ReadTextureSettings(settings);settings.cubemapConvolution=TextureImporterCubemapConvolution.Specular;t.SetTextureSettings(settings);t.sRGBTexture=false;t.maxTextureSize=1024;
        }
        if(assetPath.Contains("/Coat/"))t.maxTextureSize=4096;
    }
    public static void Audit(){
        var lines=new System.Collections.Generic.List<string>();
        foreach(var id in AssetDatabase.FindAssets("t:Model",new[]{Root})){
            string path=AssetDatabase.GUIDToAssetPath(id);
            foreach(var mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>()){
                bool ok=mesh.vertexCount>0&&mesh.normals.Length==mesh.vertexCount&&mesh.uv.Length==mesh.vertexCount&&mesh.normals.All(n=>n.sqrMagnitude>.5f)&&mesh.uv.All(v=>!float.IsNaN(v.x+v.y));
                lines.Add((ok?"PASS ":"CHECK ")+path+" "+mesh.name+" "+mesh.vertexCount);
            }
        }
        var cubemap=AssetDatabase.LoadAssetAtPath<Cubemap>(Root+"Shop.hdr");
        lines.Add("HDR "+(cubemap?cubemap.width:0));
        File.WriteAllLines("Logs/ShearInspection.txt",lines);
    }
 }
}
#endif

