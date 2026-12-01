using System.Linq;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class CameraRescueFixSetup
    {
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z08_Piso3Aulas.unity",OpenSceneMode.Single);
            var actors=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<UpperFloorActor>()).ToArray();var person=actors.Single(a=>a.role==UpperActorRole.Rescue);
            var interaction=person.GetComponent<UntieRescueInteractable>();if(interaction==null)interaction=person.gameObject.AddComponent<UntieRescueInteractable>();interaction.actor=person;
            var trigger=person.GetComponent<BoxCollider2D>();if(trigger==null)trigger=person.gameObject.AddComponent<BoxCollider2D>();trigger.isTrigger=true;trigger.size=new Vector2(1.3f,1.1f);
            EditorSceneManager.SaveScene(scene);
            scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity",OpenSceneMode.Single);
            foreach(var camera in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<SecurityCamera2D>())){camera.animationDrivenSweep=true;EditorUtility.SetDirty(camera);}
            EditorSceneManager.SaveScene(scene);
            scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity",OpenSceneMode.Single);
            var zone=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();var machine=zone.GetComponentInChildren<VendingMachineInteractable>();
            var fox=zone.GetComponentsInChildren<UpperFloorActor>().Single(a=>a.role==UpperActorRole.Fox);
            fox.transform.position=(Vector2)machine.transform.position+Vector2.right*1.4f+Vector2.down*.45f;
            var robots=zone.GetComponentsInChildren<MiniAutoController>().OrderBy(r=>r.name).ToArray();Vector2[] positions={new Vector2(6.56f,10.5f),new Vector2(15.6f,10),new Vector2(33.7f,9.2f)};
            for(int i=0;i<3;i++)UpperFloorMissionSetup.SetPatrol(robots[i],positions[i],Vector2.up);
            foreach(var robot in robots)
            {
                if(Vector2.Distance(robot.transform.position,fox.transform.position)<fox.safeRadius+1.5f)throw new System.InvalidOperationException("Un robot está demasiado cerca del zorrito.");
            }
            EditorSceneManager.SaveScene(scene);Debug.Log("CAMERA_RESCUE_FIX_OK");
        }
    }
}
