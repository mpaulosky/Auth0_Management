#!/usr/bin/env bash
# Sourced by each check_gh_repo case's setup.sh: copies the case's fixture/ into PARITY_SCRATCH (run/scratch, the folder beside the
# one the checker runs in, which the case's args name as ../scratch) and gives each path its real name, then the setup.sh goes on
# to make what a checked-in file can't hold (an empty folder, a symlink, a name with a newline in it).
#
# The checker runs in an empty folder and writes nothing, so nothing is left in it for expected.tree/ to hold, and the files it
# reads stay outside it. A fixture's names keep it out of the repo's own checks and loadable on every checkout: a folder whose
# name starts with a dot is checked in as dot-<rest>, and every file has .fixture added (so no fixture is a .sh shellcheck and
# shfmt lint, or a .md markdownlint reads). A file over 16 KiB is checked in gzipped, as <name>.gz.fixture.
set -euo pipefail
case_folder="$(cd "$(dirname "${BASH_SOURCE[1]}")" && pwd)"
cd "$PARITY_SCRATCH"
cp -R -- "$case_folder/fixture/." .
rm -f -- .gitkeep
# Deepest first, so a folder is renamed after what is in it.
while IFS= read -r -d '' path; do
	name="${path##*/}"
	folder="${path%/*}"
	real="${name%.fixture}"
	real="${real%.gz}"
	[[ "$real" != dot-* ]] || real=".${real#dot-}"
	if [[ "$name" == *.gz.fixture ]]; then
		gzip -dc -- "$path" > "$folder/$real"
		rm -- "$path"
	elif [[ "$real" != "$name" ]]; then
		mv -- "$path" "$folder/$real"
	fi
done < <(find . -depth -mindepth 1 -print0)
