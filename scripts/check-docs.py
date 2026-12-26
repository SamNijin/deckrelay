#!/usr/bin/env python3
"""Validate the DeckRelay documentation scaffold; no runtime tests are implied."""
from pathlib import Path
from urllib.parse import unquote
import json
import os
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
FEATURES = ROOT / "docs" / "features"
BUGS = ROOT / "docs" / "bugs"
ERRORS = []

def require(condition, msg):
    if not condition:
        ERRORS.append(msg)

def read(path):
    try:
        return path.read_text(encoding="utf-8")
    except (OSError, UnicodeError) as exc:
        ERRORS.append(f"Cannot read {path.relative_to(ROOT)}: {exc}")
        return ""

def load(path, key):
    try:
        data = json.loads(read(path))
        require(data.get("schemaVersion") == 1, f"Invalid schema version: {path.name}")
        records = data[key]
        if not isinstance(records, list):
            raise TypeError(f"{key} is not a list")
        return records
    except (ValueError, KeyError, TypeError, AttributeError) as exc:
        ERRORS.append(f"Invalid registry {path.relative_to(ROOT)}: {exc}")
        return []

def valid_docs_file(base, name):
    return isinstance(name, str) and Path(name).name == name and name.endswith(".md") and (base / name).is_file()

def present(value):
    if not isinstance(value, str) or not value.strip():
        return False
    return value.strip().lower() not in {"pending", "unknown", "not run", "none", "tbd", "n/a"}

features = load(FEATURES / "registry.json", "features")
bugs = load(BUGS / "registry.json", "bugs")
feature_index = read(FEATURES / "README.md")
bug_index = read(BUGS / "README.md")
feature_ids, test_ids, feature_paths, bug_ids, bug_paths = set(), set(), set(), set(), set()
feature_status = {"planned", "deferred", "in_progress", "implemented", "verified", "released", "retired"}
bug_status = {"reported", "triaged", "reproduced", "in_progress", "fixed", "released", "cannot_reproduce", "duplicate", "closed_not_planned"}
for entry in features:
    if not isinstance(entry, dict):
        ERRORS.append("Non-object feature registry entry")
        continue
    fid = entry.get("id", "")
    status, release, path = entry.get("status"), entry.get("release"), entry.get("path")
    if not isinstance(fid, str):
        ERRORS.append("Feature ID must be a string")
        continue
    require(bool(re.fullmatch(r"F-\d{3,}", fid)), f"Invalid feature ID: {fid}")
    require(fid not in feature_ids, f"Duplicate feature ID: {fid}")
    feature_ids.add(fid)
    require(isinstance(status, str) and status in feature_status, f"{fid}: unknown status {status}")
    require(isinstance(release, str) and bool(re.fullmatch(r"V\d+\.\d+", release)), f"{fid}: invalid release")
    require(valid_docs_file(FEATURES, path), f"{fid}: missing/invalid feature doc {path}")
    if not valid_docs_file(FEATURES, path):
        continue
    require(path not in feature_paths, f"{fid}: duplicate feature path {path}")
    feature_paths.add(path)
    text = read(FEATURES / path)
    require(text.startswith(f"# {fid} "), f"{fid}: heading ID mismatch")
    require(f"- Release: {release}\n" in text and f"- Status: {status}\n" in text, f"{fid}: doc/registry metadata mismatch")
    require(f"| {fid} | [{entry.get('title')}]({path}) | {release} | {status} |" in feature_index, f"{fid}: human index row mismatch")
    for heading in ("Purpose", "User flow and requirements", "Modules and responsibilities", "Contract and state", "Failure handling and privacy", "Acceptance and test plan", "Implementation and test evidence"):
        require(f"## {heading}\n" in text, f"{fid}: missing {heading}")
    tests = entry.get("tests", [])
    require(isinstance(tests, list) and bool(tests), f"{fid}: no tests")
    if not isinstance(tests, list):
        continue
    for tid in tests:
        if not isinstance(tid, str):
            ERRORS.append(f"{fid}: invalid test ID")
            continue
        require(bool(re.fullmatch(fr"TC-{re.escape(fid)}-\d{{2,}}", tid)), f"{fid}: malformed test ID {tid}")
        require(tid not in test_ids, f"Duplicate test ID {tid}")
        test_ids.add(tid)
        require(f"| {tid} |" in text, f"{fid}: test missing from doc {tid}")
        if status in {"verified", "released"}:
            require(bool(re.search(fr"^\| {re.escape(tid)} \|.*\| (?:Passed|Pass) \|$", text, re.M | re.I)), f"{fid}: {tid} has no passing result")
    if status in {"verified", "released"}:
        require(isinstance(entry.get("evidence"), list) and any(present(x) for x in entry["evidence"]), f"{fid}: verified/released requires evidence links or report references")
    if status == "released":
        require(present(entry.get("releaseTag")), f"{fid}: released requires actual releaseTag")
