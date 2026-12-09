using UnityEngine;

[System.Serializable]
public class PandaStandConfig
{
    public float stiffnessNmprad;
    public float dampingNmsprad;
    public float[] qReadyRad;
    public float lambda;

    public static PandaStandConfig Load()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, "panda-stand.json");
        string json = System.IO.File.ReadAllText(path);
        
        return JsonUtility.FromJson<PandaStandConfig>(json);
    }
}