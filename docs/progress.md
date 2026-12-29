# Progress — AR Floor Plan Visualizer

Last updated: 2026-12-25. Read alongside [PLAN.md](PLAN.md), which has the design, data contract and milestones.


## V26: Dark mode (2026-12-29)

- **Look.** `Appearance.IsDark` (Core) says which look the app has. `AppearanceKeeper` remembers the choice in Settings: Automatic (the device's),
  Light or Dark. `LumenAppearance.mm` reads the device's look and gives the same one to the clock, keyboard and system sheets.
- **Glass.** `GlassRecipe` has a slate tint for the dark look. Highlights on all dark glass are at 37.5% of the light ones, and what is selected
  is a smoky pill with white ink, as when standing inside a room.
- **Colours.** `DuskInk` turns whole pages as well as panels. `TilePaint` has the deep room tiles with bright icons.
- **Stage.** `SkyTone.Slate` stands in for the day, Sunlight's sky is turned down, and the model's board is grey. Pictures sent to be
  rendered are still taken in the light look.
- **Saved pictures** of plans are kept once for each look (`-dark`).
- **Virtual room.** It looks for surfaces while the view is still too (`StudioBuilder`), so a model can be placed without moving first.
- **Not verified on a device:** following the iPad's own setting, and the colour of the clock and keyboard.

## V25: The whole plan page in AR (2026-12-29)

- **One stage, one page.** AR no longer builds a model or screens of its own. `PlanStage` (`PlanStage.Room.cs`) sets its scenery, with the
  model, compass and sun path, on the placement spot and is seen through the AR camera. `PlanDetailScreen` (`.Room.cs`) lies over the camera
  view with the same tabs, chat, versions and renders. `ArExperience` only runs the session and moves the model; `ArHud` only finds the surface.
- **Layout.** `DetailLayout` has a `Card` shape for AR: tabs and Lumen at the foot, the tab's bar over them, and the panel folded to its header
  in the corner. A conversation takes the whole side, with the message box under it. A phone keeps its sheet, lowered to the header.
- **Touch.** Drag the model to move it, drag beside it to turn it, pinch and twist to resize and turn, double tap to reset, tap a room to open it.
- **Walk in** is the Renders tab's inside view. The eye has a Thumbstick switch: off puts the model around the viewer to walk on foot.
- **Glass.** The `ViewCopy` renderer feature keeps a half-size copy of the AR camera's picture for the glass to bend.
- **Pink stills on iPad.** `PlanStage.Develop` reads from a single-sample copy, as reading a multisampled film gave magenta on iOS.
- Removed `ModelGestures`, `ViewModeController` and `ArChat`.
- **Not verified on a device:** the pink fix, frame rate, the glass over a real camera feed, and touch in AR.

## V24: One way back, and calmer dark glass (2026-12-29)

- `UiKit.BackButton`: one round glass button for every page inside the panel (rooms, renders, Versions, Chats, choices),
  on the same line as the title. `UiKit.StepButtons` joins previous and next in one pill with up and down arrows.
- `GlassLook.Raised`: glass for buttons that stand on a panel.
- Edges of glass are half as bright over a dark picture (`GlassRecipe.ShineAt`), blue buttons included.
- `DuskInk` lightens dark coloured inks; the cards in Versions use the theme's card colour, so they darken too.

## V23: One layout for every tab (2026-12-28)

- **The plan's name** is in the pill with the back button, and tapping it opens its menu (versions, rename, undo, delete). A phone has it at the top of
  the sheet. The panel's title is the open tab, over a `FactStrip` of three facts. There is no "more" button.
- **Overview** has a `CoverPicture` behind its title: the latest render, or until there is one a warm portrait of the model (`PlanStage.Portray`).
- **One bar.** Everything at the foot of the picture is a `FootBar`: 60 tall, round ends, 34 above the edge.
- **Sunlight** lists rooms by now, later and earlier (`SunStyle.Time`), and picks its day from a menu. **Vastu** says where a place would be better.
- **Direction.** Eight buttons turn the ring, a handle shows that it turns, and `DoorArrow` marks the main door.
- **Renders** is one page. A photo fills the screen (`PhotoPrint` runs it on, mirrored and soft, behind the panel) under the same choices as before it.
  "Render again" sends the view that photo was made from. Compare pulls a line between the two. Quality never changes by itself, as it sets the price.

Checked: 239 EditMode tests, and every tab at iPad and iPhone size with a stand-in server. **Not yet tried:** a device, real touches, a real render.

## V22: A surface that terraforms, and a studio for the Editor (2026-12-28)

- **Finding a surface.** `SurfaceScan` and `Terraform.shader` replace the dots, outline and target. Hexagonal columns rise where a surface is known, roll
  like terrain, lie down into a landing pad where the model will stand, and are swept away in a ring when it is placed. Same on a device and in the Editor.
- **The garden studio.** `StudioBuilder` builds the room that XR Simulation shows in place of its grey test box. `VirtualRoom` carries its sun and the size
  of model that suits its table, and gives the simulated camera a sky, grading and smooth edges. It is left out of iOS builds with the simulation settings.
- **Mouse.** Drag turns the model, the wheel resizes it, a click moves it. Right-drag and W A S D move the simulated camera.
- **Labels** wait until the walls are up, and hide completely when close by.

Checked: 226 EditMode tests, and the whole flow in the Editor at iPad size with a scripted camera. **Not yet tried:** a device, a real mouse, a phone's shape.

## V21: Glass with something behind it (2026-12-28)

The plan page follows Apple's rules for Liquid Glass: controls are one layer of glass over a picture, never glass on glass. The home page is as it was.

- **The sky.** `StageSky` keeps a strip of colours from the sky to the ground. The stage's camera draws it behind the model, faded rooms blend into
  it, and the page lays the same sky under the floor plan and photos. `SkyTone` has the colours and `SunMood` moves them with the sun. Stills (covers,
  portraits, photos for rendering) keep their plain background.
- **Separate sheets.** Tabs, panel and message box each have their own glass, arranged by `DetailLayout`. On a phone the tabs are at the foot with a round
  Lumen button; the message box takes their place in a conversation. Beside the panel the model is seen from closer by, so it runs on under it.
- **One tone a screen.** Inside a room all of the page's glass is dark (`GlassBackdrop.IsDark`). `DuskInk` gives whatever is on a large sheet its
  colours for the dark, going by the theme's own.
- **The eye** is beside View in AR, and its card grows out of it.
- **Opening a plan.** `PageZoom` has the page grow out of what was tapped (`IPageSource`: a card, or the picture at the top) and shrink back into it,
  in step with `PageStack`. `PagePortal` draws the window, and stays as the page's backdrop. It opens at once and is filled when the plan has come. A
  drag from the left edge takes hold of the page. `FloorPlanBuilder.BuildAsync` builds the model a little in each frame, behind the still.
- **Fixed:** the panel was made before the picture it lies over, so it never got it and was plain white. Glass looks for its picture when it is
  built, so the picture has to come first.

## V20: One system for every component (2026-12-28)

Everything that floats is the same clear glass, and every part comes in one form. `UiKit` offers nothing else, so screens can't drift apart.

- **The glass** barely blurs what is behind it. It evens out its contrast and bends it more and more towards the edge. `GlassRecipe` has the
  numbers, opacity included (`Wash`). Over a dark picture small sheets turn smoky and what is written on them turns white (`GlassPanel.Dusk`,
  `GlassInk`); `GlassBackdrop` knows how bright the picture is by reading back a tiny copy now and then.
- **The plan page.** The live picture fills the screen and the details float over it on a panel, or on a sheet on a phone. `ClearView` widens the
  camera's view so that the model stays framed in the part that is clear. As the panel is see-through, `PanelDeck` fades out what others cover.
- **Menus, dialogs and messages** show the screen behind them, which `ScreenSnapshot` takes a still of just before they come up.
- **Parts:** `Corner` has three sizes (panel 32, card 20, tile 10) and anything to tap has round ends. `ButtonStyle` is primary or secondary, plain or
  glass, in two heights. `Segmented` is the only switch, tabs included. Lists are on a `ListCard`.
- **AR and the picture viewer** use smoky glass that is plainly see-through, as there is no picture of the camera's view to bend.

## V19: Glass and the home page (2026-12-27)

Controls that float over a picture are glass; anything to read stays on plain white.

- **One component.** `UI/Kit/GlassPanel` draws a sheet of glass, `GlassLook` says what it is for (control, bar, accent, field, tag, thumb, lens)
  and `GlassRecipe` holds the numbers, so the look of the whole app changes in one place. Builders ask for it with `UiKit.Glass`,
  `ButtonStyle.Glass`, `ButtonStyle.GlassAccent` or `Track.Glass`.
- **What is behind.** `GlassBackdrop` sits on the picture and keeps one softened copy with mip levels for all the glass over it. The live model is
  softened once a frame, a still once. Shape and look travel in the vertices, so sheets over one picture share a material (`Shaders/Ui/GlassPanel`).
- **Without a picture** behind it, glass is a nearly solid sheet with the same rim. The message box is one, as the list under it isn't a picture.
- **Home page.** `LibraryHero` shows the plan that changed last in warm sunlight (`PlanStage.Photograph` as a portrait, kept by `PortraitStore`). Cards are pictures with their name on a strip of glass. `WelcomePanel` greets someone without plans.

## V17: Photos (2026-12-26)

**Render** under the model makes a photorealistic picture of what the model shows. Nothing is rendered until the user taps the button.

- **Choosing a view.** *From above* is the page's own preview: turn, tilt and pinch freely. *Stand inside* is the AR walk mode's thumbstick and
  look pad on the plan's page (`AR/Walk/StageWalk`, `PlanStage.GoInside`), with the model at life size. What is in view is what is sent.
- **Styles:** as designed, Modern, Scandinavian, Japandi, Kerala, each by day or in the evening. The prompt
  (`backend/src/floorplan/photos/prompt.py`) names the room and its furniture. *Modern* redesigns the furniture, finishes and decor; the others
  may not move or add any. Walls, doors, windows and the camera always stay.
- **Your own touch:** up to 500 characters of the user's own wishes, which go before the style but not before the walls.
- **Cost:** `gpt-image-2.5-sunburst` at `low`, about $0.02 a photo by list prices. `OPENAI_IMAGE_MODEL` and `OPENAI_IMAGE_QUALITY` change it.
  *Best* in the app uses `high` (`OPENAI_IMAGE_BEST_QUALITY`), about $0.05.
  One photo per plan at a time, and a failed one is never retried by itself.
- **Server:** `photos/studio.py` works in the background; `photos/album.py` keeps each photo with the view it came from. A photo remembers the
  plan's version and is marked once the plan has changed.
- **App:** `UI/Photo/` (`PhotoView` holds the parts together) and `UI/Flow/PhotoFlow`. Sharing on iOS is `Plugins/iOS/LumenShare.mm`.
- **Known limits:** the image model can shift the framing a little and add small things. Sunlight in a photo is a mood, not a study.
- **Checked** in the Editor at iPad size against a stand-in painter, with 297 backend and 213 EditMode tests. **Not tested yet:** a real
  render from the app, what *Modern* and *Best* look like, the phone layout, buildings of several floors, Save, and anything on a device, including the share sheet.
- **Gotcha:** the scene is marked as changed soon after it is rebuilt. Open it again before running tests, or a save dialog blocks them.

## V16: a building that holds together (2026-12-26, in progress)

Target: `backend/samples/real/building_sheet.png`, two floors and a terrace. The drawing is the truth. The curved area by the first-floor
stairs is open to below; the store is at the level of the side lobby, four steps down.

- **Stairs** (`geometry/stairwells.py`): a stair cut by its plan takes the shape drawn on the floor above or below. Openings follow the stair, the
  inside of its turn in a staircase room, and headroom elsewhere. Steps have a sloping underside instead of being solid to the floor.
- **Floors agree** (`geometry/cohere.py`): outer walls are moved onto one line from floor to floor and share one thickness.
  `geometry/stairways.py` squares off slanted walls that cut through a stair (a misread door swing).
- **Slabs and roofs:** slabs reach the wall faces and lie under terraces too. `LevelGeometry.roofs` covers rooms with nothing above them.
- **Walker:** step height 0.22 m; at 0.32 m its head met the ceiling on stairs. Checked in Play mode with the walker's body, ground floor to terrace
  and back to the first floor.
- **Reading the sheet better.** Small drawings are enlarged to 1600 px. `details.py` reads sections, elevations and the schedule of openings together:
  door and window tags then give exact sizes. `review.py` shows the model its reading drawn over the drawing and takes corrections for up to
  2 rounds; a wall change needs ink under it. `crosscheck.py` adds doubts from the other floors, the schedule and the pipeline.
- **Pitched roofs** (`geometry/roofs.py`): one plane per eave, porch roofs on posts, clay tiles in Unity (`RoofTile`).
- **Cost:** a 3-drawing sheet takes about 11 calls (sheet, details, 3 floors, 2 x 3 checks), plus one per floor if furniture is drawn.
- **Score** (`uv run eval-building house_two_floors data/<id>`, hand trace in `eval/buildings/`), one run of gpt-6.2-sol: wall F1 0.99,
  room IoU 0.89, openings recall 1.00 and precision 0.99, stairs 2/2. Before: 0.95, 0.87, 0.44, 0.47, 1/2. The prompts were written with this
  sheet in view, so expect less on others. The app's `.env` still says `gpt-6-luna`, which hasn't been tried with this.
- **Known gaps:** the section's 3.09 + 0.13 m is read as 3.0 + 0.15. The lobby and store four steps down are flat (`steps_down` is in the
  contract but was not read, and has no geometry). A void away from a stair is ignored. A full wall stands between the dining room and the stair.
