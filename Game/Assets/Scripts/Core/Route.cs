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
        // Each message stands on its own so a skipper can restore ports in any order.
        public static readonly string[] Dispatches={
            "Mara at the mill saw the test flash. She's putting sacks of meal by the landing, ready for the first crossing.",
            "A fishing crew answers with three short flashes. They've been waiting behind the headland for a way through the sound.",
            "The watch can see the reef marker again. A deckhand rows out with a fresh coat of white paint for it.",
            "The orchard crew has moved the apple crates out of the rain. One has your name on it.",
            "The bridge keeper reports a steady light on the water. The milk launch can make its dawn run.",
            "From the gatehouse, Mara reads back the channel code. The gulls on the gallery rail are less pleased.",

            "The nursery's night watch can pick out the steps to the jetty. They're bringing the fern trays down in pairs.",
            "A grower on the bank has packed the last orchid cuttings in damp paper for the ferry.",
            "The lamp catches a strand of drift net across the cove. The harbor crew is already hauling it clear.",
            "Rain is running off the pier roof. Underneath, the glasshouse crew is sorting dry seed from the damaged stock.",
            "A line of lanterns winds down from the canopy. The growers are carrying the young trees to shelter.",
            "The conservator checks off the last seed drawer. Every variety has a dry envelope and a destination.",

            "The plum growers hang a strip of red cloth above the safe landing. The new light picks it up across the bay.",
            "The lamp doubles in the still pool. A bell keeper radios to say the fog bank is lifting.",
            "The marsh hand can see the footbridge from the ferry steps. A pair of cranes has claimed the far end.",
            "The pickers stack the last baskets under canvas. There's a pot of hot tea at the watch station.",
            "The boatman runs his skiff across the cut and back. The lamps now mark the narrow turn by the fish pens.",
            "The bell ropes fall still. A single answering chime rolls across the water from the pilot house.",

            "At the top of the hill the survey crew takes a new bearing. The chart had the old light two degrees west.",
            "Moonlight and the beacon cast two shadows across the garden. The chart team can tell the breakwater from the reef.",
            "An observer lines the lamp up with the north star. She pencils a safe heading on the chart.",
            "The brass sight on the survey boat swings toward your lamp. The navigator calls the angle to the chart room.",
            "From the bluff, the lookout spots a broken marker drifting toward the shoals. A launch sets out to recover it.",
            "Two points of light line up in the transit glass. The surveyor inks the bearing onto the ferry chart.",

            "The anchor crew can see their chain marks again. They haul the repair tug off the mud on the rising tide.",
            "The gantry swings a fresh cable drum over the quay. A rigger waves from the cab as the light comes up.",
            "The last dock gate is open. The tug crew tests the winch and packs a spare line.",
            "A tester at the works reports a clean connection through the new cable. The ends are capped for the voyage.",
            "The wharf foreman checks the copper seals under the lamp. Six spare coils are waiting for the repair tug.",
            "The shipwright marks the safe draft on the wall. A newly patched workboat slips down the ways.",

            "The light catches blowing snow over the pier. A crew in orange coats lays grit on the landing.",
            "Glacier blue shines through the lamp room windows. The ice pilot marks the mouth of the open lead.",
            "The bridge crew lowers the rope gate. A handcart loaded with folded blankets rolls toward the ferry.",
            "The keeper's stove is lit again. Two stranded deckhands are warming up while they wait for a berth.",
            "The thaw has lifted the floating dock. The keeper sets the gangway at its new height and signals all clear.",
            "The ridge answers with a low bell. The supply train has reached the upper station with the generator parts.",

            "The pump crew flashes a lantern from the well house. They've found the old line down to the shore.",
            "The beacon throws long shadows across the dunes. A row of buried pipe supports leads to the water tanks.",
            "Ochre dust washes out of the first bucket. The well keeper sets a clear second bucket aside for testing.",
            "A porter radios from the saffron sheds. The path is clear for the carts carrying empty water cans.",
            "The terrace wall held through the storm. A surveyor has found the stone cover over the lower cistern.",
            "The shadow on the dial reaches the quay. The pump crew seals the first water drums for the outer islands.",

            "Warm light cuts through a veil of ash. A crew at the cove finds the steps down to the loading stage.",
            "The lamp glints off black glass along the beach. The foundry crew lines the safe path with chalk.",
            "A deckhand traces the edge of the shelf in white paint. The tug can see where the deep water starts.",
            "The fireweed is down and the relay is steady. The forge sends a cart of cool castings to the scales.",
            "The crane driver gets a clear view of the basin. A pallet of ceramic insulators settles onto the quay.",
            "The foreman stamps the new joints with a tiny lighthouse. He keeps the first casting for the keeper.",

            "Gold leaves spin through the beam. A harbor clerk opens the shutters and sets out the passenger ledger.",
            "A florist ties a bundle of roses to the handrail. The landing is ready for the night shift.",
            "The pilot boat checks the narrow reach under your light. The captain reports enough water for a full load.",
            "A line of passengers is forming on the castle steps. The youngest is carrying a model of the ferry.",
            "The sound carries a call from the harbor office. The crew has signed on and the mail is aboard.",
            "The outer lamp turns over the open sea. The ferry captain can see the entrance to the harbor again."
        };
        public static readonly string[] JobNames={"Approach","Seed rescue","Relay chain","Clear channel","Wild harvest","Harbor lights"};
        public static readonly string[] Specialty={"Turf rake","Spiral feeder","Petal rake","Ripple reel","Dock sweeper","Thaw roller","Dune feeder","Ripple reel","Crown mulcher"};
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
