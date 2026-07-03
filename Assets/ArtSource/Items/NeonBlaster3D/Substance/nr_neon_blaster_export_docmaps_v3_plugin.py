import runpy


SCRIPT_PATH = (
    "C:/Users/mrodr/Documents/Codex/2026-06-30/ho/outputs/"
    "NeonRoyale_UnityScaffold/Assets/ArtSource/Items/NeonBlaster3D/"
    "Substance/export_neon_blaster_unity_docmaps.py"
)


def start_plugin():
    runpy.run_path(SCRIPT_PATH, run_name="__main__")


def close_plugin():
    pass
