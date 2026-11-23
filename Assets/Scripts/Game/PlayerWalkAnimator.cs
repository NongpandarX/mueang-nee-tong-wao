using System;
using UnityEngine;

/// <summary>A small procedural walk cycle for the imported Polytope player rig.</summary>
[DisallowMultipleComponent]
public sealed class PlayerWalkAnimator : MonoBehaviour
{
    [SerializeField, Range(0f, 45f)] private float legSwingDegrees = 27f;
    [SerializeField, Range(0f, 40f)] private float armSwingDegrees = 18f;
    [SerializeField, Range(0f, 40f)] private float kneeBendDegrees = 16f;
    [SerializeField, Min(1f)] private float cyclesPerSecond = 1.6f;
    [SerializeField, Min(0.01f)] private float movementThreshold = 0.08f;
    [SerializeField, Min(1f)] private float blendSpeed = 9f;

    private PlayerAndWorldController world;
    private Vector3 previousPosition;
    private float phase;
    private float blend;
    private Bone leftLeg, rightLeg, leftKnee, rightKnee, leftArm, rightArm;
    private bool ready;

    public float MotionBlend => blend;

    private struct Bone
    {
        public Transform transform;
        public Quaternion restRotation;
        public Vector3 axis;
        public Bone(Transform bone, Vector3 worldAxis)
        {
            transform = bone;
            restRotation = bone.localRotation;
            axis = bone.InverseTransformDirection(worldAxis).normalized;
        }
        public void Set(float angle)
        {
            if (transform != null)
                transform.localRotation = restRotation * Quaternion.AngleAxis(angle, axis);
        }
    }

    private void Awake()
    {
        world = GetComponentInParent<PlayerAndWorldController>();
        Transform model = transform.Find("Player visual");
        if (model == null) { Debug.LogWarning("Walk animation: Player visual not found.", this); enabled = false; return; }
        Transform[] bones = model.GetComponentsInChildren<Transform>(true);
        Transform Find(string name) { return Array.Find(bones, bone => bone.name == name); }
        var ll=Find("PT_LeftUpLeg"); var rl=Find("PT_RightUpLeg");
        var lk=Find("PT_LeftLeg"); var rk=Find("PT_RightLeg");
        var la=Find("PT_LeftArm"); var ra=Find("PT_RightArm");
        if (ll==null || rl==null || lk==null || rk==null || la==null || ra==null)
        { Debug.LogWarning("Walk animation: the model's arm/leg bones were not found.", this); enabled = false; return; }
        Vector3 right=transform.right;
        leftLeg=new Bone(ll,right); rightLeg=new Bone(rl,right);
        leftKnee=new Bone(lk,right); rightKnee=new Bone(rk,right);
        leftArm=new Bone(la,right); rightArm=new Bone(ra,right);
        ready=true;
    }

    private void OnEnable()
    {
        previousPosition=transform.position;
        phase=0f;
        blend=0f;
    }

    private void LateUpdate()
    {
        if (!ready) return;
        float dt=Time.deltaTime;
        Vector3 delta=transform.position-previousPosition;
        previousPosition=transform.position;
        delta.y=0;
        float distance=delta.magnitude;
        // Teleports and a locked dialogue must never trigger a walking cycle.
        bool moving=dt>0f && distance<1f && distance/dt>movementThreshold && (world==null || !world.IsLocked);
        blend=Mathf.MoveTowards(blend,moving?1f:0f,blendSpeed*dt);
        if (blend>0f) phase+=dt*cyclesPerSecond*Mathf.PI*2f;
        float step=Mathf.Sin(phase);
        leftLeg.Set(step*legSwingDegrees*blend);
        rightLeg.Set(-step*legSwingDegrees*blend);
        leftArm.Set(-step*armSwingDegrees*blend);
        rightArm.Set(step*armSwingDegrees*blend);
        leftKnee.Set(-Mathf.Max(0f,-step)*kneeBendDegrees*blend);
        rightKnee.Set(-Mathf.Max(0f,step)*kneeBendDegrees*blend);
    }

    private void OnDisable()
    {
        if (!ready) return;
        leftLeg.Set(0f); rightLeg.Set(0f); leftKnee.Set(0f); rightKnee.Set(0f);
        leftArm.Set(0f); rightArm.Set(0f); blend=0f;
    }
}
