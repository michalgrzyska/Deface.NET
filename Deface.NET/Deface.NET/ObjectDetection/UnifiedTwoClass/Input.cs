using Microsoft.ML.Data;
using System.Diagnostics.CodeAnalysis;

namespace Deface.NET.ObjectDetection.UnifiedTwoClass;

[ExcludeFromCodeCoverage]
internal class Input(float[] image)
{
    [VectorType(1, 3, UnifiedTwoClassConstants.Height, UnifiedTwoClassConstants.Width)]
    [ColumnName(UnifiedTwoClassConstants.Input)]
    public float[] Image { get; set; } = image;
}