for entry in features:
    if isinstance(entry, dict):
        deps = entry.get("depends", [])
        require(isinstance(deps, list), f"{entry.get('id')}: depends must be a list")
        if isinstance(deps,list):
            for dep in deps:
                require(isinstance(dep, str) and dep in feature_ids and dep != entry.get("id"), f"{entry.get('id')}: invalid or self dependency {dep}")
require(set(p.name for p in FEATURES.glob("F-*.md")) == feature_paths, "Unregistered feature docs or missing registry entries")

for entry in bugs:
    if not isinstance(entry, dict):
        ERRORS.append("Non-object bug registry entry")
        continue
    bid, status, path = entry.get("id", ""), entry.get("status"), entry.get("path")
    if not isinstance(bid, str):
        ERRORS.append("Bug ID must be a string")
        continue
    require(bool(re.fullmatch(r"BUG-\d{4,}", bid)), f"Invalid bug ID {bid}")
    require(bid not in bug_ids, f"Duplicate bug ID {bid}")
    bug_ids.add(bid)
    require(isinstance(status,str) and status in bug_status, f"{bid}: unknown status")
    require(entry.get("severity") in {"critical", "high", "medium", "low", "triage_pending"}, f"{bid}: severity missing")
    require(present(entry.get("issue")), f"{bid}: issue link missing")
    affected = entry.get("featureIds", [])
    require(isinstance(affected, list) and bool(affected) and all(isinstance(x,str) and x in feature_ids for x in affected), f"{bid}: affected feature IDs invalid")
    require(valid_docs_file(BUGS, path), f"{bid}: missing bug document")
    if not valid_docs_file(BUGS, path):
        continue
    require(path not in bug_paths, f"{bid}: duplicate bug doc {path}")
    bug_paths.add(path)
    text = read(BUGS / path)
    require(text.startswith(f"# {bid} ") and f"- Status: {status}\n" in text, f"{bid}: doc metadata mismatch")
    require(f"| {bid} |" in bug_index and f"]({path})" in bug_index, f"{bid}: missing human index row")
    for heading in ("Symptoms and expected behavior", "Reproduction", "Root cause", "Workaround", "Solution", "Regression and verification", "Resolution and release"):
        require(f"## {heading}\n" in text, f"{bid}: missing {heading}")
    if status in {"fixed", "released"}:
        for field in ("rootCause", "solutionSummary", "verificationEvidence", "mergedPR"):
            require(present(entry.get(field)), f"{bid}: fixed/released requires {field}")
        tests = entry.get("regressionTests")
        require(isinstance(tests, list) and bool(tests) and all(present(x) for x in tests), f"{bid}: fixed/released requires regression test IDs")
    if status == "released":
        require(present(entry.get("fixedVersion")), f"{bid}: released requires fixedVersion")
require(set(p.name for p in BUGS.glob("BUG-*.md")) == bug_paths, "Unregistered bug docs or missing registry entries")

# Ignore dependency and build trees; only authored project Markdown is in scope.
skip = {".git", ".dart_tool", ".gradle", ".vs", "build", "bin", "obj", "node_modules", "dist", "artifacts", "coverage", "vendor"}
markdown_count = 0
for current, dirs, files in os.walk(ROOT):
    here = Path(current)
    if here != ROOT:
        require(".git" not in dirs and ".git" not in files, f"Nested Git repository: {here.relative_to(ROOT)}")
    dirs[:] = [d for d in dirs if d not in skip]
    for filename in files:
        if not filename.endswith(".md"):
            continue
        path = here / filename
        markdown_count += 1
        text = read(path)
        for destination in re.findall(r"\]\(([^)]+)\)", text):
            link = destination.strip().split("#", 1)[0]
            if not link or re.match(r"^[A-Za-z][A-Za-z0-9+.-]*:", link):
                continue
            link = unquote(link.split(' "', 1)[0].strip("<>"))
            target = (path.parent / link).resolve()
            require(target == ROOT or ROOT in target.parents, f"{path.relative_to(ROOT)}: link escapes root: {destination}")
            require(target.exists(), f"{path.relative_to(ROOT)}: broken link: {destination}")
for app in ("mobile_app","desktop_companion"):
    require((ROOT / app / "README.md").is_file(), f"Required application folder missing: {app}")
require(not (ROOT / ".gitmodules").exists(), "Nested submodules are not allowed")
if ERRORS:
    print("\n".join(f"ERROR: {msg}" for msg in ERRORS), file=sys.stderr)
    sys.exit(1)
print(f"Documentation structure valid: {len(feature_ids)} feature docs, {len(test_ids)} acceptance IDs, {len(bug_ids)} accepted bug records, {markdown_count} Markdown files. Runtime tests are separate.")
