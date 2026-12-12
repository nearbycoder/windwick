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
            // Expand around the closest grid coordinate. Resolve ties in the
            // same order as a row-major scan of the whole sea.
            int col=(int)Math.Round((x+128)/Step), row=(int)Math.Round((z+136)/Step);
            float min=float.MaxValue; int n=0;
            for(int r=1;r<=W*2;r*=2)
            {
                int top=Math.Max(0,row-r), bottom=Math.Min(H-1,row+r);
                int left=Math.Max(0,col-r), right=Math.Min(W-1,col+r);
                for(int a=top;a<=bottom;a++)
                for(int b=left;b<=right;b++)
                {
                    int i=a*W+b;
                    if(!water[i]) continue;
                    float dx=x-GridX(i), dz=z-GridZ(i);
                    float d=dx*dx+dz*dz;
                    if(d<min || d==min && i<n) { min=d; n=i; }
                }
                if(min<r*r*Step*Step) break;
            }
            return n;
        }
        // Replotting while sailing usually changes just the starting cell.
        // Continue the previous flood toward that cell. Paths copy their
        // points, so changing destination cannot alter an existing route.
        [ThreadStatic] static Search cache;
        sealed class Search
        {
            readonly int[] queue=new int[W*H], previous=new int[W*H];
            int head, tail, destination=-1;
            public int[] Find(int src,int dst)
            {
                if(destination!=dst) {
                    Array.Clear(previous,0,previous.Length);
                    head=0; tail=1; queue[0]=destination=dst;
                    previous[dst]=dst+1;
                }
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
                return previous;
            }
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
            if(cache==null) cache=new Search();
            int[] previous=cache.Find(src,dst);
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
