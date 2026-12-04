using System;
using System.Linq;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EscapeUNIFRANZ.EditorTools
{
    public static class UpperFloorUsbBombSetup
    {
        public static void Build()
        {
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var fourth = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z09_Piso4Aulas.unity");
                var zone = fourth.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ZoneContext>()).Single();
                var factory = zone.GetComponentsInChildren<TimedCartFactory>().Single();
                factory.stations = zone.GetComponentsInChildren<WorkshopAssemblyAnimation>(true);
                var old = zone.transform.Find("Servidores_USB_Piso4");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var group = new GameObject("Servidores_USB_Piso4").transform;
                group.SetParent(zone.transform, false);
                foreach (int x in new[] { 1014, 1136 })
                {
                    var owner = new GameObject("Servidor_Insertar_USB_" + x);
                    owner.transform.SetParent(group, false);
                    owner.transform.position = new Vector2(x / 32f, (736 - (x == 1136 ? 350 : 326)) / 32f);
                    owner.AddComponent<CircleCollider2D>().isTrigger = true;
                    owner.GetComponent<CircleCollider2D>().radius = .65f;
                    var terminal = owner.AddComponent<WorkshopUsbTerminal>();
                    terminal.factory = factory;
                    var data = new SerializedObject(terminal);
                    data.FindProperty("priority").intValue = 30;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.MarkSceneDirty(fourth);
                EditorSceneManager.SaveScene(fourth);

                var fifth = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/Z10_Piso5Aulas.unity");
                var barrier = fifth.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ScrapBombBarrier>()).Single();
                barrier.fuseSeconds = ScrapBombBarrier.DefaultFuseSeconds;
                if (barrier.chargeLabel == null)
                    barrier.chargeLabel = BombMineSeparationSetup.ChargeLabel(barrier.transform, barrier.transform.position + Vector3.up * .45f);
                barrier.chargeLabel.text = "BOMBA\n00:05";
                EditorSceneManager.MarkSceneDirty(fifth);
                EditorSceneManager.SaveScene(fifth);

                var usb = AssetDatabase.LoadAssetAtPath<ItemData>(MetalFactorySetup.Generated + "workshop_usb.asset");
                if (usb != null)
                {
                    usb.description = usb.examineText = "Inserta esta memoria USB en los servidores del piso 4 para desactivar las máquinas que fabrican robots.";
                    EditorUtility.SetDirty(usb);
                }
                AssetDatabase.SaveAssets();
                if(System.IO.File.Exists(WorkshopServerAnimationSetup.Source+"servidor_izquierdo_spritesheet.png"))WorkshopServerAnimationSetup.Build();
                Debug.Log("UPPER_FLOOR_USB_BOMB_OK terminals=2 floor4Shutdown=persistent floor5Fuse=5");
            }
            finally
            {
                if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }
    }
}
