# TR.Export

Civil 3D 2026 add-in that synchronizes drawing entities with an ArcGIS feature service. All entities are exported
as polylines to the lines layer; points and polygons are out of scope for now (the code supports them, see below).

## Projects

| Project | Target | Role |
|---|---|---|
| `TR.Export.Addin` | net10.0-windows | AutoCAD UI: commands, selection, Esc cancellation, settings, DI composition root. |
| `TR.Export.Db` | net10.0-windows | Headless database layer: entity filter, geometry conversion, projection, feature model building. Database APIs only (`acdbmgd`, `AeccDbMgd`, `AecBaseMgd`), no `accoremgd`. |
| `TR.Export.ArcGis` | net10.0 | ArcGIS REST client and synchronization. **No AutoCAD references**, so it is unit-testable. |
| `TR.Export.ArcGis.Tests` | net10.0 | xUnit v3 tests for `TR.Export.ArcGis`. |
| `TR.Export.API` | net10.0 | The add-in's API for other clients (e.g. Symetri AI tools): interfaces and result types only, no AutoCAD references. Built on `Symetri.Contracts.Desktop.ProductApi` (Symetri feed). |

**API:** `TR.Export.API` follows the Symetri AutoCAD SDK example. The add-in implements `ITRExportApi`
(`Api/TRExportApi.cs`) and hands it out through its single, stateless `ISymetriApiFactory` (`Api/TRExportApiFactory.cs`),
which the AI tooling finds by reflection in the loaded add-in assembly. All operations run through the same
`ExportRunner` as the commands (Esc cancels) and return a `SyncReport`: counts plus `FailedHandles`.

| Operation | Like | What it does |
|---|---|---|
| `ExportSelection()` | `TREXPORT` with a selection | Exports the current selection (pickfirst); Failed when nothing is selected. Never deletes. |
| `ExportAll()` | `TREXPORT` All | Exports all of model space and deletes records of entities no longer in the drawing. Destructive. |
| `DeleteAllExport()` | `TREXPORTDELETE` | Deletes every record of the drawing from the feature service. Destructive. |
| `SelectEntities(numEntities)` | — | Replaces the selection with up to `numEntities` random lightweight polylines from model space (Empty when there are none). |

`ExportAll` is a separate operation rather than a flag on `ExportSelection`, so the AI tooling can mark it
destructive and the selection export stays non-destructive. Call the operations on AutoCAD's main thread.

**API on or off:** the `TRExportApi` build property (in `Directory.Build.props`) decides whether the add-in
references `TR.Export.API` and compiles its `Api` folder. On master it is off: `TR.Export.API` is not built
(`<Build Project="false" />` in the solution), and the add-in builds and runs without it, with no Symetri package.
The `Wrpr` branch turns it on with a `TRExport.Api.props` file next to `Directory.Build.props`.

**AI tools:** the Symetri AI tool wrapper for this API (`TRExport.AITools`) is kept on the `Wrpr` branch, not here.

Dependencies: Addin → Db → ArcGis. Interfaces live in each project's `Contracts` folder; implementations are internal
and registered by `AddTRExportDb()` / `AddTRExportArcGis()`.

## Build and load

- **.NET 10, not .NET 8:** Civil 3D 2026 (build 25.1.179) runs on .NET 10, and its assemblies reference
  System.Runtime 10.
