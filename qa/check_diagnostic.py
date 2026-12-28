"""Allow only the documented numeric snapshot, without identifiers or free text."""
import re
import sys
from pathlib import Path

FORMAT = re.compile(
    r"\d+\.\d FPS  \d+\.\d{2} ms\n"
    r"(?:OpenGL(?: ES)?|Vulkan|D3D1[12]|Metal|WebGPU)  \d+x\d+  Scene -?\d+\n"
    r"RAM (?:N/A|\d+ MiB)  CPU (?:N/A|\d+\.\d%)\n"
    r"GPU (?:N/A|\d+%)  VRAM (?:N/A|\d+ MiB)\n"
    r"Cache \d+ MiB\n"
    r"(?:Local|Sync \d+\.\d{2} ms  Ping N/A)\n"
)


def check(text):
    if not FORMAT.fullmatch(text):
        raise ValueError("Format inattendu ou données supplémentaires dans le relevé")


if __name__ == "__main__":
    sample = "60.0 FPS  16.67 ms\nVulkan  1280x720  Scene 10\nRAM N/A  CPU N/A\nGPU N/A  VRAM N/A\nCache 0 MiB\nLocal\n"
    check(sample)
    for extra in ["\n", "profile/config.json", "127.0.0.1", "Nick=Player"]:
        try:
            check(sample + extra)
        except ValueError:
            continue
        raise AssertionError(extra)
    for path in sys.argv[1:]:
        check(Path(path).read_text(encoding="ascii"))
    print("PASS",len(sys.argv)-1,"exports")
