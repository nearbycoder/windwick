# Design notes

## The first five minutes

The quickest reward is a visible path through tall grass. The second is the rush of loose clippings into the intake. Returning with a full load trades a short interruption for a bonus and the first meaningful equipment choice. A larger bag extends the next outing. A wider cutter fills that bag sooner. Bumble eventually collects and delivers loads so the focus shifts to route planning and clearing harder crops.

The [reference playthrough](https://www.youtube.com/watch?v=nSvBmiNzMhU) helped identify the moments worth testing. The early inventory pressure and manual collection around 6–16 minutes, the vacuum around 28 minutes, sweeping cuts around 43–49 minutes and the helper phase after an hour suggested a progression from small passes to continuous movement. Windwick adds regional machinery, secondary crops, repair work and a connected ocean. The game uses original Blender models. No video, audio, dialogue or extracted assets from the reference are distributed.

The walk-behind deck cuts a rectangle 1.55 metres ahead of the operator. Looking up or down changes the view while steering changes the swath. The grass mask records the short collapse animation, clipping state and direction of the last pass. A ground-level intake can gather loose grass on its own. A fitted auto-bagger routes fresh cuttings into free catcher space before the intake picks up loose clippings. Bumble carries a separate load until landing. Neither the link nor the compactor can skip the cutting budget or earn tokens before a load is delivered.

![The service yard beside the dock](Yard.jpg)

## Life on the water

Each harbor has a persistent planting mask and its own fuel account. Trimming, collecting, and pressing are distinct states. The press pays once per cutting. A harbor order adds a separate one-time bonus for delivering nine tenths of the marked plot. The game derives plot progress from delivered beds, including visits stored in older saves. Only the payment status needs a separate record. Departing closes out the bag and stores the field, split stems, work reserve and portable press. The boat uses continuous position, momentum, turn rate and shoreline contact. The chart searches navigable water and simplifies the result into suggested turns. Islands can be visited in any order. A late harbor can pay more, but has denser work and higher equipment requirements. The ending checks the set of restored relays.

Both the player and the trail rover draw on the same work reserve. Cutting tools and Dynamo ranks raise the sustained cut rate toward the local limit. This caps how quickly a very wide head can clear a field. There is no elapsed-time check at the finale.

### Optional routes

The freight circuit follows the 54 piers in numerical order and loops from Last Light back to Kitehaven. Each origin must have a lit beacon. Accepting a case reserves the only slot on deck. A successful docking at the named recipient stamps the receipt and pays the quoted amount once. Mowing, restoring lamps and completing harbor orders have separate checks. The final delivery is possible after the credits.

Every ticket piece points to a planted bed. Packing that bed sets a permanent bit for the owner of the ticket. The game can reconstruct this credit for older saves from active cargo, collected beds and archived islands. First-season saves must agree with the harvested cells. Subsequent seasons keep the album when fields regrow. The saved direction of cut uses one bit per bed, with runs of three or more identical bytes compressed. A load cannot claim the full-bag bonus early by changing the dispatch threshold.

## Verification

Run `Tools/test.sh --quick` for focused mowing, delivery, paint, refit and braking checks. Run `Tools/test.sh` for the full suite, which adds all 2,862 directed harbor routes and six accelerated campaigns. All pilots steer the boat and pay for equipment. The test also takes an early trip to Last Light, returns to a partial harvest, reloads at sea, tries to light a beacon without upgrading, and checks bag accounting, refund value, repeat visits, corrupted saves and a new season.

Run `Tools/test.sh --sail` to drive all 2,862 routes using course assist. Each test starts at a pier in the stock launch. It must stop within docking range at the destination, still afloat, with zero beacon or harvesting credit.

Version 0.5.0 requires at least **874,402 distinct cuttings** delivered across the archipelago. The clean sweep pilot delivered all **1,016,275**. Times are simulated game time, rounded to the nearest second.

| Pilot | Time | Ranks | Bagging add-ons |
| --- | ---: | ---: | ---: |
| Suggested upgrades | 3h 16m 06s | 256 | 2 |
| Walk only, frequent save and reload | 3h 39m 21s | 256 | 2 |
| Focus on cutter speed and logistics | 3h 22m 57s | 186 | 0 |
| Clean Sweep on every island | 4h 09m 36s | 271 | 2 |
| Clean Sweep, 54 orders, 54 shipments and eight kits | 4h 10m 28s | 273 | 2 |
| Fast route with 33 orders, 54 shipments and eight kits | 3h 18m 09s | 260 | 2 |

The last two times include the final crossing to deliver the keeper's mail. Their clocks stopped at the 54th beacon at 4h 09m 25s and 3h 17m 06s respectively. The suggested-upgrade pilot sailed without freight and reached the ending first. The lower bound for harvesting alone is about 2 h 27 min, assuming each island starts with a full work reserve and the pilot sustains its maximum rate. Human play times will vary. Offline save checks detect damage and some inconsistencies. They cannot prevent someone from modifying their own client.

`Tools/survey.sh` runs a separate, unsaved campaign in the built Mac player, checks the catcher needle at half load, full load and after unloading, renders the ten attachments, captures representative ports, both maps, touch controls and the finale, and exits with a failure code if a crossing or harbor stalls. It also drives two adjacent rows, loads freight, checks the shipment count after each docking, tests map pin placement and earns a signal flag by delivering every cutting in the first district in a fresh voyage. The captures and log go under Local. Other targets were compiled separately. Device-specific controls and performance still need hardware playtests.

![The local chart and cleared paths](Chart.jpg)

![The archipelago and a suggested course](Ocean.jpg)
