import os
import runpy


SCRIPT_PATH = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    "apply_neon_blaster_base_layers.py",
)


def start_plugin():
    runpy.run_path(SCRIPT_PATH, run_name="__main__")


def close_plugin():
    pass
