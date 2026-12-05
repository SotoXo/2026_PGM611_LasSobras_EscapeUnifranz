using UnityEditor;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    public static class MinePhysicsRepairSetup
    {
        public const string Path="Assets/_Project/Art/Shared/Generated/Misiones/CraftedMine.prefab";
        public static void Build()
        {
            var root=PrefabUtility.LoadPrefabContents(Path);
            try
            {
                var body=root.GetComponent<Rigidbody2D>();if(body==null)body=root.AddComponent<Rigidbody2D>();
                body.bodyType=RigidbodyType2D.Dynamic;body.gravityScale=0;body.constraints=RigidbodyConstraints2D.FreezeAll;body.sleepMode=RigidbodySleepMode2D.NeverSleep;
                root.GetComponent<Collider2D>().isTrigger=true;PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            Debug.Log("MINE_PHYSICS_PREFAB_REPAIRED");
        }
    }
}