- **AutoCAD path:** `Directory.Build.props` sets `AcadDir` (default `C:\Program Files\Autodesk\AutoCAD 2026\`).
  AutoCAD assemblies are referenced with `Private=false`.
- **Loading (like Revit add-ins):** a Debug build of the add-in registers it for demand loading under
  `HKCU\Software\Autodesk\AutoCAD\R25.1\ACAD-9100:409\Applications\TRExportAddin`, pointing at `bin\Debug`.
  It loads when AutoCAD starts. Build with `/p:RegisterAddin=false` to skip this; the `UnregisterAddin` target
  removes the key.
- **Locked DLL:** close Civil 3D before rebuilding; a running session locks the add-in DLL.
- **Tests:** `global.json` selects the Microsoft.Testing.Platform runner (required for xUnit v3 with `dotnet test`
  on the .NET 10 SDK).

## Settings

`TR.Export.Addin/appsettings.json`, read from the add-in's folder:

| Key | Meaning |
|---|---|
| `FeatureService:ServiceUrl` | Feature service URL (`…/FeatureServer`). |
| `FeatureService:LinesLayerName` | Layer for polyline features (`Design Lines`). **Required.** |
| `FeatureService:PointsLayerName` | Layer for point features. Optional; empty = layer not used. Empty for now (out of scope). |
| `FeatureService:PolygonsLayerName` | Layer for polygon features. Optional; empty = layer not used. Empty for now (out of scope). |
| `FeatureService:DefaultMaxRecordCount` | Page and batch size when the layer reports no `maxRecordCount`. |
| `FeatureService:RollbackOnFailure` | Passed to `applyEdits`. **`false`**, so one rejected entity does not reject its whole batch (see failed entities below). |

The settings are validated on first use; invalid settings give a message naming the file. **No secrets in this
file.** Authentication is prepared (`IAccessTokenProvider`, sent as `X-Esri-Authorization: Bearer …`) but off:
requests are anonymous until a token provider is registered.

## Commands

| Command | What it does |
|---|---|
| `TREXPORT` | Uses the current selection (pickfirst). Without one, it asks `Export [Select/All] <Select>:`. Select uses a selection filter for the exportable types. All takes every exportable entity in **model space**. |
| `TREXPORTDELETE` | Deletes every record of this drawing (`origin` = drawing file name) from all configured layers, after `Delete all records of … [Yes/No] <No>:`. The drawing is not changed. Script use: `(command "TREXPORTDELETE" "Yes")`. |
| `TRTEST` | Synchronizes the entity with handle `90a61` (development aid). |
| `TREXPORTINFO` | Shows a short drawing summary. |

**Esc** cancels through a `CancellationToken`. Batches already sent to the service stay applied.

## Synchronization

The export is a synchronization; the layers end up matching the drawing.

- **Routing by geometry type:** a polyline goes to the lines layer, a polygon to the polygons layer, a point to the
  points layer. Only configured layers are read and written. A feature whose layer is not configured fails the run
  before any request. Today every feature is a polyline, so only the lines layer is used.
- All configured layers must use the same spatial reference; otherwise the run fails with a message.

1. **Preconditions:** the drawing must be saved (the file name is part of the ids), and it must have a Civil 3D
   coordinate system. Otherwise the run fails before anything is sent.
2. **Read all, then compare, then write.** All configured layers' records of this drawing (`origin = '<drawing file name>'`) are read
   first, paged by `maxRecordCount`, attributes only. Reading before writing avoids offset paging skipping records
   that are deleted between pages, and a cancel or error while reading changes nothing.
3. **Compare** by `uid`, per layer:
   - not in the layer → add;
   - different `content_hash` → update;
   - same hash → unchanged.
4. **Deletes:**
   - All deletes records whose entity is gone, and duplicate uids.
   - A selection run deletes only the old record of an entity that **moved to another layer** (only possible once
     polygons or points are enabled). It's counted as 1 deleted + 1 added.
5. **Write** with `applyEdits` per layer, in batches of the layer's `maxRecordCount`.

The result message gives the added / updated / unchanged / deleted counts, plus the number of selected entities
that were skipped because their type is not exportable.

**Only this drawing's records are ever touched.** Updates and deletes go by object id, and every one of them must
come from a record of this drawing's `origin`. This is enforced in four places, and each check throws
`OriginSafetyException` before anything is written:

1. **Query:** only `origin = '<drawing file name>'` is asked for.
2. **Every row read:** its `origin` must equal the drawing file name exactly (ordinal, case-sensitive). Other rows
   are ignored, because a server may compare more loosely, e.g. case-insensitively.
3. **The request:** the origin must not be empty, and every feature must carry that origin.
4. **Every edit:** before the first write in any layer, each update and delete must target a record read in step 2.

Adds never touch existing records. `TREXPORTDELETE` / `DeleteAllExport` use the same path with no features.

**Known limitation: drawing file names must be unique per feature service.** The origin is the file name only, so
two drawings with the same name in different folders count as one drawing. All and `TREXPORTDELETE` would delete
the other's records, and identical uids would overwrite each other. This is accepted for now; the fix would be a
different drawing identity, either the full path or a unique id stored in the drawing.

**Failed entities don't stop the export.** An entity fails when its feature can't be built (geometry, projection or
an AutoCAD error) or when the service rejects its add or update. The run goes on with the others and still ends Ok;
the result lists the failed handles (`ExportResult.Failures`, `SyncReport.FailedHandles`) and the message names the
first reason. Rejected edits are matched to their entity by order (the service answers in the order the edits
were sent) and by the `handle` attribute. Notes:

- A failed entity's existing record is **kept**, also by All: the entity is still in the drawing, so its uid is
  passed as "keep" and never deleted as missing.
- A rejected delete has no entity; it is counted in the message only.
- Cancellation and drawing-wide problems (no coordinate system, unsaved drawing, service unreachable) still stop the
  whole run.

## Feature model (`EntityFeature`)

| Field | Value |
|---|---|
| `uid` | Deterministic GUID: MD5 of `"{drawing file name}:{handle}"`. Stable across runs. **Renaming the drawing gives new uids**, so its records are treated as a different drawing's. |
| `handle` | Entity handle (integer). |
| `origin` | Drawing file name. |
| `model` | `"Model"`. |
| `level_` | Layer name. |
| `line_style` | Linetype name. |
| `color` | `#RRGGBB`. ByLayer is resolved to the layer's color. |
| `weight` | Lineweight (AutoCAD enum value). |
| `content_hash` | See below. |

### Content hash

- SHA-256 of a canonical JSON form of the feature, first 128 bits as 32 lowercase hex characters.
- It covers all attributes except `content_hash` itself, sorted by name, so attributes added later are included
  automatically. It also covers the geometry type, its wkid and its coordinates.
- Coordinates are rounded to **4 decimals in layer units** before hashing, so floating-point noise from the
  projection does not trigger updates.
- After any change to the hash input, every existing record shows as updated once.

## Geometry

- **One converter per entity type** (`IGeometryConverter`). `GeometryFactory` picks the converter, then projects
  the result.
- **The exportable types are the types with a registered converter:** the entity filter and the add-in's selection
  filter follow `AddTRExportDb()` automatically.
- **Supported types:** line, arc, circle, spline, lightweight polyline, 2D polyline, 3D polyline, Civil 3D feature
  line, block reference.
- **Block references** (`IEntityExploder`, `BlockReferenceExploder`) become one feature each: a polyline with a path
  per piece of linework, nested references included.
  - Technique: `Explode()` gives world-coordinate copies one level deep. They are appended to the owner space in a
    nested transaction, converted with the normal converters, and the transaction is **aborted**, so the drawing is
    never changed. Appending is needed because 2D/3D polylines read their vertices by ObjectId.
  - Nested block references are exploded the same way, recursively.
  - Invisible pieces and pieces without a converter (text, hatches, dimensions, …) are skipped. A block
    without linework is sent with an empty polyline.
- **Ellipses are not supported**, neither on their own nor inside blocks. A block reference scaled differently in X
  and Y explodes its circles and arcs into ellipses; `BlockReferenceExploder` skips them explicitly, so that linework
  is missing from the block's feature.
- **Output:** in world coordinates with Z.
  - Every entity becomes a polyline: one path, or for a block reference one path per piece. Circles and closed
    curves are sent as closed paths (ending at their first point).
  - **Polygons are out of scope.** To enable them later: in `GeometryFactory.Create`, turn a closed curve's path
    into a ring with `PolygonRing.FromClosedPath` (already written and tested: closed, clockwise, null when it
    encloses no area), and set `PolygonsLayerName`.
- **Curves are densified within ±1 US survey foot**, converted to the drawing's Civil 3D units (meters, US survey
  feet or international feet; other units fail with a message).
  - Arcs, circles and bulges are split at equal angle steps sized from the radius and tolerance.
  - Splines are split adaptively: spans are halved while the curve strays more than the tolerance from the chord.
  - Spline-fit and curve-fit 2D/3D polylines follow AutoCAD's fitted vertices, so the tolerance is not guaranteed
    for them.
