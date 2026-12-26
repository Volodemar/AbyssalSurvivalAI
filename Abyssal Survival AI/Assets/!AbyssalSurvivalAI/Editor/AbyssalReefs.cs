using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class AbyssalReefs
{
    [Serializable]
    public class Rock
    {
        public string reef;
        public float x, y, z, width, height, depth;
    }

    [Serializable]
    public class Layout
    {
        public Rock[] rocks;
    }

    [MenuItem("Abyssal/Обновить коллайдеры скал")]
    public static void Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Error: Ошибка обновления скал во время игры");
        var json = File.ReadAllText("../Blender/World/ReefVolumes.json");
        var layout = JsonUtility.FromJson<Layout>(json);
        foreach (var group in layout.rocks.GroupBy(v => v.reef))
        {
            var path = "Assets/!AbyssalSurvivalAI/Prefabs/World/" + group.Key + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var volumes = root.transform.Find("RockVolumes").gameObject;
                var boxes = volumes.GetComponents<BoxCollider>();
                int index = 0;
                foreach (var rock in group)
                {
                    var box = index < boxes.Length ? boxes[index] : volumes.AddComponent<BoxCollider>();
                    box.size = new Vector3(rock.width, rock.height, rock.depth);
                    box.center = new Vector3(rock.x, rock.y, rock.z);
                    index++;
                }
                for (; index < boxes.Length; index++)
                    UnityEngine.Object.DestroyImmediate(boxes[index]);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                if (!ok)
                    throw new InvalidOperationException("Error: Ошибка сохранения " + path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
