# Altar at a checkpoint (v0.215): where the hero rests, saves and spends the crimson on upgrades (the altar panel).
# A low stone altar on two worn steps, its die laid in ashlar, a cracked top slab with a broken corner, a shallow
# stone bowl on it holding a crimson ember, and a crimson cloth hanging down its front - the one crimson accent the
# player reads at a glance, like the grapple ring's rag. Pivot = the floor under its centre; ~1.25 m tall, 1.8 m wide.
import math
import random
from mathutils import Vector
import creature_kit as K

a = K.Part("Altar")
rnd = random.Random(1215)

# Steps: worn, the lower one chipped at the ends.
a.prism([(-0.92, 0.0), (0.92, 0.0), (0.9, 0.14), (0.78, 0.16), (-0.8, 0.16), (-0.9, 0.12)], -0.55, 0.55)
a.box(-0.74, 0.16, 0.74, 0.3, -0.46, 0.46)

# Die: a block tapering a little to the top, laid in courses on the front.
a.prism([(-0.6, 0.3), (0.6, 0.3), (0.55, 0.98), (-0.55, 0.98)], -0.36, 0.36)
a.ashlar(-0.58, 0.58, 0.3, 0.98, -0.37, course=0.23, proud=(0.02, 0.04), bevel=0.03, seed=7)
# A recess in the die's face, where something used to stand.
a.box(-0.16, 0.5, 0.16, 0.82, -0.42, -0.38)

# Top slab: overhanging, its right front corner broken off, a crack across it.
a.prism([(-0.74, 0.98), (0.74, 0.98), (0.74, 1.04), (0.62, 1.1), (0.5, 1.12), (-0.74, 1.12)], -0.48, 0.48)
a.box(0.05, 1.12, 0.08, 1.125, -0.48, 0.1)

# Bowl on the slab: a shallow stone dish on a short foot.
a.lathe([(0.0, 1.12), (0.09, 1.12), (0.07, 1.16), (0.12, 1.18), (0.24, 1.24), (0.26, 1.28), (0.21, 1.27), (0.0, 1.22)],
        sides=20, center=(-0.18, 0, 0.02))
# The crimson ember in it: a few lumps glowing over the rim.
for k in range(4):
    a.blob(Vector((-0.18 + rnd.uniform(-0.1, 0.1), 1.28 + rnd.uniform(0, 0.03), 0.02 + rnd.uniform(-0.08, 0.08))),
           (rnd.uniform(0.05, 0.08), rnd.uniform(0.03, 0.05), rnd.uniform(0.05, 0.07)), segs=8, rings=5,
           mat=K.CRIMSON, bumps=0.2, seed=k)

# Crimson cloth draped over the slab's front edge and hanging down the die, torn at the hem.
z = -0.5
hem = [(0.38, 0.6), (0.33, 0.52), (0.27, 0.62), (0.21, 0.5), (0.15, 0.58), (0.1, 0.55), (0.04, 0.66)]
a.prism([(0.04, 1.13), (0.4, 1.13)] + hem, z - 0.012, z + 0.004, mat=K.CRIMSON)
a.box(0.04, 1.12, 0.4, 1.135, -0.5, 0.0, mat=K.CRIMSON)   # (and lying back over the top)

# Rubble and a fallen candle stub at its foot.
for k in range(5):
    x = rnd.choice([-1, 1]) * rnd.uniform(0.95, 1.25)
    a.blob(Vector((x, 0.06, rnd.uniform(-0.3, 0.3))), (rnd.uniform(0.07, 0.13), rnd.uniform(0.05, 0.08), rnd.uniform(0.07, 0.12)),
           segs=7, rings=4, bumps=0.3, seed=10 + k)
a.tube([(0.55, 1.12, 0.25), (0.55, 1.24, 0.25)], 0.035, sides=7)

a.displace(0.006, scale=5.0, seed=9)
a.build()