- **Next:** plinth and sunken lobby, balcony railing, arched windows, sunshades, then furniture.
- **Not tested yet:** on a device.

## V15: Sunlight (2026-12-25)

- The Sunlight button under the model lights the home by the real sun: drag through the day or play it, for today or any
  month. Rooms show when direct sun reaches them, and each has a page with June, December and its hours through the year.
- **Server:** `backend/src/floorplan/sun/`. `position.py` is NOAA's approximation, `windows.py` finds each window's
  direction and what of the home itself stands in its light, `report.py` puts the day together. No model calls.
  It needs the direction that Vastu also uses, and a city (India only, as all keep one time zone). The default is Bengaluru.
- **Routes:** `GET /plans/{id}/sunlight?on=`, `PUT /plans/{id}/city`, `GET /cities`. The app only moves along the path it is given.
- **App:** `UI/Sun/` (`SunView` holds the parts together), `UI/Flow/SunFlow`, `Runtime/Stage/SunPath`, `Surroundings.ShowDaylight`.
  `DirectionFlow` asks for the direction, for both Vastu and sunlight. The assistant has a `check_sunlight` tool.
- **How the light works:** only the real-time sun moves. The baked light is tinted, not baked again. An unseen lid per level
  (`FloorPlanModel.IsLidded`) keeps the sun out of rooms that are open from above, so it comes in through windows only.
