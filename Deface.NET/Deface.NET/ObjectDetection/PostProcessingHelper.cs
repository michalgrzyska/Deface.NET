namespace Deface.NET.ObjectDetection;

internal static class PostProcessingHelper
{
    public static List<DetectedObject> NMS(List<DetectedObject> faces, float iouThreshold)
    {
        var count = faces.Count;
        if (count <= 1)
        {
            return count == 0 ? [] : [faces[0]];
        }

        var sortedFaces = new List<DetectedObject>(faces);
        sortedFaces.Sort(static (a, b) => b.Confidence.CompareTo(a.Confidence));

        Span<bool> suppressed = count <= 256 ? stackalloc bool[count] : new bool[count];
        List<DetectedObject> selectedFaces = new(count);

        for (int i = 0; i < count; i++)
        {
            if (suppressed[i])
            {
                continue;
            }

            var bestFace = sortedFaces[i];
            selectedFaces.Add(bestFace);

            for (int j = i + 1; j < count; j++)
            {
                if (!suppressed[j] && IOU(bestFace, sortedFaces[j]) > iouThreshold)
                {
                    suppressed[j] = true;
                }
            }
        }

        return selectedFaces;
    }

    private static float IOU(DetectedObject box1, DetectedObject box2)
    {
        var intersectionX1 = Math.Max(box1.X1, box2.X1);
        var intersectionY1 = Math.Max(box1.Y1, box2.Y1);
        var intersectionX2 = Math.Min(box1.X2, box2.X2);
        var intersectionY2 = Math.Min(box1.Y2, box2.Y2);

        var intersectionArea = Math.Max(0, intersectionX2 - intersectionX1 + 1) * Math.Max(0, intersectionY2 - intersectionY1 + 1);

        var box1Area = (box1.X2 - box1.X1 + 1) * (box1.Y2 - box1.Y1 + 1);
        var box2Area = (box2.X2 - box2.X1 + 1) * (box2.Y2 - box2.Y1 + 1);
        var unionArea = box1Area + box2Area - intersectionArea;

        return (float)intersectionArea / unionArea;
    }

    public static List<DetectedObject> RescaleBoundingBoxes(List<DetectedObject> scaledBoxes, int originalWidth, int originalHeight, int width, int height)
    {
        var scale = Math.Min((float)width / originalWidth, (float)height / originalHeight);
        var invScale = 1f / scale;

        var offsetX = (width - (int)(originalWidth * scale)) / 2;
        var offsetY = (height - (int)(originalHeight * scale)) / 2;

        List<DetectedObject> originalBoxes = new(scaledBoxes.Count);

        for (int i = 0; i < scaledBoxes.Count; i++)
        {
            var box = scaledBoxes[i];
            var x1 = (box.X1 - offsetX) * invScale;
            var y1 = (box.Y1 - offsetY) * invScale;
            var x2 = (box.X2 - offsetX) * invScale;
            var y2 = (box.Y2 - offsetY) * invScale;

            originalBoxes.Add(new((int)x1, (int)y1, (int)x2, (int)y2, box.Confidence));
        }

        return originalBoxes;
    }
}
