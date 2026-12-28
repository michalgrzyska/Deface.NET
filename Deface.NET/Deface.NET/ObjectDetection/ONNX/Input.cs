using Microsoft.ML.Data;
using System.Diagnostics.CodeAnalysis;

namespace Deface.NET.ObjectDetection.ONNX;

[ExcludeFromCodeCoverage]
internal class Input(float[] image)
{
    [VectorType(1, 3, OnnxDetectorConstants.Height, OnnxDetectorConstants.Width)]
    [ColumnName(OnnxDetectorConstants.Input)]
    public float[] Image { get; set; } = image;
}
