using UnityEngine;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        Transform keeper;
        readonly Transform[] thighs=new Transform[2], shins=new Transform[2], boots=new Transform[2];
        float stride,walking;
        Vector3 walkDirection;

        void AssembleKeeper()
        {
            keeper=Part(rig,"keeper",Vector3.zero);
            for(int i=0;i<2;i++)
            {
                string side=i==0 ? "L" : "R";
                thighs[i]=Part(keeper,"thigh"+side,new Vector3(i==0 ? -.107f : .107f,.911f,-.243f));
                shins[i]=Part(thighs[i],"shin"+side,Vector3.down*.422f);
                boots[i]=Part(shins[i],"boot"+side,Vector3.down*.389f);
            }
            keeper.gameObject.SetActive(false);
        }
        void Walk(float dt,Vector3 travel,bool visible)
        {
            if(keeper.gameObject.activeSelf!=visible) keeper.gameObject.SetActive(visible);
            if(!visible || dt<=0) return;
            float distance=travel.magnitude;
            walking=Mathf.MoveTowards(walking,Mathf.Clamp01(distance/(dt*1.8f)),dt*9);
            if(distance>.0001f)
                walkDirection=Vector3.Lerp(walkDirection,rig.InverseTransformDirection(travel/distance),1-Mathf.Exp(-dt*19));
            stride=Mathf.Repeat(stride+Mathf.Min(distance*4.0f,dt*16.5f),Mathf.PI*2);
            float sink=(.033f-.006f*Mathf.Cos(stride*2))*walking;
            keeper.localPosition=Vector3.down*sink;
            // Solve hip and knee towards the moving ankle. Planted soles stay level
            // regardless of which direction the operator pushes the handlebar.
            const float upper=.422f,lower=.389f;
            for(int i=0;i<2;i++)
            {
                float phase=stride+Mathf.PI*i;
                float swing=Mathf.Sin(phase)*walking;
                float toe=Mathf.Max(0,Mathf.Cos(phase))*walking;
                float vertical=.811f-sink-.101f*toe;
                float along=.213f*swing*walkDirection.z,side=.142f*swing*walkDirection.x;
                float length2=vertical*vertical+along*along+side*side;
                float bend=Mathf.Acos(Mathf.Clamp((length2-upper*upper-lower*lower)/(2*upper*lower),-1,1));
                float angle=Mathf.Atan2(lower*Mathf.Sin(bend),upper+lower*Mathf.Cos(bend));
                thighs[i].localRotation=Quaternion.AngleAxis(Mathf.Atan2(side,vertical)*Mathf.Rad2Deg,Vector3.forward)*
                    Quaternion.Euler(-(Mathf.Atan2(along,Mathf.Sqrt(vertical*vertical+side*side))+angle)*Mathf.Rad2Deg,0,0);
                shins[i].localRotation=Quaternion.Euler(bend*Mathf.Rad2Deg,0,0);
                boots[i].localRotation=Quaternion.Inverse(thighs[i].localRotation*shins[i].localRotation)*Quaternion.Euler(12*toe,0,0);
            }
        }
    }
}
