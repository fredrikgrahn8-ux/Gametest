# Batch 2, pull request 2: the generator library and the carbine's form — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a carbine recipe becomes a closed triangle mesh of six parts, placed where the frozen measures say, with
shape tests that catch holes, floating parts and a length that does not match.

**Architecture:**
- **A new project, `src/Gametest.Generators`,** with its tests in `tests/Gametest.Generators.Tests`.
  - It depends on `Gametest.Logic` for the recipe and the measures.
  - It has no engine types: a mesh is arrays of floats and ints.
- **Two sub-generators,** turning and extruding.
- **One grammar,** the carbine.
- **The client** does not use it yet. That is pull request 3.

**Tech Stack:** .NET 10, xunit. No new package.

**Spec:** `docs/superpowers/specs/2026-12-18-batch-2-roadmap.md`, pull request 2 and "What a carbine is, here".

## Global Constraints

- **Mesh units are metres,** in `float`. The measures are in mm, and are divided by 1000.
- **The axes are as in pull request 1:**
  - x runs forward along the bore, y up, and z to the carbine's right;
  - the origin is the rear face of the receiver on the bore axis.
- **`Mesh`:**
  - `public sealed record Mesh(float[] Positions, float[] Normals, int[] Indices)`;
  - three floats a vertex, three indices a triangle;
  - triangles wind counter-clockwise seen from outside. Godot's front face is clockwise, so the client (pull request 3) reverses each triangle at the boundary. The signed volume of a closed
    mesh is positive.
- **`Lathe.Turn(IReadOnlyList<(float X, float Radius)> profile, int segments)`** turns a profile about the x axis.
  - A radius of 0 at either end closes that end in a point.
  - Otherwise the end is closed with a flat cap.
  - A `boreRadius` overload makes a tube with an inner wall, closed by annular caps.
- **`Extrude.Prism(IReadOnlyList<(float X, float Y)> outline, float halfWidth)`** extrudes a simple polygon in the
  xy plane from z = −halfWidth to +halfWidth, with caps.
  - The polygon may come in either winding; the generator orders it.
  - Convex outlines only in this batch, so a cap can be a fan.
- **The parts of the carbine,** in mm, then turned into metres. R, H, S, B, M, h and d are as in pull request 1,
  and θ is the grip angle from vertical.

  | Part | Built by | Shape |
  |---|---|---|
  | receiver | prism | box x 0..R, y −H/2..+H/2, half-width 15 |
  | barrel | turned tube | x R..R+B, outer radius d/2, bore 0.4·d/2, 16 segments |
  | stock | prism | quad (−S, −H/2 − 50), (−S, +H/2), (0, +H/2), (0, −H/2), half-width 20 |
  | grip | prism | parallelogram 30 mm deep and 100 mm long, top edge on y = −H/2 centred on x = 0.25·R, leaning back by θ, half-width 14 |
  | magazine | prism | rectangle 70 deep and M long, top on y = −H/2, front edge at x = 0.85·R, half-width 12 |
  | sight | turned cylinder | radius 15, x 0.35·R..0.65·R, its axis at y = H/2 + h − 15 |
  | sight post | prism | 20 deep, from y = H/2 to the sight's underside, centred on x = 0.5·R, half-width 6 |

  The parts overlap where they meet. Nothing is welded: each part is its own closed mesh, and the carbine is their
  list.
- **`CarbineForm.Build(CarbineRecipe r)`** returns `IReadOnlyList<Part>`, where
  `public sealed record Part(string Name, Mesh Mesh)`. It also offers `Mesh Combined(IReadOnlyList<Part>)`, which
  joins the parts by offsetting their indices.
- **The shape tests** (`ShapeChecks`, in the library, so that pull request 3 can run them on every recipe):
  - `bool IsClosed(Mesh)`: every edge is used by exactly two triangles, once in each direction.
  - `double SignedVolume(Mesh)`.
  - `bool Touches(Mesh a, Mesh b, float tolerance)`: the bounding boxes overlap or meet, within the tolerance.
  - `(float Min, float Max) ExtentX(Mesh)`.
- **What the form must do:**
  - Every part `IsClosed`, with `SignedVolume > 0`.
  - Every part touches the receiver, within 0.5 mm, except the sight, which touches the sight post.
  - The combined x extent is −S..R+B, which equals the frozen overall length within 1 mm.
- **Coverage:** the new project's code is at least 80 % covered. Strict build.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **The bore wall** keeps both annular caps, and the tube stays closed.
- **A zero-radius end** of a lathe profile gives no degenerate triangles of zero area that break `IsClosed`'s edge
  count.
- **Winding:** a mirrored outline (clockwise) still gives positive volume.
- **The extremes:** the grip at 25°, the shortest and the longest carbine, and the thickest barrel all pass the shape
  tests.
- **Normals** point outward. On a turned surface they are the surface's own normals, not flat. On a prism's sides
  and caps they are flat.

---

### Task 1: The library, the sub-generators and the shape checks

**Files:**
- Create: `src/Gametest.Generators/Gametest.Generators.csproj` (net10.0, referencing `Gametest.Logic`),
  `Mesh.cs`, `Lathe.cs`, `Extrude.cs` and `ShapeChecks.cs`
- Create: `tests/Gametest.Generators.Tests/…`
- Modify: `Gametest.slnx`, adding both projects

- [ ] **Write the failing tests:**
  - a unit cube by prism: closed, volume 1 within 1e-5;
  - the same outline clockwise: volume still positive;
  - a cone (one end radius 0): closed, volume πr²h/3 within 1 % at 64 segments;
  - a tube with a bore: closed, volume π(R²−r²)L within 1 %;
  - `IsClosed` false for a cube with one triangle removed;
  - `Touches` true for two boxes meeting face to face, and false for boxes 1 mm apart at a tolerance of 0.5 mm.
- [ ] Implement, then run the strict build and the tests.
- [ ] Commit.

### Task 2: The carbine's grammar

**Files:**
- Create: `src/Gametest.Generators/CarbineForm.cs` and `Part.cs`
- Test: `tests/Gametest.Generators.Tests/CarbineFormTests.cs`

**Interfaces (consumes):**
- From Task 1: `Mesh`, `Lathe`, `Extrude` and `ShapeChecks`.
- From pull request 1: `CarbineRecipe`, `CarbineMeasures.Of` and `CarbineRecipeLine.Parse`.

- [ ] **Write the failing tests,** for every one of the roadmap's 20 recipes, held as a string as in pull request 1's
  test:
  - seven parts, by the names in the table;
  - each part closed, with positive volume;
  - the touches in Global Constraints;
  - the x extent equal to `CarbineMeasures.Of(r).OverallLengthMm` within 1 mm.

  Also: two recipes that differ only in the barrel length give equal meshes for every part except the barrel (the
  form follows the numbers, one slider one part).
- [ ] Implement, then run the strict build and the tests.
- [ ] Commit.

### Task 3: The pull request

- [ ] Push `batch2/pr2-form` and open a pull request into `batch2/pr1-recipe`.
- [ ] **Body:** a line "Nothing to play: …" (the first pictures come in pull request 3), what it does, and the rulings.
- [ ] Watch CI. At most 12 pushes.
