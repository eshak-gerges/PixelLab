# Pixel Lab — Interactive Rasterization Algorithms Visualizer (IT381)

An interactive 2D **C# / OpenTK / OpenGL 3.3 Core** application for **Computer Graphics (IT381)** by team **Pixel Pioneers**.

The window is divided into two synchronized interactive panels:
- **Left Panel (`SpaceScene`):** An animated 2D solar system with elliptical orbits, 3 planets moving at different speeds, a hierarchical orbiting moon, twinkling stars, constellation & comet trails, and a player-controlled spacecraft with glowing thruster particles and all 5 geometric transformations applied inside the Vertex Shader.
- **Right Panel (`AlgorithmPanel`):** A live step-by-step visualizer for the 5 course rasterization algorithms (**DDA**, **Bresenham**, **Composite Bresenham**, **Midpoint Circle**, and **Midpoint Ellipse**) with interactive mouse editing and clickable algorithm tabs.

---

## Requirements & Setup

- **.NET 8 SDK** (or newer)
- **OpenTK 4.9.4** (restored automatically from NuGet)
- Desktop GPU with **OpenGL 3.3 Core** support

### How to Run
```bash
cd PixelLab
dotnet run
```
Or open `PixelLab.csproj` in Visual Studio / Rider and press **Run**.
All shader files (`Shaders/basic.vert` and `Shaders/basic.frag`) are loaded via relative paths and automatically copied to the build output directory.

---

## Project Structure

| File | Responsibility |
| --- | --- |
| `Program.cs` | Entry point and OpenGL 3.3 Core window configuration |
| `Shaders/basic.vert` | Vertex Shader applying `uProjection`, `uModel`, `uPointSize`, and passing `vColor` |
| `Shaders/basic.frag` | Fragment Shader outputting interpolated Vertex Colors (`FragColor`) |
| `Renderer.cs` | Loads/compiles GLSL shaders, manages VAO/VBO, and executes `GL.DrawArrays` |
| `Geometry.cs` | Reusable 2D shape builders (`Line`, `Triangle`, `Rect`, `GradientRect`, `Circle`, `GradientCircle`, `Ellipse`, `Ring`, `EllipseRing`, `Polyline`) |
| `RasterAlgorithms.cs` | DDA, Bresenham, Composite Bresenham, Midpoint Circle, and Midpoint Ellipse implementations |
| `SpaceScene.cs` | Left-panel animated space scene, 5 shader transformations, hierarchical moon, thruster particle system, camera zoom, and theme transition |
| `AlgorithmPanel.cs` | Right-panel raster grid, unified world/grid mouse mapping, mouse picking, and step-by-step reveal |
| `PixelLabWindow.cs` | Main `GameWindow` loop (`OnLoad`, `OnResize`, `OnUpdateFrame`, `OnRenderFrame`, `OnMouseWheel`) and live status title bar |

---

## Controls

| Key / Mouse Action | Effect |
| --- | --- |
| `1` – `5` (or click top 5 bars) | Select algorithm: `1` DDA, `2` Bresenham, `3` Composite Bresenham, `4` Midpoint Circle, `5` Midpoint Ellipse |
| **Left Click** (right panel) | Move line **End** point, or set Circle radius / Ellipse `(Rx, Ry)` |
| **Right Click** (right panel) | Move line **Start** point (for algorithms `1`–`3`) |
| **Arrow Keys** | **Translate** spacecraft |
| `A` / `D` | **Rotate** spacecraft |
| `+` / `-` | **Scale** spacecraft |
| `R` | **Reflect** spacecraft vertically |
| `Q` / `E` | **Shear** spacecraft horizontally |
| **Mouse Wheel** or `Z` / `X` | **Camera Zoom** in/out on the space scene |
| `T` | Smooth **Night ↔ Twilight Day** theme transition |
| `Space` | Pause / Resume animation and raster reveal |
| `P` | Restart algorithm step-by-step reveal |
| `H` | Reset spacecraft transformations and camera zoom |
| `Esc` | Close application |

---

## Course Requirements & Bonus Features Covered

### Mandatory Requirements (10/10)
1. **OpenGL Primitives (5 types):** `Points`, `Lines`, `LineStrip`, `LineLoop`, `Triangles`.
2. **Line, Circle & Ellipse helpers:** Implemented in `Geometry.cs` and rasterized in `RasterAlgorithms.cs`.
3. **Vertex Colors & Shaders:** Separate GLSL files (`Shaders/basic.vert`, `Shaders/basic.frag`) with real per-vertex color gradients (sky, sun, planets, spacecraft wings, comet trail, progress bar).
4. **Geometric Transformations (All 5 in Vertex Shader):** Translation, Rotation, Scaling, Reflection, and Shearing combined in `uModel`.
5. **Time-based Animation:** All orbits, moon, star twinkle, particles, theme blend, and algorithm reveal use `deltaTime`.
6. **Interaction:** 15+ keyboard & mouse controls.
7. **Scene Objects:** 8+ distinct objects with 3 orbiting planets moving at different speeds + moon + controllable ship.
8. **Code Organization:** Modular C# classes with clear XML/inline comments and `.gitignore`.
9. **Original Additions:** Live step-by-step rasterization reveal with ideal-line comparison + interactive mouse editing for lines, circles, and ellipses.
10. **GitHub Collaboration:** Modular structure ready for clean per-member commits.

### Bonus Features
- **Particle System:** Dynamic glowing thruster sparks emitted behind the moving spacecraft with alpha blending.
- **Hierarchical Animation:** Moon orbiting Planet 2 while Planet 2 orbits the Sun.
- **Smooth Day/Night Theme Transition:** Press `T` to smoothly blend between Deep Space Night and Twilight Day.
- **Camera Zoom + Scissor Clipping:** Mouse wheel / `Z` / `X` zooms the space scene cleanly inside its panel.
- **Mouse Picking:** Clickable algorithm selector tabs and exact grid picking.

---

## Sources
- IT381 Computer Graphics Lab Handouts (DDA, Bresenham, Composite Bresenham, Midpoint Circle, Midpoint Ellipse) — FCI Minia University.
- OpenTK 4 Documentation: https://opentk.net/learn/
