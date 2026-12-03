using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class ArtCatalogReferenceTests
    {
        [Test]
        public void OrganizedSpritesAndPrefabsKeepTheirImportedDependencies()
        {
            const string root = "Assets/_Project/Art";
            var paths = AssetDatabase.FindAssets("t:Sprite", new[] { root })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct();
            int checkedSprites = 0;
            foreach (string path in paths)
                foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
                {
                    Assert.That(sprite.texture, Is.Not.Null, path + ": " + sprite.name);
                    Assert.That(sprite.rect.width, Is.GreaterThan(0), path);
                    Assert.That(sprite.rect.height, Is.GreaterThan(0), path);
                    checkedSprites++;
                }
            Assert.That(checkedSprites, Is.GreaterThan(0), "The audit must inspect imported sprites.");
            foreach (string id in AssetDatabase.FindAssets("t:Prefab", new[] { root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(id);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, path);
                foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                        Is.Zero, path + ": " + child.name);
            }
        }
    }
}
