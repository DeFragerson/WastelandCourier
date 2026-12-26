# Wasteland Courier
*Working title · Game vision · Draft 5*

Build an open-world delivery game in Unity about the pleasure of driving a loaded vehicle through a radioactive wasteland. Give the player long stretches of quiet, satisfying travel. Every so often, let something happen that makes them take their foot off the gas.

## Original setup handoff (historical)

> The setup milestone below is complete. The project now has a playable test world. Read [PROJECT_STATE.md](PROJECT_STATE.md) for the latest decisions and [README.md](README.md) for launch and verification steps. Keep the design goals below as background for future work.

The owner will switch agents before construction. Leave the template scene unchanged until the owner starts the build. Only vendor assets and template content are present. No custom gameplay or test world has been built.

- Open `~/Projects/WastelandCourier` in Unity 6000.7.1f1. The project is registered in Hub and uses URP 17.7 and Input System 6.7.
- Editor terms accepted. All four approved packages imported under Assets/Ezereal Assets, Assets/MapEditor and Assets/Game Assets/Aegis77. Enabled Audio, Vehicles and Terrain Physics. Unity batch compilation passed in a temporary project copy. Play mode remains untested.
- When authorized to build, check the Console, URP materials and input bindings. Preserve project settings when importing demos. Check the supplied truck before sourcing any other model or controller.
- Start with driving feel on uneven ground. Keep scenery, upgrades, walking and anomalies for later. Use the comparison below once the empty truck feels good.

## The drive

The first question for every design decision is **would this delivery still be fun if nothing strange happened?**

Take a job, load the cargo, study the roads, and pick a route. Drive to another survivor settlement, deliver what survived, and learn a little more about the place. With each trip, the player should get better at reading the terrain and knowing what their vehicle can handle.

The player drives one truck throughout the game. Use simplified, forgiving physics that still convey weight through steering, suspension, and braking. Save upgrades until the core delivery loop feels good.

Driving is strictly third-person. Frame the road ahead and the open truck bed so the player can spot a rut and see what it does to the load. Switch to first-person whenever the player gets out and walks.

Let the player pack as much cargo as physically fits in the bed. Every extra crate makes the load harder to manage. Crates can slide, collide, and tumble out on rough ground. A fall can damage the cargo and force the driver to double back, get out, and reload it. A crate can also arrive intact with damaged contents.

Consider a tie-down item later. It could secure a few select pieces while leaving the rest of the load at risk, so packing and careful driving still matter.

Make smooth driving feel good. Let the player find a rhythm in easing over a crest, lining up the wheels with a worn track, and letting the suspension settle before the next dip. Give them room to recover from a mistake. Even an uneventful run should leave them proud of the condition of their cargo.

## Visual style — provisional

Aim for a cohesive, low-poly 3D world with the deliberately lo-fi feel of *Easy Delivery Co.* Carry that style through the truck, cargo, terrain, settlements, survivors, and anomalies. Keep it consistent from the chase camera down to the objects the player handles on foot.

Make every detail count. Give the truck a distinctive silhouette, use broad shapes and simple textures, and put wear where hands, tires, and crates would leave it. A few bright scrapes along the tailgate can tell the story of hundreds of deliveries. Try muted wasteland colors with warm pools of light around inhabited places.

Experiment with very light dithering in shadows and distant fog. Compare the same drive with it on and off. Drop it if it shimmers in motion or makes it harder to read ruts, spot a shifting crate, or notice something strange ahead.

Treat these choices as a starting point. Revisit them once we can see the truck moving through the landscape.

## The world

Draw on the deliberate traversal of *Death Stranding* and the atmosphere of *Metro 2033* and *S.T.A.L.K.E.R.* Give this world its own geography, history, and strange phenomena. Imagine the sound of loose tools in the cab, a distant radio tower that stays in sight for miles, and warm light spilling out of a delivery bay at dusk.

Deliveries connect settlements of survivors. Some people are outspoken and eager to share their version of events. Others remain mysterious even after several visits. Develop individual characters as the world takes shape.

Let the player piece together the lore through the work. What do people keep ordering? Why has a familiar destination gone quiet? Why does every driver take the long way around one perfectly good stretch of road? Leave the answers and the larger story open for us to develop together.

## Anomalies

Keep encounters rare enough that whole deliveries can pass in peace. Some anomalies are small wonders. Others react to proximity, damage cargo, or seem to notice the driver and act with intent. Preserve the possibility that something beautiful is dangerous and something terrifying is harmless.

Give the player time to observe, test a hunch, turn back, or take another road. Let them learn from subtle signs without explaining every mystery. Danger should feel understandable in hindsight. If every odd sight punishes curiosity, players will learn to avoid them all.

## One possible delivery

A driver carrying fragile instruments reaches a concrete bridge. Halfway across, rain is falling upward. The driver stops. A loose washer rolls along the hood toward the bridge, then rattles back into place.

The bridge is the smoothest route. The bypass runs down a steep quarry track where the crates are sure to shift if the driver rushes. Do they wait to see if the effect pulses again, ease forward to find its edge, or turn around and trust their driving on the descent?

The choice gets interesting because the player knows exactly how this load behaved on the last hill. The bridge is the one thing they don't understand.

## First day — get the truck feeling right

Focus on driving the truck over uneven terrain in third-person. Try the same stretch of ruts, bumps, slopes, and bends at different speeds. Tune steering, braking, grip, suspension, and camera movement until the player can feel the ground beneath the wheels and recover from a bad line without fighting the controls.

The first test is simple. Is it fun to turn around and drive that stretch again, even with an empty bed?

## Approved starter assets

These four free Unity Asset Store packages are the starting choices. Use Ezereal’s modular truck as the single vehicle. The loose cargo shown in its demo is the handling reference. Verify how the demo implements it before assuming the package includes a complete cargo system.

| Package | Intended use | Listed compatibility |
| --- | --- | --- |
| [Ezereal Car Controller](https://assetstore.unity.com/packages/tools/physics/ezereal-car-controller-302577) | Truck and controller. Start with the supplied prefab and inspect its configurable systems. | URP on Unity 6.0 |
| [AK Road Editor](https://assetstore.unity.com/packages/tools/level-design/ak-road-editor-312766) | Road layout and uneven test routes. | URP on Unity 6.0 |
| [Low Poly Wooden Crate](https://assetstore.unity.com/packages/3d/props/industrial/low-poly-wooden-crate-308305) | First physical cargo. Replaceable. | URP on Unity 2022.3 |
| [Simple Stylized Cardboard Boxes](https://assetstore.unity.com/packages/3d/props/simple-stylized-cardboard-boxes-308830) | Mixed loads. Replaceable. | URP on Unity 2022.3 |

**First comparison.** Drive the same short loop empty, with one crate, then with a tall loose stack. Include a rut, an off-camber bend and a downhill stop. Favor the setup where a careful driver can keep the load steady and a rushed driver can tell exactly why a crate fell. Keep scenery and visual effects out of this test.

## Still open

Revisit upgrades after the delivery loop works. Decide how much players can learn about anomalies when we design specific encounters. The bridge is an example. Individual survivors, settlement histories, and the larger story are still open. Save implementation phases for a separate planning session.