- Polyline vertices and feature line arcs need an open transaction (both `TREXPORT` paths run in one).

## Coordinate systems

- **Source:** the drawing's Civil 3D coordinate system (Drawing Settings → Units and Zone). None assigned → the run
  stops with a message.
- **Target:** the layer's spatial reference (`latestWkid` preferred over `wkid`), matched to an AutoCAD coordinate
  system by EPSG code. Unknown code → the run fails with the EPSG number.
- **Projection runs locally** with AutoCAD's coordinate system engine (CS-MAP, the one Civil 3D and Map use),
  datum shift included. The service's GeometryServer is deliberately **not** used.
- **Z** is only scaled to the layer's linear unit; the vertical datum is not changed. This is meaningless for
  geographic layers (degrees, e.g. EPSG 4326).
- The EPSG lookup is built once per session; the first run takes a moment longer. When several AutoCAD coordinate
  systems share an EPSG code, the first one is used.
- Curves are densified in drawing units **before** projecting.

## Good to know

- **Threading:** the Db layer blocks on the ArcGIS calls (`GetAwaiter().GetResult()`) on AutoCAD's main thread. That
  is safe only because the ArcGis layer uses `ConfigureAwait(false)` throughout; keep it that way.
- **Service lifetimes:** `ITRExportService` and the ArcGIS services are transient (typed `HttpClient` from
  `IHttpClientFactory`); the add-in resolves them per command.
