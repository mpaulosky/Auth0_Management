#!/usr/bin/env dotnet
#:include Gh.cs
#:include HtmlEntities.cs
#:include ReleasePost.cs
#:include BackfillBlogPosts.cs
#:property PublishAot=false
// Write release blog posts for past releases and refresh the release tables. BackfillBlogPosts.cs holds the logic, on ReleasePost.cs's
// posts and tables; Gh.cs the argument parser and Script.Run.
//
// Called by .github/workflows/backfill-blog-posts.yml, after a step that builds it (dotnet build .github/scripts/backfill_blog_posts.cs):
//
//     dotnet run --no-build --file .github/scripts/backfill_blog_posts.cs -- [--regenerate true] [--pr-numbers "1, 3"]
//
// and by the docs job in .github/workflows/release.yml, which names the PRs its run just released:
//
//     dotnet run --no-build --file .github/scripts/backfill_blog_posts.cs -- --wait-for-prs "187, 188" \
//         --summaries-dir "$RUNNER_TEMP/summaries" --summary-prs "187,188"
//
// Every non-draft GitHub Release names its source PR in a "Source PR: #n" line. For each release whose PR has no
// docs/blogs/<date>-pr-{n}-*.md post (or every release with --regenerate true, read without its blanks and in any case), it writes the post as
// release_post.cs does, under the release's existing tag, oldest version first. It never creates tags or Releases. Then the README,
// docs/README.md and docs/index.html tables are rebuilt once, even when no post was written, so docs/README.md follows a README-only
// [skip-release] merge. When main is already up to date, no file changes. The build's output is under the temporary folder, not the
// checkout, so the workflows' git status sees only README.md and docs/.
//
// GitHub's release list can lag a just-published Release by several seconds, so with --wait-for-prs it lists again until every named PR has
// a Release, every 2s for up to half a minute. A PR whose release failed never appears; after the last attempt the run writes what is
// listed, and the next run picks up the rest.
//
// The AI summaries (#52). Both workflows first run it in their prompts job with --prompts-dir DIR, which writes, instead of the posts and
// tables, DIR/<n>.txt: the prompt for each PR it would write a post for, Dependabot's aside. Their summarize job hands each prompt to
// Claude Code and uploads the summaries it keeps, and the docs or backfill job runs it with --summaries-dir DIR --summary-prs "n, ...".
// The folder is untrusted data: only a regular file named <n>.md for a PR in --summary-prs (any PR when it isn't given; none when it's
// empty), of at most 16 KiB of valid UTF-8, is used, and anything else is left out with a warning. Every email address in a summary that
// .github/ci/tests/config-pins.test.sh's pin_email would fail becomes "[email address removed]", with only the count logged; when that
// pattern can't be read from the work tree, the summary is dropped. A post without a summary goes out without its AI Summary section.
//
// The repository is --repo, else REPOSITORY, else GITHUB_REPOSITORY; ANTHROPIC_MODEL names the summaries' model, as release_post.cs reads
// it. Exit 0 with what it wrote logged on stdout; 1 when a gh call or a file write fails (the exception on stderr); 2 on a usage error
// (argparse's: --pr-numbers, --wait-for-prs and --summary-prs must be comma-separated PR numbers, read as str.isdigit() and int() read
// them, --prompts-dir and --summaries-dir can't be given together, an option may be given by a unique prefix of its name, and --repo is
// required when neither variable names a repository). The standard library only.
using Baseline;

return Script.Run((stdout, stderr) => BackfillBlogPosts.Command(args, stdout, stderr));
