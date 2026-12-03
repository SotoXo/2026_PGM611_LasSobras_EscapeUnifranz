using UnityEditor;
using UnityEngine;
using EscapeUNIFRANZ.World;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class FloorMapArtSetup
    {
        public static void Build()
        {
            for(int floor=1;floor<=5;floor++)
            {
                string root="Assets/_Project/Art/Levels/"+(floor==1?"Piso_1_PlantaBaja":"Piso_"+floor+"_Aulas")+"/";
                string p=root+"MapaDelPiso.asset";var data=AssetDatabase.LoadAssetAtPath<FloorMapArt>(p);if(data==null){data=ScriptableObject.CreateInstance<FloorMapArt>();AssetDatabase.CreateAsset(data,p);}
                string[] names=floor==1?new[]{"piso.png","muros.png","objetos.png"}:floor==2?new[]{"piso.png","muros.png","objetos.png"}:new[]{"piso.png","muros.png","objetos.png"};
                data.floor=floor;data.ground=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Mapa/"+names[0]);data.walls=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Mapa/"+names[1]);data.objects=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Mapa/"+names[2]);
                if(floor==3)data.decoration=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Mapa/decoracion.png");else data.decoration=null;
                data.chatarraPuerta=floor==5?AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Mapa/chatarra_puerta.png"):null;
                data.preview=AssetDatabase.LoadAssetAtPath<Texture2D>(root+"Mapa/MapaCompleto.png");
                data.editablePath=root+"Piso_"+floor+"_editable.ase";data.scenePath="Assets/_Project/Scenes/Zones/"+(floor==1?"Z00_Entrada":floor==2?"Z07_Aula2":"Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas")+".unity";
                if(data.ground==null||data.walls==null||data.objects==null)throw new System.InvalidOperationException("Faltan imágenes del piso "+floor);
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();Debug.Log("FLOOR_MAP_ART_OK");
        }
    }
}
