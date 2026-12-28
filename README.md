# Forced Arsenal · AK-47

[Русская инструкция](README.ru.md)

A single-player AK-47 prototype and shooting range for s&box. Open [forced_arsenal.sbproj](forced_arsenal.sbproj) in s&box Studio and press **Play** in `scenes/minimal.scene`. The editor shows the rifle up close. The range appears when you press Play.

![AK-47 on the shooting range](Range.png)

## Controls

| Input | Action |
| --- | --- |
| WASD, mouse | Move and look |
| Left click, hold right click | Fire, aim down sights |
| B | Switch between automatic and semi-automatic fire |
| R | Reload |
| T | Attach or remove the holographic sight |
| Shift + W | Sprint |
| 1 or X | Holster or draw |
| Alt | Lower or raise the rifle manually |
| C | Switch between first and third person |
| F | Refill reserve ammo |
| H | Toggle controls |

The rifle starts with 30 rounds loaded and 120 in reserve. The six targets reset automatically. Each takes one head hit or three torso hits to knock down.

The editable [rifle prefab](Assets/ak47.prefab) contains the geometry. The [C# components](Code) handle the range, weapon behavior, animation, HUD and sound. [Wall Ready](https://github.com/Hazardooo/sbox_wall_ready) is a separate Sandbox addon. This prototype runs locally without it.
