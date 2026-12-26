# Courier 07

Adaptation of **Flatbed Delivery Truck** (delivery-flat.glb) by Kenney, [Car Kit](https://kenney.nl/assets/car-kit), [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [License listing](https://www.getcarve.app/assets/car-delivery-flat) · [Source GLB mirror at commit 3694c68](https://github.com/shorepine/kenney/blob/3694c6879e487c108f55677be7dd2ca75b07cc3b/3d/car/delivery-flat.glb).

The remeshed cab and wheels use a new palette. The bonnet, frame, stakes, deck, steps, lighting, stencils, and tandem assembly are project-specific. The Ezereal electric controller still drives the two main axles. A third axle rolls freely on separate suspension.

The editor scene bake reads the triangle streams in Source~. To regenerate those streams, run python build.py from Source~ with NumPy installed, then run the scene bake in Unity. Keep Source~ with the project. It is excluded from player builds.
