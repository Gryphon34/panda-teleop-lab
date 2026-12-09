using System.Collections;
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
    [SerializeField] private Transform goal;
    

    private List<float> gravityForces = new List<float>();
    private List<int> dofStarts = new List<int>();
    
    private float fixedTime = 1f;
    private float currentTime = 0f;
    private float stiffness;
    private float damping;
    private float lambda;
    
    private float[] qReadyRad;
    private float[] targetRad;
    private bool poseApplied = false;                                // ★

    private void Start()
    {
        PandaStandConfig config = PandaStandConfig.Load();
        
        stiffness = config.stiffnessNmprad;
        damping = config.dampingNmsprad;
        qReadyRad = config.qReadyRad;
        lambda = config.lambda;
        
        targetRad = (float[])qReadyRad.Clone();
        
        root.immovable = true;
        root.GetDofStartIndices(dofStarts);
        

        for (int i = 0; i < joints.Length; i++)
        {
            ArticulationDrive drive = joints[i].xDrive;
            drive.stiffness = stiffness;
            drive.damping = damping;
            joints[i].xDrive = drive;

            joints[i].jointPosition = new ArticulationReducedSpace(qReadyRad[i]);

            SetTargetRad(joints[i], qReadyRad[i]);
        }

        //StartCoroutine(MeasureNumericJacobian());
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
        // IK (DLS): θ = 칸 × Δp ÷ (칸² + λ²)
        if (poseApplied)                                             // ★
        {
            Vector3[] columns = ComputeAnalyticJacobian();
            Vector3 deltaP = goal.position - tcpTransform.position;
            Matrix4x4 denominator = BuildDenominator(columns, lambda);
            Vector3 y = ComputeY(denominator, deltaP);
            float[] thetas = ComputeTheta(columns, y);

            for (int i = 0; i < joints.Length; i++)
            {
                targetRad[i] =joints[i].jointPosition[0] + thetas[i];
                SetTargetRad(joints[i], targetRad[i]);
            }
        }
        // 첫 FixedUpdate 뒤 물리 스텝이 지나야 Start에서 놓은 q_ready가 Transform에 반영된다
        poseApplied = true;                                          // ★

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
            float error = qReadyRad[i] - actual;
            Debug.Log($"joint{i + 1} error {error:F4}" +
                      $" gravity {gravity[dofStarts[joints[i].index]]}");
        }
        Debug.Log($"tcpTransform {tcpTransform.position.y:F4}");
    }

    private Vector3[] ComputeAnalyticJacobian()
    {
        Vector3[] columns = new Vector3[joints.Length];
        Vector3 tcpPos = tcpTransform.position;

        for (int i = 0; i < joints.Length; i++)
        {
            Vector3 pin = -joints[i].transform.up;
            Vector3 jointPos = joints[i].transform.position;
            columns[i] = Vector3.Cross(pin, tcpPos - jointPos);
        }
        return columns;
    }

    private Matrix4x4 BuildDenominator(Vector3[] analytic, float lambda)
    {
        Matrix4x4 table = Matrix4x4.zero;
        for (int i = 0; i < analytic.Length; i++)
        {
            for (int k = 0; k < 3; k++)
            {
                for (int j = 0; j < 3; j++)
                {
                    table[k, j] += analytic[i][k] * analytic[i][j];
                }
            }
        }

        for (int d = 0; d < 3; d++)
        {
            table[d, d] += lambda*lambda;
        }

        table[3, 3] = 1;
        
        return table;
    }

    private Vector3 ComputeY(Matrix4x4 denominator, Vector3 deltaP)
    {
        return denominator.inverse.MultiplyVector(deltaP);
    }

    private float[] ComputeTheta(Vector3[] columns, Vector3 y)
    {
        float [] thetas = new float[columns.Length];
        for (int i = 0; i < columns.Length; i++)
        {
            thetas[i] = Vector3.Dot(columns[i], y);
        }
        return thetas;
    }

    private IEnumerator MeasureNumericJacobian()
    {
        yield return new WaitForSeconds(2f);
        
        float deltaRad = 0.01f;
        Vector3 p0 = tcpTransform.position;
        Vector3[] analytic = ComputeAnalyticJacobian();
        Vector3[] numeric = new Vector3[joints.Length];
        for (int i = 0; i < joints.Length; i++)
        {
            joints[i].jointPosition = new ArticulationReducedSpace(qReadyRad[i] + deltaRad);
            SetTargetRad(joints[i], qReadyRad[i] + deltaRad);
            yield return new WaitForFixedUpdate();
            Vector3 p1 = tcpTransform.position;
            joints[i].jointPosition = new ArticulationReducedSpace(qReadyRad[i]);
            SetTargetRad(joints[i], qReadyRad[i]);
            numeric[i] = (p1 - p0) / deltaRad;
        }

        for (int i = 0; i < joints.Length; i++) Debug.Log($"joint{i+1} 해석 {analytic[i]:F6} 수치 {numeric[i]:F6}");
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
