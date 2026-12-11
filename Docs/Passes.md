# Windwick 0.3.1 · Clean Sweep

[Play in your browser](https://nearbycoder.github.io/windwick/?v=0.3.1) · [Controls](../README.md#controls) · [Campaign test results](Design.md#verification)

For a quick tour, turn on **Row pace** with **Z** and head across Kitehaven. Press **N** to track a contact. After the beacon lights, keep harvesting and deliver the last load to unlock Vermilion. Open **Tab → Inspect mower** to try it.

![The Row pace guides and the next field marker on Kitehaven](Guide.jpg)

Version 0.3.1 fixes a terrain and equipment shader compilation error affecting WebGL, Android and iOS in 0.3.0. All six targets now include all six Windwick shaders. The build helper checks the Unity log for errors and missing programs.

## Twenty refinements

| Pass | Change | Check |
| ---: | --- | --- |
| 1 | Row pace matches travel speed to cutting capacity. Mint edges show where to line up the next pass. | On the same off-center sprint the mower missed 40 patches with Row pace off and zero with it on. |
| 2 | The paid auto-bagger catches fresh cuttings before the brush gathers older clippings. Excess drops on the ground. | Mowing alone caught 103 fresh cuttings with the attachment enabled. |
| 3 | Bumble now carries a separate load. The catcher is free as soon as the courier leaves. | The catcher picked up 47 more cuttings while 360 were in flight. |
| 4 | The HUD estimates the next payout. A full load keeps its bonus when you upgrade the catcher during a delivery. | The quoted 336 tokens arrived after a capacity upgrade and reload. |
| 5 | A field marker follows remaining contacts, quota crops and missed patches. | The pilot found and delivered all 1,911 cuttings on Kitehaven, including those on the edges. |
| 6 | Clean Sweep awards count fully delivered islands once each. They carry over to the next season. | The pilot earned 54 awards, retained all 54 after replanting and unlocked every paint color. |
| 7 | **Fit all required** offers a single purchase for outstanding relay ranks. | The test refit cost 680 tokens either way. Insufficient funds and repeat purchases were rejected. |
| 8 | Saves preserve in-flight cargo, paint and sweep awards. The game can recover a previous valid save when one is available. | Loaded saves from 0.1.0 and 0.2.0. A legacy delivery of 1,050 cuttings paid 5,094 tokens once. Corruption checks also passed. |
| 9 | Tap controls let players toggle mowing and collection. Opening a menu cancels movement and running tools. | Inspected the touch layout in the Mac player and checked that the controls cleared on pause. |
| 10 | The workshop previews all seven finishes and supports pinch zoom. Only earned colors can be applied. | Inspected the Vermilion preview. The simulation rejected locked colors and restored an applied finish from a save. |
| 11 | The chart cycles through unlit islands and shows distance along a navigable course and fuel already delivered. | Checked all 2,862 directed routes at intervals of at most half a metre. Each ended at its destination pier. |
| 12 | Hold **Space** or **Brake** to slow the boat near a dock. | The test boat stopped in 2.51 m from 16 m/s. |
| 13 | Red and green channel buoys mark harbor approaches. | Checked the view between the buoys on the approach to Thistle Sound. |
| 14 | Bumble has a new Blender model with four shrouded rotors and a cargo pod. Its flight follows the delivery timer. | Inspected the courier in the built player and checked the delivery and return to collection in simulation. |
| 15 | A rotating beam and a wider view of the tower mark each restored beacon. | Checked that the lamp and the entire message fit in the celebration shot. |
| 16 | Eight shared grass meshes replace per-island grass geometry. | The player reported 298,172 shared vertices across the archipelago. Runs before and after the change each delivered 877,990 cuttings. |
| 17 | The meadow switches detail with camera distance and uses the lighter meshes in Eco mode. | Compared the same field in both modes and inspected fresh clippings and cleared stubble. |
| 18 | A fourth pilot now tries to deliver every cutting before leaving each port. | It cleared all 1,016,275 patches, bought 271 equipment ranks and finished in 4 h 09 m 37 s of game time. |
| 19 | Each port has its own dispatch from people preparing for the restored service. | The player completed the 54 stops. Checked the opening dispatch and the final homecoming in the player. |
| 20 | A modeled passenger ferry sails home after the last beacon. **Keep exploring** leaves the current fields intact. | Checked the final approach and end menu in the packaged Mac game. The simulation separately verified starting a new season. |

![Bumble flying above the meadow at Limebrook](Courier.jpg)

![Kitehaven after its first delivery of lamp fuel and the relay repair](Beacon.jpg)

The gameplay tests use the same simulation as the game. The visual checks use the macOS player. The other builds still need playtests on their target devices. See [Design and playtesting](Design.md#verification) for reproduction steps and the limits of the timing and integrity checks.
