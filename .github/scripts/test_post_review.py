"""Tests for post_review.py (linkify, diff placement) and the review prompt."""

import argparse
import contextlib
import io
import unittest

import post_review
import run_review

REPO = "kappmeier/gravo"
SHA = "abc123"


class LinkifyTextTest(unittest.TestCase):
    def test_bare_path_line_becomes_blob_link(self):
        out = post_review.linkify_text("see GravoCore/Deck.vb:42 for details", REPO, SHA)
        self.assertEqual(
            out,
            "see [GravoCore/Deck.vb:42]"
            "(https://github.com/kappmeier/gravo/blob/abc123/GravoCore/Deck.vb#L42) for details",
        )

    def test_backticked_path_line_loses_backticks_and_links(self):
        out = post_review.linkify_text("in `GravoCore/Deck.vb:42` the call is wrong", REPO, SHA)
        self.assertEqual(
            out,
            "in [GravoCore/Deck.vb:42]"
            "(https://github.com/kappmeier/gravo/blob/abc123/GravoCore/Deck.vb#L42)"
            " the call is wrong",
        )

    def test_backticked_path_without_line_links_without_fragment(self):
        out = post_review.linkify_text("see `post_review.py`", REPO, SHA)
        self.assertEqual(
            out,
            "see [post_review.py]"
            "(https://github.com/kappmeier/gravo/blob/abc123/post_review.py)",
        )

    def test_backticked_dot_path_line_links(self):
        out = post_review.linkify_text("see `.github/workflows/ai-review.yml:14`", REPO, SHA)
        self.assertEqual(
            out,
            "see [.github/workflows/ai-review.yml:14]"
            "(https://github.com/kappmeier/gravo/blob/abc123/.github/workflows/ai-review.yml#L14)",
        )

    def test_backticked_non_path_stays(self):
        text = "the `summary` key and `--pr` flag"
        self.assertEqual(post_review.linkify_text(text, REPO, SHA), text)

    def test_backticked_code_identifier_stays_plain(self):
        """Tests that backticked identifiers with dots are not linkified.

        The dot does not identify a file suffix."""
        text = "see `DbSchemaVersion.Equals` and `version.Minor`"
        self.assertEqual(post_review.linkify_text(text, REPO, SHA), text)

    def test_backticked_file_name_links(self):
        """Tests that backticked file names are linkified."""
        out = post_review.linkify_text("see `Properties.vb`", REPO, SHA)
        self.assertEqual(
            out,
            "see [Properties.vb]"
            "(https://github.com/kappmeier/gravo/blob/abc123/Properties.vb)",
        )

    def test_backticked_gitignore_links(self):
        """Tests that backticked dotfiles are linkified."""
        out = post_review.linkify_text("see `.gitignore`", REPO, SHA)
        self.assertEqual(
            out,
            "see [.gitignore]"
            "(https://github.com/kappmeier/gravo/blob/abc123/.gitignore)",
        )

    def test_existing_urls_are_not_rewritten(self):
        text = (
            "see https://github.com/kappmeier/gravo/blob/abc123/GravoCore/Deck.vb#L42 "
            "and https://host:8080/x"
        )
        self.assertEqual(post_review.linkify_text(text, REPO, SHA), text)

    def test_file_url_quotes_path_and_appends_line_fragment(self):
        self.assertEqual(
            post_review.file_url("my dir/F.vb", 3, REPO, SHA),
            "https://github.com/kappmeier/gravo/blob/abc123/my%20dir/F.vb#L3",
        )

    def test_multiple_refs_in_one_text_all_linkified(self):
        out = post_review.linkify_text("GravoCore/Deck.vb:42 and `GravoApp/App.axaml:7`", REPO, SHA)
        self.assertEqual(
            out,
            "[GravoCore/Deck.vb:42]"
            "(https://github.com/kappmeier/gravo/blob/abc123/GravoCore/Deck.vb#L42)"
            " and [GravoApp/App.axaml:7]"
            "(https://github.com/kappmeier/gravo/blob/abc123/GravoApp/App.axaml#L7)",
        )

    def test_empty_repository_leaves_text_unchanged(self):
        self.assertEqual(post_review.linkify_text("GravoCore/Deck.vb:42", "", SHA),
                         "GravoCore/Deck.vb:42")


SAMPLE_DIFF = """diff --git a/GravoCore/Deck.vb b/GravoCore/Deck.vb
--- a/GravoCore/Deck.vb
+++ b/GravoCore/Deck.vb
@@ -1,2 +1,3 @@
 context
+added line
-old line
@@ -10,1 +11,1 @@
+another
"""


class DiffPlacementTest(unittest.TestCase):
    def test_parse_diff_lines_collects_new_side_lines(self):
        lines = post_review.parse_diff_lines(SAMPLE_DIFF)
        self.assertEqual(
            lines,
            {("GravoCore/Deck.vb", 1), ("GravoCore/Deck.vb", 2), ("GravoCore/Deck.vb", 11)},
        )

    def test_split_findings_keeps_inline_comments_on_diff_lines(self):
        findings = [
            post_review.ReviewFinding("GravoCore/Deck.vb", 2, "on added line"),
            post_review.ReviewFinding("GravoCore/Deck.vb", 1, "on context line"),
            post_review.ReviewFinding("GravoCore/Deck.vb", 99, "off diff"),
        ]
        inline, off = post_review.split_findings(findings,
                                                 post_review.parse_diff_lines(SAMPLE_DIFF))
        self.assertEqual([f.line for f in inline], [2, 1])
        self.assertEqual([f.line for f in off], [99])


class ReviewPromptTest(unittest.TestCase):
    """Tests for the review prompt template.
    
    These tests check that the review prompt template contains certain instructions. Given the
    non-deterministic nature of AI-generated content, testing the presence of key instructions
    is the best we can.
    """

    def test_template_formats_and_asks_for_short_lines(self):
        """Asserts that the review prompt asks for short lines in comments."""
        template = run_review.load_prompt_template()
        rendered = template.format(readme="", solution="", layout="", pr_number="27", diff="")
        self.assertIn("80 to 100", rendered)

    def test_template_tells_reviewer_to_quote_the_added_line(self):
        """Asserts that the review prompt asks to quote the exact added line in each comment."""
        template = run_review.load_prompt_template()
        rendered = template.format(readme="", solution="", layout="", pr_number="37", diff="")
        self.assertIn("quote the exact added", rendered)


class PostInlineCommentArgsTest(unittest.TestCase):
    """Checks the field flags of the inline-comment gh api call."""

    def test_line_is_sent_as_raw_field_so_api_gets_an_integer(self):
        """Sends line as a raw -F field so the API receives an integer."""
        args = argparse.Namespace(pr="34", commit=SHA, dry_run=True)
        finding = post_review.ReviewFinding("GravoApp/Views/KanaInputBehavior.cs", 32, "fix this")
        buffer = io.StringIO()
        with contextlib.redirect_stdout(buffer):
            post_review.post_inline_comment(args, REPO, finding)
        printed = buffer.getvalue()
        self.assertIn("-F line=32", printed)
        self.assertNotIn("-f line=32", printed)
        self.assertIn(f"-f commit_id={SHA}", printed)


if __name__ == "__main__":
    unittest.main()
