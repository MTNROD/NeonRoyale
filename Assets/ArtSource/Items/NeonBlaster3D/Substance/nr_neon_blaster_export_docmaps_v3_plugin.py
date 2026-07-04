import os
import runpy


SCRIPT_PATH = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    "export_neon_blaster_unity_docmaps.py",
)


def start_plugin():
    runpy.run_path(SCRIPT_PATH, run_name="__main__")


def close_plugin():
    pass
