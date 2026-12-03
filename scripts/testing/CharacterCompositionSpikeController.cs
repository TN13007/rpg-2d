using System;
using Godot;

namespace RPG2D.Testing
{
    /// <summary>
    /// Drives the isolated visual comparison between layered cutout characters and a weighted Polygon2D mesh.
    /// </summary>
    public partial class CharacterCompositionSpikeController : Node2D
    {
        private Node2D _characterAAnchor = null!;
        private Node2D _characterBAnchor = null!;
        private Node2D _characterAFrontArmPivot = null!;
        private Node2D _characterBFrontArmPivot = null!;
        private Node2D _characterAFrontElbowPivot = null!;
        private Node2D _characterBFrontElbowPivot = null!;
        private Bone2D _rigShoulderBone = null!;
        private Bone2D _rigElbowBone = null!;
        private Bone2D _rigHipBone = null!;
        private Bone2D _rigKneeBone = null!;
        private Polygon2D _rigBodyMesh = null!;
        private Label _statusLabel = null!;

        private bool _isLayeredPoseActive;
        private bool _isRigPoseActive;
        private bool _isCharacterAInFront = true;

        public override void _Ready()
        {
            _characterAAnchor = GetNode<Node2D>("LayeredComposition/CharacterAAnchor");
            _characterBAnchor = GetNode<Node2D>("LayeredComposition/CharacterBAnchor");
            _characterAFrontArmPivot =
                GetNode<Node2D>("LayeredComposition/CharacterAAnchor/FrontArmPivot");
            _characterBFrontArmPivot =
                GetNode<Node2D>("LayeredComposition/CharacterBAnchor/FrontArmPivot");
            _characterAFrontElbowPivot =
                GetNode<Node2D>("LayeredComposition/CharacterAAnchor/FrontArmPivot/FrontElbowPivot");
            _characterBFrontElbowPivot =
                GetNode<Node2D>("LayeredComposition/CharacterBAnchor/FrontArmPivot/FrontElbowPivot");

            _rigBodyMesh = GetNode<Polygon2D>("RiggedComposition/RigAnchor/RigBodyMesh");
            _rigShoulderBone = GetNode<Bone2D>(
                "RiggedComposition/RigAnchor/Skeleton2D/RootBone/SpineBone/ShoulderBone"
            );
            _rigElbowBone = GetNode<Bone2D>(
                "RiggedComposition/RigAnchor/Skeleton2D/RootBone/SpineBone/ShoulderBone/ElbowBone"
            );
            _rigHipBone = GetNode<Bone2D>(
                "RiggedComposition/RigAnchor/Skeleton2D/RootBone/HipBone"
            );
            _rigKneeBone = GetNode<Bone2D>(
                "RiggedComposition/RigAnchor/Skeleton2D/RootBone/HipBone/KneeBone"
            );
            _statusLabel = GetNode<Label>("StatusLabel");

            ConfigureRigBodyMesh();
            ApplyLayeredDepthOrder();
            ApplyLayeredPose();
            ApplyRigPose();
            UpdateStatus();
        }

        public override void _UnhandledInput(InputEvent inputEvent)
        {
            if (inputEvent is not InputEventKey keyEvent ||
                !keyEvent.Pressed ||
                keyEvent.Echo)
            {
                return;
            }

            bool handled = true;

            switch (keyEvent.Keycode)
            {
                case Key.Q:
                    _isLayeredPoseActive = !_isLayeredPoseActive;
                    ApplyLayeredPose();
                    break;

                case Key.E:
                    _isRigPoseActive = !_isRigPoseActive;
                    ApplyRigPose();
                    break;

                case Key.F:
                    _isCharacterAInFront = !_isCharacterAInFront;
                    ApplyLayeredDepthOrder();
                    break;

                case Key.R:
                    _isLayeredPoseActive = false;
                    _isRigPoseActive = false;
                    _isCharacterAInFront = true;
                    ApplyLayeredPose();
                    ApplyRigPose();
                    ApplyLayeredDepthOrder();
                    break;

                default:
                    handled = false;
                    break;
            }

            if (handled)
            {
                GetViewport().SetInputAsHandled();
                UpdateStatus();
            }
        }

