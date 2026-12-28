#!/usr/bin/env bash
set -euo pipefail
export CMAKE_BUILD_PARALLEL_LEVEL=3
out="$PWD/Online5-Linux-x86_64"
dotnet publish linux/Online.csproj -c Release -r linux-x64 --self-contained true -o "$out"
git clone --no-checkout https://github.com/mariopartyrd/partyboard.git partyboard
cd partyboard
git checkout --detach de89693fc3bf43a98848afa0dd3f94852097af0e
git submodule update --init --recursive
git apply ../patches/partyboard.patch
git -C extern/musyx apply ../../../patches/musyx.patch
git apply ../patches/chaos.patch
git apply ../patches/rumble.patch
git apply ../patches/modes-ui.patch
git apply --ignore-space-change ../patches/graphics.patch
git apply --ignore-space-change ../patches/widescreen.patch
git apply --ignore-space-change ../patches/diagnostics.patch
git -C extern/aurora apply ../../../patches/modes-card.patch
git apply --ignore-space-change ../patches/controls-audio.patch
git apply --ignore-space-change ../patches/selector.patch
git apply --ignore-space-change ../patches/turn-preview.patch
git apply --ignore-space-change ../patches/seat-control.patch
git apply --ignore-space-change ../patches/chaos-plus.patch
git apply --ignore-space-change ../patches/plus-ui.patch
git -C extern/aurora apply --ignore-space-change ../../../patches/plus-card.patch
git apply --ignore-space-change ../patches/randomizer.patch
git -C extern/aurora apply --ignore-space-change ../../../patches/random-card.patch
git apply --ignore-space-change ../patches/series.patch
git apply --ignore-space-change ../patches/quick.patch
git apply --ignore-space-change ../patches/packs.patch
git apply --ignore-space-change ../patches/europe.patch
git apply --ignore-space-change ../patches/board-stats.patch
git -C extern/aurora apply --ignore-space-change ../../../patches/quick-card.patch
git apply ../linux/port.patch
cmake --preset linux-default-relwithdebinfo -DAURORA_SDL3_PROVIDER=vendor -DAURORA_SDL3_LINKAGE=static -DPARTY_BOARD_ENABLE_SENTRY_NATIVE=OFF
cmake --build --preset linux-default-relwithdebinfo --target install
# Build the matching shared library independently. Keep the game statically linked.
sdl=$(find build -ipath '*/sdl-src/CMakeLists.txt' -print -quit)
test -n "$sdl"
cmake -S "$(dirname "$sdl")" -B build/deck-sdl -DSDL_STATIC=OFF -DSDL_SHARED=ON -DSDL_TEST_LIBRARY=OFF -DCMAKE_BUILD_TYPE=Release
cmake --build build/deck-sdl --target SDL3-shared
mkdir -p "$out/Jeu"
cp -a build/install/{partyboard,*.so*,res} "$out/Jeu/"
cp -L build/deck-sdl/libSDL3.so.0 "$out/Jeu/"
touch "$out/Jeu/portable.flag"
cd ..
cp -r Mods "$out/Jeu/"
cp -r licences linux/README.md "$out/"
install -m 755 linux/Launcher.py "$out/Launcher.py"
find "$out/Jeu" -type f \( -name '*.so*' -o -name partyboard \) -exec strip --strip-debug {} +
"$out/Online" --check
ldd "$out/Jeu/partyboard" | tee /tmp/libs.txt
if grep -q 'not found' /tmp/libs.txt; then exit 1; fi
tar czf Online5-Linux-x86_64.tar.gz Online5-Linux-x86_64
sha256sum Online5-Linux-x86_64.tar.gz > SHA256-linux.txt
