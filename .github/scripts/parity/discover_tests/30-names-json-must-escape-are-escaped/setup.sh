#!/usr/bin/env bash
# Makes what a file in tree/ can't hold: the folders Q"uote\Back and T<tab>ab, whose '"', '\' and tab Windows can't check out.
# They are checked in as quote-back/ and tab/.
set -euo pipefail
mv -- tests/quote-back 'tests/Q"uote\Back'
mv -- tests/tab $'tests/T\tab'
