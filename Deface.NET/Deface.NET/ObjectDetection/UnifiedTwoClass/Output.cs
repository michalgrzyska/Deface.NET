using Microsoft.ML.Data;
using System.Diagnostics.CodeAnalysis;

namespace Deface.NET.ObjectDetection.UnifiedTwoClass;

[ExcludeFromCodeCoverage]
internal class Output
{
    [VectorType(1, UnifiedTwoClassConstants.NumAnchors, UnifiedTwoClassConstants.BoxStride)]
    [ColumnName(UnifiedTwoClassConstants.Boxes)]
    public float[] Boxes { get; set; } = [];

    [VectorType(1, UnifiedTwoClassConstants.NumAnchors, UnifiedTwoClassConstants.NumClasses)]
    [ColumnName(UnifiedTwoClassConstants.Scores)]
    public float[] Scores { get; set; } = [];
}
