using UnityEngine;

[System.Serializable]
public class BlockConfig
{
    public float blockContactOffsetM;

    public static BlockConfig Load()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, "block.json");
        string json = System.IO.File.ReadAllText(path);
        
        
        return JsonUtility.FromJson<BlockConfig>(json);
    }
}