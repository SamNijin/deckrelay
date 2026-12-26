#!/usr/bin/env python3
"""Fail if an APK has unexpected permissions or analytics components (ADR-0008)."""
import os
import pathlib
import re
import subprocess
import sys

ALLOWED = {
    "android.permission.INTERNET",
    "android.permission.CAMERA",
    "android.permission.ACCESS_NETWORK_STATE",
}
# Android adds this app-private permission to every app that uses AndroidX.
PRIVATE_SUFFIX = ".DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION"
FORBIDDEN = ("com.google.mlkit", "com.google.android.gms", "com.google.android.datatransport")


def find_aapt2() -> str:
    sdk = os.environ.get("ANDROID_HOME") or os.environ.get("ANDROID_SDK_ROOT")
    if not sdk:
        sys.exit("Set ANDROID_HOME to the Android SDK folder.")
    name = "aapt2.exe" if os.name == "nt" else "aapt2"
    tools = sorted(pathlib.Path(sdk, "build-tools").glob(f"*/{name}"))
    if not tools:
        sys.exit(f"No aapt2 found under {sdk}/build-tools.")
    return str(tools[-1])


def main() -> int:
    if len(sys.argv) != 2:
        sys.exit("Usage: check-apk.py path/to/app.apk")
    apk, aapt2 = sys.argv[1], find_aapt2()

    def dump(*args: str) -> str:
        return subprocess.run(
            [aapt2, "dump", *args, apk], check=True, capture_output=True, encoding="utf-8"
        ).stdout

    permissions = set(re.findall(r"^uses-permission[^:]*: name='([^']+)'", dump("permissions"), re.M))
    if "android.permission.INTERNET" not in permissions:
        sys.exit("Could not read the permissions; the check itself needs attention.")
    manifest = dump("xmltree", "--file", "AndroidManifest.xml")
    problems = [
        f"unexpected permission {p}"
        for p in sorted(permissions - ALLOWED)
        if not p.endswith(PRIVATE_SUFFIX)
    ] + [f"forbidden component {name}" for name in FORBIDDEN if name in manifest]
    for problem in problems:
        print(f"ERROR: {problem}", file=sys.stderr)
    if not problems:
        print("APK permissions and components are as expected.")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
