<p align="center"><img src="Game/Assets/Resources/Type/Wordmark.png" width="430" alt="Windwick"></p>
<p align="center"><a href="https://nearbycoder.github.io/windwick/"><b>Play in your browser</b></a> · <a href="https://github.com/nearbycoder/windwick/releases/latest">Download a build</a> · <a href="Docs/Design.md">Design and playtesting</a> · <a href="Docs/Passes.md">What's new in 0.3.1</a></p>

A storm cut the lighthouse cable. The islands have backup generators, but the ferry needs a clear line of lights all the way home. Harvest the wild meadows, press cuttings into fuel, and find the lost brass contacts. Take your motorboat anywhere in an open archipelago of **54 islands across nine regions**.

![The walk-behind mower on Kitehaven](Docs/Arrival.jpg)

## How to play

1. Walk into the grass. Hold the left mouse button to cut and the right to collect. Hold both to do a continuous pass.
2. Bring the cuttings to the teal press with yellow rollers by the landing. A full load earns 20% more tokens. Gold grass is worth four times as much as ordinary grass.
3. Open the workshop with **Tab**. Click **Fit** to spend tokens on a rank. Nothing buys itself. The workshop highlights the ranks required for the local relay. When several ranks are missing, **Fit all required** shows the combined price and buys just those ranks. Spare ranks can be refunded.
4. Cut and collect under the floating brass rings. Check **M** for the remaining contacts, fuel, special crop quota and equipment needs. Use **E** at the relay by the lighthouse.
5. Follow the paved path south past the press. Step onto the wooden pier and press **E** to board. You can leave at any time. The harbor presses your remaining bag when you board.
6. Select a destination with **M**. Use **Next unlit island** to cycle destinations. The dotted line and distance follow a course around land. Look for the red and green buoys. Steer to any island's south pier and press **E** within eight metres to dock. Your equipment, tokens and progress stay with you. All 54 lights must be on to finish, in any order.

## Mowing and bagging

The needle on the right handle reads **catcher fill**. Pressing your clippings empties the catcher and adds to **Lamp fuel**. The mower itself never needs gas.

Press **C** to look over the groundskeeper's shoulder. The cutter follows the deck as you turn. Loose clippings sit above the darker stubble until your brush, rover or Bumble gathers them.

| After mowing | After collection |
| --- | --- |
| ![Loose clippings](Docs/Clippings.jpg) | ![Cleared strip](Docs/Mown.jpg) |

Open **Workshop → Bagging add-ons** to fit two optional upgrades. Lighting beacons makes the parts available. You choose when to spend your tokens.

| Add-on | Available after | Token price | Effect |
| --- | --- | ---: | --- |
| Auto-bagger | 3 lit beacons | 950 | Hold Mow to collect as you cut. Switch it off with T or in the workshop. |
| Grass compactor | 9 lit beacons and the auto-bagger | 3,600 | Every catcher holds 50% more, including future upgrades. |

Press **Z** for **Row pace**. It marks the edges of the cut in mint and slows you down when the mower falls behind. With the auto-bagger fitted, fresh cuttings go straight into the catcher until it fills. The HUD shows how many tokens the load will earn.

When Bumble takes a load, you can start filling the catcher again immediately. The full-load bonus is fixed at dispatch, even if you buy a bigger catcher while Bumble is flying.

![Loading the grass press](Docs/Press.jpg)

## Clean sweeps

Deliver every cutting on an island to earn a **Clean Sweep**. Press **N** or choose **Track next patch** on the island map to find missing contacts, special crops and the last stray clippings. You can relight the beacon and come back later to finish mowing.

Open **Tab → Inspect mower** to preview all seven finishes. Harbor teal is yours from the start. Earn Vermilion, Indigo, Olive, Aubergine, Copper and Porcelain by clearing 1, 2, 4, 8, 16 and 27 distinct islands. Select an unlocked swatch and choose **Apply paint**. These rewards are cosmetic.

![Previewing Vermilion on the spiral reel mower](Docs/Paint.jpg)

## Controls

