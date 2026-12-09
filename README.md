# Ethics in VR – Risteys & Kalastus

Two small Google Cardboard VR games about ethical dilemmas, made for the Frugal VR course at the University of Oulu
by **Maximilian Nemerth and Jan Eilbrecht**.

- **Risteys** – the trolley problem. You start in a classroom, go to the train station and play four levels where you get closer and closer to what happens.
- **Kalastus** – fishing. Sit in a boat on a lake, the sea or a river. In the ethical mode you share the fish with three other fishers, in the free mode you just fish.

Both games are in Finnish and English (switch on the chalkboard).

## Project setup

- Unity **6000.6.7f1**, Built-in render pipeline, new Input System
- Cardboard XR plugin: the DPI calibration fork in `Cardboard-Calibration-Tool-main/` (added as a local package)
- Our own code is in `Assets/Ethics/` (`Scripts/` = game logic, `Editor/` = scene builders). The gaze/press interaction is in `Assets/CardboardInteract/` (from the course).

## Scenes

All scenes are in `Assets/Scenes/`. The first scene of each app is its classroom.

| Risteys (trolley) | Kalastus (fishing) |
|---|---|
| `Risteys_1_Classroom` (start) | `Kalastus_1_Classroom` (start) |
| `Risteys_2_TrainStation` | `Kalastus_2_Lake` |
| `Risteys_3_ControlRoom` | `Kalastus_3_Sea` |
| `Risteys_4_Platform` | `Kalastus_4_River` |
| `Risteys_5_Cab` | |
| `Risteys_6_OnTheTrack` | |

## Building an app

Only one app can be built at a time, so pick the scenes first:

1. **Ethics → Build settings: Risteys (trolley app)** or **Ethics → Build settings: Kalastus (fishing app)**.
   This ticks only the scenes of that app and puts its classroom first. (You can also do it by hand in
   File → Build Profiles: tick only the `Risteys_*` or only the `Kalastus_*` scenes, classroom at the top.)
2. Set the app name in **Player Settings** (Product Name, e.g. `Risteys` or `Kalastus`, and a matching bundle ID if both should be installed at the same time).
3. Build for Android or iOS.

**Android:** the two ruler scenes of the calibration plugin (`Ruler_Scene_xdpi`, `Ruler_Scene_ydpi`) have to be the first two scenes,
then the classroom. This is done automatically when you switch the platform to Android. Orientation: Landscape Right.

**iOS:** the ruler scenes are switched off automatically, the app starts in the classroom. Orientation: Landscape Left.

If the scenes ever look broken, **Ethics → Build All Scenes** generates all of them again from the builder scripts.

## Controls

- Look at something and press the Cardboard button (or tap the screen) to choose.
- Walk: look at the floor and tilt your head to the right.
- Hold the button for 3 seconds to recenter the view.

## Assets

3D models from Kenney (CC0), the Quaternius nature pack and Microsoft Rocketbox avatars (MIT); the licenses are in the asset folders.