- **Not counted:** other buildings, trees, and balconies or roofs that overhang a window.
- **Not tested yet:** frame rate on a device, and `check_sunlight` with the real model.

## V14: Vastu (2026-12-25)

- The Vastu button under the model checks the main door and rooms against Vastu. The direction is set once per plan,
  by pointing the device out of the main door or by turning a dial by hand, and is kept through every version.
- **Rules:** `backend/src/floorplan/vastu/rules.py`, one line per kind of room. Any direction not listed is acceptable.
  `report.py` finds the entrances, guesses the main door and main bedroom (both can be changed) and rates each place.
  It is all fixed rules: no model calls. A room within 8 degrees of a different verdict is flagged as a close call.
- **Routes:** `GET /plans/{id}/vastu`, `PUT /plans/{id}/orientation`. The bearing stored is that of the drawing's top.
- **App:** `UI/Vastu/` (panels, wheel, compass screen), `UI/Flow/VastuFlow`, `Runtime/Stage/CompassRing`,
  `Runtime/Sensors/CompassSensor`. The assistant has a `check_vastu` tool that sees its own unsaved changes.
- **Gotcha:** the Input System has no compass on iOS, so `Plugins/iOS/LumenCompass.mm` reads it from Core Location.
  Magnetic headings need no permission. In the Editor, set `CompassSensor.Simulated` to try the live screen.
- **Not tested yet:** the real compass on a device, and `check_vastu` with the real model.

## V13: Lumen, the assistant (2026-12-25)

"Edit with AI" was one instruction in a sheet. It is now a conversation about the plan, on its page and in AR.

- **Backend, `assistant/`:** `agent.py` runs the model with tools for up to 8 rounds; `tools.py` holds the tools, whose docstrings
  are the prompt; `workbench.py` is the copy of the plan they work on; `digest.py` describes the plan; `conversation.py` runs one answer
  per plan in the background. The app polls (0.35 s), so an answer survives leaving the page or the app.
- **Versions** (`versions.py`) replace the one-step `previous.json`. They form a tree: going back never loses anything.
  `changes.py` says what differs between two versions in plain words.
- **Chats:** a plan can have many, each in `chats/<id>.json` and each knowing only its own past, which keeps the model's context small.
  Its title is its first message. The single `chat.json` of the first build is moved in as the first chat when it is next read.
