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

    private float[,] denominator;

    private float[] poseError;   // 0~2 위치 차이(m), 3~5 회전 벡터(rad)
    private float[] dlsY;
    private float[] qReadyRad;
    private float[] targetRad;
    private float[] thetas;
    
    private Vector3[] pins;
    private Vector3[] jointPositions;
    private Vector3[] columns;
    
    private bool poseApplied = false;                                // ★
    private bool goalRotationCopied = false;

    private void Start()
    {
        PandaStandConfig config = PandaStandConfig.Load();
        
        columns = new Vector3[joints.Length];
        thetas = new float[joints.Length];
        pins = new Vector3[joints.Length];
        jointPositions =  new Vector3[joints.Length];
        
        // 6 = 위치 3 + 방향 3 (관절 수와 무관)
        denominator = new float [6, 6];
        poseError = new float[6];
        dlsY = new float[6];
        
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
        // IK (DLS, 6개): e = 위치 차이 3 + 회전 벡터 3, 분모 × y = e, Δθᵢ = 칸ᵢ · y
        if (poseApplied)                                             // ★
        {
            // 목표 방향 = q_ready에서의 손 방향. IK 첫 스텝에 한 번만 복사한다
            if (goalRotationCopied == false)
            {
                goal.rotation = tcpTransform.rotation;
                goalRotationCopied = true;
            }

            ReadJointAxes();
            ComputeAnalyticJacobian(tcpTransform.position, columns, pins, jointPositions );

            Vector3 deltaP = goal.position - tcpTransform.position;
            Quaternion r = goal.rotation * Quaternion.Inverse(tcpTransform.rotation);
            Vector3 rotationVector = ToRotationVector(r);
            
            poseError[0] = deltaP.x;
            poseError[1] = deltaP.y;
            poseError[2] = deltaP.z;
            poseError[3] = rotationVector.x;
            poseError[4] = rotationVector.y;
            poseError[5] = rotationVector.z;
            BuildDenominator(columns, pins,lambda, denominator);
            ComputeY(denominator, poseError, dlsY);
            ComputeTheta(columns, pins, dlsY, thetas );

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
            //LogState(gravityForces);   // 그리퍼 측정 중 잠시 끔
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

    private void ReadJointAxes()
    {
        for (int i = 0; i < pins.Length; i++)
        {
            jointPositions[i] = joints[i].transform.position;
            pins[i] = -joints[i].transform.up; // 임포트한 Panda의 관절 회전축은 -up 방향
        }
    }

    private static void ComputeAnalyticJacobian(Vector3 tcpPosition, Vector3[] columns, Vector3[] pins, Vector3[] jointPositions)
    {
        Vector3 tcpPos = tcpPosition;

        for (int i = 0; i < jointPositions.Length; i++)
        {
            Vector3 pin = pins[i];
            Vector3 jointPos = jointPositions[i];
            columns[i] = Vector3.Cross(pin, tcpPos - jointPos);
        }
    }

    // 관절 i 칸의 k번 숫자. 0~2 = 위치 칸(columns), 3~5 = 방향 칸(핀)
    private static float GetColumnValue(Vector3[] columns, Vector3[] pins, int i, int k)
    {
        if (k < 3)
        {
            return columns[i][k];
        }
        else
        {
            return pins[i][k - 3];
        }
    }

    // 분모 (6×6): d[k, j] = Σ(관절 i) 칸ᵢ[k] · 칸ᵢ[j], 대각선에 + λ²
    private static void BuildDenominator(Vector3[] columns, Vector3[] pins, float lambda, float [,] d)
    {
        // d는 매 스텝 다시 쓰므로 먼저 0으로 비운다
        for (int i = 0; i < d.GetLength(0); i++)
        {
            for (int j = 0; j < d.GetLength(1); j++)
            {
                d[i, j] = 0;
            }
        }

        for (int i = 0; i < columns.Length; i++)
        {
            for (int k = 0; k < d.GetLength(0); k++)
            {
                for (int j = 0; j < d.GetLength(1); j++)
                {
                    d[k,j] += GetColumnValue(columns, pins, i, k) * GetColumnValue(columns, pins, i, j);
                }
            }
        }

        for (int h = 0; h < d.GetLength(0); h++)
        {
            d[h,h] +=  lambda * lambda;
        }
        
    }

    // 분모 × y = e 를 가우스 소거로 푼다. d와 e는 푸는 동안 덮어쓴다
    private static void ComputeY(float[,] d, float[] e, float[] y)
    {
        // ① 소거: 줄 i -= factor × 줄 k, factor = d[i,k] / d[k,k] → 아래 왼쪽이 0
        for (int k = 0; k < d.GetLength(0)-1; k++)
        {
            for (int i = k + 1; i < d.GetLength(0); i++)
            {
                float factor = d[i, k] / d[k, k];
                e[i] -= factor * e[k];
                for (int j = k; j < d.GetLength(1); j++)
                {
                    d[i, j] -= factor * d[k, j];
                }
            }
        }

        // ② 뒤에서 대입: y[i] = (e[i] − Σ(j > i) d[i,j] · y[j]) / d[i,i], 아래 줄부터
        for(int i = d.GetLength(0)-1; i>=0;i--)
        {
            float sum = 0;
            for (int j = i + 1; j < d.GetLength(0); j++)
            {
                sum += d[i, j] * y[j];
            }

            y[i] = (e[i] - sum) / d[i, i];
        }
    }

    // Δθᵢ = 칸ᵢ · y (칸 6개와 y 6개의 내적)
    private static void ComputeTheta(Vector3[] columns, Vector3[] pins, float[] y, float[] thetas)
    {
        for (int i = 0; i < columns.Length; i++)
        {
            float sum = 0;
            for (int k = 0; k < y.Length; k++)
            {
                sum += GetColumnValue(columns, pins, i, k) * y[k];
            }

            thetas[i] = sum;
        }
    }

    // 쿼터니언 → 회전 벡터 (축 × 각도 rad). w < 0이면 짧은 길로 뒤집고, θ ≈ 0이면 0
    private static Vector3 ToRotationVector(Quaternion r)
    {
        float thetaRad;
        
        if (r.w < 0)
        {
            r.x = -r.x;
            r.y = -r.y;
            r.z = -r.z;
            r.w = -r.w;
        }

        thetaRad = 2 * Mathf.Acos(Mathf.Min(r.w, 1f));
        
        if (thetaRad < 1e-6) return Vector3.zero;

        Vector3 axis = new Vector3(r.x, r.y, r.z) / Mathf.Sin(thetaRad / 2);

        return axis * thetaRad;
    }

    private IEnumerator MeasureNumericJacobian()
    {
        yield return new WaitForSeconds(2f);
        
        float deltaRad = 0.01f;
        Vector3 p0 = tcpTransform.position;
        ReadJointAxes();
        ComputeAnalyticJacobian(tcpTransform.position, columns, pins, jointPositions);
        Vector3[] analytic = (Vector3[])columns.Clone();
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

    private static void SetTargetMeter(ArticulationBody finger, float targetMeter)
    {
        ArticulationDrive drive = finger.xDrive;    
        drive.target = targetMeter;
        finger.xDrive = drive;
    }
}
