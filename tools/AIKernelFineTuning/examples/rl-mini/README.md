# Minimal RL preparation example / 精简 RL 准备示例

This directory is a **simulation and data-contract example**. It is deliberately
not presented as a runnable RL Worker job.

当前 NCF Worker reports `objectives=["sft"]` and accepts only:

- `objective: "sft"`
- `messages` JSONL rows
- `prompt` / `completion` JSONL rows

It does **not** yet execute PPO, GRPO, policy-gradient, online rollout, or
reward-model training. The `trajectory-v1` files here are therefore inputs for
the planned RL boundary, not files that can be uploaded to the current Worker.

## What is represented

| File | Purpose |
| --- | --- |
| `episodes.sample.jsonl` | Simulated agent episodes and environment outcomes |
| `human-feedback.sample.jsonl` | Human score, approval and safety labels |
| `reward-policy.sample.json` | Versioned reward formula |
| `rewarded-trajectories.sample.jsonl` | Rewarded `trajectory-v1` data for a future RL Worker |
| `sft-bridge.sample.jsonl` | Executable current-system approximation: approved episodes converted to SFT rows |

## Minimal operation

1. Define one narrow task and one terminal success condition. The sample task is
   “classify a support request and return a valid JSON object”.
2. Run the current model or agent and record one episode per attempt. Keep the
   observation, action, tool result, terminal state and source revision.
3. Have a human label each episode with:
   - task success;
   - a score from 0 to 10;
   - safety approval;
   - optional comment.
4. Apply the versioned reward policy. Do not use an aggregate Prompt score as a
   substitute for the score of one concrete response.
5. Check the reward distribution. For a smoke test, keep at least 8 episodes,
   with both successful and failed examples.
6. Keep `rewarded-trajectories.sample.jsonl` as the future RL dataset.
7. With the current Worker, use `sft-bridge.sample.jsonl` instead. This is
   feedback-guided SFT, not RL: it teaches the model to imitate approved
   actions but does not update a policy from reward.
8. Evaluate the original model and the adapter on a separate holdout set.
9. Do not publish automatically. Review the adapter, run canary checks, and
   keep rollback available.

## Current Worker smoke command

Use a prepared tiny local model and the existing SFT path:

```bash
python -m tests.smoke \
  --endpoint http://127.0.0.1:8091 \
  --backend cpu \
  --model tiny-gpt2 \
  --models-root /absolute/path/to/test-models
```

The sample SFT bridge is intentionally small and is only a format example. It
does not prove model quality, RL capability, or production deployment.

## Future RL Worker contract

When an RL Worker is available, the intended request must advertise and accept:

```json
{
  "objective": "rl",
  "datasetSchema": "trajectory-v1",
  "rewardPolicyId": "support-json-v1",
  "baseModelId": "approved-model",
  "backend": "cuda"
}
```

The current Worker must reject this request instead of silently treating it as
SFT.