| Action | Desktop |
| --- | --- |
| Walk, run, look | WASD, Shift, mouse or arrow keys |
| Cut, collect | Left and right mouse buttons or Space and F |
| Board, dock, use relay or open nearby workshop | E |
| Workshop from anywhere | Tab or B |
| Inspect mower | V in the workshop, drag to rotate, wheel to zoom, arrows to change heads and Space to run the motor |
| Switch first-person and raised views | C |
| Toggle an installed auto-bagger | T |
| Toggle Row pace | Z |
| Track or stop tracking the next patch | N |
| Switch wide cutter and regional attachment | R outside Kitehaven |
| Send Bumble to sell a partial load | Q with Bumble rank 2 |
| Place a field press at your feet | G with Dynamo rank 2 |
| Local or world map | M |
| Local map controls | Drag to pan, wheel to zoom, Q/E to rotate, right drag to tilt, Space to locate, Home to reset |
| Boat throttle, reverse, steer, boost, brake | W, S, A/D, Shift, Space |
| Hide HUD, pause | H, Escape |

On touchscreens, play in landscape. Drag the left side to move, the right side to look, and hold **Mow** or **Collect**. Select **Raise view** in the pause menu for the overhead camera. Use **Board** and **Dock** by a pier. Drive with the left stick and push it all the way forward for boost. Hold **Brake** as you approach the pier. Pinch to zoom the island map or the mower preview. The pause menu includes Eco graphics, look speed, camera motion and Row pace. Set **Tool buttons** to **Tap** to switch mowing and collection on and off with single taps or clicks.

The game saves locally during play, on purchases, when boarding or docking, and when pausing. Pick **Save & leave** before closing the browser. Saves belong to the current device and browser profile. Saves from 0.1.0 and 0.2.0 load in this version. After the finale, **Keep exploring** leaves the islands as you found them. **Plant another season** regrows the meadows and keeps your gear, sweep awards and paint.

![Approaching a harbor by motorboat](Docs/Approach.jpg)

## Builds

This is a silent gameplay preview. The soundtrack, effects and voice pass are deferred. The [release](https://github.com/nearbycoder/windwick/releases/latest) offers macOS, Linux, Windows, Android ARM64, WebGL and an unsigned iOS build. The macOS download is not notarized. The APK is a test build. iOS requires Apple signing and provisioning before it can run on a device. The web download needs an HTTP host that serves WebAssembly. The hosted game is ready to play on GitHub Pages.

## Build from source

Open **Game** in Unity **6000.3.29f1** with the desired platform modules installed. Open the Windwick scene and enter Play mode. The runtime constructs the scene from the game state when the player starts.

The shell helpers default to a Unity Hub installation on macOS. Set UNITY to the editor executable and MONO_HOME to Unity's MonoBleedingEdge directory for a different location. Run one Unity build at a time.

```sh
Tools/test.sh
Tools/unity.sh Mac
Tools/survey.sh
Tools/unity.sh Web
Tools/unity.sh Linux
Tools/unity.sh Windows
Tools/unity.sh Android
Tools/unity.sh IOS
```

Output goes to Builds. The iOS target generates the Xcode project in Builds/iOS. Choose your development team and provisioning settings in Xcode. The Web build includes the custom template and a .nojekyll file for static hosting.

[Art](Art) contains the Blender 5.3 Python source. The exported meshes, icons and lettering are checked in, so Blender is optional for playing and building. Regenerate the art from the project root with Blender on PATH.

```sh
for kit in island flora biomes landmarks meadow equipment specials glove launch mower decks implements controls groundskeeper yard cables channel surfaces icons wordmark; do
    blender -b -t 6 --factory-startup --python-exit-code 1 -P "Art/$kit.py" || exit 1
done
```

[pack.py](Art/pack.py) exports indexed triangles, normals and colors. [Models.cs](Game/Assets/Scripts/Models.cs) reads the mesh packs. [The simulation](Game/Assets/Scripts/Core) runs independently of Unity so the same rules drive the player and the test pilot.

![Inspecting the spiral reel in the workshop](Docs/Workbench.jpg)

## License

Original Windwick code, art, and asset generators are available under the [MIT license](LICENSE). The bundled Nunito fonts are distributed under the [SIL Open Font License](Game/Assets/Resources/Type/OFL.txt). Unity and platform runtimes retain their own licenses.
