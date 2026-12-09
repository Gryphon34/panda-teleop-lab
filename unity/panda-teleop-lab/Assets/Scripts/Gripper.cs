using UnityEngine;

public class Gripper : MonoBehaviour
{
    [SerializeField] private ArticulationBody Finger1, Finger2;
    private float GripForceN = 35;
    private float dampingNspm = 700;
    private bool Closed = false;
    
    private void Start()
    {
        ArticulationDrive finger1Drive = Finger1.xDrive;
        ArticulationDrive finger2Drive = Finger2.xDrive;

        finger1Drive.stiffness = 0;
        finger2Drive.stiffness = 0;
        
        finger1Drive.damping = dampingNspm;
        finger2Drive.damping = dampingNspm;
        
        Finger1.xDrive = finger1Drive;
        Finger2.xDrive = finger2Drive;
    }

    private void FixedUpdate()
    {
        if (Closed)
        {
            Finger1.jointForce = new ArticulationReducedSpace(-GripForceN);
            Finger2.jointForce = new ArticulationReducedSpace(-GripForceN);
        }
        else
        {
            Finger1.jointForce = new ArticulationReducedSpace(GripForceN);
        }
    }

    public void Grip(bool closed)
    {
        Closed = closed;
    }
}