- **ArcGIS errors:** ArcGIS reports errors as `{"error": …}` with HTTP 200; the client turns them into
  `FeatureServiceException`.
- **Possible assembly conflicts:** the add-in loads `Microsoft.Extensions.*` into AutoCAD's default load context.
  Another add-in shipping different versions could conflict.
- **Known extra requests:** each run fetches the layer description more than once.

## Code size

Counted on 2026-12-24 over all `.cs` files (without `bin`/`obj`). "Code" means lines with a statement or declaration:
not blank, not a comment, not `using`/`namespace`, and not a line holding only braces or brackets.

| Project | Files | All lines | Code | Comments | Blank | `using`/`namespace` | Braces only |
|---|---:|---:|---:|---:|---:|---:|---:|
| `TR.Export.Addin` | 9 | 428 | 167 | 61 | 67 | 41 | 92 |
| `TR.Export.Db` | 37 | 1,200 | 428 | 235 | 184 | 125 | 228 |
| `TR.Export.ArcGis` | 34 | 1,304 | 524 | 247 | 205 | 80 | 248 |
| **Production total** | **80** | **2,932** | **1,119** | **543** | **456** | **246** | **568** |
| `TR.Export.ArcGis.Tests` (60 tests) | 16 | 1,055 | 513 | 25 | 229 | 69 | 219 |
| **Solution total** | **96** | **3,987** | **1,632** | **568** | **685** | **315** | **787** |

Plus about 230 lines of project, settings and solution files.

**About 1,100 lines of production code.** That's 38 % of the production lines. Most of the rest is layout and
documentation:
- **Braces and blank lines (35 %):** the C# layout the analyzers enforce.
- **XML documentation (18 %, 528 of the 543 comment lines):** it records the decisions in this README where they
  apply.
- **`using`/`namespace` lines (8 %).**

### What the 1,100 lines do

| Area | Code lines | Functionality |
|---|---:|---|
| Add-in: commands, selection, Esc, settings, DI | 167 | `TREXPORT` with pickfirst / Select / All and a type-filtered selection prompt, `TRTEST`, Esc cancellation via a polled key state, settings with validation, demand-load registration. |
| Db: export service, filter, feature model | 144 | Saved-drawing and coordinate-system checks, entity filtering with skipped count, deterministic uids, ByLayer color resolution, result messages. |
| Db: geometry | 234 | Converters for 8 entity types plus block references. Densification of arcs, circles, bulges and splines within ±1 US survey foot (closed-form for arcs, adaptive for splines). Nested block explosion that leaves the drawing unchanged. |
| Db: coordinate systems and tolerance | 50 | Drawing coordinate system from Civil 3D, EPSG lookup, local datum-aware projection with AutoCAD's engine, Z unit scaling, tolerance in drawing units. |
| ArcGIS: REST client, serialization, settings | 226 | Layer lookup, layer description, paged queries, batched `applyEdits`, ArcGIS JSON for geometries and errors, prepared token authentication, settings validation. |
| ArcGIS: synchronization | 151 | Read-all-then-write sync over up to three layers, add/update/unchanged/delete planning, the delete policy (All, moved features, duplicates), safe `where` quoting, routing by geometry type, a shared spatial reference check. |
| ArcGIS: models and content hash | 147 | Feature model, geometries, coordinate transform, polygon rings, a canonical JSON form with rounding, SHA-256 content hash. |
| **Total** | **1,119** | |

### Why there are many small files

The average file is 37 lines; the largest is 143 (`FeatureServiceClient.cs`). This is deliberate:
- **Each project's interfaces and contract types sit in a `Contracts` folder**, one per file (14 files, 49 code lines). They let the
  layers be swapped and tested.
- **Each entity type has its own small converter** (10–30 lines). A new type is one new class and one registration
  line, with no edits to existing code.
- **The Symetri CodeScene targets** (at most 30 lines per method, complexity 8, nesting depth 2) split logic into
  small named methods. That adds signature and brace lines in exchange for readability.

### Test code

513 code lines in 60 tests: almost one test line per line of the ArcGIS production code it covers. The REST client
is tested against a fake HTTP service. The sync planner, content hash, geometry serialization, polygon rings and
settings validation are also covered. `TR.Export.Db` and `TR.Export.Addin` need AutoCAD at run time and have no
unit tests; they are tested in Civil 3D.

### Where it could be smaller

- **Fewer interfaces:** merge the interfaces that have a single implementation and no test double into their
  classes.
- **Shorter documentation:** trim the XML comments on internal members.

Both would cut lines without adding or removing functionality.
