namespace Deface.NET.ObjectDetection.UnifiedTwoClass;

internal static class UnifiedTwoClassConstants
{
    public const string Input = "images";
    public const string Boxes = "boxes";
    public const string Scores = "scores";

    public const int FaceClassId = 0;
    public const int LicensePlateClassId = 1;
    public const int NumClasses = 2;
    public const int NumAnchors = 8400;
    public const int BoxStride = 4;
    public const int Width = 640;
    public const int Height = 640;
}
