"""Regression tests for the coverage CLI. Run after dotnet tool restore."""
import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


def totals(lines=85, branches=70):
    return (f'<coverage lines-covered="{lines}" lines-valid="100" '
            f'branches-covered="{branches}" branches-valid="100"/>')


def detailed(filename, hits):
    rows = "".join(
        f'<line number="{i}" hits="{hit}" branch="true" '
        f'condition-coverage="{100 * hit}% ({2 * hit}/2)">'
        f'<conditions><condition number="0" type="jump" coverage="{100 * hit}%"/>'
        '</conditions></line>' for i, hit in enumerate(hits, 1)
    )
    return f"""<coverage lines-covered="{sum(hits)}" lines-valid="{len(hits)}"
        branches-covered="{sum(hits) * 2}" branches-valid="{len(hits) * 2}">
        <sources><source>.</source></sources>
        <packages><package name="Sample"><classes>
        <class name="{Path(filename).stem}" filename="{filename}">
        <methods/><lines>{rows}</lines></class>
        </classes></package></packages></coverage>"""


def branch_detail(path):
    return f"""<CoverageSession><Modules><Module hash="a">
      <ModulePath>Sample.dll</ModulePath><ModuleName>Sample</ModuleName>
      <Files><File uid="1" fullPath="Foo.cs"/></Files>
      <Classes><Class><FullName>Foo</FullName><Methods>
      <Method cyclomaticComplexity="2" nPathComplexity="2" isGetter="False" isSetter="False"
              isConstructor="False" isStatic="True" sequenceCoverage="100" branchCoverage="50">
        <Summary numSequencePoints="1" visitedSequencePoints="1"
                 numBranchPoints="2" visitedBranchPoints="1"/>
        <MetadataToken>1</MetadataToken><Name>System.Void Foo::Run()</Name>
        <FileRef uid="1"/><SequencePoints>
          <SequencePoint vc="1" sl="1" el="1" sc="1" ec="2" fileid="1" uspid="1" ordinal="0" bec="2" bev="1"/>
        </SequencePoints><BranchPoints>
          <BranchPoint vc="{1-path}" ordinal="0" path="0" offset="3" offsetend="5" sl="1" fileid="1"/>
          <BranchPoint vc="{path}" ordinal="1" path="1" offset="3" offsetend="8" sl="1" fileid="1"/>
        </BranchPoints>
      </Method></Methods></Class></Classes>
    </Module></Modules></CoverageSession>"""


class CoverageGateTests(unittest.TestCase):
    def check_gate(self, *reports, details=None):
        with tempfile.TemporaryDirectory() as directory:
            for index, report in enumerate(reports):
                folder = ("collector", "trx/In/host", "other")[index]
                path = Path(directory, folder, "coverage.cobertura.xml")
                path.parent.mkdir(parents=True)
                path.write_text(report, encoding="utf-8")
                if details:
                    path.with_name("coverage.opencover.xml").write_text(details[index], encoding="utf-8")
            summary = Path(directory, "summary")
            result = subprocess.run(
                [sys.executable, Path(__file__).with_name("coverage.py"), directory],
                capture_output=True, text=True,
                env={**os.environ, "GITHUB_STEP_SUMMARY": str(summary)},
            )
            if result.returncode == 0:
                self.assertEqual(summary.read_text(encoding="utf-8"), result.stdout)
            return result

    def test_single_and_trx_duplicate_at_threshold(self):
        for reports in ((totals(),), (totals(), totals())):
            result = self.check_gate(*reports)
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertEqual(result.stdout.strip(), "Line coverage 85.00%, branch coverage 70.00%")

    def test_complementary_hits_on_same_source_are_unioned(self):
        result = self.check_gate(detailed("Foo.cs", [1, 0]), detailed("Foo.cs", [0, 1]))
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(result.stdout.strip(), "Line coverage 100.00%, branch coverage 100.00%")

    def test_same_cobertura_counts_can_cover_opposite_paths(self):
        report = '<coverage lines-covered="1" lines-valid="1" branches-covered="1" branches-valid="2"/>'
        result = self.check_gate(report, report, details=[branch_detail(0), branch_detail(1)])
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(result.stdout.strip(), "Line coverage 100.00%, branch coverage 100.00%")

    def test_duplicate_cannot_outweigh_distinct_uncovered_file(self):
        covered = detailed("Foo.cs", [1, 1, 1])
        result = self.check_gate(covered, covered, detailed("Bar.cs", [0]))
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(result.stdout.strip(), "Line coverage 75.00%, branch coverage 75.00%")

    def test_missing_or_malformed_report_fails_even_with_valid_neighbor(self):
        self.assertIn("No Cobertura report", self.check_gate().stderr)
        for invalid in ("<coverage", "<wrong/>", "<coverage/>", totals(-1), totals(101)):
            with self.subTest(invalid=invalid):
                result = self.check_gate(totals(), invalid)
                self.assertNotEqual(result.returncode, 0)
                self.assertIn("coverage.cobertura.xml", result.stderr)
                self.assertNotIn("Traceback", result.stderr)

    def test_summary_only_reports_cannot_be_safely_combined(self):
        result = self.check_gate(totals(), totals(95, 80))
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("per-line coverage", result.stderr)

    def test_duplicate_reports_still_enforce_both_thresholds(self):
        for report in (totals(84, 100), totals(100, 69)):
            result = self.check_gate(report, report)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("Minimum coverage", result.stderr)


if __name__ == "__main__":
    unittest.main()
