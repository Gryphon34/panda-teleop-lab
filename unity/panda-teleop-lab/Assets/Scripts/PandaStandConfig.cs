[System.Serializable]
public class PandaStandConfig
{
    public float stiffnessNmprad;
    public float dampingNmsprad;
    public float[] qReadyRad;

    private void Start()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, "panda-stand.json");
    }
}