# Windwick 0.5.1 · Field performance and quality

[Play in your browser](https://nearbycoder.github.io/windwick/?v=0.5.1) · [Download](https://github.com/nearbycoder/windwick/releases/tag/v0.5.1) · [Controls](../README.md#controls) · [Previous update](PacketRun.md)

Try **Map → Crop** on Carp Crossing. The lamp needs 664 gold cuttings. In the example below, 589 have reached the press and another 73 are already packed. Choose **Track gold grass** to find the last two. The guide stops when you have enough to deliver.

![Carp Crossing with the remaining gold grass highlighted in turquoise](Crop.jpg)

## Twenty improvements and their checks

| Round | What changed | Playtest or measurement |
| ---: | --- | --- |
| 1 | The catcher ring reserves empty and gold for exactly empty and exactly full. | Checked every fill count at six capacities from 90 to 156,000. |
| 2 | At 90% the bag shows how many cuttings remain for the 20% bonus. | Collected 81, then 90, then sold the load. Checked the payout and the physical needle at half, full and empty. |
| 3 | Bumble can reach cuttings beyond the old 17-cell search limit with the antenna fitted. | Compared pickup with a 9.52 m circle at 21,609 positions, including just outside the circle. |
| 4 | The crop tracker finds local seed or gold grass independently of missing brass contacts. | Checked the selected variety on quota islands and the absence of stale targets after lighting each relay. |
| 5 | The crop panel distinguishes delivered, packed and still needed. | Checked the two-cutting shortfall on Carp Crossing and followed the first target back to the field. |
| 6 | The map key follows the chosen highlight. Plot, loose and crop filters now tint the ground as well as the grass. | Compared the three overlays with the normal map, including the hollow brass marker. |
| 7 | The map reads the actual bed at cut edges. Blending standing and pressed grass used to draw false yellow piles. | Inspected parallel rows and a partly mown late-game field. |
| 8 | Zoomed-out meadow maps use three blades and two clipping strips per bed, with no decorative flowers. | Compared wide and zoomed maps. The same planted cells remain visible and selectable. |
| 9 | Detail levels reuse the Blender grass, sprig and clipping templates. Cut updates upload the existing pixel buffer. | Visited all 54 islands and checked the shared geometry count in the player. |
| 10 | Approaching a harbor reuses one grass mesh in 16 blocks. A small texture marks which beds are still standing. | Profiled the boat leaving the last port and inspected a harbor approach and the bow camera. |
| 11 | Island visibility is recomputed after a half metre of boat movement, chart changes or docking. | Switched between the chart, boat and shore, checking for lingering offshore grass. |
| 12 | Open-water and dock queries use nearby coasts from 32 m squares. | Matched 270,000 collision decisions against the original search and sailed all 2,862 directed crossings. |
| 13 | Walking skips shoreline and tree checks inside a clear central area derived for each island. | Matched 270,000 on-foot collision decisions, including points beside piers and banks. |
| 14 | Mowing reuses ordered offsets and pickup skips empty scans. | Tested seven headings, separate pickup, auto-bagging and 30,000 dry passes over a finished meadow. |
| 15 | The HUD reuses a single catcher texture and precomputed colors through all 51 fill steps. | Filled and emptied the bag and checked the stationary and moving player profiles. |
| 16 | Fixed-position menus skip automatic layout. The desktop HUD draws once per repaint and touch controls keep their pointer events. | Profiled the field, chart and orders board. Inspected touch controls while mowing and docking. |
| 17 | Autosaves reuse a buffer for the checksum and text encoding. | Compared allocation per save with a completed 0.5.0 campaign and verified identical save text. |
| 18 | Unchanged islands retain their compressed bed and mowing-stripe data between saves. | Revisited islands, reloaded at sea and checked that old stripes and orders survived. |
| 19 | Loading validates four archived beds at once and opens the saved island directly. | Checked old saves, truncated data, inventory conservation, payouts and full-chart round trips. |
| 20 | Pause offers 30, 60 or 120 fps and optional frame statistics independently of Eco graphics. | Cycled all three targets and tested a steady 50 fps input and a 250 ms hitch. Checked that the readout clears the dock prompt. |

![Nine more cuttings earn the full-load bonus on the starter mower](Bonus.jpg)

## Campaign checks

Six accelerated policies restored all 54 lights. The quickest took **3 h 16 min 06 s** of simulated play. Clearing every meadow, completing the orders and carrying the freight took **4 h 10 min 28 s** to the last light. The final return shipment happens after the clock stops. These are bot times. There is no three-hour timer blocking the ending.

An additional **20 shuffled campaigns** passed. Each started at Kitehaven, changed the visiting order within each region, walked some islands, completely cleared one meadow per region and reloaded journeys at sea and on land. Across 1,080 visits and 180 full clears, all six possible final lights in Crown Reach triggered the ending. Times ranged from 3 h 31 min 01 s to 3 h 39 min 08 s, with a median of 3 h 34 min 45 s.

Saves from 0.1.0, 0.2.0, 0.3.1, 0.4.0 and 0.5.0 loaded successfully. A delivery in progress at the time of an old save paid out once. Keep a separate copy of your save before downgrading.

## Measurements

The standalone simulation used Unity's bundled Mono runtime and one 389,488-character save created by the 0.5.0 pilot after 588,307 ticks. Both versions re-encoded it byte for byte. The table reports elapsed milliseconds for a whole batch, taking the median of five warmed batches in each process, then the median across three runs. The allocation counter covers the calling thread. Each run produced the same checksum, 36,677,276,297.

| Batch | Calls | 0.5.0, ms | 0.5.1, ms | Allocated bytes per call, before → after |
| --- | ---: | ---: | ---: | ---: |
| Save | 12 | 50.45 | 25.84 | 2,420,808 → 787,648 |
| Load | 8 | 79.50 | 55.49 | 1,233,080 → 1,213,160 |
| Water collision | 400,000 | 120.31 | 22.97 | 0 → 0 |
| Foot collision | 240,000 | 43.69 | 16.91 | 0 → 0 |
| Patch search | 3,000 | 2.00 | 2.01 | 0 → 0 |
| Mow a finished field | 30,000 | 33.54 | 15.95 | 0 → 0 |
| Plan a course | 270 | 325.46 | 83.41 | 336 → 336 |
| Read the ledger | 10,000 | 3.81 | 3.72 | 0 → 0 |

The completed save took about 49% less time to encode on repeat saves, with 67% fewer bytes allocated per call. Route planning took 74% less time. The first save after leaving an island still encodes its newly archived field. The game retains these compressed blocks and a reusable buffer between saves.

### Rendered player

The Mac runs alternated the instrumented 0.5.0 player and the packaged 0.5.1 player three times on the same Apple M5 Max using Metal at 1280 × 800. Each scenario warmed up for 48 frames, then sampled 240 uncapped frames. Mowing and sailing advance two simulation steps per sample. Each cell shows the median of the three runs, **0.5.0 → 0.5.1**. Frame intervals include scheduling delays. They measure elapsed time between frames, including time outside the renderer.

| Native scenario | Median frame, ms | 95th percentile, ms | 99th percentile, ms | Heap growth, B/frame |
| --- | ---: | ---: | ---: | ---: |
| Kitehaven, stationary | 0.79 → 0.79 | 0.81 → 0.81 | 0.81 → 0.82 | 5,324 → 3,106 |
| Mowing | 0.58 → 0.55 | 1.78 → 0.92 | 2.12 → 2.15 | 31,351 → 28,774 |
| World map | 0.40 → 0.40 | 0.51 → 0.41 | 0.52 → 0.42 | 14,865 → 8,072 |
| Orders | 0.62 → 0.62 | 0.67 → 0.67 | 0.69 → 0.68 | 9,932 → 5,120 |
| Last Light, stationary | 0.96 → 0.95 | 0.97 → 0.97 | 0.98 → 0.98 | 5,188 → 3,054 |
| Last Light, local map | 1.27 → 1.10 | 1.34 → 1.22 | 1.36 → 1.23 | 8,004 → 4,232 |
| Last Light, Eco | 0.44 → 0.44 | 0.46 → 0.46 | 0.47 → 0.47 | 4,642 → 2,918 |
| Sailing, Eco | 0.43 → 0.41 | 0.52 → 0.50 | 3.11 → 0.55 | 113,237 → 6,058 |

Sailing showed the largest change in managed heap growth, down about 95% in this workload. The 95th percentile while mowing fell from 1.78 to 0.92 ms. Its 99th percentile edged up from 2.12 to 2.15 ms. Some stationary views barely changed. Earlier runs during unrelated system activity showed much larger swings, so use these figures to compare workloads on this machine. Actual frame rates depend on the device, scene and display.

Heap growth is the change in managed memory over the short sample with garbage collection paused, divided by 240. It excludes GPU and native memory. Normal gameplay keeps garbage collection enabled.

![Touch docking controls and optional frame statistics shown together in the Mac test player](TouchDockStats.jpg)

## Repeat the checks

Run these from the project root using the [Unity setup](../README.md#build-from-source).

| Command | Coverage |
| --- | --- |
| `Tools/test.sh --quick` | Pickup radius, catcher, frame meter, boundaries, row turns, payments and replay checks |
| `Tools/test.sh` | The quick checks plus six complete campaigns and route validation |
| `Tools/test.sh --tours` | Twenty repeatable campaigns with shuffled islands, selected full clears, walking sections and reloads |
| `Tools/test.sh --sail` | Every origin and destination pair with course assist |
| `Tools/test.sh --routes` | Navigation allocations, distance and leg count |
| `Tools/test.sh --performance` | Save, load, collision, mowing, navigation and ledger benchmarks. Creates a completed campaign in `Local/Performance.save` on first run, then reuses it. |
| `Tools/unity.sh Mac` | Build the macOS player for the next two checks |
| `Tools/survey.sh` | Accelerated rendered campaign, isolated from player progress. Screenshots go to `Local/Survey`. |
| `Tools/profile.sh` | Eight uncapped workloads in the native player. Set `PLAYER` to the executable of another instrumented build for a comparison. |

The release checks covered a rendered macOS player, including the application bundled in the download, plus compilation and shader checks for all six targets. Windows, Linux, browser and mobile performance still need measurements on those devices.
