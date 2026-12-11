using System;
using System.Collections.Generic;

namespace Windwick
{
    // Flood the sea on a coarse chart. Straighten the resulting course with
    // finer checks against the live coast, leaving room to turn the launch.
    public sealed class Fairway
    {
        const int W=187,H=142,Step=8;
        static float GridX(int i) => (i%W)*Step-128;
        static float GridZ(int i) => (i/W)*Step-136;
        static readonly bool[] water=Water();
        static bool[] Water()
        {
            var wet=new bool[W*H];
            for(int i=0;i<wet.Length;i++) wet[i]=Voyage.Navigable(GridX(i),GridZ(i),7);
            return wet;
        }
        static int Nearest(float x,float z)
        {
            float min=float.MaxValue; int n=0;
            for(int i=0;i<water.Length;i++)
            {
                if(!water[i]) continue;
                float dx=x-GridX(i), dz=z-GridZ(i);
                float d=dx*dx+dz*dz;
                if(d<min) { min=d; n=i; }
            }
            return n;
        }
        static bool Clear(float x,float z,float endX,float endZ)
        {
            int steps=(int)(Math.Max(Math.Abs(x-endX),Math.Abs(z-endZ))/2)+1;
            for(int i=1;i<=steps;i++)
            {
                float u=(float)i/steps;
                if(!Voyage.Navigable(x+(endX-x)*u,z+(endZ-z)*u,Math.Min(4,i*.6f))) return false;
            }
            return true;
        }
        public readonly List<float> X=new List<float>(),Z=new List<float>();
        public int Count => X.Count;
        public readonly int Port;
        public float Remaining(float x,float z,int from=0)
        {
            float length=0;
            for(int i=from;i<Count;i++)
            {
                float dx=X[i]-x,dz=Z[i]-z;
                length+=(float)Math.Sqrt(dx*dx+dz*dz);
                x=X[i]; z=Z[i];
            }
            return length;
        }
        public Fairway(float startX,float startZ,int port)
        {
            Port=port;
            var c=Coastline.At(port);
            if(Math.Abs(startX-c.CX)<.001f && Math.Abs(startZ-c.DockZ)<.001f)
            { X.Add(c.CX); Z.Add(c.DockZ); return; }
            int src=Nearest(startX,startZ),dst=Nearest(c.CX,c.DockZ-10);
            int[] queue=new int[W*H],previous=new int[W*H];
            int head=0,tail=0; queue[tail++]=dst; previous[dst]=dst+1;
            while(head<tail && previous[src]==0)
            {
                int cur=queue[head++];
                for(int dz=-1;dz<=1;dz++)
                for(int dx=-1;dx<=1;dx++)
                {
                    int next=cur+dz*W+dx;
                    if((uint)next>=water.Length || (uint)(cur%W+dx)>=W || !water[next] || previous[next]!=0) continue;
                    previous[next]=cur+1; queue[tail++]=next;
                }
            }
            float x=startX,z=startZ;
            if(previous[src]!=0)
            {
                int cur=src;
                while(cur!=dst)
                {
                    int next=previous[cur]-1;
                    while(next!=dst && Clear(x,z,GridX(previous[next]-1),GridZ(previous[next]-1)))
                        next=previous[next]-1;
                    cur=next;
                    x=GridX(cur); z=GridZ(cur); X.Add(x); Z.Add(z);
                }
            }
            X.Add(c.CX); Z.Add(c.DockZ);
        }
    }
}
