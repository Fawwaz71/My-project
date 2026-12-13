# Classroom 108

Interactive model of Classroom 108 (Computer Graphics final project), Unity 6000.3.5f2, URP.

## Projector & monitor

Aim at the object and press **E** (same interaction HUD as the light switch and seats).

| Control | Action |
| --- | --- |
| **E** on the ceiling projector | Turn on projector / Turn off projector |
| **E** on the lecturer's keyboard | Next slide (only while the projector is on) |
| **Right Arrow** / **Page Down** | Next slide (while the projector is on) |
| **Left Arrow** / **Page Up** | Previous slide (while the projector is on) |
| **E** on the lecturer's PC monitor | Turn on monitor / Turn off monitor |

How it works:

- **Projector** (`ProjectorController`): a Spot Light at the lens, aimed at the roll-down screen
  in front of the whiteboard (or at the whiteboard if there is no screen), uses the current slide as its
  **light cookie**, so the slide appears on the board. Each slide is turned into a square cookie with a black
  border (the spot cone is the circle inside the cookie). When on, the lens and an indicator LED glow and a
  subtle beam cone is drawn with the custom URP shader `Classroom/Projector Beam`
  (`Assets/Shaders/ProjectorBeam.shader`: additive, fades with distance from the lens and at edge-on sides,
  drifting dust noise). When off, the light, beam and glow are all disabled.
- **Monitor** (`MonitorController`): a screen quad on the display panel of the lecturer PC
  switches between `MonitorOff` (black, no emission) and `MonitorOn` (desktop wallpaper with emission),
  plus a dim light on the desk while on.

Setup: open `SampleScene` and run **Tools > Classroom > Setup Projector & Monitor**, then save the scene.
It builds everything under the `Projector & Monitor` object and writes generated assets to
`Assets/Materials/ProjectorMonitor/` and `Assets/Textures/Slides/Cookies/`. It can be undone and is safe to run again.
The imported model is not changed.

To change the slides, put PNG/JPG images in `Assets/Textures/Slides/` (shown in file-name order) and run
the menu again. The desktop wallpaper is `Assets/Textures/Monitor/DesktopWallpaper.png`.
