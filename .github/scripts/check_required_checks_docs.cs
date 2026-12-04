#!/usr/bin/env dotnet
#:include Gh.cs
#:include ../../tests/Workflows.Tests/Rules/RequiredChecksRule.cs
#:include CheckRequiredChecksDocs.cs
#:property PublishAot=false
// Fail when docs/PROCESS.md's Required checks list, or a ci.yml job comment, disagrees with the checks main's ruleset (main-rules)
// requires. CheckRequiredChecksDocs.cs holds the logic, Gh.cs the argument parser and Script.Run, and
// tests/Workflows.Tests/Rules/RequiredChecksRule.cs the list and the parsing. That file is the only copy of the list: Workflows.Tests'
// RequiredChecksDocsTests runs it too, in the test matrix (#229).
//
// Run by the Hook tests job in .github/workflows/ci.yml on every PR, docs-only included, after a step that builds it
// (dotnet build .github/scripts/check_required_checks_docs.cs). CI runs the PR's own copy, unlike the other checkers #256 moved to the
// base's (Mal's ruling on #313): it checks docs against a list the ruleset mirrors and calls no API, so a PR that guts it can only let its
// docs misstate the list, while the base's copy would fail every PR that changes the list:
//
//     dotnet run --no-build --file .github/scripts/check_required_checks_docs.cs -- --root .
//
// The test matrix skips on a PR that changes only docs (Q58 b), and a docs-only PR that edits docs/PROCESS.md is the one most likely to
// change the list. A wrong list would then merge, caught only on main (#239).
//
// It reads docs/PROCESS.md and .github/workflows/ci.yml under --root. Each finding is one ::error:: line, with %, CR and LF in the
// runner's escapes. It reads the list only from the bullet a reader sees, never from an HTML comment or a code block. It fails on
// any non-ASCII letter or mark in the doc, on a named entity it doesn't decode, and on more than one mention of "required checks"
// (Q93 1 on #249): every mention is a label, so the doc holds the words once, in the bullet. A mention is counted on the text as a
// reader sees it, not on its spelling: tags with their attributes, comments, images and link targets dropped, escapes and entities
// decoded, NFKC, then only letters and digits kept, lower-cased. "requiredchecks" anywhere in that text is a mention: in a table, a
// heading or a sentence, after any separator or none, and inside a longer word ("requiredchecksum"), which fails closed. The text a
// reader can't see, in comments and code blocks, is folded the same way and its mentions count too. There are eight readings: a mask
// (Hidden, erring toward hiding, or SurelyHidden, erring toward showing) by tags dropped or kept by images and link targets dropped or
// kept (River's R1, Q97 1). Every reading must count exactly one mention, and the bullet's label must match as written, with no tag,
// entity or escape (G4 on round 6). A lone CR is a line break, as GitHub reads it (G5). It refuses, naming the feature and its line,
// rather than decoding them (Mal's F10-F12, Q97 1). Anywhere in the doc, comments and code included: a ```math fence (G1), a
// ```mermaid one (G11, Q107 1) or a ```geojson, ```topojson or ```stl one (J4, Q112 1) anywhere on a line, any whitespace before
// the word (J1); a fence or comment opener after an indent, a quote or a list marker (H1); one after a shown line starting, after
// any indent, quote or list marker, with "<" and a letter, "/", "?" or "!", an HTML block's start or an autolink (H2, K5); a
// control character other than a tab or a line feed, or an entity for any (J1, Q111 1); "--!>", which HTML5 reads as a comment's
// end (J2); a first line starting "---", front matter (J5); and "<!-->" or "<!--->", which GitHub reads as a whole empty comment
// though the guard's Hidden mask read it as opening one to the next "-->" (River's R2). A fence, "--!>" and an empty comment are
// looked for raw and decoded, an opener raw only. In the text SurelyHidden shows (G2), where only a
// comment or a fence that opens at a line's start and closes hides anything: TeX math (any "$"), a footnote ("[^"), an image ("![",
// <img> or <image>, H11), a <pre> with an attribute (H10: GitHub draws <pre lang="mermaid">), a Tag match that isn't a CommonMark tag
// or autolink, follows an odd run of backslashes, or holds "<" or a backtick past its first character (G3, H3), and a link target
// holding whitespace or "[".
//
// Exit 0 when both agree with the list; 1 on any finding, or when a file can't be read; 2 on a usage error (argparse's: --root is
// required). The standard library only.
using Baseline;

return Script.Run((stdout, stderr) => CheckRequiredChecksDocs.Run(args, stdout, stderr));
