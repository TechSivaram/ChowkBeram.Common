"""Report and enforce Cobertura coverage for the test assembly."""
import os
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

report, = Path(sys.argv[1]).rglob("coverage.cobertura.xml")
root = ET.parse(report).getroot()
lines = int(root.attrib["lines-covered"]) / int(root.attrib["lines-valid"])
branches = int(root.attrib["branches-covered"]) / int(root.attrib["branches-valid"])
summary = f"Line coverage {lines:.2%}, branch coverage {branches:.2%}"
print(summary)
if "GITHUB_STEP_SUMMARY" in os.environ:
    with open(os.environ["GITHUB_STEP_SUMMARY"], "a", encoding="utf-8") as stream:
        print(summary, file=stream)
if lines < 0.85 or branches < 0.70:
    sys.exit("Minimum coverage is 85% lines and 70% branches.")
