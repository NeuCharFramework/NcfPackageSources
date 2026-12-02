"""Deployment manifest validation for the independent inference runtime."""

from __future__ import annotations

import hashlib
import json
from dataclasses import dataclass
from pathlib import Path


class ManifestError(ValueError):
    """Raised when a deployment manifest is unsafe or incomplete."""


@dataclass(frozen=True)
class DeploymentManifest:
    runtime_id: str
    model_id: str
    base_model_id: str
    base_model_fingerprint: str
    runtime_kind: str
    backend: str
    base_model_path: Path
    adapter_path: Path
    capability_profile: dict


def _safe_relative(root: Path, value: str, field: str) -> Path:
    if not isinstance(value, str) or not value or Path(value).is_absolute():
        raise ManifestError(f"{field} must be a relative path.")
    candidate = (root / value).resolve()
    if not candidate.is_relative_to(root.resolve()):
        raise ManifestError(f"{field} escapes the model root.")
    current = root.resolve()
    for part in Path(value).parts:
        current /= part
        if current.is_symlink():
            raise ManifestError(f"{field} contains a symlink.")
    if not candidate.exists() or not candidate.is_dir():
        raise ManifestError(f"{field} must reference an existing directory.")
    return candidate


def load_manifest(path: Path, model_root: Path) -> DeploymentManifest:
    """Loads a manifest and resolves only regular directories below model_root."""
    path = path.resolve()
    if path.is_symlink() or not path.is_file():
        raise ManifestError("Deployment manifest must be a regular file.")
    try:
        payload = json.loads(path.read_text(encoding="utf-8-sig"))
    except (OSError, UnicodeError, json.JSONDecodeError) as exc:
        raise ManifestError("Deployment manifest is not valid UTF-8 JSON.") from exc
    if not isinstance(payload, dict):
        raise ManifestError("Deployment manifest must be a JSON object.")

    required = ("runtimeId", "modelId", "baseModelId", "baseModelFingerprint",
                "runtimeKind", "backend", "baseModelPath", "adapterPath")
    missing = [key for key in required if not isinstance(payload.get(key), str) or not payload[key]]
    if missing:
        raise ManifestError(f"Deployment manifest is missing: {', '.join(missing)}.")
    if payload["backend"] != "cpu":
        raise ManifestError("The first inference runtime only permits the CPU backend.")
    capability = payload.get("capabilityProfile", {})
    if not isinstance(capability, dict):
        raise ManifestError("capabilityProfile must be a JSON object.")

    root = model_root.resolve()
    if root.is_symlink() or not root.is_dir():
        raise ManifestError("Inference model root must be an existing regular directory.")
    return DeploymentManifest(
        runtime_id=payload["runtimeId"],
        model_id=payload["modelId"],
        base_model_id=payload["baseModelId"],
        base_model_fingerprint=payload["baseModelFingerprint"],
        runtime_kind=payload["runtimeKind"],
        backend=payload["backend"],
        base_model_path=_safe_relative(root, payload["baseModelPath"], "baseModelPath"),
        adapter_path=_safe_relative(root, payload["adapterPath"], "adapterPath"),
        capability_profile=capability,
    )


def sha256_file(path: Path) -> str:
    """Computes a bounded-stream SHA-256 fingerprint for a regular file."""
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()
