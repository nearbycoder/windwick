using System;

namespace Windwick
{
    // A single headland turn. Commands ordinary walk input along the next
    // lane's cross-track axis, never writes position or changes the work rate.
    public sealed class RowTurn
    {
        readonly float sideX,sideZ,originX,originZ,initial,delta,spacing;
        readonly int duration;
        int elapsed;
        public RowTurn(Voyage g,float heading,bool left)
        {
            initial=heading; delta=left ? -180 : 180;
            float sign=left ? -1 : 1;
            sideX=sign*(float)Math.Cos(heading*Math.PI/180);
            sideZ=-sign*(float)Math.Sin(heading*Math.PI/180);
            spacing=g.Radius*2-.12f;
            originX=g.X; originZ=g.Z;
            duration=(int)Math.Ceiling(Math.Max(.8f,spacing/3.75f)/Voyage.Tick);
        }
        public bool Apply(Voyage g,ref Controls c)
        {
            float t=Math.Min(1,++elapsed/(float)duration);
            float actual=(g.X-originX)*sideX+(g.Z-originZ)*sideZ;
            float travel=Math.Min(1,Math.Max(0,(spacing*t-actual)/(Voyage.Tick*g.WalkingSpeed)));
            c.X=sideX*travel; c.Z=sideZ*travel;
            c.Heading=initial+delta*t*t*(3-2*t);
            c.Run=c.Pace=false;
            return elapsed>=duration;
        }
    }
}
