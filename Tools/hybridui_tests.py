#!/usr/bin/env python3
"""Summarises a Unity test run: compiler errors/warnings from the log and real counts from the NUnit XML.
Exit code 0 only if the results exist, at least one test ran, none failed and there were no compiler errors."""
import argparse
import os
import sys
import xml.etree.ElementTree as ElementTree


def compiler_messages(log_path):
    errors = set()
    warnings = set()
    if not os.path.exists(log_path):
        return errors, warnings
    with open(log_path, errors="replace") as log_file:
        for line in log_file:
            if "error CS" in line:
                errors.add(line.strip())
            elif "warning CS" in line:
                warnings.add(line.strip())
    return errors, warnings


def summarise(arguments):
    errors, warnings = compiler_messages(arguments.log)
    print("compiler errors: " + str(len(errors)) + "  warnings: " + str(len(warnings)))
    for line in sorted(errors) + sorted(warnings):
        print("  " + line)

    if not os.path.exists(arguments.results):
        print("NO RESULTS: " + arguments.results)
        return 1
    try:
        root = ElementTree.parse(arguments.results).getroot()
    except ElementTree.ParseError:
        print("UNREADABLE RESULTS: " + arguments.results)
        return 1

    totals = {key: int(root.get(key, "0")) for key in ("total", "passed", "failed", "skipped", "inconclusive")}
    print("{mode}: total={total} passed={passed} failed={failed} skipped={skipped} inconclusive={inconclusive}".format(
        mode=arguments.mode, **totals))
    for suite in root.iter("test-suite"):
        if suite.get("type") == "TestFixture":
            print("  " + suite.get("fullname", "") + ": " + suite.get("passed", "0") + "/" + suite.get("total", "0"))
    for case in root.iter("test-case"):
        if case.get("result") == "Failed":
            print("  FAILED " + case.get("fullname", ""))

    if errors or totals["total"] == 0 or totals["failed"] > 0:
        return 1
    return 0


def main():
    parser = argparse.ArgumentParser()
    commands = parser.add_subparsers(dest="command", required=True)
    summary_command = commands.add_parser("summary")
    summary_command.add_argument("--results", required=True)
    summary_command.add_argument("--mode", required=True)
    summary_command.add_argument("--log", required=True)
    arguments = parser.parse_args()
    return summarise(arguments)


if __name__ == "__main__":
    sys.exit(main())
