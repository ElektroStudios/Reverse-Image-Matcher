# Reverse Image Matcher Change Log 📋

## v1.0 *(current)* 🆕
Initial Release.
#### 🚀 New Features:
    • Local reverse image matching using DINOv2 Small ONNX and spatial composition scoring.
    • DirectML GPU acceleration with adapter selection and CPU fallback.
    • Independent recursive folder scanning, persistent feature caching and ranked visual suggestions.
    • Side-by-side manual review with up to 999 candidates per image.
    • Collision-aware image renaming, configurable automatic omission of matching filenames and session undo of both rename and confirmation operations.
    • SQLite journal with recovery, database backups and XXH3-128 image identity.
    • Dark WinForms interface with full-resolution image opening, resizable activity log and keyboard-friendly navigation.
    • Model download and SHA-256 verification script, Core and WinForms regression tests, and Windows CI configuration.
