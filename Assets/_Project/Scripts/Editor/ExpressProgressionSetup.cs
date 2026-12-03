using System.IO;
using System.Linq;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.Map;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class ExpressProgressionSetup
    {
        const string Generated="Assets/_Project/Art/Items/Generados/Express/";
        static ZoneContext Open(string name)=>EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zones/"+name+".unity").GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
        static GameObject SaveTemplate(Component component,string name)
        {string path=Generated+name+".prefab";return component!=null?PrefabUtility.SaveAsPrefabAsset(component.gameObject,path):AssetDatabase.LoadAssetAtPath<GameObject>(path);}
        static void Save(ZoneContext zone)=>EditorSceneManager.SaveScene(zone.gameObject.scene);
        static void Objectives(ZoneContext zone,NarrativeObjectiveStep[] steps)
        {foreach(var old in zone.GetComponentsInChildren<NarrativeZoneObjectives>())Object.DestroyImmediate(old);zone.gameObject.AddComponent<NarrativeZoneObjectives>().steps=steps;}
        public static void Build()
        {
            Directory.CreateDirectory(Generated);AssetDatabase.Refresh();
            // The map folders and scene contents have already been swapped once, keeping
            // private texture references separate. This stage can safely be repeated.
            var fourth=Open("Z09_Piso4Aulas");var fox=fourth.GetComponentsInChildren<UpperFloorActor>().FirstOrDefault(a=>a.role==UpperActorRole.Fox);var foxPrefab=SaveTemplate(fox,"Fox");if(fox!=null)Object.DestroyImmediate(fox.gameObject);
            var core=fourth.GetComponentsInChildren<ItemPickupInteractable>().FirstOrDefault(p=>p.ItemId==ElevatorAccess.CoreClearance);var corePrefab=SaveTemplate(core,"CoreClearance");if(core!=null)Object.DestroyImmediate(core.gameObject);
            Objectives(fourth,new[]{new NarrativeObjectiveStep{id="piso4_reserved",text="Piso 4 fuera de servicio."}});Save(fourth);
            var fifth=Open("Z10_Piso5Aulas");
            foreach(var old in fifth.GetComponentsInChildren<ItemPickupInteractable>().Where(p=>p.ItemId==ElevatorAccess.Module).ToArray())Object.DestroyImmediate(old.gameObject);
            if(corePrefab!=null&&!fifth.GetComponentsInChildren<ItemPickupInteractable>().Any(p=>p.ItemId==ElevatorAccess.CoreClearance))
            {
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(corePrefab,fifth.transform);var spawn=fifth.GetComponentsInChildren<SpawnPoint>().Single(p=>p.SpawnId=="from_elevator");
                if(!ElevatorProgressionSetup.TryFindReachable(fifth,spawn.Position,new Vector2(32.27f,16.08f),new Vector2[0],out var point))throw new System.InvalidOperationException("Sin ubicación para autorización del núcleo");obj.transform.position=point;
            }
            if(foxPrefab!=null&&!fifth.GetComponentsInChildren<UpperFloorActor>().Any(a=>a.role==UpperActorRole.Fox))
            {var obj=(GameObject)PrefabUtility.InstantiatePrefab(foxPrefab,fifth.transform);obj.transform.position=(Vector2)fifth.GetComponentInChildren<VendingMachineInteractable>().transform.position+new Vector2(1.4f,-.45f);}
            var safeFox=fifth.GetComponentsInChildren<UpperFloorActor>().FirstOrDefault(a=>a.role==UpperActorRole.Fox);
            if(safeFox!=null&&fifth.GetComponentsInChildren<MiniAutoController>().Any(r=>Vector2.Distance(r.transform.position,safeFox.transform.position)<safeFox.safeRadius))safeFox.transform.position=Free((Vector2)fifth.GetComponentInChildren<VendingMachineInteractable>().transform.position+new Vector2(-7f,-.2f),safeFox.transform);
            var groundMachineTemplate=SaveTemplate(fifth.GetComponentInChildren<VendingMachineInteractable>(),"GroundMachine");
            var cameraPrefabs=fifth.GetComponentsInChildren<SecurityCamera2D>().OrderBy(c=>c.name).Select((c,i)=>SaveTemplate(c,"Camera_"+i)).ToArray();
            Objectives(fifth,new[]{new NarrativeObjectiveStep{id="piso5_core_search",text="Evita las cámaras y recupera la autorización del núcleo.",untilItem=ElevatorAccess.CoreClearance},new NarrativeObjectiveStep{id="piso5_core_return",text="Regresa a planta baja y continúa hacia el laboratorio."}});Save(fifth);
            var third=Open("Z08_Piso3Aulas");
            foreach(var old in third.GetComponentsInChildren<SecurityCamera2D>().ToArray())Object.DestroyImmediate(old.gameObject);
            var cameraRoot=third.transform.Find("Camaras_Piso3");if(cameraRoot==null){cameraRoot=new GameObject("Camaras_Piso3").transform;cameraRoot.SetParent(third.transform,false);}
            foreach(var prefab in cameraPrefabs)PrefabUtility.InstantiatePrefab(prefab,cameraRoot);
            var bins=third.GetComponentsInChildren<TrashBinInteractable>().OrderBy(b=>new SerializedObject(b).FindProperty("binId").stringValue).ToList();
            var binPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Items/Generados/SupplyBin.prefab");
            while(bins.Count<3)bins.Add(((GameObject)PrefabUtility.InstantiatePrefab(binPrefab,third.transform)).GetComponent<TrashBinInteractable>());
            foreach(var bin in bins.Skip(3))Object.DestroyImmediate(bin.gameObject);
            Vector2[] binPositions={new Vector2(8.5f,14.8f),new Vector2(19.5f,14.7f),new Vector2(35.5f,14.6f)};
            for(int i=0;i<3;i++)
            {
                if(PrefabUtility.IsPartOfPrefabInstance(bins[i].gameObject))PrefabUtility.UnpackPrefabInstance(bins[i].gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                bins[i].name="Basurero_Piso3_"+i;bins[i].refillCans=i==2;bins[i].refillSeconds=120;var data=new SerializedObject(bins[i]);data.FindProperty("binId").stringValue=i==2?"piso3_bin_refill":"piso3_supply_"+i;data.ApplyModifiedPropertiesWithoutUndo();
                bins[i].transform.position=Free(binPositions[i],bins[i].transform);
            }
            bins[2].name="Basurero_Reposicion_2min";bins[2].transform.position=Free(new Vector2(35.5f,14.6f),bins[2].transform);
            var marker=bins[2].GetComponent<MinimapTrackable2D>();if(marker!=null)marker.displayName="Basurero · reposición cada 2 min";
            foreach(var extra in third.GetComponentsInChildren<VendingMachineInteractable>().Skip(1).ToArray())Object.DestroyImmediate(extra.gameObject);
            Objectives(third,new[]{new NarrativeObjectiveStep{id="piso3_combat",text="Evita las cámaras. El basurero del cuarto derecho repone latas cada 2 minutos."}});Save(third);
            var second=Open("Z07_Aula2");var pickup=second.GetComponentsInChildren<ItemPickupInteractable>().FirstOrDefault(p=>p.ItemId==ElevatorAccess.Card||p.ItemId==ElevatorAccess.RepairKit);if(pickup==null)throw new System.InvalidOperationException("Falta la recogida del piso 2.");
            string itemPath="Assets/_Project/Data/Narrative/Items/"+ElevatorAccess.RepairKit+".asset";var kit=AssetDatabase.LoadAssetAtPath<ItemData>(itemPath);if(kit==null){kit=ScriptableObject.CreateInstance<ItemData>();AssetDatabase.CreateAsset(kit,itemPath);}kit.id=ElevatorAccess.RepairKit;kit.displayName="Kit de electrónica del ascensor";kit.description="Repara el control del ascensor para habilitar el piso 5.";kit.examineText="Entra al centro del ascensor del piso 2 para instalarlo. Los pisos 3 y 4 están fuera de servicio. Esta pieza no se consume al fabricar minas.";kit.category=ItemCategory.KeyItem;kit.consumable=false;kit.icon=AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Art/Shared/Generated/Misiones/electronics_box.asset").icon;EditorUtility.SetDirty(kit);
            pickup.item=kit;pickup.itemId=kit.id;pickup.pickupId=kit.id;pickup.name="Kit_Electronica_Ascensor";var renderer=pickup.GetComponent<SpriteRenderer>();renderer.sprite=kit.icon;pickup.transform.localScale=Vector3.one*(.55f/Mathf.Max(kit.icon.bounds.size.x,kit.icon.bounds.size.y));
            var track=pickup.GetComponent<MinimapTrackable2D>();if(track!=null){track.displayName=kit.displayName;var markerData=new SerializedObject(track);markerData.FindProperty("markerId").stringValue=kit.id;markerData.FindProperty("objectiveId").stringValue="piso2_kit_search";markerData.ApplyModifiedPropertiesWithoutUndo();}var scan=pickup.GetComponent<EscapeUNIFRANZ.Interaction.Scannable2D>();if(scan!=null){var data=new SerializedObject(scan);data.FindProperty("shortLabel").stringValue=kit.displayName;data.ApplyModifiedPropertiesWithoutUndo();}
            Objectives(second,new[]{new NarrativeObjectiveStep{id="piso2_kit_search",text="Busca el kit de electrónica para reparar el ascensor.",untilItem=kit.id},new NarrativeObjectiveStep{id="piso2_kit_install",text="Entra al ascensor para instalar el kit y habilitar el piso 5.",untilFlag=GameFlagId.ElevatorFloor5Authorized},new NarrativeObjectiveStep{id="piso2_express",text="Piso 5 disponible. Los pisos 3 y 4 están fuera de servicio."}});Save(second);
            var ground=Open("Z00_Entrada");var existingMachine=ground.GetComponentInChildren<VendingMachineInteractable>();Vector2 machinePosition=existingMachine!=null?(Vector2)existingMachine.transform.position:new Vector2(8.1f,5.5f);var machinePrefab=groundMachineTemplate;
            foreach(string name in new[]{"Z00_Entrada","Z01_Hall","Z02_ARCA"})
            {
                ground=Open(name);foreach(var bin in ground.GetComponentsInChildren<TrashBinInteractable>().ToArray())Object.DestroyImmediate(bin.gameObject);foreach(var vending in ground.GetComponentsInChildren<VendingMachineInteractable>().ToArray())Object.DestroyImmediate(vending.gameObject);
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(machinePrefab,ground.transform);obj.transform.position=Free(machinePosition,obj.transform);obj.name="Expendedora_PlantaBaja";var data=new SerializedObject(obj.GetComponent<VendingMachineInteractable>());data.FindProperty("machineId").stringValue="ground_single_vending";data.ApplyModifiedPropertiesWithoutUndo();
                if(ground.GetComponent<GroundPanelPower>()==null)ground.gameObject.AddComponent<GroundPanelPower>();
                Objectives(ground,new[]{new NarrativeObjectiveStep{id="entrada_reparar",text="Repara las conexiones del panel. La alimentación ya está instalada.",untilFlag=GameFlagId.PowerEntranceRestored},new NarrativeObjectiveStep{id="entrada_cctv",text="Revisa la terminal CCTV.",untilFlag=GameFlagId.EntranceCodeObserved},new NarrativeObjectiveStep{id="entrada_carnet",text="Recoge el carnet en odontología para pasar el torniquete.",untilItem="key"},new NarrativeObjectiveStep{id="entrada_continue",text="Resuelve el acceso y continúa hacia el ascensor."}});Save(ground);
            }
            FloorMapArtSetup.Build();AssetDatabase.SaveAssets();Debug.Log("EXPRESS_PROGRESSION_OK");
        }
        static Vector2 Free(Vector2 desired,Transform owner)
        {Physics2D.SyncTransforms();Vector2 best=default;float score=float.MaxValue;for(float y=-1;y<=1;y+=.125f)for(float x=-1;x<=1;x+=.125f){float d=x*x+y*y;if(d>=score)continue;var p=desired+new Vector2(x,y);if(Physics2D.OverlapBoxAll(p+Vector2.up*.11f,new Vector2(.5f,.3f),0).Concat(Physics2D.OverlapBoxAll(p+Vector2.down*.27f,new Vector2(.38f,.22f),0)).Any(c=>!c.isTrigger&&!c.transform.IsChildOf(owner)))continue;score=d;best=p;}if(score==float.MaxValue)throw new System.InvalidOperationException("No hay sitio para el basurero de reposición.");return best;}
    }
}
