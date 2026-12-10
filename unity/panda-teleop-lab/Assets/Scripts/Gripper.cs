using UnityEngine;

public class Gripper : MonoBehaviour
{
    [SerializeField] private ArticulationBody finger1;
    [SerializeField] private ArticulationBody finger2;
    private float gripForceN;
    private float dampingNspm;
    private float contactOffsetM;
    private bool closed = false;
    
    private void Start()
    {
        GripperConfig config = GripperConfig.Load();

        gripForceN = config.gripForceN;
        dampingNspm = config.dampingNspm;
        contactOffsetM = config.contactOffsetM;
        
        ArticulationDrive finger1Drive = finger1.xDrive;
        ArticulationDrive finger2Drive = finger2.xDrive;

        finger1Drive.stiffness = 0;
        finger2Drive.stiffness = 0;
        
        finger1Drive.damping = dampingNspm;
        finger2Drive.damping = dampingNspm;
        
        finger1.xDrive = finger1Drive;
        finger2.xDrive = finger2Drive;

        // contactOffset: 기본 0.01이면 손가락끼리 간격 2cm에서 막힘(측정).
        // 0.001 = 한 스텝 이동량과 같음. 측정상 뚫리지 않고 간격 2mm에서 멈춤.
        foreach (Collider c in finger1.GetComponentsInChildren<Collider>()) c.contactOffset = contactOffsetM;
        foreach (Collider c in finger2.GetComponentsInChildren<Collider>()) c.contactOffset = contactOffsetM;
    }

    private void FixedUpdate()
    {
        if (closed)
        {
            finger1.jointForce = new ArticulationReducedSpace(-gripForceN);
            finger2.jointForce = new ArticulationReducedSpace(-gripForceN);
            Debug.Log($"시간: {Time.fixedTime} f1: {finger1.jointPosition[0]:F4}" +
                      $" f2: {finger2.jointPosition[0]:F4}");
        }
        else
        {
            finger1.jointForce = new ArticulationReducedSpace(gripForceN);
            finger2.jointForce = new ArticulationReducedSpace(gripForceN);
        }
        
        
    }
    public void Grip(bool isPressed)
    {
        closed = isPressed;
    }
}