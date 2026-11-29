---
name: reaper-boss
description: The Reaper, the sixth boss (v0.147, model only so far) - Death with his scythe: model build, pitfalls, the proposed fight
metadata:
  type: project
---

# The Reaper – sixth boss

The user (2026-11-29): "další boss", then turned down my pick (a red snowman from his ideas: "Ne") and said "co třeba
reaper s kosou?". Model done in v0.147.0. The fight is only proposed and waits for his word.

## Model (`ArtSource/reaper_build.py`, `Art/Enemy/Reaper.fbx`), ~3.1 m (SCALE 1.4)
- **Body:** floating, no legs.
  - A gaunt hunched robe (`ROBE_KEYS`, folds deepening downwards), drawn in by a knotted rope girdle.
  - Its hem frays into 22 long torn strips, pointed and swept back, on 6 `Tatter.<n>.<k>` chains (SpringBones).
- **Cowl:**
  - Deep, peaked, a capelet over the shoulders.
  - Built by `hood_build`: rows wrapped from one side of the opening to the other. Dropping faces with `keep` cut its edge in steps (a saw).
  - The rim is rolled out by `hood_disp`. A tube round it read as a pipe.
- **Crimson lining:**
  - Cloth (robe, cowl, sleeves, tatters) is collected by `cloth(...)` into its own mesh "Reaper", solidified with `material_offset = 1`: the inner shell is crimson.
  - Bone, rope and the hourglass are a second mesh "ReaperBones", solidified without an offset.
  - In one mesh the offset turned the skull and the bones crimson: the kit's blobs and lofts are wound inward, their visible side is the solidify's shell.
  - The tatters' winding was reversed so that their outside stays ink.
- **Skull:**
  - Rows round it (`SKULL_KEYS`, metres), the features cut in metres by `skull_h(zz, th)`: deep socket bowls with rims, a heart-shaped nose hole, cheekbones, hollow temples, a brow ridge; the cranium long behind, the maxilla forward and narrow.
  - A sphere displaced by directions gave shallow bumps for sockets: they read as swellings.
  - The coals (GLOW) sit on the sockets' floors (`skull_surf`).
  - The teeth and the dropped jaw are placed on the skull's own surface (`skull_surf`). Rods placed by hand stood beside the face like a handle.
  - A neck spine of five vertebrae goes down into the dark.
- **Arms:**
  - Bell sleeves (cloth, lined crimson), open at the cuff, torn.
  - From each, the forearm's two bones, a wrist and a skeletal hand: four fingers of three bones (`Finger.<side>.<i>.<k>`), a thumb of two, knuckle balls, a bony claw at each tip.
  - Both arms hang alike at rest.
- **Hourglass:**
  - On the right hip: two plates, three turned posts, crimson sand (above, a thread, the heap below), a chain up to the girdle.
  - The user's "přesýpací hodiny" from the story ideas.
- **Scythe** (separate object "Scythe", origin at the lower grip, the snath up +z, the blade forward -y):
  - A worn crooked snath, two knobbed grips standing out behind, iron collars at the heel.
  - A 1.05 m crescent blade, its edge on the inside of the curve, built like the Executioner's axe (two faces, `q if front else reversed`).
  - The crimson edge is a clean band (v > 0.72). A ragged one, face by face, stepped like stairs.
- **Checked:**
  - Close-ups in Blender from 4 sides and of the skull.
  - In the game next to the hero (a temporary test that put the FBX in the Executioner's room with the game's boss materials).

## Proposed fight (mine, sent to the user; nothing built)
Theme: death and time - the hourglass.
- **Attacks:**
  1. **Reap:** a wide low sweep of the scythe (~3.5 m) - jump it. The shield holds it, but the blade hooks round it and drags the hero a step in.
  2. **Hook:** from afar he reaches over and hooks the hero with the blade's point, pulling him in to the next reap. A blow at the right moment knocks the blade off.
  3. **The hourglass turned:** for 3 s time runs slow for the hero (he moves at half speed), not for him. An arrow into the hourglass stops it and stuns him.
  4. **Through the dark:** he fades (his eyes glow first where he will come) and floats out of another place - through walls too.
  5. **Souls:** he calls up wraiths (the game's Wraith) from the floor. Each one killed is a breath of life back to the hero.
- **Defence:**
  - Ethereal: blows pass through the robe while he floats; he is solid only during and just after his own attacks (the opening).
  - The skull is his weak spot (x1.5).
- **Phases:**
  - Under half, the hourglass cracks: crimson sand trails him, he is quicker, and throws the scythe so that it comes back like a sickle.
  - Under a fifth he turns the great hourglass: a 30 s countdown. Kill him before it runs out, or the final reap takes a whole life.
