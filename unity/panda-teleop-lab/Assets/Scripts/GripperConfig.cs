using UnityEngine;

[System.Serializable]
public class GripperConfig
{
    public float gripForceN;
    public float dampingNspm;
    public float contactOffsetM;

    public static GripperConfig Load()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, "gripper.json");
        string json = System.IO.File.ReadAllText(path);
        
        return JsonUtility.FromJson<GripperConfig>(json);
    }
}