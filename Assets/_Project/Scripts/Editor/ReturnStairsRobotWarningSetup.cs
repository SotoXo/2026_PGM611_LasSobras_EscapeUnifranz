using System.Linq;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class ReturnStairsRobotWarningSetup
    {
        public static void Build()
        {
            foreach(int floor in new[]{3,4,5})
            {
                var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z"+(floor+5).ToString("D2")+"_Piso"+floor+"Aulas.unity");
                var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
                foreach(var stairs in zone.GetComponentsInChildren<UStairway>())
                {
                    stairs.allowDeparture=stairs.routeId=="middle"?floor==4:floor==5;
                    stairs.allowAscent=stairs.routeId=="middle"?floor==3:floor==4;EditorUtility.SetDirty(stairs);
                }
                foreach(var cart in zone.GetComponentsInChildren<MiniAutoController>().Where(c=>c.directionalArt!=null))YellowAutoExplosionSetup.ConfigureWarning(cart);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Debug.Log("RETURN_STAIRS_AND_ROBOT_WARNING_OK 3<->4 middle, 4<->5 original; arming=1s");
        }
    }
}
