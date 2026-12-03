# Tunis Centre OSM Export

`Assets/tunis_centre.json` contains the first M1 city area around the Tunis Clock Tower.

## Area

- Origin: `36.800244, 10.186200`
- South: `36.797998`
- West: `10.183395`
- North: `36.802490`
- East: `10.189005`
- Approximate size: `500 m x 500 m`

The checked-in file contains 51 complete building footprints, 95 clipped highway segments, and 13 tagged nodes. It includes Place du 14 Janvier 2011 and the eastern start of Avenue Habib Bourguiba.

## Source

- Source: OpenStreetMap via Overpass API
- OSM snapshot: `2026-11-21T20:30:09Z`
- License: Open Database License (ODbL)
- Required credit: Map data from OpenStreetMap contributors

The source export was cropped offline. Runtime and editor city generation do not require an internet connection, account, or API key.

## Step 1.11 West Block 01

`Assets/tunis_centre_west01.json` extends the same north/south limits west to
longitude `10.181300`. It adds the Hotel Africa block and the next section of
Avenue Habib Bourguiba while retaining the Clock Tower origin.

- South: `36.797998`
- West: `10.181300`
- North: `36.802490`
- East: `10.189005`
- Contents: 110 building footprints and 165 highway ways
- OSM snapshot: `2026-11-25T14:29:26Z`

The extension is the first one-block expansion and must be rebuilt, baked, and
tested before the boundary moves farther west.

## Overpass Query

Use this query in Overpass Turbo to refresh the same area. Export the result as raw JSON. Keep only complete building footprints at the boundary before replacing the checked-in file.

```overpass
[out:json][timeout:60];
(
  node["natural"="tree"](36.797998,10.183395,36.802490,10.189005);
  way["building"](36.797998,10.183395,36.802490,10.189005);
  way["highway"](36.797998,10.183395,36.802490,10.189005);
);
out body geom(36.797998,10.183395,36.802490,10.189005);
```
