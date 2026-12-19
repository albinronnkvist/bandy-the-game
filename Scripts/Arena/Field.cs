using Godot;
using Color = Godot.Color;
using Vector3 = Godot.Vector3;

namespace AlbinRonnkvist.BandyTheGame.Scripts.Arena;

/// <summary>
/// Generates a full-size bandy field with ice, field markings,
/// collision geometry and goal frames.
/// </summary>
/// <remarks>
/// Dimensions are based on FIB Bandy Playing Rules, sections 1.1–1.4.
/// One Godot unit represents one metre.
/// X represents length, Y represents height and Z represents width.
/// The field is centred around the world origin.
/// </remarks>
public partial class Field : Node3D
{
    /// <summary>
    /// Emitted when the ball fully enters a goal.
    /// <paramref name="side"/> is -1 for the west goal and +1 for the east goal.
    /// </summary>
    [Signal]
    public delegate void GoalScoredEventHandler(int side);

    // Field dimensions
    private const float MinimumLength = 100f;
    private const float MaximumLength = 110f;
    private const float MinimumWidth = 60f;
    private const float MaximumWidth = 65f;

    // Ice dimensions
    private const float IceThickness = 0.2f;
    private const float IceMargin = 3f;

    // Field markings
    private const float LineWidth = 0.07f;
    private const float LineThickness = 0.001f;
    private const float MarkingElevation = 0.005f;
    private const float SpotDiameter = 0.15f;
    private const float CentreCircleRadius = 5f;
    private const float CornerArcRadius = 1f;

    // Penalty area
    private const float PenaltyAreaRadius = 17f;
    private const float PenaltySpotDistance = 12f;
    private const float FreeStrokePointDistance = 17f;
    private const float FreeStrokeCircleRadius = 5f;

    // Goal dimensions
    /// <summary>
    /// Width of the goal mouth in metres (FIB regulation).
    /// </summary>
    public const float GoalWidth = 3.5f;

    // Side boards
    private const float BoardHeight = 0.15f;
    private const float BoardCapHeight = 0.02f;
    private const float BoardThickness = 0.1f;
    private const float BoardCornerInset = 5f;
    private const float BoardBounce = 0.3f;
    private const float BoardEndTaperLength = 0.4f;
    private const float GoalHeight = 2.1f;
    private const float GoalUpperDepth = 1f;
    private const float GoalLowerDepth = 2f;
    private const float GoalPostThickness = 0.075f;
    private const float GoalTriggerDepth = 0.9f;

    // Geometry quality
    private const int CircleSegments = 256;

    private StandardMaterial3D _iceMaterial = null!;
    private StandardMaterial3D _markingMaterial = null!;
    private StandardMaterial3D _goalMaterial = null!;
    private StandardMaterial3D _boardMaterial = null!;
    private StandardMaterial3D _boardCapMaterial = null!;

    /// <summary>
    /// Gets or sets the playing field length in metres.
    /// </summary>
    [Export(PropertyHint.Range, "100,110,1")]
    public float Length { get; set; } = MaximumLength;

    /// <summary>
    /// Gets or sets the playing field width in metres.
    /// </summary>
    [Export(PropertyHint.Range, "60,65,1")]
    public float Width { get; set; } = MaximumWidth;

    /// <summary>
    /// Gets the distance from the field centre to either end line.
    /// </summary>
    private float HalfLength => Length / 2f;

    /// <summary>
    /// Gets the distance from the field centre to either sideline.
    /// </summary>
    private float HalfWidth => Width / 2f;

    /// <summary>
    /// Initializes the field when it enters the scene tree.
    /// </summary>
    public override void _Ready()
    {
        Length = Mathf.Clamp(Length, MinimumLength, MaximumLength);
        Width = Mathf.Clamp(Width, MinimumWidth, MaximumWidth);

        CreateMaterials();
        CreateIceSurface();
        CreateSideBoards();
        CreateFieldMarkings();
        CreateGoals();
    }

    /// <summary>
    /// Creates a low metallic board along each long side that the ball can
    /// bounce off. The boards stop <see cref="BoardCornerInset"/> metres before
    /// each corner so corner play stays open. Lifted shots can still clear them.
    /// </summary>
    private void CreateSideBoards()
    {
        var boardLength = Length - 2f * BoardCornerInset;
        if (boardLength <= 0f)
        {
            return;
        }

        var zOffset = HalfWidth + BoardThickness / 2f;
        CreateSideBoard("SideBoardSouth", -zOffset, boardLength);
        CreateSideBoard("SideBoardNorth", zOffset, boardLength);
    }

