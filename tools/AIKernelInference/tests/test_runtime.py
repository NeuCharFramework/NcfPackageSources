import json
import tempfile
import unittest
from pathlib import Path

from fastapi.testclient import TestClient

from inference_runtime.api import create_app
from inference_runtime.manifest import ManifestError, load_manifest


KEY = "inference-test-key-012345678901234567890123"


class FakeRuntime:
    loaded = False

    def chat(self, messages, max_tokens):
        self.loaded = True
        return f"received:{messages[-1]['content']}:{max_tokens}"


class InferenceRuntimeTests(unittest.TestCase):
    def test_manifest_rejects_path_escape(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / "base").mkdir()
            (root / "adapter").mkdir()
            manifest = root / "manifest.json"
            manifest.write_text(json.dumps({
                "runtimeId": "runtime-1",
                "modelId": "model-1",
                "baseModelId": "base",
                "baseModelFingerprint": "a" * 64,
                "runtimeKind": "transformers-peft",
                "backend": "cpu",
                "baseModelPath": "../outside",
                "adapterPath": "adapter",
            }), encoding="utf-8")
            with self.assertRaises(ManifestError):
                load_manifest(manifest, root)

    def test_manifest_loads_only_bounded_regular_directories(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / "base").mkdir()
            (root / "adapter").mkdir()
            manifest_path = root / "manifest.json"
            manifest_path.write_text(json.dumps({
                "runtimeId": "runtime-1",
                "modelId": "model-1",
                "baseModelId": "base",
                "baseModelFingerprint": "a" * 64,
                "runtimeKind": "transformers-peft",
                "backend": "cpu",
                "baseModelPath": "base",
                "adapterPath": "adapter",
                "capabilityProfile": {"chat": True},
            }), encoding="utf-8")
            result = load_manifest(manifest_path, root)
            self.assertEqual("model-1", result.model_id)
            self.assertTrue(result.base_model_path.is_dir())
            self.assertTrue(result.adapter_path.is_dir())

    def test_api_requires_key_and_exposes_openai_compatible_contract(self):
        from inference_runtime.manifest import DeploymentManifest

        manifest = DeploymentManifest(
            runtime_id="runtime-1",
            model_id="model-1",
            base_model_id="base",
            base_model_fingerprint="a" * 64,
            runtime_kind="transformers-peft",
            backend="cpu",
            base_model_path=Path("/tmp/base"),
            adapter_path=Path("/tmp/adapter"),
            capability_profile={"chat": True},
        )
        client = TestClient(create_app(manifest, runtime=FakeRuntime(), inference_key=KEY))
        self.assertEqual(401, client.get("/health").status_code)
        headers = {"Authorization": f"Bearer {KEY}"}
        self.assertEqual(200, client.get("/health", headers=headers).status_code)
        self.assertEqual(200, client.get("/v1/models", headers=headers).status_code)
        response = client.post(
            "/v1/chat/completions",
            headers=headers,
            json={
                "model": "model-1",
                "messages": [{"role": "user", "content": "hello"}],
                "max_tokens": 12,
            },
        )
        self.assertEqual(200, response.status_code)
        self.assertEqual("received:hello:12", response.json()["choices"][0]["message"]["content"])
        self.assertEqual(404, client.post(
            "/v1/chat/completions",
            headers=headers,
            json={"model": "other", "messages": [{"role": "user", "content": "hello"}]},
        ).status_code)
        streaming = client.post(
            "/v1/chat/completions",
            headers=headers,
            json={
                "model": "model-1",
                "messages": [{"role": "user", "content": "hello"}],
                "stream": True,
            },
        )
        self.assertEqual(200, streaming.status_code)
        self.assertIn("data: [DONE]", streaming.text)


if __name__ == "__main__":
    unittest.main()
