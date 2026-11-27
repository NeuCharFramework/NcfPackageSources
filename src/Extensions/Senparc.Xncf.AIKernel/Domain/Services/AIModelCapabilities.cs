using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.AIKernel.Domain.Services;

public enum AIInputModality
{
    Text = 1,
    Image = 2,
    Audio = 3,
    Video = 4,
    File = 5
}

public enum AIOutputModality
{
    Text = 1,
    Image = 2,
    Audio = 3,
    Embedding = 4,
    StructuredData = 5
}

public enum AIModelFeature
{
    Streaming = 1,
    ToolCalling = 2,
    StructuredOutput = 3,
    AudioTranscription = 4,
    Timestamps = 5,
    SpeakerDiarization = 6,
    LongContext = 7,
    BatchProcessing = 8
}

public sealed class AIModelCapabilityProfile
{
    public IReadOnlyList<AIInputModality> InputModalities { get; set; } =
        Array.Empty<AIInputModality>();

    public IReadOnlyList<AIOutputModality> OutputModalities { get; set; } =
        Array.Empty<AIOutputModality>();

    public IReadOnlyList<AIModelFeature> Features { get; set; } =
        Array.Empty<AIModelFeature>();

    public long? MaxInputBytes { get; set; }
    public int? MaxAudioSeconds { get; set; }
    public int? ContextWindowTokens { get; set; }
    public IReadOnlyList<string> Languages { get; set; } = Array.Empty<string>();

    public bool SupportsInput(AIInputModality modality) =>
        InputModalities?.Contains(modality) == true;

    public bool SupportsOutput(AIOutputModality modality) =>
        OutputModalities?.Contains(modality) == true;

    public bool SupportsFeature(AIModelFeature feature) =>
        Features?.Contains(feature) == true;
}
