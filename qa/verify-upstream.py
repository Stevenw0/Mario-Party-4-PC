"""Compare release DLL hashes with upstream archives without extracting or running them."""
import hashlib
import io
from pathlib import Path
import tarfile
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
PACKAGES = {
    "encounter/nod/releases/download/v2.0.0-alpha.12/libnod-windows-x86_64.tar.gz": {"nod.dll"},
    "encounter/sdl3-build/releases/download/v3.4.10/SDL3-windows-amd64.tar.gz": {"SDL3.dll"},
    "encounter/dawn/releases/download/v20260807.225922/dawn-windows-amd64.tar.gz": {
        "dxcompiler.dll", "dxil.dll", "webgpu_dawn.dll"
    },
}
# Aurora builds these DLLs from source. Check the source tarballs, not binary equivalence.
SOURCES = {
    "zlib-ng/zlib-ng/archive/refs/tags/2.3.3.tar.gz": "f9c65aa9c852eb8255b636fd9f07ce1c406f061ec19a2e7d508b318ca0c907d1",
    "pnggroup/libpng/archive/refs/tags/v1.6.58.tar.gz": "a9d4df463d36a6e5f9c29bd6f4967312d17e996c1854f3511f833924eb1993cf",
}


def fetch(path):
    with urllib.request.urlopen("https://github.com/" + path, timeout=60) as response:
        data = response.read(256 * 1024 * 1024 + 1)
    if len(data) > 256 * 1024 * 1024:
        raise ValueError("Archive exceeds size limit")
    return data


def main():
    hashes = {}
    for line in (ROOT / "windows/dependencies.sha256").read_text().splitlines():
        digest, name = line.split("  Jeu/")
        hashes[name] = digest
    for url, names in PACKAGES.items():
        seen = set()
        with tarfile.open(fileobj=io.BytesIO(fetch(url)), mode="r:gz") as archive:
            for entry in archive:
                name = entry.name.split("/")[-1]
                if name not in names:
                    continue
                if name in seen or not entry.isfile() or entry.size > 128 * 1024 * 1024:
                    raise ValueError("Unexpected member " + entry.name)
                with archive.extractfile(entry) as stream:
                    digest = hashlib.file_digest(stream, "sha256").hexdigest()
                if digest != hashes[name]:
                    raise ValueError("Upstream mismatch for " + name)
                seen.add(name)
                print("PASS binary", name, digest)
        if names != seen:
            raise ValueError(f"Missing from {url}: {names - seen}")
    for url, expected in SOURCES.items():
        if hashlib.sha256(fetch(url)).hexdigest() != expected:
            raise ValueError("Source mismatch for " + url)
        print("PASS source", url, expected)


if __name__ == "__main__":
    main()
