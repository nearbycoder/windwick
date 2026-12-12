# Windwick 0.4.0 · Harbor orders

[Play online](https://nearbycoder.github.io/windwick/?v=0.4.0) · [Controls](../README.md#controls) · [Six campaign results](Design.md#verification) · [Previous release](Passes.md)

Try **J → Track this plot** on Kitehaven. A circle of orange grass will appear ahead of your mower. Cut through it, collect the clippings and return to the press. Your first 274 deliveries from the circle earn an extra 274 tokens. Collect payment in **Orders** and choose how to spend it in **Tab**.

![Mara's request at the first harbor](Orders.jpg)

## Thirty improvements

| Round | Change | Check |
| ---: | --- | --- |
| 1 | Added an optional job at every harbor. The six layouts include a ring, a diagonal lane and three terraces. | Checked all 54 plot sizes. Both full-clear pilots fulfilled every order. |
| 2 | Track the next marked patch from the order book. Orange tips distinguish the plot while mowing. | Inspected the marked circle in the meadow and from above. |
| 3 | The ledger shows delivered and packed counts separately. A bonus can be claimed from another island. | Sailed away, claimed Kitehaven's payment, reloaded and returned. The game rejected a second claim. |
| 4 | **Claim all** collects every outstanding payment without buying equipment. | After a full harvest it paid 867,516 tokens. The second attempt paid zero. |
| 5 | Revisit dispatches from restored beacons and compare progress across a district's six ports. | Checked the first dispatch and a completed district in the player. |
| 6 | A timber noticeboard opens orders beside the pier. Produce crates appear when the order is paid. | Inspected the board before and after payment. |
| 7 | Earn a signal flag for the launch by settling all six jobs in a district. | Earned the first in the player. The full campaign retained all nine after replanting. |
| 8 | Sunrise gold is the eighth mower finish and rewards all 54 Clean Sweeps. | Both full-clear pilots applied it and kept it into the next season. |
| 9 | Select an equipment name to watch its price while mowing. Fitting the rank clears the goal. | Saved a goal without funds, confirmed there was no purchase and checked that fitting the part cleared it. |
| 10 | Hinged pickup skirts extend the reach of the brush. | Checked the 85 cm difference and framed the full width in the workshop. |
| 11 | A dispatch switch sends partial loads when they finish an order, field or outstanding quota. | Compared a saved load with the switch on and off, without a manual Send action. |
| 12 | An offset hitch moves the rover out toward the right-hand edge of the swath. | Tested the offset switch and completed all fields under the shared cutting limit. |
| 13 | A four-blade propeller improves acceleration and braking. | The upgraded launch reached 1.65 times the stock speed during the same short acceleration test. |
| 14 | Separated the outboard from the hull in Blender. Steering turns the engine and the fitted propeller spins with speed. | Inspected the launch under way and docked. |
| 15 | Rebuilt the portable press with a ramp, a pair of driven rollers, wheels and a solar panel. | Checked the deployed baler at ground level with the mower out of its intake. |
| 16 | Deploy the press beside the operator on open grass. Nearby field presses take priority over the main press for full-bag directions. | Verified a walkable deployment 1.41 m from the operator and a save round trip. |
| 17 | Lock the heading with **L** while looking up or down. Arrow-key camera movement no longer moves the operator on foot. | Checked the locked bearing indicator and separate steering and walking inputs. |
| 18 | **U** turns the mower into the adjacent row. The next turn alternates sides. | Twelve open-ground turns ended within 2 mm of the planned lane. Each step obeyed walking speed. |
| 19 | An optional readout shows cuts per second and the remaining cutting reserve. | Inspected the readout with field guidance and a locked heading active. |
| 20 | Adjust field of view from 55° to 87°. Tailwind changes the angle gradually. | Checked the pause controls, normal view and steady-camera setting. |
| 21 | Slide along a curved shoreline when both movement axes are blocked. The pilot can also approach a target from inland. | Recovered the last cutting on island 39 where the new rover route originally stalled. |
| 22 | Filter the island map by order plot, loose clippings or the quota crop. | Inspected all three layers in the built game. |
| 23 | **Find loose clippings** follows uncollected piles, separate from standing grass. | Checked the loose-only map and its count against a fresh strip of 34 clippings. |
| 24 | Pin a walkable spot on the island map. A marker guides you until arrival. | The player projected a world position onto the chart and placed the pin within 1 cm of the original point. |
| 25 | Find the nearest unlit pier and see outstanding ranks, refit cost and remaining harvest before sailing. | Inspected the chart and compared the local refit quote with individual purchases. |
| 26 | **P** follows the plotted course. Brake or steer to take over. The player chooses when to dock. | Drove all 2,862 directed courses. Every stock launch stopped in range of the selected pier, still afloat. |
| 27 | The route planner reuses search arrays and resumes its search when the destination stays the same. | Measured 923,536 allocated bytes for 2,862 plotted courses, down from 609,087,088. Both runs produced 16,507 legs covering 1,944,115.796 m. |
| 28 | A 20-minute day brings moving shadows, sunset reflections and stars. The clock in the pause menu switches to fixed daylight. | Inspected the same island at morning, sunset and blue hour. The workshop and maps use daylight. |
| 29 | Continuing a completed voyage saved at sea returns to the boat. Replanting shows the value of any payments you would lose. | Reloaded a post-finale cruise and checked the warning in the game. |
| 30 | Expanded the pilot suite with a full-clear kit route and a fast route that spends the bonuses it earns along the way. | All six routes passed. The fastest bought four kits, collected 30 bonuses and finished in 3 h 15 m 42 s. |

| Paid order at the pier | Portable roller press |
| --- | --- |
| ![Noticeboard and crates](Consignment.jpg) | ![Portable baler](Baler.jpg) |

![The harbor in evening light](Evening.jpg)

## Reproducing the checks

Run `Tools/test.sh` for the six campaigns, `Tools/test.sh --sail` for every directed crossing and `Tools/test.sh --routes` for the allocation count after warm-up. The memory figure is cumulative managed allocation for planning routes in the standalone simulation. It does not measure peak memory or rendering speed. The [design notes](Design.md) describe the separate accelerated player test. Screenshots were captured on macOS.
