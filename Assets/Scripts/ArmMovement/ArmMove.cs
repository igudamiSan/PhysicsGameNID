using UnityEngine;

public class ArmMove : MonoBehaviour
{
    [SerializeField] float minLimitAngle;
    [SerializeField] float maxLimitAngle;
    public int forceDir = 1;
    public string arm; 
    JointLimits jointLimits;
    HingeJoint joint;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        joint = GetComponent<HingeJoint>();
        joint.useLimits = true;
        jointLimits.max = maxLimitAngle;
        jointLimits.min = minLimitAngle;
        joint.limits = jointLimits;
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKey(arm)){
            GetComponent<Rigidbody>().AddForce(Vector3.right*forceDir, ForceMode.Impulse);
        }
    }
}
