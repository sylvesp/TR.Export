# JR — TR.Export

------------------------------------------
This project was build using AI Tools **BUT** it is **NOT a vibe-coded project**. 
The role of the AI was that of a Very Fast Code Writing Minion **(VFCWM :)**

Everything was created step by step by me instructing the AI in planning mode what to code and revieing the output plan and then the implementation.

------------------------------------------

## Description
An Autocad Civil 3D  add-in that synchronizes drawing entities with an ArcGIS feature service. 

**The solution is for AutoCAD Civil 3D 2026 with the .net10 framework**

------------------------------------------

## Solution structure

`Source/TR.Export/TR.Export.slnx`:

| Project | Role |
|---|---|---|
| `TR.Export.Addin` | **Thin Client:** Commands, selection, Esc cancellation, settings, DI. Implements the API only where it is enabled (`TRExportApi`, see Build). |
| `TR.Export.Db` |  Headless drawing layer: entity filter, geometry conversion, projection, feature building. |
| `TR.Export.ArcGis` | ArcGIS REST client and synchronization. No AutoCAD references. |
| `TR.Export.ArcGis.Tests` | xUnit v3 tests for `TR.Export.ArcGis`. |
| `TR.Export.API` | Public API (`ITRExportApi`) for other clients. **Does not compile in the 'master' branch!**|

Dependencies: Addin → Db → ArcGis; Addin → API only when the API is enabled. `Docs/` holds the task description and sample drawings.

------------------------------------------

## Build

Requirements: Civil 3D 2026, the .NET 10 SDK, 

The solution is set up so that the **API project is skipped** during compilation
(The API needs a Nuget Package that is not public). The add-in then builds without its `Api` folder and runs
without the API. To include the API, add `Source/TR.Export/TRExport.Api.props` containing
`<Project><PropertyGroup><TRExportApi>true</TRExportApi></PropertyGroup></Project>` and build the API project
in the solution.

```
dotnet build Source/TR.Export/TR.Export.slnx
dotnet test  Source/TR.Export/TR.Export.slnx
```

- Civil 3D is expected in `C:\Program Files\Autodesk\AutoCAD 2026\`. Override with `/p:AcadDir=…`.
- Close Civil 3D before rebuilding: a running session locks the add-in DLL.

------------------------------------------

## Load in AutoCAD

A Debug build registers the add-in for demand loading at startup (HKCU, pointing at the build output). Start
Civil 3D 2026 and the add-in loads on its own; `TREXPORTINFO` confirms it. Build with `/p:RegisterAddin=false` to
skip the registration.

| Command | What it does |
|---|---|
| `TREXPORT` | Exports the selection, or asks `Export [Select/All]`. All also deletes the records of entities no longer in the drawing. |
| `TREXPORTDELETE` | Deletes all records of this drawing from the feature service (asks first). |
| `TREXPORTINFO` | Shows a short drawing summary. |

Esc cancels a running export.

------------------------------------------

## Settings

`TR.Export.Addin/appsettings.json`, next to the add-in DLL. Read at startup; restart Civil 3D after a change.
No secrets in this file.

| Key | Meaning |
|---|---|
| `ServiceUrl` | Feature service URL (`…/FeatureServer`). |
| `LinesLayerName` | Target layer, e.g. `Design Lines`. Required. |
| `PointsLayerName`, `PolygonsLayerName` | Empty: points and polygons are out of scope. |
| `DefaultMaxRecordCount` | Page and batch size when the layer reports none. |
| `RollbackOnFailure` | `false`, so one rejected entity doesn't reject its whole batch. |

------------------------------------------

## Design decisions

- **Synchronization, not a one-way push:** all of the drawing's records are read first, then compared, then written
  (adds, updates, deletes). A cancel or error while reading changes nothing.
- **Identity:** `origin` = the drawing file name. `uid` = a GUID derived from file name + handle, so it stays the
  same across runs. Changes are detected with a `content_hash` (SHA-256 of attributes and geometry, rounded to 4
  decimals).
- **Only this drawing's records are touched:** checked on the query, again on every row read (exact match), and on
  every edit before sending.
- **Deletes only happen when All entities are exported:** a selection export never deletes.
- **A failed entity doesn't stop the run:** its handle is reported and its existing record is kept.
- **Geometry:** every entity becomes a polyline in the lines layer. Curves are densified within ±1 US survey foot.
  Block references are exploded inside a transaction that is then aborted, so the drawing never changes.
- **Projection runs locally** with AutoCAD's coordinate system engine, from the drawing's Civil 3D coordinate system
  to the layer's spatial reference. The service's GeometryServer is not used.

------------------------------------------

## Known limits

- **Drawing file names must be unique per feature service.** Two drawings with the same name in different folders
  overwrite and delete each other's records.
- **Renaming a drawing** makes its records look like another drawing's, and they are exported again as new.
- **The drawing must be saved and have a Civil 3D coordinate system.**
- **Not supported:** ellipses (also inside blocks), points and polygons, text and hatches.
- **Z is only scaled to the layer's unit;** the vertical datum is not converted.
- **Esc doesn't undo** batches already sent.
- **Only Db-free code is unit-tested:** `TR.Export.Db` and `TR.Export.Addin` are tested in Civil 3D only.
