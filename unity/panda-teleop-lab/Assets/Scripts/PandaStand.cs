using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// Panda를 q_ready 자세로 세운다. (1주차: 서기)
public class PandaStand : MonoBehaviour
{
    [SerializeField] ArticulationBody root;      // panda_link0
    [SerializeField] ArticulationBody[] joints;  // panda_link1 ~ panda_link7 (7개)
    [SerializeField] private bool useGravityCompensation = true;
    [SerializeField] private Transform tcpTransform;
    
    // q_ready (rad), joint1 ~ joint7
    private readonly float[] readyRad = { 0f, -Mathf.PI / 4, 0f, -3 * Mathf.PI / 4, 0f, Mathf.PI / 2, Mathf.PI / 4 };

    private List<float> gravityForces = new List<float>();
    private List<int> dofStarts = new List<int>();
    
    private float fixedTime = 1f;
    private float currentTime = 0f;

    private const float Stiffness = 600f;   // N·m/rad (libfranka)
    private const float Damping = 50f;      // N·m·s/rad (libfranka)
    
    

    private void Start()
    {
        root.immovable = true;
        root.GetDofStartIndices(dofStarts);

        for (int i = 0; i < joints.Length; i++)
        {
            ArticulationDrive drive = joints[i].xDrive;
            drive.stiffness = Stiffness;
            drive.damping = Damping;
            joints[i].xDrive = drive;

            joints[i].jointPosition = new ArticulationReducedSpace(readyRad[i]);

            SetTargetRad(joints[i], readyRad[i]);
        }
    }

    private void FixedUpdate()
    {
        currentTime += Time.fixedDeltaTime;
        root.GetJointGravityForces(gravityForces);

        for (int i = 0; i < joints.Length; i++)
        {
            float gravity = gravityForces[dofStarts[joints[i].index]];
            
            if (useGravityCompensation == false) gravity = 0;
            joints[i].jointForce = new ArticulationReducedSpace(gravity);
        }
        
        if (currentTime >= fixedTime)
        {
            LogState(gravityForces);
            currentTime = 0f;
        }
    }

    private void LogState(List<float> gravity)
    {
        for (int i = 0; i < joints.Length; i++)
        {
            float actual = joints[i].jointPosition[0];
            float error = readyRad[i] - actual;
            Debug.Log($"joint{i + 1} error {error:F4}" +
                      $" gravity {gravity[dofStarts[joints[i].index]]}");
        }
        Debug.Log($"tcpTransform {tcpTransform.position.y:F4}");
    }

    // 목표 각도를 rad으로 받아서, 드라이브에는 도로 넣는다.
    // 변환은 이 함수 안에서만 한다.
    private static void SetTargetRad(ArticulationBody joint, float targetRad)
    {
        ArticulationDrive drive = joint.xDrive;
        drive.target = targetRad * Mathf.Rad2Deg;
        joint.xDrive = drive;
    }
}