        private void ConfigureRigBodyMesh()
        {
            _rigBodyMesh.Skeleton = new NodePath("../Skeleton2D");

            PackedVector2Array uvCoordinates = new();
            foreach (Vector2 vertex in _rigBodyMesh.Polygon)
            {
                uvCoordinates.Add(vertex);
            }

            _rigBodyMesh.Uv = uvCoordinates;
            _rigBodyMesh.ClearBones();

            _rigBodyMesh.AddBone(
                new NodePath("RootBone/SpineBone"),
                CreateWeights(
                    1.0f, 1.0f, 0.35f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.15f,
                    0.35f, 1.0f, 1.0f, 1.0f, 1.0f, 0.35f, 0.0f, 0.0f
                )
            );
            _rigBodyMesh.AddBone(
                new NodePath("RootBone/SpineBone/ShoulderBone"),
                CreateWeights(
                    0.0f, 0.0f, 0.65f, 0.90f, 0.65f, 0.20f, 0.0f, 0.20f, 0.75f,
                    0.65f, 0.0f, 0.0f, 0.0f, 0.0f, 0.65f, 0.90f, 0.65f
                )
            );
            _rigBodyMesh.AddBone(
                new NodePath(
                    "RootBone/SpineBone/ShoulderBone/ElbowBone"
                ),
                CreateWeights(
                    0.0f, 0.0f, 0.0f, 0.10f, 0.35f, 0.80f, 1.0f, 0.80f, 0.10f,
                    0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0.10f, 0.35f
                )
            );

            int vertexCount = _rigBodyMesh.Polygon.Length;
            if (vertexCount != 17 || _rigBodyMesh.Uv.Length != vertexCount)
            {
                throw new InvalidOperationException(
                    "The rig sample must keep 17 mesh vertices and one UV coordinate per vertex."
                );
            }

            if (_rigBodyMesh.GetBoneCount() != 3)
            {
                throw new InvalidOperationException(
                    "The rig sample must have exactly three weighted mesh influences."
                );
            }

            for (int boneIndex = 0; boneIndex < _rigBodyMesh.GetBoneCount(); boneIndex++)
            {
                if (_rigBodyMesh.GetBoneWeights(boneIndex).Length != vertexCount)
                {
                    throw new InvalidOperationException(
                        $"Rig bone {boneIndex} does not have one weight per mesh vertex."
                    );
                }
            }

            for (int vertexIndex = 0; vertexIndex < vertexCount; vertexIndex++)
            {
                float totalWeight = 0.0f;

                for (int boneIndex = 0; boneIndex < _rigBodyMesh.GetBoneCount(); boneIndex++)
                {
                    totalWeight += _rigBodyMesh.GetBoneWeights(boneIndex)[vertexIndex];
                }

                if (Mathf.Abs(totalWeight - 1.0f) > 0.001f)
                {
                    throw new InvalidOperationException(
                        $"Rig vertex {vertexIndex} has a total bone weight of {totalWeight}, not 1."
                    );
                }
            }
        }

        private static PackedFloat32Array CreateWeights(params float[] weights)
        {
            PackedFloat32Array packedWeights = new();
            foreach (float weight in weights)
            {
                packedWeights.Add(weight);
            }

            return packedWeights;
        }

        private void ApplyLayeredDepthOrder()
        {
            _characterAAnchor.ZIndex = _isCharacterAInFront ? 2 : 0;
            _characterBAnchor.ZIndex = _isCharacterAInFront ? 0 : 2;
        }

        private void ApplyLayeredPose()
        {
            float armRotation = _isLayeredPoseActive ? -0.95f : 0.0f;
            float elbowRotation = _isLayeredPoseActive ? 0.35f : 0.0f;

            _characterAFrontArmPivot.Rotation = armRotation;
            _characterBFrontArmPivot.Rotation = armRotation;
            _characterAFrontElbowPivot.Rotation = elbowRotation;
            _characterBFrontElbowPivot.Rotation = elbowRotation;
        }

        private void ApplyRigPose()
        {
            _rigShoulderBone.Rotation = _isRigPoseActive ? -0.15f : 0.0f;
            _rigElbowBone.Rotation = _isRigPoseActive ? 0.85f : 0.0f;
            _rigHipBone.Rotation = _isRigPoseActive ? 0.18f : 0.0f;
            _rigKneeBone.Rotation = _isRigPoseActive ? -0.30f : 0.0f;
        }

        private void UpdateStatus()
        {
            string layeredPose = _isLayeredPoseActive ? "reach" : "rest";
            string rigPose = _isRigPoseActive ? "bent" : "rest";
            string foregroundActor = _isCharacterAInFront ? "A" : "B";

            _statusLabel.Text =
                $"Cutout pose: {layeredPose}    |    Foreground actor: {foregroundActor}" +
                $"    |    Skeleton pose: {rigPose}";
        }
    }
}
