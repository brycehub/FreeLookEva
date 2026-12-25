#!/bin/bash
# Builds the mod.
#
#   KSP="/path/to/Kerbal Space Program" ./build.sh
#
# Needs Mono's C# compiler (mcs), and a KSP 1.12 with FreeIva and Harmony installed to build against.
# The finished mod ends up in build/GameData/FreeBuildEVA.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"

: "${KSP:?Say where KSP is, for example: KSP=\"\$HOME/.local/share/Steam/steamapps/common/Kerbal Space Program\" ./build.sh}"
command -v mcs >/dev/null || { echo "No C# compiler found. Install Mono first (the package is usually called mono-mcs or mono-devel)." >&2; exit 1; }
managed="$KSP/KSP_x64_Data/Managed"
[ -d "$managed" ] || managed="$KSP/KSP_Data/Managed" # Linux version
for needed in "$managed/Assembly-CSharp.dll" "$KSP/GameData/FreeIva/Plugins/FreeIva.dll" "$KSP/GameData/000_Harmony/0Harmony.dll"; do
	[ -f "$needed" ] || { echo "Not found: $needed" >&2; exit 1; }
done

refs=("-r:$KSP/GameData/FreeIva/Plugins/FreeIva.dll" "-r:$KSP/GameData/000_Harmony/0Harmony.dll")
for dll in mscorlib System System.Core Assembly-CSharp Assembly-CSharp-firstpass UnityEngine UnityEngine.CoreModule UnityEngine.AnimationModule \
	UnityEngine.PhysicsModule UnityEngine.UI UnityEngine.UIModule UnityEngine.IMGUIModule UnityEngine.InputLegacyModule UnityEngine.TextRenderingModule; do
	refs+=("-r:$managed/$dll.dll")
done

version="$(sed -n 's/.*const string Version = "\(.*\)";.*/\1/p' Source/Boot.cs)"
name="${NAME:-FreeBuildEVA}" # another name lets a test swap it into a running game
out="${OUT:-build/GameData/FreeBuildEVA}"
[ -n "${OUT:-}" ] || rm -rf build
mkdir -p "$out/Plugins"
mcs -target:library -optimize+ -warn:4 -nowarn:0649,0414 -nostdlib -noconfig "${refs[@]}" -out:"$out/Plugins/$name.dll" Source/*.cs
for file in GameData/FreeBuildEVA/*.cfg README.md LICENSE; do [ -f "$file" ] && cp "$file" "$out/"; done
echo "Built FreeBuildEVA $version in $out"
