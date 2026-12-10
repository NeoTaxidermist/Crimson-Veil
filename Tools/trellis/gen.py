"""Image -> 3D through the free microsoft/TRELLIS.2 Hugging Face Space (MIT).
usage: Tools/trellis/.venv/Scripts/python.exe Tools/trellis/gen.py input.png out.glb [resolution] [decimation] [seed]
(usually through Tools/trellis/batch.ps1; the workflow is in Docs/claude/ai-models.md)
HF token (optional, more GPU quota): env HF_TOKEN."""
import os, shutil, sys, time
from gradio_client import Client, handle_file

src, out = sys.argv[1], sys.argv[2]
res = sys.argv[3] if len(sys.argv) > 3 else "1024"
dec = int(sys.argv[4]) if len(sys.argv) > 4 else 300000
seed = int(sys.argv[5]) if len(sys.argv) > 5 else 0
t = time.time()
c = Client("microsoft/TRELLIS.2", token=os.environ.get("HF_TOKEN") or None, verbose=False)
c.predict(api_name="/start_session")
img = c.predict(handle_file(src), api_name="/preprocess_image")
print("preprocessed", round(time.time() - t), "s", flush=True)
names = c.view_api(print_info=False, return_format="dict")["named_endpoints"]
if "/generate_glb" in names:
    # (the Space since 2026-12: one call from the image to the GLB, the same defaults otherwise)
    glb = c.predict(image=handle_file(img), seed=seed, resolution=res, decimation_target=dec, texture_size=2048,
                    api_name="/generate_glb")
    dl = None
else:
    c.predict(handle_file(img), seed, res, api_name="/image_to_3d")
    print("generated", round(time.time() - t), "s", flush=True)
    glb, dl = c.predict(dec, 2048, api_name="/extract_glb")
shutil.copy(dl or glb, out)
print("saved", out, os.path.getsize(out), "bytes", round(time.time() - t), "s")