- **Placing furniture** by request uses the same solver as furnishing (`RoomSolver`), which can now work around standing pieces.
  `geometry/reshape.py` moves a wall with its doors, the walls that meet it and the furniture against it.
- **App, `UI/Chat/`:** `ChatView` is a log and a message box, used by the page and by `ArChat`. `Conversation` follows the server,
  `AssistantFlow` puts changed plans up, compares and changes versions. `EditSheet`, `WorkPill` and `/plans/{id}/edit` are gone.
- The sample plan is saved to the server the first time something is asked about it (`POST /plans`).

Checked: 205 backend and 182 EditMode tests, and in the Editor with a scripted model at iPad and iPhone sizes and in simulated AR.
The user has tried it with the real model, before there were several chats.

Gotchas:
- Only a change of walls may go through `prepare_floor`: cleaning a saved floor again can shift other rooms slightly.
- Plans with `derive_walls` true can't have a wall moved; the tool points the model to `redraw_floor`.
- An `AppScreen`'s `slidingPanel` must not be something `DetailLayout` resizes, or it springs back to its first position.

## V12: the plan page as a workspace (2026-12-25)

Checked in the Editor at iPad (both ways up) and iPhone sizes against a stand-in server, **not yet on a device**.

- **Layout.** `DetailLayout` puts the model beside, above or, on a phone, under a sheet of details. The picture is 3D, *Plan* or *Original*.
- **Picking a room**, in the model, the floor plan or the list, brings it forward everywhere. `PlanStage.RoomAt` finds the room under a tap,
  `RoomFocus` fades the rest (through `PlanLight.hlsl`), and `RoomPanel` shows its size, windows, doors and furniture (`RoomFacts`).
- **Model controls.** Turn, tilt, pinch, double-tap to reset; roof, furniture, labels and spread-out floors (`ModelToolbar`).
- **Edit with AI** works on the page as well as in AR. `POST /plans/{id}/undo` takes back the last edit, furnishing or removal; one step only.
- Covers are framed by `PlanStage.FramePreview`. After changing it, raise `CoverStore.Look` so that kept pictures are taken again.

## V11: Lumen, and a new home page (2026-12-25)

The app is now called **Lumen** (`Theme.AppName`, `PlayerSettings.productName`; the bundle id is unchanged). Checked in the Editor, **not yet on a
device**. 174 Unity tests and 182 backend tests pass.

- **Home page.** A grid of cards (`CardGrid`, 2 to 4 columns) under a bar that stays put. `LibraryLayout` fits the controls to a tablet or a phone.
  Pull down to refresh; the server is only mentioned when it is offline.
- **Covers.** `PlanStage.Photograph` takes a still of each model while the page is at rest; `CoverStore` keeps them on the device by plan and time of
  last change. The original drawing shows until then, or whenever *Drawing* is picked.
- **Card menu** (⋯ or press and hold): view in AR, rename, delete with a confirmation. `PopoverMenu` replaced the action sheet everywhere.
- **Opening a plan** grows its picture into the page (`PictureFlight`, in step with `PageStack`).
- **Backend.** New plans that would share a name are numbered; renaming no longer changes `updated_at`.

Gotchas:
- Run Unity tests with the scene saved: with unsaved changes a dialog opens and every CLI command times out until it is answered.
- Changing the product name moves the Editor's `PlayerPrefs`, so the server address has to be entered again.

## V10: visual and app polish (2026-12-25)

Plan and reasoning: [PLAN_POLISH.md](PLAN_POLISH.md). Checked in the Editor (XR Simulation and a stand-in server), **not yet on a device**.
126 Unity tests pass, and the shaders compile for iOS Metal.

- **Doors.** `WallTidier` merges walls that lie on top of each other as a plan is read, so saved plans are fixed too. Linings, architraves,
  thresholds, skirting and sills never share a plane with the wall. `DoorSet` swings doors open ahead of a walker; on a table they stand open.
- **Light.** `LightBake` (Burst) traces sky, sun bounce and lamp light through each level into a 3D texture, read by `Surface.shader`. There are two
  settings: *Dollhouse* (open top, even sky) and *Interior* (ceilings, daylight, lamps). About 0.1 s for a flat and 0.75 s for a three-floor
  building on the development PC, on worker threads.
- **Materials and models.** Scanned CC0 assets from Poly Haven and ambientCG, fetched by `tools/fetch_assets.py` into `Assets/FloorPlanViz/Scanned`.
  Scanned armchair, coffee table, bedside table, media unit, shelves, plants, pendant, vases and frames; the rest are still modelled in code.
- **Walkthrough.** Garden sky and lawn, sun aimed through the main room's windows, room reflections, SSAO, tone mapping and bloom.
  The AR camera feed is never graded. `FrameRateGuard` lowers the 3D resolution (to 65% at most) if frames run late on a device.
- **Generation.** `PlanStage` plays full screen while a plan is read: the photo lands on a blueprint grid, its walls rise as light (`PlanRelief`),
  then the finished model builds itself. Furnishing uses the same scene, and AI edits sweep the model in AR.
- **App.** Live 3D model on the plan page (drag to turn), iOS-style page slide with swipe back, `MomentumScroll`, sliding segmented control,
  traced floor plan, placeholders while loading.
- **Fixed on the way.** The placed model was lost if ARKit dropped its anchor; after an AI edit the app no longer knew the model was placed; a bad
  response to an edit removed the model on show.

Gotchas:
- `Shaders/PlanLight.hlsl` and `ModelEffects`/`PlanLight.cs` share constants and global names. Change them together.
- Renderer 1 in both URP assets is for life-size views; it differs from the default only in its contact shadow radius.
- Changing `ScannedImporter` makes Unity reimport every texture (a few minutes, once).

