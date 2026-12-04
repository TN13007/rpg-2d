# Character Composition Spike

**Status:** isolated visual experiment for Issue [#61](https://github.com/TN13007/rpg-2d/issues/61). This is prototype-only artwork and is not part of the normal game flow.

## Run the scene

Open `scenes/prototypes/character_composition_spike.tscn` in Godot 4.7.2 .NET and run the current scene (F6). A dedicated Camera2D is centered at the scene origin so the full comparison board is framed in the viewport. The project main scene is unchanged.

| Key | Action |
|---|---|
| `Q` | Toggle a subtle whole-sprite lean on the two illustrated actors. |
| `E` | Toggle the skeletal actor's shoulder, elbow, hip and knee pose. |
| `F` | Swap which cutout actor is drawn in front. |
| `R` | Reset both poses and restore Actor A as the foreground actor. |

The layered side uses a neutral, fully clothed adult character illustration with long black hair covering the eyes. Both actors reuse the same SVG texture; one is mirrored. The artwork is prototype art, not a final production character. The right side intentionally keeps the small Polygon2D rig geometry so its mesh and bone behavior remain easy to inspect.

## What the scene tests

### Static layered cutout

Two actors reuse one illustrated full-body SVG sprite. Each has an independent anchor; the second is mirrored, and the foreground actor can be swapped without moving either anchor. The Q key applies a small whole-sprite lean to demonstrate a simple transform-based pose.

This is a deliberate visual upgrade, not proof of a complete cutout rig: a single full-body image cannot articulate individual limbs or change clothing layers. Production layered cutouts will still need separate body/clothing artwork, pivots and per-part draw ordering.

### Polygon2D skeletal mesh

One actor uses a single torso-and-arm Polygon2D mesh with 17 authored vertices and 22 triangle faces. Its UV array has one coordinate per vertex. The controller assigns three weight arrays (spine, shoulder and elbow) and checks that each array matches the mesh vertex count.

The Skeleton2D hierarchy includes root, spine, shoulder, elbow, wrist, hip and knee bones. The pose toggle bends the shoulder and elbow mesh while also moving the separate leg polygons through the hip and knee chain. A few explicit internal vertices are placed around the shoulder and elbow so their influence on triangle deformation can be inspected.

The sample deliberately avoids runtime IK and any general-purpose rig abstraction.

## Comparison and current recommendation

| Concern | Layered cutout | Weighted Polygon2D |
|---|---|---|
| Two-actor overlap | Explicit actor anchors and per-part Z order; foreground actor can be swapped while retaining a limb above the partner. | A mesh follows its own skeleton; cross-actor overlap still needs separate draw-order handling. |
| Pose authoring | The current illustrated sprite supports whole-body transforms only; individual limbs require separated art layers and pivots. | Each pose changes bone transforms; the mesh needs UVs, topology and per-vertex weights before bending is useful. |
| Body proportions | Separate silhouettes and pivots can be authored per character without sharing one set of weights. | A changed silhouette may require retuning topology and weights; this spike does not establish a reusable multi-proportion rig. |
| Bend quality | No continuous surface deformation; joints are assembled from overlapping pieces and can show seams if the art does not overlap cleanly. | A continuous surface can bend, but shoulder/elbow triangles depend on vertex placement and weight transitions. |
| Outfit and layer variants | Garment layers can be replaced or reordered independently. | A garment that deforms with the body needs compatible mesh topology, UVs and weights or a separate attached layer. |
| Reuse | Reuse depends on consistent pivots and a small set of authored parts. | Reuse depends on a stable skeleton, compatible proportions and weight authoring across each mesh/outfit. |

### Structural observations from this implementation

- The illustrated sprite version needs no skeleton, UV layout or skin-weight authoring. Its composition is controlled by two actor anchors and whole-sprite transforms; it does not yet demonstrate independent limb layers.
- The weighted version requires mesh topology, UV coordinates, three per-vertex influence arrays and an explicit bone hierarchy before a pose can be tested.
- The weighted mesh uses a modest number of vertices, but the shoulder and elbow require deliberate internal vertices and weight transitions. A more detailed silhouette or outfit would increase authoring work.
- The skeletal hierarchy does not remove the need to solve cross-actor Z ordering; that remains a scene-composition concern.
- The current sample is one proportion only. It cannot support a conclusion that one rig can cover different body proportions or clothing silhouettes.

### Recommendation for the first vertical slice

Use **layered cutout artwork as the default presentation baseline**. The first slice needs two-character composition, different actor proportions, outfit-state layers and reliable foreground/background ordering. The illustrated sprite is a clearer composition placeholder, but it does not replace the production requirement for separate garment/body layers.

Keep skeletal deformation as a **selective option**, not the default character pipeline. Adopt it for a specific reusable body part or character only when the in-editor result demonstrates clean shoulder/elbow bends and the saved authoring effort is greater than the cost of mesh, UV and weight setup. Do not introduce a universal rig from this spike.

## Verification status and owner review

The CI job launches this scene headlessly after the Godot .NET build, which checks scene loading and script startup. That does not establish visual quality.

The following observations still require a visual run in Godot 4.7.2 .NET:

- whether the illustrated actors read clearly and the two foreground arrangements overlap correctly;
- whether shoulder, elbow, hip and knee deformation looks acceptable;
- whether the mesh produces stretched triangles, visible gaps or unexpected folds;
- how long it takes to author a second pose for each method.

Record those results in the Issue before committing to the production art pipeline. The recommendation above is a conservative architecture choice based on the required presentation flexibility and the authoring responsibilities demonstrated by the two setups; visual bend quality remains unverified until the scene is inspected in-engine.
