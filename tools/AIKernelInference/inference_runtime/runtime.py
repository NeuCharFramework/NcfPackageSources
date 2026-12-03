"""Lazy local Transformers/PEFT runtime.

The module intentionally imports torch/transformers/peft only when the first
inference request arrives, so manifest and HTTP contract checks remain runnable
in lightweight CI environments.
"""

from __future__ import annotations

import os
from threading import Lock

from .manifest import DeploymentManifest


class RuntimeErrorBase(RuntimeError):
    """Raised when local model loading or inference fails."""


class LocalInferenceRuntime:
    """Loads one validated local base model and adapter at a time."""

    def __init__(self, manifest: DeploymentManifest):
        self.manifest = manifest
        self._lock = Lock()
        self._model = None
        self._tokenizer = None

    @property
    def loaded(self) -> bool:
        return self._model is not None and self._tokenizer is not None

    def load(self) -> None:
        if self.loaded:
            return
        with self._lock:
            if self.loaded:
                return
            os.environ.setdefault("HF_HUB_OFFLINE", "1")
            os.environ.setdefault("TRANSFORMERS_OFFLINE", "1")
            os.environ.setdefault("TOKENIZERS_PARALLELISM", "false")
            try:
                import torch
                from peft import PeftModel
                from transformers import AutoModelForCausalLM, AutoTokenizer

                tokenizer = AutoTokenizer.from_pretrained(
                    self.manifest.base_model_path,
                    local_files_only=True,
                    trust_remote_code=False,
                )
                model = AutoModelForCausalLM.from_pretrained(
                    self.manifest.base_model_path,
                    local_files_only=True,
                    trust_remote_code=False,
                    use_safetensors=True,
                    torch_dtype=torch.float32,
                )
                model = PeftModel.from_pretrained(
                    model,
                    self.manifest.adapter_path,
                    local_files_only=True,
                ).eval()
                self._tokenizer = tokenizer
                self._model = model
            except Exception as exc:
                raise RuntimeErrorBase(f"Local inference model load failed: {exc}") from exc

    def chat(self, messages: list[dict], max_tokens: int = 256) -> str:
        """Generates one deterministic non-streaming assistant response."""
        if not 1 <= max_tokens <= 2048:
            raise RuntimeErrorBase("max_tokens must be between 1 and 2048.")
        self.load()
        try:
            import torch

            tokenizer = self._tokenizer
            model = self._model
            if hasattr(tokenizer, "apply_chat_template") and tokenizer.chat_template:
                prompt = tokenizer.apply_chat_template(
                    messages,
                    tokenize=False,
                    add_generation_prompt=True,
                )
            else:
                prompt = "\n".join(
                    f"{message['role']}: {message['content']}" for message in messages
                ) + "\nassistant:"
            encoded = tokenizer(
                prompt,
                return_tensors="pt",
                truncation=True,
                max_length=32768,
            )
            with torch.no_grad():
                output = model.generate(
                    **encoded,
                    max_new_tokens=max_tokens,
                    do_sample=False,
                )
            generated = output[0][encoded["input_ids"].shape[-1]:]
            return tokenizer.decode(generated, skip_special_tokens=True).strip()
        except Exception as exc:
            raise RuntimeErrorBase(f"Local inference request failed: {exc}") from exc
