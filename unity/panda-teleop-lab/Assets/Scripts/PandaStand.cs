using UnityEngine;

// Panda를 q_ready 자세로 세운다. (1주차: 서기)
public class PandaStand : MonoBehaviour
{
    [SerializeField] ArticulationBody root;      // panda_link0
    [SerializeField] ArticulationBody[] joints;  // panda_link1 ~ panda_link7 (7개)

    // q_ready (rad), joint1 ~ joint7
    readonly float[] readyRad = { 0f, -Mathf.PI / 4, 0f, -3 * Mathf.PI / 4, 0f, Mathf.PI / 2, Mathf.PI / 4 };

    const float Stiffness = 600f;   // N·m/rad (libfranka)
    const float Damping = 50f;      // N·m·s/rad (libfranka)

    void Start()
    {
        root.immovable = true;

        for (int i = 0; i < joints.Length; i++)
        {
            ArticulationDrive drive = joints[i].xDrive;
            drive.stiffness = Stiffness;
            drive.damping = Damping;
            joints[i].xDrive = drive;

            SetTargetRad(joints[i], readyRad[i]);
        }
    }

    // 목표 각도를 rad으로 받아서, 드라이브에는 도로 넣는다.
    // 변환은 이 함수 안에서만 한다.
    static void SetTargetRad(ArticulationBody joint, float targetRad)
    {
        ArticulationDrive drive = joint.xDrive;
        drive.target = targetRad * Mathf.Rad2Deg;
        joint.xDrive = drive;
    }
}
