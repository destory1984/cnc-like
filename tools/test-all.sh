#!/usr/bin/env bash
# Runs EditMode then PlayMode tests. Exit 1 if either fails.
cd "$(dirname "$0")/.." || exit 1
powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-tests.ps1 -Platform EditMode || exit 1
powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-tests.ps1 -Platform PlayMode || exit 1
