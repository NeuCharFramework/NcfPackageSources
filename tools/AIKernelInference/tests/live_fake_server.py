"""Local authenticated HTTP fake Runtime for the NCF live client smoke test."""

from pathlib import Path

import uvicorn

from inference_runtime.api import create_app
from inference_runtime.manifest import DeploymentManifest


class FakeRuntime:
    loaded = True

    def chat(self, messages, max_tokens):
        return "live-ok"


manifest = DeploymentManifest(
    runtime_id="live-test-runtime",
    model_id="live-test-model",
    base_model_id="live-test-base",
    base_model_fingerprint="a" * 64,
    runtime_kind="test-fake",
    backend="cpu",
    base_model_path=Path("/tmp"),
    adapter_path=Path("/tmp"),
    capability_profile={"chat": True},
)

app = create_app(
    manifest,
    runtime=FakeRuntime(),
    inference_key="live-inference-key-012345678901234567890123",
)

if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=8094, log_level="warning")
