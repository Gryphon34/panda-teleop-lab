using UnityEngine;

// 사람 손 없이 블록 쥐기를 재는 실험. 조종 탓인지 물리 탓인지 가르기 위한 것
// 순서: 블록을 바닥에 똑바로 놓기 → 손을 블록 위로 → 천천히 내리기 → 기다리기 → 쥐기 → (켜면) 들기
// 좌표: Unity 월드, Y 위. 거리는 m, 로그는 mm
public class GripTest : MonoBehaviour
{
    [SerializeField] private Transform goalTransform;
    [SerializeField] private Transform tcpTransform;
    [SerializeField] private Gripper gripper;
    [SerializeField] private GoalKeyboard goalKeyboard;
    [SerializeField] private Rigidbody block;

    [SerializeField] private float approachHeightM = 0.15f;   // 블록 가운데에서 이만큼 위에서 출발
    [SerializeField] private float graspHeightM = 0f;         // 쥘 때 TCP 높이 = 블록 가운데 + 이 값
    [SerializeField] private float moveSpeedMps = 0.05f;      // 목표점 이동 속도
    [SerializeField] private float settleS = 1.5f;            // 움직임이 멎길 기다리는 시간
    [SerializeField] private float holdS = 3f;                // 쥔 채로 두는 시간
    [SerializeField] private bool liftAfterHold = false;      // 켜면 쥔 뒤 들어 올림
    [SerializeField] private float liftHeightM = 0.1f;

    private enum Phase { Approach, Descend, Settle, Hold, Lift, LiftHold, Done }

    private Phase phase = Phase.Approach;
    private float phaseStartS;
    private Vector3 blockCenterM;

    private void Start()
    {
        // GoalKeyboard가 매 프레임 Grip(스페이스바)을 보내서 쥐기 명령을 덮어쓰므로 끈다
        goalKeyboard.enabled = false;

        // 블록을 지금 x, z 그대로 바닥(y = 0) 위에 똑바로, 멈춘 채로 놓는다
        float halfSizeM = block.transform.lossyScale.y * 0.5f;
        blockCenterM = new Vector3(block.position.x, halfSizeM, block.position.z);
        block.transform.SetPositionAndRotation(blockCenterM, Quaternion.identity);
        block.linearVelocity = Vector3.zero;
        block.angularVelocity = Vector3.zero;

        phaseStartS = Time.fixedTime;
        Debug.Log($"[GripTest] 시작. 블록 가운데 ({blockCenterM.x:F3}, {blockCenterM.y:F3}, {blockCenterM.z:F3}) m");
    }

    private void FixedUpdate()
    {
        float elapsedS = Time.fixedTime - phaseStartS;

        switch (phase)
        {
            case Phase.Approach:
                if (MoveGoalTo(blockCenterM + Vector3.up * approachHeightM) && elapsedS >= settleS) NextPhase(Phase.Descend);
                break;

            case Phase.Descend:
                if (MoveGoalTo(blockCenterM + Vector3.up * graspHeightM)) NextPhase(Phase.Settle);
                break;

            case Phase.Settle:
                if (elapsedS >= settleS)
                {
                    LogHandAndBlock("쥐기 직전");
                    gripper.Grip(true);
                    NextPhase(Phase.Hold);
                }
                break;

            case Phase.Hold:
                LogHandAndBlock("쥐는 중");
                if (elapsedS >= holdS) NextPhase(liftAfterHold ? Phase.Lift : Phase.Done);
                break;

            case Phase.Lift:
                LogHandAndBlock("드는 중");
                if (MoveGoalTo(blockCenterM + Vector3.up * (graspHeightM + liftHeightM))) NextPhase(Phase.LiftHold);
                break;

            case Phase.LiftHold:
                LogHandAndBlock("든 채로");
                if (elapsedS >= holdS) NextPhase(Phase.Done);
                break;

            case Phase.Done:
                break;
        }
    }

    // 목표점을 한 스텝만큼 target 쪽으로 옮긴다. 도착했으면 true
    private bool MoveGoalTo(Vector3 targetM)
    {
        goalTransform.position = Vector3.MoveTowards(goalTransform.position, targetM, moveSpeedMps * Time.fixedDeltaTime);
        return goalTransform.position == targetM;
    }

    private void NextPhase(Phase next)
    {
        phase = next;
        phaseStartS = Time.fixedTime;
        Debug.Log($"[GripTest] {Time.fixedTime:F2}초: {next}");
    }

    // 블록이 TCP에서 얼마나 떨어졌는지(mm, 월드 축), 블록이 얼마나 돌았는지(도),
    // 손이 아래 방향에서 얼마나 기울었는지(도). 손 기울기는 TCP의 Y 축이 손가락 방향이라는 가정
    private void LogHandAndBlock(string label)
    {
        Vector3 offsetMm = (block.position - tcpTransform.position) * 1000f;
        Vector3 blockDeg = block.rotation.eulerAngles;
        float handTiltDeg = Vector3.Angle(tcpTransform.up, Vector3.down);

        Debug.Log($"[GripTest] {Time.fixedTime:F2} {label}" +
                  $" 블록-TCP mm x {offsetMm.x:F1} y {offsetMm.y:F1} z {offsetMm.z:F1}" +
                  $" 블록 각도 x {WrapDeg(blockDeg.x):F1} y {WrapDeg(blockDeg.y):F1} z {WrapDeg(blockDeg.z):F1}" +
                  $" 손 기울기 {handTiltDeg:F1}");
    }

    // 0~360도를 -180~180도로 (350도 → -10도)
    private static float WrapDeg(float deg)
    {
        return deg > 180f ? deg - 360f : deg;
    }
}
