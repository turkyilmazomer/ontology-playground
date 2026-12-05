#!/usr/bin/env python3
"""Merge Cobertura reports by line and fail when line coverage is below a minimum.

A line counts as covered when any report hits it, so assemblies exercised by several
test projects are measured once. Usage:

    python3 tools/ci/coverage-gate.py --min 80.0 TestResults/coverage.cobertura*.xml
"""
import argparse
import sys
import xml.etree.ElementTree as ElementTree
from collections import defaultdict


def merge(paths):
    lines = defaultdict(bool)
    for path in paths:
        root = ElementTree.parse(path).getroot()
        for package in root.iter("package"):
            assembly = package.get("name", "")
            for cls in package.iter("class"):
                filename = cls.get("filename", "")
                for line in cls.iter("line"):
                    key = (assembly, filename, line.get("number"))
                    lines[key] = lines[key] or int(line.get("hits", "0")) > 0
    return lines


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--min", type=float, required=True, help="minimum line coverage in percent")
    parser.add_argument("reports", nargs="+", help="Cobertura XML files")
    args = parser.parse_args()

    lines = merge(args.reports)
    if not lines:
        print("coverage-gate: no lines found in the reports", file=sys.stderr)
        return 1

    per_assembly = defaultdict(lambda: [0, 0])
    for (assembly, _, _), covered in lines.items():
        per_assembly[assembly][0] += covered
        per_assembly[assembly][1] += 1
    for assembly, (covered, total) in sorted(per_assembly.items()):
        print(f"  {assembly:50} {100 * covered / total:6.2f}% ({covered}/{total})")

    covered = sum(lines.values())
    percent = 100 * covered / len(lines)
    print(f"coverage-gate: line coverage {percent:.2f}% ({covered}/{len(lines)}), minimum {args.min:.2f}%")
    if percent < args.min:
        print("coverage-gate: FAILED, coverage is below the minimum", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
