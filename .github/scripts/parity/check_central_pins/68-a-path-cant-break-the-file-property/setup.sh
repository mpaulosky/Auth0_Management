#!/usr/bin/env bash
# Makes what a file in tree/ can't hold: the folder a,b:c%d, whose ':' Windows can't check out. It is checked in as renamed/.
set -euo pipefail
mv renamed 'a,b:c%d'
