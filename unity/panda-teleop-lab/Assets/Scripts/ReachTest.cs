using UnityEngine;

public class ReachTest: MonoBehaviour
{
    public Transform tcpTransform;
    public Transform goalTransform;
    private Vector3 prevTransform;
    private Vector3 startGoal;
    private int counter = 0;
    private int currentLine = 0;

    private Vector3[] offsets =
    {
        new Vector3(0f, 0f, 0.05f),
        new Vector3(0f, 0f, 0.2f),
        new Vector3(0f, 0.05f, 0f),
        new Vector3(-0.05f, 0f, 0f),
        new Vector3(0f, 0f, 1f)
    };

    private void Start()
    {
        startGoal = goalTransform.position;
        //goalTransform.position = startGoal + offsets[0];   // 그리퍼 측정 중 잠시 끔
    }

    // 그리퍼 측정 중 잠시 끔: 이름을 바꿔 Unity가 부르지 않게 함. 되돌릴 때 FixedUpdate로
    private void FixedUpdateOff()
    {
        Vector3 movePosition = tcpTransform.position - prevTransform;
        
        if (movePosition.magnitude <= 0.00002f) counter++;
        else counter = 0;
        
        prevTransform = tcpTransform.position;

        if (counter == 25)
        {
            Debug.Log($"오차: {(goalTransform.position - tcpTransform.position).magnitude * 1000f}mm"
                + $" 현재 줄 번호: {currentLine}");
            currentLine++;
            if (currentLine < offsets.Length)
            {
                goalTransform.position = startGoal +  offsets[currentLine];
            }
        }
    }
}