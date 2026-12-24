# Pixel Lab — Interactive Rasterization Algorithms Visualizer
**Course:** Computer Graphics (IT381) — FCI Minia University  
**Team Name:** Pixel Pioneers (`TEAM-CC29450B28294E07`)  
**Supervisor:** Dr. Mohamed Hossam Elmasry  

> **Note before exporting to PDF:** Capture 2–3 screenshots from running `PixelLab`, paste them in Section 3, fill in your actual GitHub repository link and each member's completed commits, then export to PDF (2–3 pages).

---

## 1. Project Idea & Objectives

**Team Members:**
- **Eshak Gerges Atya Saad** (81437698) — Team Leader
- **Anton Boles Mina Hilmy** (82892045) — Programming
- **Mousa Mary Ebeed Yousef** (82909215) — Graphics & Animation
- **Antonious Gamal Malak Kamel** (81439516) — Testing & Documentation

**Pixel Lab** is a 2D interactive graphics application built directly with **C#**, **OpenTK**, and **OpenGL 3.3 Core** (without any game engine). Its main goal is to connect the mathematical rasterization algorithms studied in the IT381 labs with real-time interactive OpenGL visualization.

The application splits the viewport into two interactive panels:
1. **Animated Space Scene (Left Panel):** A dynamic 2D solar system featuring elliptical orbits, planets moving at different speeds, a hierarchical moon, twinkling stars, a constellation, a comet trail, and a controllable spacecraft with thruster particles.
2. **Rasterization Algorithms Visualizer (Right Panel):** An interactive coordinate grid that executes **DDA**, **Bresenham**, **Composite Bresenham**, **Midpoint Circle**, and **Midpoint Ellipse** step by step so students can observe pixel selection, compare discrete pixels against the ideal mathematical line, and edit endpoints or radii directly with the mouse.

---

## 2. Implementation Details

### Architecture & Code Organization
The code is modularized into dedicated C# classes and external GLSL shaders loaded via relative paths:
- `Shaders/basic.vert` & `Shaders/basic.frag`: Vertex and Fragment Shaders applying `uProjection`, `uModel`, `uPointSize`, and interpolating per-vertex `aColor`.
- `Renderer.cs`: Loads/compiles GLSL shaders, configures VAO/VBO (stride = 6 floats: `X, Y, R, G, B, A`), and dispatches `GL.DrawArrays`.
- `Geometry.cs`: Reusable helpers for `Line`, `Triangle`, `Rect`, `GradientRect`, `Circle`, `GradientCircle`, `Ellipse`, `Ring`, and `EllipseRing`.
- `RasterAlgorithms.cs`: Original C# implementations of DDA, Bresenham, Composite Bresenham, Midpoint Circle (8-way symmetry), and Midpoint Ellipse (two-region 4-way symmetry).
- `SpaceScene.cs`: Renders the space scene with OpenGL scissor clipping, camera zoom, smooth Night/Twilight theme blending, hierarchical moon motion, and an alpha-blended thruster particle system.
- `AlgorithmPanel.cs`: Maps mouse clicks accurately between screen space and the logical raster grid (`GridToWorld` / `WorldToGrid`) and provides clickable selector tabs.
- `PixelLabWindow.cs`: Manages input, `deltaTime` updates, rendering, and the live status window title.

### Transformations & Animation
- **All 5 Geometric Transformations** are combined into `uModel` (`Scale(+Reflection) * Shear * Rotation * Translation`) and applied inside `basic.vert` on the GPU:
  - Translation (Arrow keys), Rotation (`A`/`D`), Scaling (`+`/`-`), Vertical Reflection (`R`), and Horizontal Shearing (`Q`/`E`).
- **Time-Based Animation:** All motion (3 orbital speeds, moon orbit, star flickering, sun pulse, particle lifetimes, smooth theme transition, and step-by-step pixel reveal) is driven by clamped `deltaTime`.

---

## 3. Results & Requirement Verification

**[Insert Screenshot 1: Full Pixel Lab window showing Space Scene + DDA/Bresenham Visualizer]**  
**[Insert Screenshot 2: Midpoint Circle or Midpoint Ellipse with Spacecraft Transformations & Twilight Theme]**

| Mandatory Requirement | Implementation Location |
| --- | --- |
| 4+ OpenGL Primitives | 5 used: `Points`, `Lines`, `LineStrip`, `LineLoop`, `Triangles` |
| Line, Circle & Ellipse functions | `Geometry.cs` (`Line`, `Circle`, `Ellipse`, `EllipseRing`) + `RasterAlgorithms.cs` |
| Vertex Colors & Shaders | `Shaders/basic.vert`, `Shaders/basic.frag` + gradient shapes in `Geometry.cs` & `SpaceScene.cs` |
| 4+ Transformations in Vertex Shader | All 5 (`Translation`, `Rotation`, `Scaling`, `Reflection`, `Shearing`) in `SpaceScene.BuildShipModelMatrix` |
| `deltaTime` Animation | `PixelLabWindow.OnUpdateFrame`, `SpaceScene.Update`, `AlgorithmPanel.AdvanceReveal` |
| 6+ Scene Objects (3+ speeds) | Sun, 3 planets (3 speeds), moon, stars, constellation, comet arc, spacecraft, particles |
| 3+ Keyboard/Mouse Controls | 15+ controls (keys `1–5`, arrows, `A/D`, `+/-`, `R`, `Q/E`, `Z/X`, `T`, `Space`, `P`, `H`, left/right click, wheel) |
| Modular C# Code & Comments | 8 well-structured source files + 2 GLSL shader files |
| 2+ Creative Additions | Step-by-step rasterizer with ideal line overlay + interactive mouse grid editing |
| Bonus Features | Thruster Particle System, Hierarchical Moon, Smooth Night/Twilight Mode, Camera Zoom, Mouse Picking |

---

## 4. Team Contributions & References

| Student Name | Role & Actual Contribution |
| --- | --- |
| Eshak Gerges Atya Saad | [Fill actual commits / modules completed] |
| Anton Boles Mina Hilmy | [Fill actual commits / modules completed] |
| Mousa Mary Ebeed Yousef | [Fill actual commits / modules completed] |
| Antonious Gamal Malak Kamel | [Fill actual commits / modules completed] |

**GitHub Repository:** `[Add GitHub repository URL here]`  
**Sources:**
- FCI Minia University — IT381 Computer Graphics Lab Materials (Labs 1–6).
- OpenTK 4 Official Learn Guide: https://opentk.net/learn/
