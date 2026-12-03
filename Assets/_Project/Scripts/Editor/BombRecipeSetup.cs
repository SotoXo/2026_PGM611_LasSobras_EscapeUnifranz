using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class BombRecipeSetup
    {
        public static void Build()
        {
            const string generated="Assets/_Project/Art/Shared/Generated/Misiones/";
            var bomb=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Narrative/Items/crafted_bomb.asset");
            if(bomb==null){BombMineSeparationSetup.Build();return;}
            bomb.displayName="Bomba";bomb.description="Fabricada con "+GameState.BombRecipeText+". Usa E junto a los escombros del piso 5.";bomb.examineText=bomb.description;EditorUtility.SetDirty(bomb);
            var electronics=AssetDatabase.LoadAssetAtPath<ItemData>(generated+"electronics_box.asset");
            electronics.displayName="Kit de electrónica";electronics.description="Componente para fabricar minas o bombas. Cada objeto tiene su propia receta.";electronics.examineText=electronics.description;EditorUtility.SetDirty(electronics);
            const string buttonPath="Assets/_Project/Data/Narrative/Items/bomb_button.asset";
            var button=AssetDatabase.LoadAssetAtPath<ItemData>(buttonPath);
            if(button==null){button=ScriptableObject.CreateInstance<ItemData>();AssetDatabase.CreateAsset(button,buttonPath);}
            button.id=GameState.BombButtonItemId;button.displayName="Botón de activación";button.description="Componente para fabricar una bomba junto con dos pilas y un kit de electrónica.";button.examineText=button.description;
            button.category=ItemCategory.Consumable;button.consumable=true;button.stackable=true;button.fallbackIcon="B";button.placeholderIcon=button.icon==null;EditorUtility.SetDirty(button);
            var bootstrap=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap/Bootstrap.unity");
            var narrative=bootstrap.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<NarrativeController>()).Single();
            var data=new SerializedObject(narrative);var catalog=data.FindProperty("itemCatalog");
            if(!Enumerable.Range(0,catalog.arraySize).Any(i=>catalog.GetArrayElementAtIndex(i).objectReferenceValue==button))
            {catalog.arraySize++;catalog.GetArrayElementAtIndex(catalog.arraySize-1).objectReferenceValue=button;data.ApplyModifiedPropertiesWithoutUndo();}
            EditorSceneManager.SaveScene(bootstrap);
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity");
            var pickup=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<CraftSupplyPickup>()).Single(p=>p.pickupId=="piso3_hacker_wall_bomb"||p.pickupId=="piso3_hacker_wall_kit");
            pickup.name="Kit_Para_Bomba";pickup.item=electronics;pickup.pickupId="piso3_hacker_wall_kit";pickup.GetComponent<SpriteRenderer>().sprite=electronics.icon;
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("BOMB_RECIPE_OK batteries=2 electronics=1 button=1; button art pending");
        }
    }
}
