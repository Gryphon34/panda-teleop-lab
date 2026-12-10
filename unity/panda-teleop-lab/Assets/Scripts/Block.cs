using UnityEngine;

public class Block : MonoBehaviour
{
    private float blockContactOffsetM;

    private void Start()
    {
        BlockConfig config = BlockConfig.Load();
        blockContactOffsetM = config.blockContactOffsetM;
        
        Collider col = GetComponent<Collider>();
        col.contactOffset = blockContactOffsetM;
    }
}