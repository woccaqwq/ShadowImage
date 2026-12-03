using UnityEngine;

[CreateAssetMenu(fileName = "PieceGroup", menuName = "Puzzle/Piece Group")]
public class PieceGroup : ScriptableObject
{
    public enum SymmetryType { None, Axial, BidirectionalAxis, Cube, Sphere, Custom }
    // The zero value keeps existing assets in the original, transform-sized mode.
    public enum ShapeType { Legacy, Cylinder, Cone, Cube, Sphere, Cuboid }

    public string displayName;
    [TextArea] public string description;
    public SymmetryType symmetryType;
    public Vector3 localSymmetryAxis = Vector3.up;
    public Vector3[] equivalentEulerAngles = new Vector3[0];

    [SerializeField] ShapeType shape;
    [SerializeField] float diameter = 1f;
    [SerializeField] float height = 1f;
    [SerializeField] float sideLength = 1f;
    [SerializeField] float width = 1f;
    [SerializeField] float depth = 1f;

    static readonly Vector3[] SignedAxes =
    {
        Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
    };

    public ShapeType Shape => shape;

    public bool TryGetDimensions(out Vector3 dimensions)
    {
        switch (shape)
        {
            case ShapeType.Cylinder:
            case ShapeType.Cone:
                dimensions = new Vector3(diameter, height, diameter);
                break;
            case ShapeType.Cube:
                dimensions = Vector3.one * sideLength;
                break;
            case ShapeType.Sphere:
                dimensions = Vector3.one * diameter;
                break;
            case ShapeType.Cuboid:
                dimensions = new Vector3(width, height, depth);
                break;
            default:
                dimensions = default;
                return false;
        }

        return IsDimension(dimensions.x) && IsDimension(dimensions.y) && IsDimension(dimensions.z);
    }

    static bool IsDimension(float value) => value > 0f && !float.IsInfinity(value);
    static float ValidatedDimension(float value) => IsDimension(value) ? value : 0.001f;

    void OnValidate()
    {
        if (shape == ShapeType.Legacy) return;
        diameter = ValidatedDimension(diameter);
        height = ValidatedDimension(height);
        sideLength = ValidatedDimension(sideLength);
        width = ValidatedDimension(width);
        depth = ValidatedDimension(depth);
    }

    SymmetryType EffectiveSymmetry => shape switch
    {
        ShapeType.Cylinder => SymmetryType.BidirectionalAxis,
        ShapeType.Cone => SymmetryType.Axial,
        ShapeType.Cube => SymmetryType.Cube,
        ShapeType.Sphere => SymmetryType.Sphere,
        ShapeType.Cuboid => SymmetryType.Cube,
        _ => symmetryType
    };

    public Quaternion ClosestEquivalentRotation(Quaternion current,Quaternion target)
    {
        var symmetry = EffectiveSymmetry;
        if (symmetry == SymmetryType.Sphere) return current;
        if (symmetry == SymmetryType.Axial || symmetry == SymmetryType.BidirectionalAxis)
        {
            var axis = shape == ShapeType.Legacy && localSymmetryAxis.sqrMagnitude > .000001f
                ? localSymmetryAxis.normalized : Vector3.up;
            var from = current * axis;
            var to = target * axis;
            if (symmetry == SymmetryType.BidirectionalAxis && Vector3.Dot(from, to) < 0) to = -to;
            return Quaternion.FromToRotation(from, to) * current;
        }

        var best = target;
        float error = Quaternion.Angle(current, best);
        if (symmetry == SymmetryType.Cube)
        {
            // Forward and up determine a proper rotation. A cuboid may only exchange equal axes.
            var lengths = shape == ShapeType.Cuboid ? new Vector3(width, height, depth) : Vector3.one;
            for (int forward = 0; forward < SignedAxes.Length; forward++)
            {
                var forwardAxis = forward / 2;
                if (lengths[forwardAxis] != lengths.z) continue;
                for (int up = 0; up < SignedAxes.Length; up++)
                {
                    var upAxis = up / 2;
                    if (upAxis == forwardAxis || lengths[upAxis] != lengths.y) continue;
                    var candidate = target * Quaternion.LookRotation(SignedAxes[forward], SignedAxes[up]);
                    Consider(current, candidate, ref best, ref error);
                }
            }
        }
        else if (symmetry == SymmetryType.Custom && equivalentEulerAngles != null)
        {
            foreach (var euler in equivalentEulerAngles)
                Consider(current, target * Quaternion.Euler(euler), ref best, ref error);
        }
        return best;
    }

    public float RotationError(Quaternion current, Quaternion target) =>
        Quaternion.Angle(current, ClosestEquivalentRotation(current, target));

    static void Consider(Quaternion current, Quaternion candidate, ref Quaternion best, ref float error)
    {
        float angle = Quaternion.Angle(current, candidate);
        if (angle < error)
        {
            best = candidate;
            error = angle;
        }
    }
}
