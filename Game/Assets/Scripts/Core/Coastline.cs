using System;

namespace Windwick
{
    // Bearings around the land are measured from east toward north. The mesh,
    // walking boundary, planting mask and hull all sample the same profile.
    public sealed class Coastline
    {
        public const int Samples=128;
        public const float Pier=-11.65f, Berth=-18.6f;
        public const double Tau=2*Math.PI;
        public readonly float CX,CZ,Half,Mid;
        public float DockZ => CZ-Mid+Berth;
        public readonly bool[] Soil, Plot;
        public readonly int Plots;
        // Low bits of four 2-bit cells, aligned with archived field bytes.
        internal readonly byte[] SoilPairs,PlotPairs;
        public readonly int[] Stubs=new int[3];
        public readonly int Beds;
        public readonly float TowerX,MillX,MillZ;
        public readonly System.Collections.Generic.List<(float x,float z)> Trees=new System.Collections.Generic.List<(float,float)>();
        public readonly System.Collections.Generic.List<(float x,float z,float yaw)> Poles=new System.Collections.Generic.List<(float,float,float)>();
        readonly float interiorSquared;
        readonly float[] lip=new float[Samples], grass=new float[Samples];
        static readonly Coastline[] all=new Coastline[Route.Stops];
        public static Coastline At(int p) => all[p]??(all[p]=new Coastline(p));
        // Six harbors per island group, in recommended sailing order.
        static readonly int[] East={
             0,122,255,316,181, 48,   442,522,694,767,628,476,   852,970,1124,1254,1129,886,
          1241,1090,951,854,1022,1194, 760,627,496,457,604,735,   295,162,  9, 84, 236, 362,
            22,197,352,278,118, -5,    515,665,812,739,569,414,  937,1086,1239,1186,1039,889 };
        static readonly int[] North={
             0, 29, -8,125,177,121,    40,-55,-10,135,206,162,   13, 92,  5, 116, 211,199,
           326,369,323,455,511,496,   303,357,279,406,516,502,   287,331,268,447,465,533,
           596,599,691,830,774,874,   638,672,606,807,842,812,  659,631,674,834,808,868 };
        Coastline(int port)
        {
            CX=East[port]; CZ=North[port];
            int w=Route.Width(port),d=Route.Depth(port);
            Half=w*Voyage.Pitch*.5f; Mid=d*Voyage.Pitch*.5f;
            for(int i=0;i<Samples;i++)
            {
                double a=Tau*i/Samples, x=Math.Cos(a), z=Math.Sin(a);
                double s=port*1.718;
                double waves=.10*Math.Sin(3*a+s)+.076*Math.Cos(5*a-s*2)+.047*Math.Sin(8*a+s*3)+.022*Math.Sin(13*a-s);
                double scale=Math.Min(.998,1-(.106-waves)*Math.Abs(x));
                double r=scale/Math.Sqrt(x*x/(Half*Half)+z*z/(Mid*Mid));
                grass[i]=(float)r;
                lip[i]=(float)(r+6.2+3.1*z*z*z*z+(.8*Math.Cos(6*a+s)+.57*Math.Sin(11*a+s))*x*x);
            }
            float sign=port%2==1 ? -1:1;
            TowerX=sign*4.75f;
            double angle=Math.PI*.5+sign*.62;
            MillX=(float)Math.Cos(angle)*(Radius(angle)-3.6f);
            MillZ=(float)Math.Sin(angle)*(Radius(angle)-3.6f);
            int n=(int)((Half+Mid+10)*.71f);
            for(int j=0;j<n;j++)
            {
                double a=Tau*(j+.21*Math.Sin(7*j+port))/n;
                float r=Radius(a)-2.17f-.84f*(float)Math.Sin(j*4.2+port);
                float x=(float)Math.Cos(a)*r,z=(float)Math.Sin(a)*r;
                if(Math.Abs(x)<6 || Near(x,z,TowerX,Mid+4.75f,5.45f) || Near(x,z,MillX,MillZ,4.4f)) continue;
                if((j+port)%7!=0) Trees.Add((x,z));
            }
            // Inside the nearest obstruction the full shoreline test and
            // tree loop cannot reject a point. Retain a margin at the edge.
            float safe=Mid+4.75f-2.74f;
            safe=Math.Min(safe,(float)Math.Sqrt(MillX*MillX+MillZ*MillZ)-2.22f);
            foreach(float radius in lip) safe=Math.Min(safe,radius-.46f);
            foreach(var tree in Trees) safe=Math.Min(safe,(float)Math.Sqrt(tree.x*tree.x+tree.z*tree.z)-.44f);
            safe=Math.Max(0,safe-.02f);
            interiorSquared=safe*safe;
            Poles.Add((-5.77f,-.68f,-40));
            int count=2*Mid>45 ? 4 : 2;
            for(int k=1;k<=count;k++)
            {
                double a=-Math.PI*(.5+(double)k/(count+1));
                float r=Radius(a)-4.25f;
                float x=(float)Math.Cos(a)*r,z=(float)Math.Sin(a)*r;
                if(!Near(x,z,MillX,MillZ,4.8f))
                    Poles.Add((x,z+Mid,(float)(a*180/Math.PI+180)));
            }
            Poles.Add((TowerX>0 ? -1.65f : 1.65f,2*Mid+3.94f,-90));
            Soil=new bool[w*d]; Plot=new bool[w*d];
            SoilPairs=new byte[(w*d+3)/4]; PlotPairs=new byte[SoilPairs.Length];
            for(int j=0;j<Soil.Length;j++)
            {
                float x=(j%w+.5f)*Voyage.Pitch-Half,z=(j/w+.5f)*Voyage.Pitch-Mid;
                float radius=Sample(grass,Math.Atan2(z,x));
                if(x*x+z*z<radius*radius) {
                    Soil[j]=true; Beds++;
                    byte bit=(byte)(1<<((j%4)*2));
                    SoilPairs[j/4]|=bit;
                    if(Voyage.InPlot(port,x/Half,z/Mid)) { Plot[j]=true; Plots++; PlotPairs[j/4]|=bit; }
                }
            }
            // A third of a turn apart, near the outer fringe of the crop.
            for(int j=0;j<3;j++) {
                double a=port*2.39996+Tau*j/3-.92;
                float r=Sample(grass,a)*(.78f+.07f*((j+port)%3));
                int col=(int)((Half+Math.Cos(a)*r)/Voyage.Pitch);
                int row=(int)((Mid+Math.Sin(a)*r)/Voyage.Pitch);
                while(!Soil[row*w+col]) col+=col<w/2 ? 1 : -1;
                Stubs[j]=row*w+col;
            }
        }
        static float Sample(float[] data,double angle)
        {
            double n=(angle/Tau+1)*Samples;
            int i=(int)Math.Floor(n);
            float t=(float)(n-i);
            return data[i&127]*(1-t)+data[(i+1)&127]*t;
        }
        public float Radius(double angle) => Sample(lip,angle);
        public float Edge(float dx,float dz) => (float)Math.Sqrt(dx*dx+dz*dz)-Radius(Math.Atan2(dz,dx));
        static bool Near(float x,float z,float cx,float cz,float r) => (x-cx)*(x-cx)+(z-cz)*(z-cz)<r*r;
        public bool Walkable(float x,float z)
        {
            if(Math.Abs(x)<1.14f && z>=Pier-3.12f && z<-6) return true;
            float dz=z-Mid;
            if(x*x+dz*dz<interiorSquared) return true;
            if(Edge(x,dz)>=-.46f) return false;
            if(Near(x,dz,TowerX,Mid+4.75f,2.74f) || Near(x,dz,MillX,MillZ,2.22f)) return false;
            foreach(var trunk in Trees) if(Near(x,dz,trunk.x,trunk.z,.44f)) return false;
            return true;
        }
    }
}