    private void CreateSideBoard(string name, float z, float length)
    {
        var bodyHeight = BoardHeight - BoardCapHeight;

        var body = new StaticBody3D
        {
            Name = name,
            Position = new Vector3(0f, 0f, z),
            PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.3f, Bounce = BoardBounce },
        };

        body.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(0f, bodyHeight / 2f, 0f),
                Mesh = new BoxMesh { Size = new Vector3(length, bodyHeight, BoardThickness) },
                MaterialOverride = _boardMaterial,
            }
        );

        body.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(0f, bodyHeight + BoardCapHeight / 2f, 0f),
                Mesh = new BoxMesh { Size = new Vector3(length, BoardCapHeight, BoardThickness) },
                MaterialOverride = _boardCapMaterial,
            }
        );

        body.AddChild(
            new CollisionShape3D
            {
                Position = new Vector3(0f, BoardHeight / 2f, 0f),
                Shape = new BoxShape3D { Size = new Vector3(length, BoardHeight, BoardThickness) },
            }
        );

        AddEndWedge(body, length / 2f, direction: 1);
        AddEndWedge(body, -length / 2f, direction: -1);

        AddChild(body);
    }

    /// <summary>
    /// Adds a rounded-triangle wedge that tapers the board end into the ice.
    /// <paramref name="direction"/> is +1 to extend toward +X, -1 toward -X.
    /// </summary>
    private void AddEndWedge(StaticBody3D body, float xAttach, int direction)
    {
        body.AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(xAttach, 0f, 0f),
                Scale = new Vector3(direction, 1f, 1f),
                Mesh = BuildEndWedgeMesh(),
                MaterialOverride = _boardMaterial,
            }
        );

        body.AddChild(
            new CollisionShape3D
            {
                Position = new Vector3(
                    xAttach + direction * BoardEndTaperLength / 2f,
                    BoardHeight / 2f,
                    0f
                ),
                Shape = new BoxShape3D
                {
                    Size = new Vector3(BoardEndTaperLength, BoardHeight, BoardThickness),
                },
            }
        );
    }

    /// <summary>
    /// Builds a mesh whose profile (XY) is a quarter of an ellipse with
    /// semi-axes <see cref="BoardEndTaperLength"/> and <see cref="BoardHeight"/>,
    /// extruded along Z by <see cref="BoardThickness"/>. The flat vertical face
    /// sits at X=0 (board side) and the arc merges into the ice at X=taperLength.
    /// </summary>
    private static ArrayMesh BuildEndWedgeMesh()
    {
        const int segments = 16;
        var taperLength = BoardEndTaperLength;
        var height = BoardHeight;
        var halfDepth = BoardThickness / 2f;

        var arc = new Vector3[segments + 1];
        for (var i = 0; i <= segments; i++)
        {
            var alpha = Mathf.Pi + (i / (float)segments) * (Mathf.Pi / 2f);
            arc[i] = new Vector3(
                taperLength * (1f + Mathf.Cos(alpha)),
                height * (1f + Mathf.Sin(alpha)),
                0f
            );
        }

        using var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        // Curved outer surface (strip between back and front slices).
        for (var i = 0; i < segments; i++)
        {
            var p1 = new Vector3(arc[i].X, arc[i].Y, -halfDepth);
            var p2 = new Vector3(arc[i + 1].X, arc[i + 1].Y, -halfDepth);
            var p3 = new Vector3(arc[i].X, arc[i].Y, halfDepth);
            var p4 = new Vector3(arc[i + 1].X, arc[i + 1].Y, halfDepth);

            st.AddVertex(p1);
            st.AddVertex(p3);
            st.AddVertex(p4);
            st.AddVertex(p1);
            st.AddVertex(p4);
            st.AddVertex(p2);
        }

        // Front and back triangular caps.
        var backCorner = new Vector3(0f, 0f, -halfDepth);
        var frontCorner = new Vector3(0f, 0f, halfDepth);
        for (var i = 0; i < segments; i++)
        {
            st.AddVertex(backCorner);
            st.AddVertex(new Vector3(arc[i].X, arc[i].Y, -halfDepth));
            st.AddVertex(new Vector3(arc[i + 1].X, arc[i + 1].Y, -halfDepth));

            st.AddVertex(frontCorner);
            st.AddVertex(new Vector3(arc[i + 1].X, arc[i + 1].Y, halfDepth));
            st.AddVertex(new Vector3(arc[i].X, arc[i].Y, halfDepth));
        }

        // Flat base on the ice.
        var b0 = new Vector3(0f, 0f, -halfDepth);
        var b1 = new Vector3(taperLength, 0f, -halfDepth);
        var b2 = new Vector3(taperLength, 0f, halfDepth);
        var b3 = new Vector3(0f, 0f, halfDepth);
        st.AddVertex(b0);
        st.AddVertex(b1);
        st.AddVertex(b2);
        st.AddVertex(b0);
        st.AddVertex(b2);
        st.AddVertex(b3);

        st.GenerateNormals();
        return (ArrayMesh)st.Commit();
    }

    /// <summary>
    /// Creates reusable materials for the field geometry.
    /// </summary>
    private void CreateMaterials()
    {
        _iceMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color("#DBE9F4"),
            Roughness = 0.08f,
            Metallic = 0.1f,
            MetallicSpecular = 0.7f,
            ClearcoatEnabled = true,
            Clearcoat = 0.3f,
            ClearcoatRoughness = 0.1f,
        };

        _markingMaterial = new StandardMaterial3D
        {
            AlbedoColor = Colors.Red,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };

        _goalMaterial = new StandardMaterial3D { AlbedoColor = Colors.Red, Roughness = 0.5f };

        _boardMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color("#D5D9DC"),
            Metallic = 0.9f,
            MetallicSpecular = 0.5f,
            Roughness = 0.25f,
        };

        _boardCapMaterial = new StandardMaterial3D
        {
            AlbedoColor = Colors.Black,
            Roughness = 0.9f,
            Metallic = 0f,
        };
    }

    /// <summary>
    /// Creates the ice surface and its collision body.
    /// Includes additional ice outside the playing boundaries.
    /// </summary>
    private void CreateIceSurface()
    {
        var size = new Vector3(Length + IceMargin * 2f, IceThickness, Width + IceMargin * 2f);

        CreateStaticBox("Ice", new Vector3(0, -IceThickness / 2f, 0), size, _iceMaterial);
    }

    /// <summary>
    /// Creates all playing field markings.
    /// </summary>
    private void CreateFieldMarkings()
    {
        CreateBoundaryLines();
        CreateCentreMarkings();
        CreateCornerMarkings();
        CreatePenaltyArea(-1f);
        CreatePenaltyArea(1f);
    }

    /// <summary>
    /// Creates the two sidelines and two end lines.
    /// </summary>
    private void CreateBoundaryLines()
    {
        CreateLine(0, -HalfWidth, Length, LineWidth);
        CreateLine(0, HalfWidth, Length, LineWidth);

        CreateLine(-HalfLength, 0, LineWidth, Width);
        CreateLine(HalfLength, 0, LineWidth, Width);
    }

    /// <summary>
    /// Creates the centre line, centre circle and centre spot.
    /// </summary>
    private void CreateCentreMarkings()
    {
        CreateLine(0, 0, LineWidth, Width);
        CreateCircle(Vector3.Zero, CentreCircleRadius);
        CreateSpot(Vector3.Zero);
    }

    /// <summary>
    /// Creates a quarter-circle inside each corner of the field.
    /// </summary>
    private void CreateCornerMarkings()
    {
        CreateArc(new Vector3(-HalfLength, 0, -HalfWidth), CornerArcRadius, 0f, 90f);

        CreateArc(new Vector3(-HalfLength, 0, HalfWidth), CornerArcRadius, -90f, 90f);

        CreateArc(new Vector3(HalfLength, 0, -HalfWidth), CornerArcRadius, 90f, 90f);

        CreateArc(new Vector3(HalfLength, 0, HalfWidth), CornerArcRadius, 180f, 90f);
    }

    /// <summary>
    /// Creates a penalty area, penalty spot and two free-stroke circles.
    /// </summary>
    /// <param name="side">
    /// Negative one for the left end and positive one for the right end.
    /// </param>
    private void CreatePenaltyArea(float side)
    {
        var goalCentre = new Vector3(side * HalfLength, 0, 0);
        var inwardDirection = -side;
        var startAngle = side < 0 ? -90f : 90f;

        CreateArc(goalCentre, PenaltyAreaRadius, startAngle, 180f);

        var penaltySpot = goalCentre + new Vector3(inwardDirection * PenaltySpotDistance, 0, 0);

        CreateSpot(penaltySpot);

        CreateFreeStrokeMarkings(goalCentre, inwardDirection);
    }

    /// <summary>
    /// Creates the two free-stroke spots and their surrounding circles.
    /// Each spot lies on the penalty area arc.
    /// </summary>
    /// <param name="goalCentre">The centre of the goal line.</param>
    /// <param name="inwardDirection">Direction towards the field centre.</param>
    private void CreateFreeStrokeMarkings(Vector3 goalCentre, float inwardDirection)
    {
        // The rulebook specifies a straight-line distance of 17 metres
        // from the intersection of the penalty arc and the end line.
        // The chord-length formula determines the corresponding angle.
        var angle = 2f * Mathf.Asin(FreeStrokePointDistance / (2f * PenaltyAreaRadius));

        var longitudinalOffset = PenaltyAreaRadius * Mathf.Sin(angle);
        var lateralOffset = PenaltyAreaRadius * Mathf.Cos(angle);

        var firstSpot =
            goalCentre + new Vector3(inwardDirection * longitudinalOffset, 0, -lateralOffset);

        var secondSpot =
            goalCentre + new Vector3(inwardDirection * longitudinalOffset, 0, lateralOffset);

        CreateSpot(firstSpot);
        CreateSpot(secondSpot);

        CreateCircle(firstSpot, FreeStrokeCircleRadius);
        CreateCircle(secondSpot, FreeStrokeCircleRadius);
    }

    /// <summary>
    /// Creates a straight rectangular field marking.
    /// </summary>
    private void CreateLine(float x, float z, float length, float width)
    {
        AddChild(
            new MeshInstance3D
            {
                Position = new Vector3(x, MarkingElevation, z),
                Mesh = new BoxMesh { Size = new Vector3(length, LineThickness, width) },
                MaterialOverride = _markingMaterial,
            }
        );
    }

    /// <summary>
    /// Creates a complete circular field marking.
    /// </summary>
    private void CreateCircle(Vector3 centre, float radius)
    {
        CreateArc(centre, radius, 0f, 360f);
    }

    /// <summary>
    /// Creates a continuous curved marking using a single mesh.
    /// </summary>
    /// <param name="centre">The centre of the arc.</param>
    /// <param name="radius">The radius in metres.</param>
    /// <param name="startAngle">The starting angle in degrees.</param>
    /// <param name="sweepAngle">The angular extent in degrees.</param>
    private void CreateArc(Vector3 centre, float radius, float startAngle, float sweepAngle)
    {
        var segments = Mathf.CeilToInt(CircleSegments * sweepAngle / 360f);

        var innerRadius = radius - LineWidth / 2f;
        var outerRadius = radius + LineWidth / 2f;

        using var surface = new SurfaceTool();

        surface.Begin(Mesh.PrimitiveType.Triangles);

        for (var i = 0; i < segments; i++)
        {
            var angleA = Mathf.DegToRad(startAngle + sweepAngle * i / segments);

            var angleB = Mathf.DegToRad(startAngle + sweepAngle * (i + 1) / segments);

            var innerA = GetArcPoint(innerRadius, angleA);
            var outerA = GetArcPoint(outerRadius, angleA);
            var innerB = GetArcPoint(innerRadius, angleB);
            var outerB = GetArcPoint(outerRadius, angleB);

            surface.AddVertex(innerA);
            surface.AddVertex(outerA);
            surface.AddVertex(outerB);

            surface.AddVertex(innerA);
            surface.AddVertex(outerB);
            surface.AddVertex(innerB);
        }

        surface.GenerateNormals();

        AddChild(
            new MeshInstance3D
            {
                Position = centre + Vector3.Up * MarkingElevation,
                Mesh = surface.Commit(),
                MaterialOverride = _markingMaterial,
            }
        );
    }

    /// <summary>
    /// Calculates a point on a circle in the horizontal XZ plane.
    /// </summary>
    private static Vector3 GetArcPoint(float radius, float angle)
    {
        return new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
    }

    /// <summary>
    /// Creates a circular field spot with a diameter of 15 centimetres.
    /// </summary>
    private void CreateSpot(Vector3 position)
    {
        AddChild(
            new MeshInstance3D
            {
                Position = position + Vector3.Up * MarkingElevation,
                Mesh = new CylinderMesh
                {
                    TopRadius = SpotDiameter / 2f,
                    BottomRadius = SpotDiameter / 2f,
                    Height = LineThickness,
                },
                MaterialOverride = _markingMaterial,
            }
        );
    }

    /// <summary>
    /// Creates a goal frame at each end of the playing field.
    /// </summary>
    private void CreateGoals()
    {
        CreateGoal(-1f);
        CreateGoal(1f);
    }

    /// <summary>
    /// Creates an Area3D inside a net that emits <see cref="GoalScored"/>
    /// when the ball crosses the goal line.
    /// </summary>
    /// <param name="side">-1 for the west goal, +1 for the east goal.</param>
    private void CreateGoalTrigger(float side)
    {
        var scoringSide = (int)side;
        var trigger = new Area3D
        {
            Name = $"GoalTrigger{(scoringSide < 0 ? "West" : "East")}",
            Position = new Vector3(
                side * (HalfLength + GoalTriggerDepth / 2f),
                GoalHeight / 2f,
                0f
            ),
        };

        trigger.AddChild(
            new CollisionShape3D
            {
                Shape = new BoxShape3D
                {
                    Size = new Vector3(GoalTriggerDepth, GoalHeight, GoalWidth),
                },
            }
        );

        trigger.BodyEntered += body =>
        {
            if (body is Ball)
            {
                EmitSignal(SignalName.GoalScored, scoringSide);
            }
        };

        AddChild(trigger);
    }

    /// <summary>
    /// Creates a goal frame with regulation internal dimensions,
    /// upper supports and lower supports.
    /// </summary>
    private void CreateGoal(float side)
    {
        CreateGoalTrigger(side);

        var x = side * (HalfLength - LineWidth / 2f + GoalPostThickness / 2f);

        var postOffset = (GoalWidth + GoalPostThickness) / 2f;
        var crossbarHeight = GoalHeight + GoalPostThickness / 2f;

        var leftBottom = new Vector3(x, GoalPostThickness / 2f, -postOffset);
        var rightBottom = new Vector3(x, GoalPostThickness / 2f, postOffset);

        var leftTop = new Vector3(x, crossbarHeight, -postOffset);
        var rightTop = new Vector3(x, crossbarHeight, postOffset);

        // Front posts and crossbar
        CreateGoalBeam(leftBottom, leftTop);
        CreateGoalBeam(rightBottom, rightTop);
        CreateGoalBeam(leftTop, rightTop);

        // Rear frame positions
        var upperOffset = Vector3.Right * side * (GoalUpperDepth + GoalPostThickness);

        var lowerOffset = Vector3.Right * side * (GoalLowerDepth + GoalPostThickness);

        var rearLeftTop = leftTop + upperOffset;
        var rearRightTop = rightTop + upperOffset;
        var rearLeftBottom = leftBottom + lowerOffset;
        var rearRightBottom = rightBottom + lowerOffset;

        // Upper and lower supports
        CreateGoalBeam(leftTop, rearLeftTop);
        CreateGoalBeam(rightTop, rearRightTop);
        CreateGoalBeam(leftBottom, rearLeftBottom);
        CreateGoalBeam(rightBottom, rearRightBottom);

        // Rear frame
        CreateGoalBeam(rearLeftTop, rearRightTop);
        CreateGoalBeam(rearLeftBottom, rearRightBottom);
        CreateGoalBeam(rearLeftTop, rearLeftBottom);
        CreateGoalBeam(rearRightTop, rearRightBottom);
    }

    /// <summary>
    /// Creates a goal frame beam between two points,
    /// including collision geometry.
    /// </summary>
    private void CreateGoalBeam(Vector3 start, Vector3 end)
    {
        var direction = end - start;
        var length = direction.Length();

        var body = CreateStaticBox(
            "GoalBeam",
            (start + end) / 2f,
            new Vector3(GoalPostThickness, GoalPostThickness, length + GoalPostThickness),
            _goalMaterial
        );

        var up =
            Mathf.Abs(direction.Normalized().Dot(Vector3.Up)) > 0.99f
                ? Vector3.Forward
                : Vector3.Up;

        body.LookAt(ToGlobal(end), up);
    }

    /// <summary>
    /// Creates a static rectangular body with matching visual
    /// and collision geometry.
    /// </summary>
    private StaticBody3D CreateStaticBox(
        string name,
        Vector3 position,
        Vector3 size,
        Material material
    )
    {
        var body = new StaticBody3D { Name = name, Position = position };

        body.AddChild(
            new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = size },
                MaterialOverride = material,
            }
        );

        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });

        AddChild(body);

        return body;
    }
}