## v2: flexible plans and whole buildings (started 2026-11-19)

Plan: [PLAN_V2.md](PLAN_V2.md). Decisions: building input supports one sheet **and** a photo per floor;
the OpenCV wall refinement waits for the eval; single floor (V0–V5) ships before buildings (V6–V7).

**V0 eval harness: done.** `backend/src/floorplan/evaluation/` (reference format, metrics, overlays, report).
`uv run eval [cases] [--repeat N] [--model M] [--effort E] [--name RUN] [--rescore RUN]` writes
`backend/eval/runs/<run>/`. References are traced in pixels with one `metres_per_unit`; each case has a
`reference_overlay.png` for checking. Six floor cases in `backend/eval/cases/`:
- `two_bedroom` (synthetic, exact) and `ground_floor_imperial` (the user's ft-in plan, hand-traced);
- `indian_30x35` and `bungalow_2bhk` (Commons, traced from printed dimensions);
- `curved_stair_first_floor` (approximate: no dimensions, textured render, curved stair, angled bay);
- (`angled_sketch` was dropped on 2026-11-19: too low-resolution to trace reliably.)
`backend/eval/buildings/somerville_four_floors` is kept for V6. Sources and licences: `backend/eval/ATTRIBUTION.md`.

**Model comparison (2026-11-19, v1 pipeline, 2 runs per case, mean over 6 cases):**

| Model | Wall F1 | Room IoU | Types | Opening R | Opening err m |
|---|---|---|---|---|---|
| gpt-5.6-luna | 0.48 | 0.56 | 0.68 | 0.34 | 0.14 |
| gpt-6-luna | 0.58 | 0.56 | 0.65 | 0.41 | 0.09 |
| **gpt-6.2-sol** | **0.71** | **0.73** | 0.74 | **0.82** | **0.05** |

The default is now **gpt-6.2-sol** (20x Luna's token price, still cents per plan). On the real ground floor it
reaches wall F1 0.93 and opening recall 0.88 (gpt-5.6-luna: 0.36 / 0.05). Every model still fails the angled and
curved cases (wall F1 ≤ 0.23) and finds no stairs: those are v1 pipeline limits (global x/y snapping, no
stair type), which V1–V4 address. Runs: `eval/runs/cmp-*`.

**V1 contract v2: done (2026-11-19).**
- Backend: `FloorSpec` (rooms with an `outdoor` flag, extra walls with a kind, openings incl. `sliding_door` and
  `opening`, stairs with flights/landings, columns) inside a `BuildingSpec` of levels; geometry is
  `BuildingGeometry` → `LevelGeometry[]`, all levels in one world frame. New room types: toilet, staircase, porch,
  terrace, store, garage.
- Outdoor rooms get no walls, so porches and sit-outs stay open; extra walls (stubs, low walls, parapets) are
  built with their own height and thickness. Stairs and columns are extracted and stored but not yet built (V4).
- Edits take a `level` (default 0). Old saved records and v1 spec files are upgraded on read (`legacy.py`). The
  sample spec and the Unity sample JSON are in the new format. Library counts and area exclude outdoor rooms.
- Unity: `BuildingGeometry`/`LevelGeometry` data, one child per level at its elevation, roof on the top level, label
  groups per level; the spec is kept as an opaque object and sent back unchanged for edits; new enum values are
  appended (materials store them as ints) and borrow an older type's material and style.
- Verified: 42 backend tests, 13 Unity EditMode tests, clean compile; a live gpt-6.2-sol parse of the real ground
  floor (13 rooms incl. 2 outdoor, 31 openings, 1 stair, 3 columns) rendered correctly in `PlanDebug`.
- Still v1 behaviour: walls come from room edges, so open-plan boundaries (dining hall / stair hall) still get
  walls. That is V2.

**V2 wall graph: done (2026-11-19).**
- `geometry/orient.py`: dominant wall directions from a length-weighted angle histogram (near-axis peaks squared
  to 0/90°, near-perpendicular pairs squared to each other); every room edge and wall is fitted onto a shared line.
  `normalize` rebuilds room corners as intersections of consecutive edge lines, so angled walls keep their angle
  (the old global x/y clustering forced everything onto the axes) and shared angled edges coincide exactly.
- `geometry/wallgraph.py`: loose walls are joined to the graph (duplicates of existing walls dropped, nearby
  endpoints merged, dangling ends extended or trimmed onto the wall they almost touch); used for extra walls now,
  for every wall from V3.
- `geometry/regions.py` (rooms as faces of the wall graph, label assignment, open-plan faces with several labels,
  fallbacks, exterior sides) and `geometry/scale.py` (ft-in / m / cm / mm parsing, bare-number unit guess, median
  scale with outlier report) are built and tested, and get wired in with the V3 prompt.
- `derive_walls` now groups edges onto lines by tolerance, not by exact rounded keys.
- Eval runs now save the model's raw answers (`runs/<run>/raw/`); `uv run eval --rebuild <run>` reruns them through
  the current geometry for free.
- 72 backend tests pass.

Eval (`v2-sol`, gpt-6.2-sol, 2 runs, mean over 6 cases) vs V1 (`v1-contract-sol`): wall F1 0.73 → **0.78**,
room IoU 0.76 → 0.76, opening recall 0.82 → **0.91**, opening position error 0.07 → **0.04 m**. Ground floor wall
F1 0.61 → 0.96 (its V1 dip was a 4% scale miss in one run, so part of this is run-to-run variance). The angled
sketch scores 0.16 even though its wings are now correctly angled: the coarse reference is the limit there.

**V3 floor extraction: done (2026-11-19).**
- The model now returns `FloorExtraction` in image pixels (`extraction.py`): wall centre lines with kinds,
  openings on wall ids, room label points (outlines traced only for outdoor and open-plan rooms), printed room
  sizes, dimension lines, stairs and columns. `to_floor` converts it to a metric `FloorSpec` (`derive_walls=False`).
- Scale order: dimension lines, then printed room sizes against the faces the walls enclose, then the model's
  own estimate, then door widths (0.9 m).
- `geometry/layout.py`: walls joined into a graph, collinear pieces bridged across doorways, rooms found as the
  graph's faces; open-plan faces shared out along the traced outlines, the rest by nearest label. Self-touching
  outlines are repaired.
- Exterior/interior is decided by which side of a wall has indoor rooms (`regions.wall_sides`).
- 89 backend tests pass.

Eval (gpt-6.2-sol): ground floor wall F1 0.99, indian_30x35 1.00, two_bedroom 1.00, bungalow 0.99 (room IoU 0.92,
opening recall 1.00). The curved-stair case was dropped from the set (its reference was too approximate).

**V4-V8 (2026-11-19).**
- V4 stairs (`geometry/stairs.py`): risers spread over the flights to the next floor (straight, dog-leg/U with
  landings, curved via an arc), railings on the sides with no wall, wells cut out of the upper floor's rooms
  and slab. An `up` stair pairs with the overlapping `down` stair above; a lone `down` stair is a well. A stair
  with too few risers for the rise (cut by the drawing) keeps 17 cm risers; 5 risers or fewer are only marked.
  Columns and floor slabs are in the geometry too.
- V5 Unity: triangulation with holes, step/landing prisms, balusters and handrails, columns, slab undersides;
  `FloorPlanModel.VisibleUpTo`, `Exploded`, `RoomCentre(level)`. Checked in `PlanDebug` with a two-storey test
  building made from the bungalow (stairs, well, slab).
- V6 buildings: `sheet.py` (drawing boxes, rotation, crops from the full-resolution upload), `building.py`
  (floors read in parallel, stacked with `geometry/align`, terrace walls become parapets), background jobs
  (`POST /jobs`, `GET /jobs/{id}`) with real stages; `try-plan --sheet` and multi-photo CLI.
- V7 app: "New plan" opens an action sheet (single floor / building on one sheet / photo per floor, multi-select),
  parses run as jobs with live stages, plan detail has a level segmented control (outline, stats and rooms per
  level, stairs and columns drawn), the AR HUD has a vertical level picker (hides the levels above) and an
  Explode toggle, walkthrough stands on the chosen level, edits go to the chosen level, library rows say
  "3 floors".
- Tests: 117 backend, 18 Unity EditMode.
- Eval, rebuilt from saved Sol answers (no new model calls): wall F1 ground 0.99, indian 1.00, two_bedroom 1.00,
  bungalow 0.99; stair recall 0.75 / 1.00 / - / 1.00.
- Sheet sanity check on gpt-6-luna: the example sheet gives Ground, First and Terrace levels at 0 / 3.15 / 6.3 m,
  rotated crops correct, curved stair found. Luna's geometry is rough and the sample sheet is only 793 x 1128 px;
  the first floor's alignment fell back to centring (37% wall match). A Sol run on a full-resolution sheet is the
  real test.
- Not done (V8): iPad run of both example plans, hip roofs (the extraction has no roof data yet), per-floor
  checklist in the progress card (it shows the live stage text instead), 90/180 degree alignment between crops.

**Floor alignment fixes (2026-11-19, untested live).** A saved 3-floor building showed floors 3-4% apart in size
(each floor had its own scale) and the terrace 2 m / 5 m off (only its stair headroom counted as exterior walls).
- `geometry/align.py` rewritten: matches the whole outline (parapets included), all walls and the stairs;
  coarse grid over every overlapping shift, then refined; scored at 0.2 / 0.08 / 0.03 m so it peaks on coincidence;
  tries quarter turns (taken only if clearly better); fits scale 0.92-1.08 between photos.
- Sheet floors share one scale pooled from every floor's dimensions (falling back to room sizes), converted
  through each crop's resize factor; a floor whose own dimensions disagree by >15% keeps its own.
- Building answers are saved with the plan (`answers.json`); `uv run try-plan data/<id>` rebuilds for free.
  Buildings parsed before this change have no answers file.

## V9 furniture (2026-12-25)

Plan: [PLAN_FURNITURE.md](PLAN_FURNITURE.md). **No live model call has been made for any of this yet.**

- Backend `furniture/`: `catalog` (real sizes), `extract` (pixel fixtures to metres), `fit` (square up, hold to size, flush to
  the wall, keep inside the room), `arrange` (heights, rooms, dining chairs), `shell` + `furnish` (room description and
  placement solver). The fixture pass runs beside the wall pass, so **each floor now costs a second vision call**. If it
  fails, the plan is kept with a warning.
- **Scale from furniture:** with no printed sizes, the usual depth of beds, counters, sofas etc. (at least 3 pieces) sets
  the scale, ahead of the model's own guess.
- Unity `Core/Geometry/Furniture/`: a procedural recipe per type, merged into one mesh per material per level. Sinks are
  cut into their counters. `FurnitureAssets` makes the materials (weave, rug, wood grain).
- App: Furniture toggle in AR; "Furnish empty rooms" / "Remove suggested furniture" on saved plans; furniture in the 2D
  plan (suggested pieces dashed). The walkthrough starts clear of furniture and looks across the room. The bundled
  sample is furnished.
- Different from the plan: chairs are placed by the backend, so they avoid walls; Undo is `DELETE /plans/{id}/suggestions`;
  pieces use up to about 6,000 triangles instead of 300, for rounded edges and cushions (sample flat: 51k in total,
  13 furniture meshes). **Frame rate on the iPhone 12 and iPad is not checked.**
- Also fixed: editing a plan with an unnamed room could be rejected with "Duplicate room ids: u1".
- Checked with a hand-traced furnished plan, a hand-written layout for the sample, and the app in the Editor against a
  stub server.
- Next: a live run on `samples/aiai/3bed_garage.png` and one auto-furnish (ask first, it costs money), then the device check.

## Where things stand

| Milestone | State |
|---|---|
| M0 Repo hygiene | Done. Template leftovers removed. User is setting up git. |
| M1 Backend | Done. Tested with the real LLM (results below). |
| M2 Unity packages + core geometry | Done |
| M3 Desktop debug scene | Done |
| M4 AR placement (XR Simulation) | Done |
| M5 App flow (home → preview → AR) | Done |
| M6 iOS device build | **Done.** Runs on the iPad Air M2 (2026-11-19). On-device AR flow still to be exercised |
| M7 Natural-language edits + walkthrough | Code done; edits not yet tried with a real key inside the app |
| M8 Polish | **Done** (2026-11-19): iOS-style UI, plan history, materials and lighting. Needs a device check |

## First thing to do next session

1. ~~Restart the Editor~~ and ~~export~~: done. `unity-project/floor-plan-viz/Builds/iOS` holds the Xcode
   project (1.4 GB, with the camera, photo library and local network entries in Info.plist).
2. Copy `Builds/iOS` to the Mac (zip it, or re-export there) and follow PLAN.md §6.8: open
   `Unity-iPhone.xcodeproj`, sign with a free Apple ID, enable Developer Mode on the device, trust the
   developer profile.
3. Optional: load the LLM output (`backend/out/llm/two_bedroom.json`) into the `PlanDebug` scene to see it in 3D.
4. Try **real floor plan photos/scans**. So far only the clean synthetic sample has been tested.

## Real LLM test (2026-11-19)

Model `gpt-5.6-luna`, input `backend/samples/two_bedroom.png`, a synthetic drawing generated from
`two_bedroom.spec.json`, so the correct answer is known. Command: `uv run try-plan samples/two_bedroom.png --out out/llm`.

- **38 s** per call.
- **Scale:** correct, taken from the "10.0 m" width label and the room dimension text.
- **Rooms: 7/7 with exact coordinates**, correct types. Names are kept in capitals as printed ("LIVING ROOM").
- **Openings: 13/13 found**, each on the correct wall with the correct room pair, and no pipeline warnings.
- **Weak spot:** door/window positions and widths are off by 0.25–0.4 m in places. For example, the entrance
  door is at y 2.75 instead of 2.5, the living room window is 1.6 m wide instead of 1.8, and the bathroom
  window is 0.9 m instead of 0.6.
- Outputs: `backend/out/llm/two_bedroom.json` and `two_bedroom.png` (side-by-side input/reconstruction).

## What has been verified

- **Backend:** 28 pytest tests pass (geometry, service retry, API with a fake model). Ruff is clean.
- **Unity:** 11 EditMode tests pass (wall slicer, triangulator, JSON round trip). All assemblies compile
  with 0 warnings.
- **`PlanDebug` scene** renders the sample: walls, door/window openings, floors coloured by room type, labels.
- **XR Simulation in Play mode:** home → *Try sample plan* → preview (2D outline) → *View in AR* → plane
  found → tap-to-place (0.6 m tabletop) → roof/labels toggles → walkthrough at 1:1, standing in the
  largest room, at floor height.
- **Network path:** with the backend running and a dummy key, an in-app edit request reached `/plans/edit`.
  The snake_case spec passed validation, and OpenAI's 401 came back as a 502 whose message appeared in the AR hint.

## M8 polish (2026-11-19)

- **Plan history.** The backend saves every parsed plan in `backend/data/<id>/` (record JSON, image, thumbnail).
  New endpoints: list, get, rename, delete, edit by id, and thumbnail/image. See `backend/README.md`. The sample
  plan stays local and uses the stateless `/plans/edit`.
- **UI rebuilt in an iOS style.** Inter font (4 weights) and Material Icons Round, generated rounded sprites, iOS system
  colours (`UI/Theme.cs`). `DensityScaler` sizes the UI in iOS points per device, so the iPad no longer looks
  oversized, and `ResponsivePadding` caps content at 680 pt on wide screens. Pages: Library (start card, connection
  badge, recent plans with thumbnails), Plan detail (2D plan, stat tiles, room list, notes, sticky "View in AR"), AR HUD
  (glass close button, title and hint pills, Place button, five-item glass toolbar). Overlays: edit sheet with
  suggestions, server settings sheet, action sheet (Rename / Delete), rename alert, progress card with stages, toast.
  Screens fade or slide in; buttons shrink slightly when pressed; sheets move up above the keyboard.
- **Model look.** Procedural textures (`Editor/Assets/Procedural.cs`): oak/ash planks, three tile sizes, deck,
  plaster, concrete. Walls have dark section-cut caps, windows have glass and frames, doors have frames, and the model
  sits on a white base board. A transparent **shadow catcher** (`Shaders/ShadowCatcher.shader`) shows the model's shadow
  on the real surface. Room labels are rounded white cards in title case, lowered to 2.3 m in walkthrough.
- **Lighting.** A warm sun with soft shadows, trilight ambient, and `LightEstimator`, which follows ARKit's ambient
  intensity and colour temperature. URP: MSAA 4x, render scale 1, 2048 shadow map, 2 cascades over 20 m, soft
  shadows, transparent objects receive shadows (the Mobile renderer had this off).
- **AR flow.** A placement reticle follows the screen centre; "Place model" places at the reticle, or tap a spot. The
  model pops in with an ease-out-back animation. Tap-to-move is disabled in walkthrough. Planes found after placement
  stay hidden. The AR session only runs while the AR view is open, and the screen doesn't sleep during AR.

Verified in the Editor (XR Simulation, backend running): library, detail, rename (saved on the server), action sheet,
settings sheet, placement with the reticle, roof/labels/walk toggles, edit sheet, progress card and error toast.
**Not yet verified on a device**: keyboard avoidance, iPad/iPhone point scaling, light estimation, real edits.

## Known issues / open items

- **Mac build steps** (full guide for Claude Code on the Mac: [MAC_BUILD.md](MAC_BUILD.md)): after copying the Windows export to the Mac, run
  `xattr -dr com.apple.quarantine . && chmod -R +x Il2CppOutputProject/IL2CPP && find . -name "*.sh" -exec chmod +x {} +`
  in `Builds/iOS`, or UnityFramework fails with `PhaseScriptExecution`. Decline Xcode's
  "Update to recommended settings" prompt. The device must be plugged in once before the free
  Personal Team can create a profile.
- **Edits with a real key** haven't been tried in the app (only via the dummy-key error path).
- **Real-world plans untested.** Expect worse results on photos, hand-drawn plans or plans without dimension text.
- In the Editor, the app's server URL was set to `http://127.0.0.1:8000` in PlayerPrefs during testing. On
  the device, type the laptop's LAN IP on the home screen.
- Ideas not done: voice input, image-tracked mode, AR environment probes for glass reflections.
- When setting up git: ignore `unity-project/floor-plan-viz/Builds/`, `Library/`, `Temp/`, `Logs/`,
  `UserSettings/`. `backend/.env` and `backend/out/` are already in `backend/.gitignore`.

## Decisions made

- **iOS only** (no Android device): iPhone 12 and iPad Air M2. Neither has LiDAR, so only human occlusion is used.
  The Mac is only used for Xcode signing.
- **Pure-LLM parsing** with the OpenAI Responses API and structured output (`responses.parse(text_format=PlanSpec)`),
  model `gpt-5.6-luna` (switched to `gpt-6.2-sol` on 2026-11-19 after the eval).
- The LLM outputs **rooms and openings only**; walls are derived in code. Points are `{x, y}` objects.
- **One repair retry** with validation feedback, then a 502.
- Image input via **NativeGallery 1.9.5** (git package) plus a bundled sample plan.
- Bundle id `com.thecubestar.floorplanviz`. Existing Unity packages are kept.
- Clean, modular code with minimal comments (the user's standing preference).

## How to run

```
# backend (needs backend/.env with OPENAI_API_KEY)
cd backend
uv run uvicorn floorplan.main:app --host 0.0.0.0 --port 8000
uv run try-plan samples/two_bedroom.png          # through the LLM
uv run try-plan samples/two_bedroom.spec.json    # geometry only, no LLM
uv run pytest
```

Unity editor menu **Floor Plan Viz**:
- *Configure iOS*: Player settings, ARKit/Simulation loaders, URP AR background feature
- *Build Assets*: textures, materials, palette, label/plane/reticle prefabs, API settings. Generated textures and
  fonts are kept once created; delete the PNG or `* SDF.asset` to regenerate it.
- *Configure Rendering*: URP quality, transparent shadows, colour temperature, visible status bar
- *Rebuild Scenes*: runs the two items above, then regenerates `Main` and `PlanDebug`. Scenes are generated, so edit
  `Editor/Ui/*Builder.cs` and `SceneBuilder`, not the scenes.
- *Build iOS Xcode Project*: writes `Builds/iOS`

## Gotchas learned (Unity CLI / Editor automation)

- **Play mode stalls when the Editor is unfocused** (`Time.frameCount` stays at 1). Run
  `UnityEngine.Application.runInBackground = true;` via eval after entering Play mode.
- Portrait test captures: `UnityEditor.PlayModeWindow.SetCustomRenderingResolution(780, 1688, "iPhone")`.
- TMP text with Ellipsis overflow renders **nothing** if its box is even slightly shorter than one line. `UiKit.Label`
  gives non-wrapping labels a one-line minimum height for this reason.
- A sliced `Image` reports its sprite borders as its preferred size, which inflates layouts. Backgrounds use `ShapeImage`.
- Avoid `using static UiKit` names that clash with Unity types (`Rect`, `Text`, `Button`, `Input`); hence `Node`, `Label`,
  `TextButton`, `TextField`.

- **Auto-tick:** run `unity command editor set_auto_tick --enabled true --persist true` once (already
  done, persisted). Without it the unfocused Editor stops ticking and every command times out.
- Use `unity command script eval --code '<C#>' --result-only --caller plugin --skill unity-cli --timeout N`.
  Passing the code as a bare positional argument hangs.
- After package adds, recompiles or Play mode changes, the Pipeline server briefly returns
  `PIPELINE_UNREACHABLE` / "Invalid response format". Run `unity status --until-ready` and retry.
- `unity recompile` returning `up_to_date` can mean "already compiled". Check `Library/ScriptAssemblies`
  timestamps, or read errors with `unity command console get --level error`.
- Tests: `unity command test run --mode EditMode --filter FloorPlanViz` (`unity test` refuses while the Editor is open).
- Screenshots: `unity command capture game_view --output-path <png>`. The Game view is landscape, so a portrait
  capture is squished; judge layout from the maths, not the pixels.
- **XR Simulation finds planes only while the simulated camera moves.** In automation, rotate the
  `SimulationCamera` GameObject (e.g. pitch 45°, sweep the yaw), then aim down (`Euler(70, 200, 0)`) and call
  `PlacementController.TryPlace` via reflection with the plane centre's screen point.
- `FindAnyObjectByType` skips inactive objects (the model is inactive until placed). Pass `FindObjectsInactive.Include`.
- Avoid `\"` inside eval code in bash single quotes; it breaks compilation.
- URP needs `ARBackgroundRendererFeature` on the renderer, or the camera feed isn't drawn (now automated).
- The "XR Origin (Mobile AR)" menu item already creates an AR Session. Don't add a second one.
- Custom `MaskableGraphic` subclasses need `[RequireComponent(typeof(CanvasRenderer))]` here.
- Install new Unity modules with the Editor closed, or restart it afterwards.
