"""OpenAI-compatible HTTP surface for the independent inference runtime."""

from __future__ import annotations

import hmac
import json
import os

from fastapi import Depends, FastAPI, Header, HTTPException
from pydantic import BaseModel, Field
from fastapi.responses import StreamingResponse

from .manifest import DeploymentManifest
from .runtime import LocalInferenceRuntime


class ChatMessage(BaseModel):
    role: str = Field(min_length=1, max_length=32)
    content: str = Field(min_length=1, max_length=131072)


class ChatCompletionRequest(BaseModel):
    model: str = Field(min_length=1, max_length=128)
    messages: list[ChatMessage] = Field(min_length=1, max_length=128)
    max_tokens: int = Field(default=256, ge=1, le=2048)
    stream: bool = False


def create_app(
    manifest: DeploymentManifest,
    runtime: LocalInferenceRuntime | None = None,
    inference_key: str | None = None,
) -> FastAPI:
    """Creates a secured app; runtime is injectable for contract tests."""
    key = inference_key if inference_key is not None else os.environ.get("NCF_INFERENCE_KEY", "")
    if len(key) < 32 or key != key.strip() or "\r" in key or "\n" in key:
        raise ValueError("NCF_INFERENCE_KEY must be at least 32 characters and newline-free.")
    runtime = runtime or LocalInferenceRuntime(manifest)
    app = FastAPI(title="NCF independent inference runtime", docs_url=None, redoc_url=None, openapi_url=None)

    def authorize(
        authorization: str | None = Header(default=None),
        x_ncf_inference_key: str | None = Header(default=None),
    ) -> None:
        bearer = authorization[7:] if authorization and authorization.startswith("Bearer ") else ""
        if not hmac.compare_digest(bearer or x_ncf_inference_key or "", key):
            raise HTTPException(status_code=401, detail="Invalid inference runtime credentials.")

    @app.get("/health")
    def health(_: None = Depends(authorize)):
        return {
            "status": "ok",
            "runtimeId": manifest.runtime_id,
            "modelId": manifest.model_id,
            "baseModelFingerprint": manifest.base_model_fingerprint,
            "loaded": runtime.loaded,
            "capabilities": manifest.capability_profile,
        }

    @app.get("/v1/models")
    def models(_: None = Depends(authorize)):
        return {"object": "list", "data": [{"id": manifest.model_id, "object": "model"}]}

    @app.post("/v1/chat/completions")
    def chat(request: ChatCompletionRequest, _: None = Depends(authorize)):
        if request.model != manifest.model_id:
            raise HTTPException(status_code=404, detail="Unknown model.")
        messages = [item.model_dump() for item in request.messages]
        response = runtime.chat(messages, request.max_tokens)
        if request.stream:
            completion_id = f"chatcmpl-{manifest.runtime_id}"

            def events():
                yield "data: " + json.dumps({
                    "id": completion_id,
                    "object": "chat.completion.chunk",
                    "model": manifest.model_id,
                    "choices": [{
                        "index": 0,
                        "delta": {"role": "assistant", "content": response},
                        "finish_reason": None,
                    }],
                }, ensure_ascii=False) + "\n\n"
                yield "data: " + json.dumps({
                    "id": completion_id,
                    "object": "chat.completion.chunk",
                    "model": manifest.model_id,
                    "choices": [{
                        "index": 0,
                        "delta": {},
                        "finish_reason": "stop",
                    }],
                }) + "\n\n"
                yield "data: [DONE]\n\n"

            return StreamingResponse(events(), media_type="text/event-stream")

        return {
            "id": f"chatcmpl-{manifest.runtime_id}",
            "object": "chat.completion",
            "model": manifest.model_id,
            "choices": [{"index": 0, "message": {"role": "assistant", "content": response}, "finish_reason": "stop"}],
        }

    return app
