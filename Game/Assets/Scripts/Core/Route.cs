using System;

namespace Windwick
{
    public static class Route
    {
        public const int Legs=6, Regions=9, Stops=Legs*Regions;
        public static readonly string[] Districts={
            "Gull Coast","Glass Keys","Petal Bay","Starwater","Iron Quays",
            "Frostline","Sun Steps","Ember Strait","Crown Reach"};
        public static readonly string[] Ports={
            "Kitehaven","Thistle Sound","Spray Point","Orchard Jetty","Limebrook","Gull Gate",
            "Fernwater","Orchid Bank","Palm Hollow","Monsoon Pier","Canopy Run","The Conservatory",
            "Plum Landing","Lantern Pool","Crane Path","Tea Terrace","Carp Crossing","Five Bells",
            "Twilight Hill","Moon Garden","North Star","Astrolabe","Telescope Bluff","The Transit",
            "Anchor Yard","Red Gantry","Dry Dock","Cable Works","Copper Wharf","Shipwright's End",
            "Flurry Bay","Blue Glacier","Snowbridge","Pine Hollow","Meltwater","Chime Peak",
            "Oasis Landing","Amber Sands","Ochre Well","Saffron Walk","Lost Terrace","The Sun Dial",
            "Cinder Cove","Obsidian","Basalt Shelf","Fireweed","Kiln Basin","The Foundry",
            "Goldleaf","Rose Landing","King's Reach","Castle Steps","Home Sound","Last Light"};
        public static readonly string[] Stories={
            "The storm snapped the channel cable. The lighthouse keeper has a plan. Press grass into fuel and run each lamp on its backup generator.",
            "The glasshouse crew saved the island seed bank. Their seedlings need the morning ferry. Bumble can carry your harvest while you clear the way.",
            "The shrine bells are guiding small boats through the fog. Recover the lamp contacts so the night crews can cross safely again.",
            "The observatory has charted a safe channel through the reefs. The survey launch needs lights along both sides of the passage.",
            "The repair yard has a replacement cable on its spool. Open a route for the tug that carries it north.",
            "Ice has closed the pass. The supply train is waiting at the upper dock with blankets, medicine and the last generator parts.",
            "The storm uncovered the old freshwater cisterns. The pump crew needs a marked route to bring clean water to the outer islands.",
            "The foundry is casting the new cable joints. Bring its six relay stations online to get the parts to the harbor.",
            "The repair tug has reached the capital. Light the final approach and the keeper can guide the first passenger ferry home."};
        public static readonly string[] JobNames={"Approach","Seed rescue","Relay chain","Clear channel","Wild harvest","Harbor lights"};
        public static readonly string[] Specialty={"Power rake","Spiral feeder","Petal rake","Prism paddles","Dock sweeper","Thaw roller","Dune feeder","Prism paddles","Star brush"};
        static readonly int[] WidthOffset={0,16,-12,9,-4,12}, DepthOffset={0,-9,18,2,16,11};
        public static int Width(int p) => (int)(1.225f*(p==0 ? 48 : p==1 ? 76 : p==2 ? 104 : 110+8*(p/Legs)+WidthOffset[p%Legs]));
        public static int Depth(int p) => (int)(1.225f*(p==0 ? 40 : p==1 ? 58 : p==2 ? 78 : 94+7*(p/Legs)+DepthOffset[p%Legs]));
        public static int Percent(int p) => 75+(p/Legs)+ExtraPercent[p%Legs];
        static readonly int[] ExtraPercent={0,3,5,15,2,11};
        public static int Goal(int p) => (Coastline.At(p).Beds*Percent(p)+99)/100;
        public static int Throughput(int p) => 64+8*(p/Legs);
        public static int PinCount(int p) => p<3 ? 3 : p%Legs==2 || p%Legs==5 ? 5 : 3;
        public static int Variety(int p) => p<3 ? 0 : p%Legs==1 ? 1 : p%Legs==4 ? 2 : 0;
    }
}
