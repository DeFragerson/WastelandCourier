# Hush Basin · v0.9 road tests

[Play and controls](../../README.md) · [Field guide](index.html) · [Editor measurements](editor.txt) · [Driving log](drive.txt)

Tested on Linux with Unity 6000.7.1f1. Editor checks and test players ran in disposable projects with independent save directories. The playable build was made separately from the game sources, without the test drivers.

## What went down the road

Run [Tools/drive-check.sh](../../Tools/drive-check.sh) from the project root with Linux Build Support installed. It copies the working tree and [BasinDrive.cs](../../Tools/BasinDrive.cs) to a temporary Unity project. It prints that location and leaves the logs there. In addition to the routes below it uses a separate save to test the controls and recovery.

| Run | Signed jobs | Distance | Repacked | Result |
| --- | ---: | ---: | ---: | --- |
| Main roads, upgraded truck | 15 | 24,593 m | 0 | Switchyard ending, 1,326 sc left |
| Short routes, stock truck | 15 | 26,309 m | 3 | Mercy Hill ending, 4,861 sc left |
| Public works | 6 | 22,082 m | 0 | Two pumps and a workshop open, 1,011 sc left |
| Exchange | 10 | 15,631 m | 0 | All ten buyers, 1,105 sc margin before fuel and streak pay |
| **Total** | **46** | **88,615 m** | **3** | **No tows** |

The story runs start with separate rookie records. The public works and exchange runs reopen the main-road record on separate launches. Their share purchases, workshop fittings, fuel and trade stock come out of the same wallet. The alternate driver uses the short-route setting and stock hardware. Its different ending and two extra fuel detours account for the longer total distance. Each driver stops for fuel and checks the saved shipment and payment. A repack is a paid stop for lost cargo. Results can vary slightly with the physics and timing.

The driver sends throttle, braking and steering to the game’s vehicle controller. It aligns the truck and its cargo at stops, takes contracts and uses services through the game code. It never sets the truck’s position between stops on the mileage runs. These tests cover whether the routes work and the driver can afford to finish. They don't measure how long a human takes to learn the controls.

### Recovery checks

The separate recovery test stages the truck for specific failures. A partial trigger press in reverse gave proportional wheel torque. The front wheels still turned while rolling downhill above the engine limit. With the truck on its roof and the tank empty, holding the winch control pulled it back onto its wheels.

The test then staged heavy four-case jobs at all five initially dry yards on both route settings. With zero scrip and no diesel, recovery returned the load to the office and paid no delivery reward. The restarted truck had enough fuel for the quoted drive to the nearest open pump. At Kiln Nine, the main-road estimate was 17.5 L and the relief crew left 22 L.

## World and handling

The [seven editor checks](../../README.md#verify-a-revision) use the authored scene, scripted driving and generated district. The detailed output includes speed, tilt, slip and load retention.

- 35,208 m of centreline across 59 roads. Checked 105,693 road samples, 94 outgoing junction directions, 180 office routes and 360 plans to lost post sites.
- 450 local offers, both endings, 3,240 trade quotes across 90 price sheets and all three public works projects. The tests round-trip active freight through the save format.
- 80 weather transitions including five storms. Replayed the forecast after saving. Checked free look and camera return at 30, 60 and 120 Hz, the winch view, camera obstruction, hand grips and the bed surface.
- On the 441 m proving ground, a stack of four stayed aboard for the 40 km/h run. The 45 km/h run finished with two. The full-throttle run intentionally blows through the stop. These results apply to this test course and load.
- Separate player tests started a four-case heavy load at each road in turn. Stock on the outward pass covered 35,002 m. The upgraded truck in wet weather covered 34,966 m in the opposite direction. All 118 passes ended with every case on board. Those runs brake before each endpoint and are separate from the 88.6 km above.

## Player checks

These checks used temporary instrumented builds during development. They combine virtual mouse, keyboard and gamepad input with staged locations, weather, balances and vehicle states. The staging scripts are excluded from the project and the mileage totals.

- Accepted the pilot light at the desk, drove 705 m, delivered an intact case at Cinder, received 193 sc and refuelled at the island. Tested the remaining starting pumps, a short cancelled fill and paying with the last few scrip. Verified that the rebuilt islands dispense at the discounted rate and persist across launches.
- A graphical test missed an exit input during a Kiln Nine fill. The rerun passed. A dedicated 13-stop sequence then confirmed exits, four-litre fills and re-entry across all seven pump sites using keyboard and gamepad controls in both headless and graphical players. A separate run verified the moving and overturned warnings.
- Completed all ten field orders, including four roadside recoveries using the hand controls. Kept a case in hand across the map. Checked the ferry postscript and the walk to the letter slot.
- Collected all 18 lost sacks, opened six safes and recovered three stranded vehicles. Resumed a partly pulled van after a restart. Checked controller and keyboard operation, sideways and rear attachments, winch heat and the final cooling reward.
- Tried all 12 workshop fittings, paint, straps and a dry-tank restart. Visited the 15 daytime photo slots and the three night lookouts. Opened saved photos, retook a subject without repeat pay and checked the album filter.
- Switched all three service slots and checked replacement archives. Tested a broken main file with a readable backup. In a separate run, replaced an unreadable slot only after confirmation and verified that both original files survived unchanged. No existing player record was used.
- Measured the title rain and key sounds, silence at zero master volume, the running truck and all three distant night sounds in the audio output. Checked that the proving ground stops the title rain.
- Checked the field guide at desktop and phone widths, all 20 images, keyboard navigation, thumbnail selection and wraparound.

## Release checks and limits

The clean player excludes the staging and drive scripts. I launched it through `Play.sh` headlessly and also ran the extracted standalone package with graphics enabled under X11. Each smoke test had its own temporary settings directory. Both loaded the scene and the test harness closed them after 16 seconds. The logs showed input shutdown and no unhandled exceptions. The guide and Linux player are included in the player archive. The pre-expansion archive was unpacked into a separate directory and compared to the archive, including its original executable.

This is automated Linux testing. There was no hands-on playthrough with a physical controller or verification on Windows, macOS or Steam Deck. The gameplay film cuts between takes, including staged recoveries and selected times of day. Its sound comes from the game.
