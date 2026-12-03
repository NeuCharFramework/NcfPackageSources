"""Command-line entry point for the independent local inference runtime."""

from __future__ import annotations

import os
from pathlib import Path

import uvicorn

from .api import create_app
from .manifest import load_manifest


def main() -> None:
    manifest_path = Path(os.environ["NCF_INFERENCE_MANIFEST"]).resolve()
    model_root = Path(os.environ["NCF_INFERENCE_MODELS_ROOT"]).resolve()
    manifest = load_manifest(manifest_path, model_root)
    app = create_app(manifest)
    uvicorn.run(
        app,
        host=os.environ.get("NCF_INFERENCE_BIND_HOST", "127.0.0.1"),
        port=int(os.environ.get("NCF_INFERENCE_PORT", "8092")),
        log_level="info",
    )


if __name__ == "__main__":
    main()
