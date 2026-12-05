using System.Collections;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace CustomMapsFramework;

internal static class MapEnvironment
{
    private static bool _playersReady;
    private static int _playersScene = -1;

    internal static void Reset()
    {
        _playersReady = false;
        _playersScene = -1;
    }

    internal static bool CanTick(SurvivalMechanics mechanics)
    {
        if (!Core.IsCustomMap || !mechanics)
        {
            return true;
        }

        int scene = mechanics.gameObject.scene.handle;
        if (_playersScene != scene)
        {
            _playersScene = scene;
            _playersReady = false;
        }

        if (_playersReady)
        {
            return true;
        }

        var scenes = Il2CppFishNet.InstanceFinder.SceneManager;
        if (scenes && scenes.IteratingQueue || GameObject.FindGameObjectsWithTag("team1").Length == 0)
        {
            return false;
        }

        _playersReady = true;
        return true;
    }

    internal static IEnumerable<T> Components<T>(Scene scene) where T : Component
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return Array.Empty<T>();
        }

        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));
    }

    internal static IEnumerator LoadMusic(MapInfo map)
    {
        string path = Path.Combine(map.AssetsPath, "music");
        if (File.Exists(path))
        {
            LoadMusicBundle(map, path);
        }
        else if (Directory.Exists(path))
        {
            yield return LoadMusicFolder(map, path);
        }
    }

    private static void LoadMusicBundle(MapInfo map, string path)
    {
        Il2CppAssetBundle bundle = Il2CppAssetBundleManager.LoadFromFile(path);
        if (bundle == null)
        {
            MelonLogger.Warning("CustomMaps: Cannot load music bundle for " + map.Map.mapName);
            return;
        }

        try
        {
            map.Ambient = bundle.Load<AudioClip>("ambient");

            for (int index = 0; index < (map.Waves?.Count ?? 0); index++)
            {
                map.Waves[index].WaveInfo.Music = bundle.Load<AudioClip>("wave" + (index + 1));
            }
        }
        finally
        {
            bundle.Unload(false);
        }
    }

    private static IEnumerator LoadMusicFolder(MapInfo map, string path)
    {
        yield return LoadClip(Path.Combine(path, "ambient.mp3"), clip => map.Ambient = clip);

        for (int index = 0; index < (map.Waves?.Count ?? 0); index++)
        {
            CustomWave wave = map.Waves[index];
            yield return LoadClip(Path.Combine(path, "wave"
                + (index + 1)
                + ".mp3"), clip => wave.WaveInfo.Music = clip);
        }
    }

    private static IEnumerator LoadClip(string path, Action<AudioClip> ready)
    {
        if (!File.Exists(path))
        {
            yield break;
        }

        WWW request = new(new Uri(Path.GetFullPath(path)).AbsoluteUri);
        try
        {
            yield return request;

            if (string.IsNullOrEmpty(request.error))
            {
                ready(request.GetAudioClip());
            }
            else
            {
                MelonLogger.Warning("CustomMaps: Cannot load music: " + request.error);
            }
        }
        finally
        {
            request.Dispose();
        }
    }

    internal static void ApplyMusic(RoomMultiplayerMenu room)
    {
        if (!Core.IsCustomMap || Core.CurrentMap == null || !room)
        {
            return;
        }

        AudioSource source = room.GetComponent<AudioSource>();
        if (source && Core.CurrentMap.Ambient && source.clip != Core.CurrentMap.Ambient)
        {
            source.clip = Core.CurrentMap.Ambient;
            source.Play();
        }

        foreach (SurvivalMechanics mechanics in room.GetComponentsInChildren<SurvivalMechanics>(true))
        {
            if (Core.CurrentMap.Waves == null || mechanics.BFBMOENLOJP == null)
            {
                continue;
            }

            for (int index = 0; index < Math.Min(Core.CurrentMap.Waves.Count, mechanics.BFBMOENLOJP.Count); index++)
            {
                AudioClip music = Core.CurrentMap.Waves[index].WaveInfo.Music;
                if (music)
                {
                    mechanics.BFBMOENLOJP[index].music = music;
                }
            }
        }
    }

    internal static void ApplyWaves(SurvivalMechanics mechanics)
    {
        if (!Core.IsCustomMap || Core.CurrentMap == null || !mechanics || mechanics.BFBMOENLOJP == null)
        {
            return;
        }

        MapInfo map = Core.CurrentMap;
        mechanics.NDMLEJBFBBP = map.IsOutside;

        if (map.Waves is { Count: > 0 })
        {
            ReplaceWaves(mechanics, map);
        }
        else
        {
            UseMapMonster(mechanics, map.Monsters[2]);
        }

        ApplyWaveLimit(mechanics);
    }

    private static void ReplaceWaves(SurvivalMechanics mechanics, MapInfo map)
    {
        mechanics.BFBMOENLOJP.Clear();

        foreach (CustomWave wave in map.Waves)
        {
            CustomWave.SpecialNPC[] npcs = wave.WaveInfo.NPCs ?? Array.Empty<CustomWave.SpecialNPC>();
            SurvivalMechanics.specialNPC[] special = npcs
                .Select(npc => new SurvivalMechanics.specialNPC
                {
                    npcName = npc.NPCName,
                    spawnChance = npc.SpawnChance,
                    isBoss = npc.IsBoss
                })
                .ToArray();

            mechanics.BFBMOENLOJP.Add(new SurvivalMechanics.waveInfo
            {
                defaultNPC = wave.WaveInfo.DefaultNPC,
                totalCount = wave.WaveInfo.TotalCount,
                music = wave.WaveInfo.Music ? wave.WaveInfo.Music : map.Ambient,
                NPC = new Il2CppReferenceArray<SurvivalMechanics.specialNPC>(special)
            });
        }
    }

    private static void UseMapMonster(SurvivalMechanics mechanics, string monster)
    {
        foreach (SurvivalMechanics.waveInfo wave in mechanics.BFBMOENLOJP)
        {
            if (wave != null)
            {
                wave.defaultNPC = monster;
            }
        }

        if (mechanics.EEEABNCOFBD != null)
        {
            mechanics.EEEABNCOFBD.defaultNPC = monster;
        }
    }

    internal static void ApplyWaveLimit(SurvivalMechanics mechanics)
    {
        if (!Core.IsCustomMap || Core.CurrentMap?.Waves is not { Count: > 0 } waves || !mechanics)
        {
            return;
        }

        int wave = Math.Clamp(mechanics.NAGMIAMFFDF, 0, waves.Count - 1);
        mechanics.PPMDDEMKAOP = waves[wave].MaxNPC;
    }

    internal static void RouteAudio(Scene scene)
    {
        AudioMixerManager manager = UnityEngine.Object.FindObjectOfType<AudioMixerManager>();
        if (!manager || !manager.LDKFGMLKMCI)
        {
            return;
        }

        AudioMixerGroup[] groups = Resources.FindObjectsOfTypeAll<AudioMixerGroup>().Where(group => group
            && group.audioMixer == manager.LDKFGMLKMCI).ToArray();
        var music = groups.FirstOrDefault(group => group.name.Equals("Music", StringComparison.OrdinalIgnoreCase));
        var effects = groups.FirstOrDefault(group => group.name.Equals("SFX", StringComparison.OrdinalIgnoreCase));

        foreach (AudioSource source in Components<AudioSource>(scene))
        {
            if (source.outputAudioMixerGroup || !source.clip)
            {
                continue;
            }

            var group = source.clip.length >= 30f ? music : effects;
            if (group)
            {
                source.outputAudioMixerGroup = group;
            }
        }
    }
}
