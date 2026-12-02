#!/usr/bin/env bash
EMAIL_OUTSIDE_ALLOWLIST='[A-Za-z0-9._%+-]@(?!(?:[A-Za-z0-9-]+\.)*(?:[Gg][Ii][Tt][Hh][Uu][Bb]\.[Cc][Oo][Mm]|[Aa][Nn][Tt][Hh][Rr][Oo][Pp][Ii][Cc]\.[Cc][Oo][Mm]|[Ee][Xx][Aa][Mm][Pp][Ll][Ee]\.(?:[Cc][Oo][Mm]|[Oo][Rr][Gg]|[Nn][Ee][Tt])|[A-Za-z0-9-]+\.(?:[Tt][Ee][Ss][Tt]|[Ee][Xx][Aa][Mm][Pp][Ll][Ee]|[Ii][Nn][Vv][Aa][Ll][Ii][Dd]|[Ll][Oo][Cc][Aa][Ll][Hh][Oo][Ss][Tt]))(?![A-Za-z0-9-]|\.[A-Za-z0-9]))[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}(?![A-Za-z0-9_])'
pin_email() { unmatched "$EMAIL_OUTSIDE_ALLOWLIST" .github/ci/tests/config-pins.test.sh; }
