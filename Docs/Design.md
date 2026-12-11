# Design notes

## The first five minutes

The quickest reward is a visible path through tall grass. The second is the rush of loose clippings into the intake. Returning with a full load trades a short interruption for a bonus and the first meaningful equipment choice. A larger bag extends the next outing. A wider cutter fills that bag sooner. Bumble eventually collects and delivers loads so the focus shifts to route planning and clearing harder crops.

The [reference playthrough](https://www.youtube.com/watch?v=nSvBmiNzMhU) helped identify the moments worth testing. The early inventory pressure and manual collection around 6–16 minutes, the vacuum around 28 minutes, sweeping cuts around 43–49 minutes and the helper phase after an hour suggested a progression from small passes to continuous movement. Windwick adds regional machinery, secondary crops, repair work and a connected ocean. The game uses original Blender models. No video, audio, dialogue or extracted assets from the reference are distributed.

The walk-behind deck cuts a rectangle 1.55 metres ahead of the operator. Looking up or down changes the view while steering changes the swath. The grass mask records the short collapse animation, clipping state and direction of the last pass. A ground-level intake can gather loose grass on its own. Fitting the auto-bagger links that same intake to the cutter. Neither the link nor the compactor can skip the cutting budget or earn tokens before a load is delivered.

![The service yard beside the dock](Yard.jpg)

## Life on the water

Each harbor has a persistent planting mask and its own fuel account. Trimming, collecting, and pressing are distinct states. A cutting can pay out once. Departing closes out the bag and stores the field, split stems, work reserve and portable press. The boat uses continuous position, momentum, turn rate and shoreline contact. The chart searches navigable water and simplifies the result into suggested turns. Islands can be visited in any order. A late harbor can pay more, but has denser work and higher equipment requirements. The ending checks the set of restored relays.

Both the player and the trail rover draw on the same work reserve. Cutting tools and Dynamo ranks raise the sustained cut rate toward the local limit. This caps how quickly a very wide head can clear a field. There is no elapsed-time check at the finale.

## Verification

Run `Tools/test.sh` for three accelerated campaigns. The first pilot buys suggested ranks, the second walks and repeatedly saves and reloads, and the third concentrates on cutter speed and logistics after meeting local requirements. They steer the boat and perform every required purchase. The test also takes an early trip to Last Light, returns to a partial harvest, reloads at sea, tries to light a beacon without upgrading, and checks bag accounting, refund value, repeat visits, corrupted saves and a new season.

The 0.2.0 simulation required **874,402 distinct deliveries** across the archipelago. The suggested-upgrade pilot recorded **3 h 22 min 16 s** with 256 ranks and both add-ons. The walking pilot took 3 h 39 min 31 s and the focused-upgrade pilot took 3 h 33 min 29 s without bagging add-ons. The sum of the minimum harvesting times, assuming every island starts with a full work reserve and sustains its maximum rate, is about 2 h 27 min before sailing and collection. Human play times will vary. Offline save checks detect damage and some inconsistencies. They cannot prevent someone from modifying their own client.

`Tools/survey.sh` runs a separate, unsaved campaign in the built Mac player, checks the catcher needle at half load, full load and after unloading, renders the ten attachments, captures representative ports, both maps, touch controls and the finale, and exits with a failure code if a crossing or harbor stalls. The captures and log go under Local. Other targets were compiled separately. Device-specific controls and performance still need hardware playtests.

![The local chart and cleared paths](Chart.jpg)

![The archipelago and a suggested course](Ocean.jpg)
