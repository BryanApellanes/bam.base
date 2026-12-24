#!/usr/bin/env bash
# Packs bam.base for nuget.org and checks the package before anything is pushed (bam.base#78).
#   bash build/pack-nuget.sh <output-dir> [--allow-missing-dependencies] [extra dotnet pack arguments...]
# Run from the repository root. Adapted from bam.maui's build/pack-nuget.sh (bam.maui#56).
# The version is PackageVersion in bam.base/bam.base.csproj, never an argument: bam.maui's nuspec asks for the
# bam.base version that file holds, so a release bumps it in source and tags the commit bamtk records. The script
# prints "version=<PackageVersion>" for the workflow to compare with the tag.
# The checks: the version is X.Y.Z or X.Y.Z-preview.N; the package holds lib/net10.0 and README.md; its nuspec
# records the commit it was built from (bam.maui's dependency check reads it); and every bam.* package it depends on
# (none today) is on nuget.org at the version it asks for, owned by the expected account (BAM_NUGET_OWNER, default
# bryanapellanes), and built from the commit this package compiled against.
# --allow-missing-dependencies turns a missing or mismatched dependency into a warning, for a dry run. A dependency
# owned by another account is an error either way. Any further arguments go to dotnet pack.
set -uo pipefail

out="${1:-}"
shift || true
allow_missing=""
if [ "${1:-}" = "--allow-missing-dependencies" ]; then allow_missing="$1"; shift; fi
if [ -z "$out" ]; then
  echo "usage: build/pack-nuget.sh <output-dir> [--allow-missing-dependencies] [dotnet pack arguments...]" >&2
  exit 2
fi

project=bam.base/bam.base.csproj
# The nuget.org ID: the owner's reserved BamToolkit. prefix, never bam.* (someone else holds Bam.; owner 2026-12-24).
id=BamToolkit.Base
version=$(tr -d '\r' < "$project" | sed -n 's#.*<PackageVersion>\([^<]*\)</PackageVersion>.*#\1#p' | head -1)
if ! [[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-preview\.[0-9]+)?$ ]]; then
  echo "::error::PackageVersion '$version' in $project isn't X.Y.Z or X.Y.Z-preview.N" >&2
  exit 2
fi
echo "version=$version"

# Windows' own tar reads zip files; elsewhere use unzip.
list() { if [ -x /c/Windows/System32/tar.exe ]; then /c/Windows/System32/tar.exe -tf "$1"; else unzip -Z1 "$1"; fi; }
extract() { if [ -x /c/Windows/System32/tar.exe ]; then /c/Windows/System32/tar.exe -xOf "$1" "$2"; else unzip -p "$1" "$2"; fi; }

# Only packages are cleared from the output directory, never the directory itself, so a stale package can't be
# mistaken for this one.
mkdir -p "$out"
find "$out" -maxdepth 1 -name '*.nupkg' -type f -delete
# The csproj sets GeneratePackageOnBuild, which makes dotnet pack skip the build (NU5026: bam.base.dll not found);
# turning it off here lets pack build first.
if ! dotnet pack "$project" -c Release -nologo -p:GeneratePackageOnBuild=false -o "$out" "$@"; then
  echo "::error::dotnet pack failed" >&2
  exit 1
fi

package="$out/$id.$version.nupkg"
if [ ! -f "$package" ]; then
  echo "::error::no $package (the pack wrote: $(ls "$out" | tr '\n' ' '))" >&2
  exit 1
fi

failed=0
entries=$(list "$package")
libs=$(printf '%s\n' "$entries" | sed -n 's#^lib/\([^/]*\)/.*#\1#p' | sort -u | tr '\n' ' ')
case " $libs" in *" net10.0 "*) ;; *) echo "::error::no lib/net10.0 in the package (it has: $libs)"; failed=1;; esac
printf '%s\n' "$entries" | grep -qx 'README.md' || { echo "::error::the package has no README.md"; failed=1; }

nuspec=$(extract "$package" "$id.nuspec" | tr -d '\r')
if ! printf '%s\n' "$nuspec" | grep -q "<id>$id</id>"; then
  echo "::error::couldn't read $id.nuspec from the package"
  exit 1
fi
# bam.maui refuses a bam.base whose nuspec doesn't name the commit it was built from.
recorded=$(printf '%s\n' "$nuspec" | grep -o '<repository [^>]*commit="[0-9a-f]*"' | sed 's/.*commit="\([0-9a-f]*\)"/\1/')
head=$(git rev-parse HEAD)
[ "$recorded" = "$head" ] || { echo "::error::the nuspec records commit '${recorded:-none}', not HEAD $head"; failed=1; }

# Each of the owner's own dependencies (BamToolkit.*, or an older bam.* ID), once per id and version, as "id version".
deps=$(printf '%s\n' "$nuspec" | grep -oiE '<dependency id="(BamToolkit|bam)\.[^"]*" version="[^"]*"' \
  | sed 's/<dependency id="\([^"]*\)" version="\([^"]*\)"/\1 \2/' | sort -u)

owner="${BAM_NUGET_OWNER:-bryanapellanes}"
problem() {
  if [ "$allow_missing" = "--allow-missing-dependencies" ]; then echo "::warning::$1; an app couldn't restore the code this package was tested with"
  else echo "::error::$1, so this package can't be published yet."; failed=1; fi
}
while read -r id range; do
  [ -z "$id" ] && continue
  wanted=$(printf '%s' "$range" | tr -d '[]()' | cut -d, -f1)
  lower=$(printf '%s' "$id" | tr '[:upper:]' '[:lower:]')
  if ! search=$(curl -fsS "https://azuresearch-usnc.nuget.org/query?q=packageid:$lower&prerelease=true&semVerLevel=2.0.0" 2>&1); then
    echo "::error::couldn't ask nuget.org who owns $id ($search); re-run when its search answers"
    failed=1
    continue
  fi
  owners=$(printf '%s' "$search" | grep -o '"owners":\[[^]]*\]' | head -1)
  if [ -n "$owners" ] && ! printf '%s' "$owners" | grep -qiF "\"$owner\""; then
    echo "::error::dependency $id on nuget.org is owned by $owners, not $owner; refusing to depend on it"
    failed=1
    continue
  fi
  versions=$(curl -fsS "https://api.nuget.org/v3-flatcontainer/$lower/index.json" 2>/dev/null || true)
  if [ -z "$owners" ] || ! printf '%s' "$versions" | grep -qiF "\"$wanted\""; then
    problem "dependency $id $wanted isn't on nuget.org: publish it first"
    continue
  fi
  # bam.base has no ProjectReferences today, so this loop doesn't run. If one is ever added, the workflow must also
  # check that sibling out at ../<id>; until then a bam.* dependency fails here (closed), with "no checkout".
  published=$(curl -fsS "https://api.nuget.org/v3-flatcontainer/$lower/$wanted/$lower.nuspec" 2>/dev/null \
    | grep -o '<repository [^>]*commit="[0-9a-f]*"' | sed 's/.*commit="\([0-9a-f]*\)"/\1/')
  built=$(git -C "../$id" rev-parse HEAD 2>/dev/null || true)
  if [ -z "$published" ] || [ "$published" != "$built" ]; then
    problem "dependency $id $wanted on nuget.org was built from ${published:-an unrecorded commit}, but this package compiled against $id ${built:-(no checkout at ../$id)}"
    continue
  fi
  echo "dependency $id $wanted: on nuget.org, owned by $owner, built from $built"
done <<< "$deps"

echo "package: $package"
echo "lib: $libs"
echo "commit: $recorded"
exit $failed
