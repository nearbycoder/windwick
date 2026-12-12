using System;

namespace Windwick
{
    // The game clock caps long steps. Measure real frame intervals separately
    // so a hitch remains visible in the performance display.
    public sealed class FrameMeter
    {
        double elapsed, peak;
        int frames;
        public string Label {get;private set;}="";
        public void Reset() { elapsed=peak=0; frames=0; Label=""; }
        public void Record(double delta)
        {
            if(!(delta>0) || double.IsInfinity(delta)) return;
            elapsed+=delta; peak=Math.Max(peak,delta);
            frames++;
            if(elapsed>=.75) {
                Label=$"{frames/elapsed:0} fps    ·    peak {1000*peak:0.0} ms";
                elapsed=peak=0; frames=0;
            }
        }
    }
}
