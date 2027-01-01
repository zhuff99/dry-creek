using System.Collections.Generic;
using UnityEngine;

namespace DryCreek
{
    // A body with nobody holding it up. The joints bend the way joints do and the ground does the rest.
    sealed partial class Human
    {
        const int Limp=9; readonly List<Rigidbody> limbs=new(); float lying; bool settled;
        public bool Down => limbs.Count>0 || settled;
        public void Fall(Vector3 push,bool struckHead)
        {
            if(Down) return;
            if(graph.IsValid()) graph.Destroy(); cast.animator.enabled=false; Physics.IgnoreLayerCollision(Limp,Limp,true); float size=root.lossyScale.x; var side=root.right;
            foreach(var r in skin) if(r is SkinnedMeshRenderer s) s.updateWhenOffscreen=true;
            Rigidbody Part(Transform bone,Vector3 from,Vector3 to,float r,float mass)
            {
                var body=bone.gameObject.AddComponent<Rigidbody>(); body.mass=mass; body.linearDamping=.12f; body.angularDamping=1.4f; body.interpolation=RigidbodyInterpolation.Interpolate; body.maxDepenetrationVelocity=1.5f; body.solverIterations=14; body.maxAngularVelocity=12;
                var shape=new GameObject("limb"){layer=Limp}.transform; shape.SetParent(bone,false); shape.position=(from+to)*.5f; shape.rotation=Quaternion.LookRotation(to-from); shape.localScale=Vector3.one/bone.lossyScale.x;
                var c=shape.gameObject.AddComponent<CapsuleCollider>(); c.direction=2; c.radius=r; c.height=(to-from).magnitude+r*1.2f; limbs.Add(body); return body;
            }
            void Hinge(Rigidbody part,Rigidbody to,float low,float high) { var j=part.gameObject.AddComponent<HingeJoint>(); j.connectedBody=to; j.axis=part.transform.InverseTransformDirection(side); j.useLimits=true; j.limits=new JointLimits{min=low,max=high}; }
            void Ball(Rigidbody part,Rigidbody to,Vector3 along,float twist,float swing)
            {
                var j=part.gameObject.AddComponent<CharacterJoint>(); j.connectedBody=to; j.axis=part.transform.InverseTransformDirection(along.normalized); j.swingAxis=part.transform.InverseTransformDirection(Vector3.Cross(along,root.forward).sqrMagnitude<.001f?side:Vector3.Cross(along,root.forward).normalized);
                j.lowTwistLimit=new SoftJointLimit{limit=-twist}; j.highTwistLimit=new SoftJointLimit{limit=twist}; j.swing1Limit=new SoftJointLimit{limit=swing}; j.swing2Limit=new SoftJointLimit{limit=swing}; j.enableProjection=true;
            }
            Vector3 hip=hips.position,neck=(shoulder[0].position+shoulder[1].position)*.5f,over=head.position+root.up*(.11f*size);
            var pelvis=Part(hips,hip-side*(.06f*size),hip+side*(.06f*size),.13f*size,15); var trunk=Part(chest,Vector3.Lerp(hip,neck,.45f),neck,.145f*size,24); var skull=Part(head,head.position+root.up*(.03f*size),over,.095f*size,5);
            Ball(trunk,pelvis,neck-hip,18,26); Ball(skull,trunk,over-neck,30,38);
            for(int k=0;k<2;k++)
            {
                var thighs=Part(thigh[k],thigh[k].position,shin[k].position,.075f*size,9); var shins=Part(shin[k],shin[k].position,foot[k].position,.055f*size,5); var uppers=Part(upper[k],upper[k].position,fore[k].position,.05f*size,3); var lower=Part(fore[k],fore[k].position,hand[k].position,.042f*size,2);
                float knee=Vector3.Angle(shin[k].position-thigh[k].position,foot[k].position-shin[k].position),elbow=Vector3.Angle(fore[k].position-upper[k].position,hand[k].position-fore[k].position);
                Ball(thighs,pelvis,shin[k].position-thigh[k].position,14,48); Hinge(shins,thighs,-knee,Mathf.Max(5,125-knee)); Ball(uppers,trunk,fore[k].position-upper[k].position,40,75); Hinge(lower,uppers,Mathf.Min(-5,elbow-130),elbow);
            }
            push.y=0; push=push.normalized; foreach(var b in limbs) b.linearVelocity=push*.9f; (struckHead?skull:trunk).linearVelocity=push*(struckHead?4.2f:2.9f)+Vector3.up*.5f; foreach(int i in new[]{4,8}) if(i<limbs.Count) limbs[i].angularVelocity=side*2.5f;
        }
        // After a few seconds nothing moves and the joints can go.
        public void Rest(float dt)
        {
            if(limbs.Count==0) return; lying+=dt; if(lying<7) return; settled=true;
            foreach(var b in limbs) { foreach(var j in b.GetComponents<Joint>()) UnityEngine.Object.Destroy(j); var c=b.GetComponentInChildren<CapsuleCollider>(); if(c) UnityEngine.Object.Destroy(c.gameObject); b.isKinematic=true; } limbs.Clear();
        }
        // The hat has come off.
        public void Bare() { foreach(var m in hair) m.SetVector("_Brim",Vector4.zero); }
    }
}
