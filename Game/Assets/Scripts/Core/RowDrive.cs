using System;

namespace Windwick
{
    // Walk a single straight run. The operator still controls cut, pickup and
    // pace. Look for soil under the intake, not at the operator's feet.
    public sealed class RowDrive
    {
        public readonly float Bearing;
        readonly float x,z,startX,startZ;
        readonly int cut;
        float lastDistance;
        int still;
        public RowDrive(Voyage g,float bearing)
        {
            Bearing=bearing;
            x=(float)Math.Sin(bearing*Math.PI/180);
            z=(float)Math.Cos(bearing*Math.PI/180);
            startX=g.X; startZ=g.Z; cut=g.Cut;
        }
        public float Distance(Voyage g) => g.Distance(startX,startZ);
        public int Cuttings(Voyage g) => g.Cut-cut;
        public bool Apply(Voyage g,ref Controls input)
        {
            if(g.Afloat || g.NearDock || !input.Trim || g.Bag>=g.Capacity ||
               input.X!=0 || input.Z!=0) return false;
            float travel=Distance(g);
            if(travel-lastDistance>.015f) { still=0; lastDistance=travel; }
            else if(++still>15) return false;
            float ahead=travel<.6f ? Voyage.DeckCenter : Voyage.DeckCenter-Voyage.DeckDepth;
            for(int i=-1;i<=1;i++) {
                float offset=g.Radius*i*.85f;
                int col=(int)Math.Floor((g.X+ahead*x+z*offset+g.Half)/Voyage.Pitch);
                int row=(int)Math.Floor((g.Z+ahead*z-x*offset)/Voyage.Pitch);
                if((uint)col>=g.Width || (uint)row>=g.Depth || !g.Planted(row*g.Width+col)) continue;
                input.X=x; input.Z=z; input.Heading=Bearing;
                return true;
            }
            return false;
        }
    }
}
