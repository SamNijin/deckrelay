#!/usr/bin/env python3
"""Check that the app lists the license of every Android library in the release build.

Run after `flutter build apk`, which creates the Gradle wrapper and downloads the libraries.
Use --update to rewrite the list after a dependency change, then review the difference.
"""
import os
import pathlib
import re
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
ANDROID = ROOT / "mobile_app" / "android"
LICENSES = ROOT / "mobile_app" / "assets" / "licenses"
LIST = LICENSES / "android_libraries.txt"
CACHE = pathlib.Path(os.environ.get("GRADLE_USER_HOME") or pathlib.Path.home() / ".gradle")
FILES = CACHE / "caches" / "modules-2" / "files-2.1"

APACHE = {
    "apache-2.0",
    "apache 2.0",
    "apache license, version 2.0",
    "the apache license, version 2.0",
    "the apache software license, version 2.0",
}
# BSD licenses name their copyright holder, so each library needs its own text.
OWN_TEXT = {
    "androidx.camera:camera-core": "libyuv",
    "androidx.datastore:datastore-preferences-external-protobuf": "protobuf",
}
NOTICES = {"jakarta.inject:jakarta.inject-api": "jakarta-inject"}


def libraries() -> list[tuple[str, str, str]]:
    gradlew = ANDROID / ("gradlew.bat" if os.name == "nt" else "gradlew")
    if not gradlew.exists():
        sys.exit("Run `flutter build apk` first.")
    output = subprocess.run(
        [str(gradlew), "-q", ":app:dependencies", "--configuration", "releaseRuntimeClasspath"],
        cwd=ANDROID, check=True, capture_output=True, encoding="utf-8",
    ).stdout
    found = set()
    for line in output.splitlines():
        match = re.search(r"--- ([\w.-]+):([\w.-]+)(?::(\{[^}]*\}|\S+))?(?: -> (\S+))?", line)
        # "(c)" marks a version rule, not a library.
        if match and not line.endswith("(c)"):
            group, name, wanted, actual = match.groups()
            # Flutter bundles the license of its own engine.
            if group != "io.flutter" and not name.endswith("-bom"):
                found.add((group, name, actual or wanted))
    if not found:
        sys.exit("Gradle listed no libraries; the check itself needs attention.")
    return sorted(found)


def declared(group: str, name: str, version: str) -> list[str]:
    """License names in the library's metadata, or in that of its nearest parent with any."""
    poms = list((FILES / group / name / version).glob("*/*.pom"))
    if not poms:
        return []
    text = poms[0].read_text(encoding="utf-8")
    names = re.findall(r"<license>.*?<name>\s*(.*?)\s*</name>", text, re.S)
    parent = re.search(r"<parent>(.*?)</parent>", text, re.S)
    if names or not parent:
        return names
    fields = [re.search(rf"<{f}>\s*(.*?)\s*</{f}>", parent[1]) for f in ("groupId", "artifactId", "version")]
    return declared(*(field[1] for field in fields)) if all(fields) else []


def main() -> int:
    problems, lines = [], []
    for group, name, version in libraries():
        library, texts = f"{group}:{name}", []
        names = declared(group, name, version)
        if not names:
            problems.append(f"{library}:{version} declares no license")
        for license_name in names:
            if license_name.lower() in APACHE:
                texts.append("Apache-2.0")
            elif license_name == "BSD-3-Clause" and library in OWN_TEXT:
                texts.append(OWN_TEXT[library])
            else:
                problems.append(f"{library}:{version} needs a review: {license_name}")
        if library in NOTICES:
            texts.append(NOTICES[library])
        problems += [f"missing text {t}.txt" for t in texts if not (LICENSES / f"{t}.txt").exists()]
        lines.append(" ".join([f"{library}:{version}", *texts]))
    if (LICENSES / "DeckRelay.txt").read_text(encoding="utf-8") != (ROOT / "LICENSE").read_text(encoding="utf-8"):
        problems.append("assets/licenses/DeckRelay.txt differs from LICENSE")

    if not problems and "--update" in sys.argv[1:]:
        LIST.write_text("\n".join(lines) + "\n", encoding="utf-8")
    listed = LIST.read_text(encoding="utf-8").splitlines() if LIST.exists() else []
    if not problems and listed != lines:
        problems += [f"not in the list: {line}" for line in lines if line not in listed]
        problems += [f"no longer used: {line}" for line in listed if line not in lines]
        problems.append("review the change, then run scripts/android-licenses.py --update")
    for problem in problems:
        print(f"ERROR: {problem}", file=sys.stderr)
    if not problems:
        print(f"Licenses of {len(lines)} Android libraries are listed.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
