# Design notes

## The first five minutes

The quickest reward is a visible path through tall grass. The second is the rush of loose clippings into the intake. Returning with a full load trades a short interruption for a bonus and the first meaningful equipment choice. A larger bag extends the next outing. A wider cutter fills that bag sooner. Bumble eventually collects and delivers loads so the focus shifts to route planning and clearing harder crops.

The [reference playthrough](https://www.youtube.com/watch?v=nSvBmiNzMhU) helped identify the moments worth testing. The early inventory pressure and manual collection around 6–16 minutes, the vacuum around 28 minutes, sweeping cuts around 43–49 minutes and the helper phase after an hour suggested a progression from small passes to continuous movement. Windwick adds regional machinery, secondary crops, repair work and a connected ocean. The game uses original Blender models. No video, audio, dialogue or extracted assets from the reference are distributed.

The walk-behind deck cuts a rectangle 1.55 metres ahead of the operator. Looking up or down changes the view while steering changes the swath. The grass mask records the short collapse animation, clipping state and direction of the last pass. A ground-level intake can gather loose grass on its own. A fitted auto-bagger routes fresh cuttings into free catcher space before the intake picks up loose clippings. Bumble carries a separate load until landing. Neither the link nor the compactor can skip the cutting budget or earn tokens before a load is delivered.

![The service yard beside the dock](Yard.jpg)

## Life on the water

Each harbor has a persistent planting mask and its own fuel account. Trimming, collecting, and pressing are distinct states. A cutting can pay out once. Departing closes out the bag and stores the field, split stems, work reserve and portable press. The boat uses continuous position, momentum, turn rate and shoreline contact. The chart searches navigable water and simplifies the result into suggested turns. Islands can be visited in any order. A late harbor can pay more, but has denser work and higher equipment requirements. The ending checks the set of restored relays.

Both the player and the trail rover draw on the same work reserve. Cutting tools and Dynamo ranks raise the sustained cut rate toward the local limit. This caps how quickly a very wide head can clear a field. There is no elapsed-time check at the finale.

## Verification

Run `Tools/test.sh --quick` for focused mowing, delivery, paint, refit and braking checks. Run `Tools/test.sh` for the full suite, which adds all 2,862 directed harbor routes and four accelerated campaigns. All four pilots steer the boat and pay for equipment. The test also takes an early trip to Last Light, returns to a partial harvest, reloads at sea, tries to light a beacon without upgrading, and checks bag accounting, refund value, repeat visits, corrupted saves and a new season.

Version 0.3.1 requires at least **874,402 distinct cuttings** delivered across the archipelago. The clean sweep pilot delivered all **1,016,275**. Times are simulated game time, rounded to the nearest second.

| Pilot | Time | Ranks | Bagging add-ons |
| --- | ---: | ---: | ---: |
| Suggested upgrades | 3h 15m 54s | 256 | 2 |
| Walk only, frequent save and reload | 3h 39m 12s | 256 | 2 |
| Focus on cutter speed and logistics | 3h 22m 54s | 186 | 0 |
| Clean Sweep on every island | 4h 09m 37s | 271 | 2 |

The lower bound for harvesting alone is about 2 h 27 min, assuming each island starts with a full work reserve and the pilot sustains its maximum rate. Human play times will vary. Offline save checks detect damage and some inconsistencies. They cannot prevent someone from modifying their own client.

`Tools/survey.sh` runs a separate, unsaved campaign in the built Mac player, checks the catcher needle at half load, full load and after unloading, renders the ten attachments, captures representative ports, both maps, touch controls and the finale, and exits with a failure code if a crossing or harbor stalls. The captures and log go under Local. Other targets were compiled separately. Device-specific controls and performance still need hardware playtests.

![The local chart and cleared paths](Chart.jpg)

![The archipelago and a suggested course](Ocean.jpg)
