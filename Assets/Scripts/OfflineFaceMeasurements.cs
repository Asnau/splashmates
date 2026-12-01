using System;

[Serializable]
public sealed class OfflineFaceEvent
{
    public int operation;
    public string stage, error, preview, nativePhase, nativeError;
    public int width, height, faces=-1, nativeMillis, attempts;
    public float[] landmarks, blendshapes, matrix;
}

// An operation token invalidates late native results without retaining any photograph.
public sealed class OfflineFaceOperation
{
    private static int sequence;
    public int Id { get; private set; }
    public bool Active { get; private set; }
    public int Begin() { Id = System.Threading.Interlocked.Increment(ref sequence); Active = true; return Id; }
    public void Cancel() { Active = false; }
    public bool Accepts(int id) => Active && id == Id;
}

public static class OfflineFaceMeasurements
{
    public static string FailureDiagnostic(OfflineFaceEvent value)
    {
        if (value == null || string.IsNullOrEmpty(value.nativeError) || value.nativeError.Length > 64) return "";
        switch (value.nativePhase)
        {
            case "model": case "crop": case "detect-full": case "detect-retry": case "detect-crop": case "encode-result": break;
            default: return "";
        }
        foreach (char c in value.nativeError)
            if (!(c >= 'A' && c <= 'Z') && !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_') return "";
        return "\nDiagnostic: " + value.nativePhase + "/" + value.nativeError;
    }
    public const int LandmarkCount = 478;
    public const int MaximumMessageCharacters = 600000;
    public static string Validate(OfflineFaceEvent value)
    {
        if (value == null || value.width < 32 || value.height < 32 || value.width > 1024 || value.height > 1024)
            return "InvalidImageSize";
        if (value.faces < 0) return "InvalidResult";
        if (value.faces == 0) return "NoFace";
        if (value.faces != 1) return "MultipleFaces";
        if (value.landmarks == null || value.landmarks.Length != LandmarkCount * 3) return "InvalidLandmarks";
        for (int i = 0; i < value.landmarks.Length; i++)
        {
            float coordinate = value.landmarks[i];
            if (!Finite(coordinate) || Math.Abs(coordinate) > 2) return "InvalidLandmarks";
            if (i % 3 != 2 && (coordinate < -.05f || coordinate > 1.05f)) return "FaceOutsideImage";
        }
        if (Distance(value, 33, 263) < Math.Max(32, Math.Min(value.width, value.height) * .06)) return "FaceTooSmall";
        if (value.blendshapes != null && value.blendshapes.Length != 0)
        {
            if (value.blendshapes.Length != 52) return "InvalidExpressions";
            foreach (float score in value.blendshapes) if (!Finite(score) || score < 0 || score > 1) return "InvalidExpressions";
        }
        if (value.matrix != null && value.matrix.Length != 0)
        {
            if (value.matrix.Length != 16) return "InvalidTransform";
            foreach (float coordinate in value.matrix) if (!Finite(coordinate)) return "InvalidTransform";
        }
        return null;
    }
    public static bool Finite(float number) => !float.IsNaN(number) && !float.IsInfinity(number);
    public static double Distance(OfflineFaceEvent value, int a, int b)
    {
        double x = (value.landmarks[a * 3] - value.landmarks[b * 3]) * value.width;
        double y = (value.landmarks[a * 3 + 1] - value.landmarks[b * 3 + 1]) * value.height;
        return Math.Sqrt(x * x + y * y);
    }
    public static string Summary(OfflineFaceEvent value)
    {
        string failure = Validate(value);
        if (failure != null) return failure;
        double eyes = Distance(value, 33, 263);
        return string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "478 landmarks validated\nJaw / eye span: {0:0.00}\nMouth / eye span: {1:0.00}\nFace height / eye span: {2:0.00}\nNative inference: {3} ms\n\nMeasurements only. No 3D face has been generated.",
            Distance(value, 234, 454) / eyes, Distance(value, 61, 291) / eyes,
            Distance(value, 10, 152) / eyes, Math.Max(0, value.nativeMillis));
    }
}
