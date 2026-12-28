using Microsoft.ML.Data;
using System.Diagnostics.CodeAnalysis;

namespace Deface.NET.ObjectDetection.ONNX;

[ExcludeFromCodeCoverage]
internal class Output
{
    [VectorType(1, OnnxDetectorConstants.NumAnchors, OnnxDetectorConstants.BoxStride)]
    [ColumnName(OnnxDetectorConstants.Boxes)]
    public float[] Boxes { get; set; } = [];

    [VectorType(1, OnnxDetectorConstants.NumAnchors, OnnxDetectorConstants.NumClasses)]
    [ColumnName(OnnxDetectorConstants.Scores)]
    public float[] Scores { get; set; } = [];
}
