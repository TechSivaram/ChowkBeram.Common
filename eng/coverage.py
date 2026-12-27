"""Merge coverage from a single test run and enforce the repository gates."""
import hashlib
import os
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from pathlib import Path


def read_xml(path, expected):
    try:
        root = ET.parse(path).getroot()
    except (ET.ParseError, OSError) as error:
        raise ValueError(f"Cannot read {path}: {error}") from error
    if root.tag != expected:
        raise ValueError(f"{path}: expected <{expected}>, found <{root.tag}>")
    return root


def counts(path):
    root = read_xml(path, "coverage")
    pairs = []
    for metric in ("lines", "branches"):
        try:
            covered = int(root.attrib[f"{metric}-covered"])
            valid = int(root.attrib[f"{metric}-valid"])
        except (KeyError, ValueError) as error:
            raise ValueError(f"{path}: missing or invalid {metric} counts: {error}") from error
        if not 0 <= covered <= valid:
            raise ValueError(f"{path}: inconsistent {metric} counts ({covered}/{valid})")
        pairs.append((covered, valid))
    return pairs


def merge(results):
    reports = sorted(results.rglob("coverage.cobertura.xml"))
    if not reports:
        raise ValueError(f"No Cobertura report found under {results}")

    # TRX copies collector attachments under In/<host>. Identical copies add no data.
    unique = {}
    for report in reports:
        data = counts(report)
        detail = report.with_name("coverage.opencover.xml")
        if detail.exists():
            if read_xml(detail, "CoverageSession").find("Modules/Module") is None:
                raise ValueError(f"{detail}: missing OpenCover modules")
        else:
            detail = None
        key = tuple(hashlib.sha256(path.read_bytes()).digest()
                    for path in (report, detail) if path)
        unique[key] = (report, detail, data)

    if len(unique) == 1:
        return next(iter(unique.values()))[2]

    # OpenCover identifies individual branch paths, unlike Cobertura percentages.
    use_details = all(detail for _, detail, _ in unique.values())
    inputs = []
    for report, detail, _ in unique.values():
        if not use_details and read_xml(report, "coverage").find(".//class/lines/line") is None:
            raise ValueError(f"{report}: distinct reports need per-line coverage to merge")
        inputs.append(str((detail if use_details else report).resolve()))

    with tempfile.TemporaryDirectory() as output:
        command = ["dotnet", "tool", "run", "reportgenerator", "--",
                   "-reports:" + ";".join(inputs), "-targetdir:" + output,
                   "-reporttypes:Cobertura", "-verbosity:Error"]
        result = subprocess.run(command, cwd=Path(__file__).resolve().parents[1],
                                capture_output=True, text=True)
        # ReportGenerator can skip a broken input while still writing a partial report.
        if result.returncode or "Error during reading report" in result.stdout + result.stderr:
            raise ValueError("Coverage merge failed. Run 'dotnet tool restore'. "
                             + result.stdout + result.stderr)
        return counts(Path(output) / "Cobertura.xml")


def main(results):
    (lines, total_lines), (branches, total_branches) = merge(results)
    if not total_lines or not total_branches:
        raise ValueError("No measurable lines or branches. Check coverage instrumentation.")
    summary = (f"Line coverage {lines / total_lines:.2%}, "
               f"branch coverage {branches / total_branches:.2%}")
    print(summary)
    if "GITHUB_STEP_SUMMARY" in os.environ:
        with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as stream:
            print(summary, file=stream)
    if lines * 100 < total_lines * 85 or branches * 100 < total_branches * 70:
        sys.exit("Minimum coverage is 85% lines and 70% branches.")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("Usage: python eng/coverage.py RESULTS_DIRECTORY")
    try:
        main(Path(sys.argv[1]))
    except (OSError, ValueError) as error:
        sys.exit(f"Coverage error: {error}")
