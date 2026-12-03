using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EscapeUNIFRANZ.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EscapeUNIFRANZ.EditorTools
{
    /// <summary>Restore map art/geometry only; keep current actors, devices and their scene references.</summary>
    internal static class StairOriginalMapRestore
    {
        sealed class Visual{public string path,asset;}
        public static void Restore(int floor,string currentPath)
        {
            string file=Path.GetFileName(currentPath),baseline=null;
            for(var folder=new DirectoryInfo(Path.GetDirectoryName(Application.dataPath));folder!=null;folder=folder.Parent)
            {string candidate=Path.Combine(folder.FullName,"Builds/UStairsBefore",file);if(File.Exists(candidate)){baseline=candidate;break;}}
            if(baseline==null)throw new InvalidOperationException("No se encontró el respaldo original del mapa: "+file);
            const string tempFolder="Assets/_Project/Scenes/EditorStairReference";
            Directory.CreateDirectory(tempFolder);string temp=tempFolder+"/"+file;File.Copy(baseline,temp,true);AssetDatabase.Refresh();
            var original=EditorSceneManager.OpenScene(temp);var zone=original.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();
            var art=zone.transform.Find("GroupLevelArt");
            var visuals=art.GetComponentsInChildren<SpriteRenderer>(true).Select(r=>new Visual{path=AnimationUtility.CalculateTransformPath(r.transform,art),asset=AssetDatabase.GetAssetPath(r.sprite)}).ToArray();
            var paths=new Dictionary<string,Vector2[][]>();
            foreach(string name in new[]{"WorldCollision_Authored","WallShadows"})
            {var collider=zone.transform.Find(name).GetComponentInChildren<PolygonCollider2D>();paths[name]=Enumerable.Range(0,collider.pathCount).Select(collider.GetPath).ToArray();}
            var current=EditorSceneManager.OpenScene(currentPath);zone=current.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ZoneContext>()).Single();art=zone.transform.Find("GroupLevelArt");
            foreach(var visual in visuals)
            {var target=art.Find(visual.path);if(target!=null&&target.TryGetComponent<SpriteRenderer>(out var renderer))renderer.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(visual.asset);}
            foreach(var entry in paths)
            {
                var owner=zone.transform.Find(entry.Key);var collider=owner.GetComponentInChildren<PolygonCollider2D>();collider.enabled=false;collider.pathCount=entry.Value.Length;
                for(int i=0;i<entry.Value.Length;i++)collider.SetPath(i,entry.Value[i]);collider.enabled=true;owner.GetComponent<CompositeCollider2D>().GenerateGeometry();
            }
            EditorSceneManager.MarkSceneDirty(current);EditorSceneManager.SaveScene(current);AssetDatabase.DeleteAsset(temp);
        }
    }
}
