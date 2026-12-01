using System.Linq;
using EscapeUNIFRANZ.EditorTools;
using EscapeUNIFRANZ.Narrative;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace EscapeUNIFRANZ.Tests.EditMode
{
    public sealed class HorrorAudioCatalogTests
    {
        [Test]
        public void CatalogResolvesClipsAndVariations()
        {
            var catalog = Resources.Load<HorrorAudioCatalog>("Audio/HorrorAudioCatalog");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.bindings.Select(binding => binding.cue), Is.Unique);
            foreach (var binding in catalog.bindings)
            {
                Assert.That(binding.clip, Is.Not.Null, binding.cue.ToString());
                Assert.That(binding.clip.length, Is.GreaterThan(0f), binding.cue.ToString());
                Assert.That(binding.volume, Is.InRange(.01f, .8f), binding.cue.ToString());
                if (binding.variations == null) continue;
                Assert.That(binding.variations.All(clip => clip != null && clip.length > 0f), Is.True, binding.cue.ToString());
            }
        }

        [Test]
        public void MenuAndCampaignReferenceMostOfTheRetroPack()
        {
            var catalog = Resources.Load<HorrorAudioCatalog>("Audio/HorrorAudioCatalog");
            var packSources = catalog.bindings
                .SelectMany(binding => new[] { binding.clip }.Concat(binding.variations ?? System.Array.Empty<AudioClip>()))
                .Select(PackSource).Where(source => source.StartsWith("WAV/")).Distinct().ToArray();
            Assert.That(packSources.Length, Is.GreaterThan(146 / 2));
            foreach (var cue in new[] { AudioCue.MusicMenu, AudioCue.AmbienceMenu, AudioCue.MusicExplore,
                AudioCue.AmbienceFloor0, AudioCue.AmbienceFloor1, AudioCue.AmbienceFloor2, AudioCue.AmbienceFloor3,
                AudioCue.AmbienceFloor4, AudioCue.AmbienceLab, AudioCue.AmbienceCore,
                AudioCue.MenuFocus, AudioCue.Button, AudioCue.FootstepTile, AudioCue.RobotMotor,
                AudioCue.ElevatorTravel, AudioCue.FrancisBroadcast })
            {
                var binding = catalog.bindings.Single(entry => entry.cue == cue);
                Assert.That(PackSource(binding.clip), Does.StartWith("WAV/"), cue.ToString());
                Assert.That(binding.volume, Is.GreaterThanOrEqualTo(.25f), cue.ToString());
            }
        }

        private static string PackSource(AudioClip clip) =>
            AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)).userData;


        [TestCase(AudioCue.MusicMenu, AudioClipLoadType.Streaming)]
        [TestCase(AudioCue.AmbienceExterior, AudioClipLoadType.Streaming)]
        [TestCase(AudioCue.AmbienceFloor4, AudioClipLoadType.CompressedInMemory)]
        [TestCase(AudioCue.RobotMotor, AudioClipLoadType.CompressedInMemory)]
        [TestCase(AudioCue.FootstepFloor, AudioClipLoadType.DecompressOnLoad)]
        [TestCase(AudioCue.MenuFocus, AudioClipLoadType.DecompressOnLoad)]
        public void ImportProfileAppliesToStandaloneAndAndroid(AudioCue cue, AudioClipLoadType loadType)
        {
            var catalog = Resources.Load<HorrorAudioCatalog>("Audio/HorrorAudioCatalog");
            var clip = catalog.bindings.Single(entry => entry.cue == cue).clip;
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
            Assert.That(importer.defaultSampleSettings.loadType, Is.EqualTo(loadType));
            foreach (var platform in new[] { "Standalone", "Android" })
                Assert.That(importer.GetOverrideSampleSettings(platform).loadType, Is.EqualTo(loadType), platform);
        }

        [Test]
        public void EntryScenesOwnTheOnlyListenersAndUseTheSameMixer()
        {
            var paths = EditorBuildSettings.scenes.Where(scene => scene.enabled)
                .Select(scene => scene.path).Where(path => path.Contains("Assets/_Project/Scenes/"));
            foreach (string path in paths)
            {
                using var inspection = SceneInspection.Open(path);
                var roots = inspection.Scene.GetRootGameObjects();
                var listeners = roots.SelectMany(root => root.GetComponentsInChildren<AudioListener>())
                    .Where(listener => listener.isActiveAndEnabled).ToArray();
                var directors = roots.SelectMany(root => root.GetComponentsInChildren<ProjectAudioHooks>())
                    .Where(director => director.isActiveAndEnabled).ToArray();
                bool entry = path.EndsWith("/Bootstrap.unity") || path.EndsWith("/MainMenu.unity");
                Assert.That(listeners.Length, Is.EqualTo(entry ? 1 : 0), path);
                Assert.That(directors.Length, Is.EqualTo(entry ? 1 : 0), path);

                foreach (var director in directors)
                {
                    var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Audio/EscapeUNIFRANZ.mixer");
                    Assert.That(director.mixer, Is.EqualTo(mixer));
                    foreach (var group in new[] { director.musicBus, director.ambienceBus, director.sfxBus, director.uiBus, director.voicesBus })
                    {
                        Assert.That(group, Is.Not.Null, path);
                        Assert.That(group.audioMixer, Is.EqualTo(mixer), path);
                    }
                    foreach (string parameter in new[] { "MasterVolume", "MusicVolume", "AmbienceVolume", "SFXVolume", "UIVolume", "VoicesVolume" })
                        Assert.That(mixer.GetFloat(parameter, out _), Is.True, parameter);
                }

                foreach (var source in roots.SelectMany(root => root.GetComponentsInChildren<AudioSource>(true)))
                    if (source.clip != null && source.playOnAwake)
                        Assert.That(source.outputAudioMixerGroup, Is.Not.Null, path + " / " + source.name);
            }
        }
    }
}
