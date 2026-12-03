# NCF Independent Inference Runtime

This service is intentionally separate from `tools/AIKernelFineTuning`.
The training Worker creates and validates adapters; this runtime loads an
approved base model plus adapter and exposes a bounded OpenAI-compatible API.

## Current Scope

- CPU Transformers + PEFT runtime;
- local-only model and adapter directories;
- `trust_remote_code=false`;
- no runtime downloads;
- one manifest-selected model;
- bounded streaming and non-streaming `POST /v1/chat/completions`;
- exact Bearer key or `X-NCF-Inference-Key`;
- `/health` and `/v1/models`;
- bounded request messages and output tokens.

The service does not publish an AIModel by itself. NCF must perform manifest
validation, tenant/owner approval, canary and rollback before setting an
AIModel visible.

## Manifest

The manifest is stored outside the model root or in a controlled deployment
directory and references only relative directories below
`NCF_INFERENCE_MODELS_ROOT`:

```json
{
  "runtimeId": "local-cpu-1",
  "modelId": "workspace-model-v1",
  "baseModelId": "base-model",
  "baseModelFingerprint": "64-lowercase-hex-characters",
  "runtimeKind": "transformers-peft",
  "backend": "cpu",
  "baseModelPath": "base-model",
  "adapterPath": "workspace-model-v1/adapter",
  "capabilityProfile": {
    "chat": true
  }
}
```

Manifest paths cannot be absolute, escape the model root, or contain
symlinks. The base model and adapter must already be locally provisioned.

## Run

Install the dedicated requirements in an isolated environment:

```bash
python -m pip install -r requirements.txt
export NCF_INFERENCE_KEY='a-random-secret-at-least-32-characters'
export NCF_INFERENCE_MODELS_ROOT='/absolute/path/to/approved-models'
export NCF_INFERENCE_MANIFEST='/absolute/path/to/deployment-manifest.json'
python -m inference_runtime
```

The default bind address is `127.0.0.1:8092`. Keep the process off the public
network unless an authenticated HTTPS gateway and host allowlist are present.
The model is loaded lazily on the first inference request.

## Verification

```bash
PYTHONPATH=. ../AIKernelFineTuning/.venv/bin/python -m unittest discover -s tests -v
```

The tests exercise manifest path safety, exact authentication, model selection,
bounded SSE streaming, and the OpenAI-compatible response contract without
requiring a model download or loading Torch.
