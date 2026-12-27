using Pharaoh.Game;
using UnityEngine;

namespace Pharaoh.EditorTools
{
    public enum Pose { Stand, Sit, Kneel }

    /// <summary>Puts a skeleton guard together from separate bones, one transform per joint.</summary>
    public sealed class SkeletonFactory
    {
        private readonly TombProps _props;
        private readonly AudioClip[] _rattles;

        public SkeletonFactory(TombProps props, AudioClip[] rattles) => (_props, _rattles) = (props, rattles);

        public Guard Create(Transform parent, string title, Vector3 position, float yaw, Pose pose, bool azure, params string[] lines)
        {
            Transform root = TombProps.Group($"Guard {title}", parent, position, yaw);
            float hipHeight = pose switch { Pose.Stand => .875f, Pose.Sit => .84f, _ => .50f };
            Transform hips = Joint("Pelvis", root, new Vector3(0f, hipHeight, 0f), pose == Pose.Stand ? 0f : 4f);
            Transform chest = Joint("Ribs", hips, new Vector3(0f, .10f, 0f), pose switch { Pose.Stand => 2f, Pose.Sit => 12f, _ => 22f });
            Transform skull = Joint("Skull", chest, new Vector3(0f, .515f, -.03f), 0f);
            Transform jaw = Joint("Jaw", skull, new Vector3(0f, .047f, .002f), 3f);

            Legs(hips, pose);
            Transform right = Arm(chest, 1f, pose == Pose.Stand ? new Vector3(6f, 0f, 8f) : new Vector3(-22f, 0f, 14f), pose == Pose.Kneel ? -112f : pose == Pose.Sit ? -78f : -88f);
            Arm(chest, -1f, pose switch { Pose.Stand => new Vector3(3f, 0f, -7f), Pose.Sit => new Vector3(-24f, 0f, -8f), _ => new Vector3(-22f, 0f, -14f) }, pose switch { Pose.Stand => -9f, Pose.Sit => -34f, _ => -112f });
            Dress(chest, hips, skull, pose);
            var grip = new Vector3(-.028f, -.335f, .004f);
            if (pose == Pose.Stand)
            {
                Vector3 hand = root.InverseTransformPoint(right.TransformPoint(grip));
                _props.Model("Spear", root, new Vector3(hand.x, .95f, hand.z), 0f, 1f, false);
            }
            else if (pose == Pose.Sit)
            {
                Transform mug = _props.Model("Mug", right, grip, 0f, 1f, false);
                mug.rotation = root.rotation * Quaternion.Euler(0f, 180f, 0f);
                mug.position -= Vector3.up * .06f;
            }

            var eyes = new Renderer[2];
            for (int i = 0; i < 2; i++) eyes[i] = _props.Glow(azure ? "eye-azure" : "eye", skull, new Vector3(i == 0 ? .032f : -.032f, .086f, .078f), .024f);

            var body = root.gameObject.AddComponent<CapsuleCollider>();
            body.radius = .30f;
            body.height = pose == Pose.Kneel ? 1.25f : 1.75f;
            body.center = Vector3.up * (body.height / 2f);
            AudioSource voice = TombProps.Sound(skull, null, .8f, 12f, false);
            var guard = root.gameObject.AddComponent<Guard>();
            AssetKit.Set(guard, ("title", title), ("lines", lines), ("chest", chest), ("skull", skull), ("jaw", jaw), ("eyes", eyes), ("voice", voice), ("rattles", _rattles), ("givesClues", lines.Length == 2));
            return guard;
        }

        private Transform Joint(string bone, Transform parent, Vector3 position, float bend)
        {
            Transform joint = _props.Model(bone, parent, position, 0f, 1f, false);
            joint.localRotation = Quaternion.Euler(bend, 0f, 0f);
            return joint;
        }

        private Transform Arm(Transform chest, float side, Vector3 shoulder, float elbow)
        {
            Transform upper = Joint("UpperArm", chest, new Vector3(side * .178f, .435f, -.02f), 0f);
            upper.localRotation = Quaternion.Euler(shoulder);
            return Joint(side > 0f ? "ForearmA" : "ForearmB", upper, new Vector3(0f, -.285f, 0f), elbow);
        }

        private void Legs(Transform hips, Pose pose)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                (float thigh, float knee) = pose switch
                {
                    Pose.Stand => (side > 0 ? -5f : 3f, side > 0 ? 7f : 3f),
                    Pose.Sit => (-88f, 86f),
                    _ => side > 0 ? (-90f, 86f) : (-4f, 92f)
                };
                Transform upper = Joint("Thigh", hips, new Vector3(side * .092f, -.015f, 0f), 0f);
                upper.localRotation = Quaternion.Euler(thigh, side * 9f, side * 2.5f);
                Joint("Shin", upper, new Vector3(0f, -.42f, 0f), knee);
            }
        }

        private void Dress(Transform chest, Transform hips, Transform skull, Pose pose)
        {
            _props.Model("Collar", chest, Vector3.zero, 0f, 1f, false);
            if (pose != Pose.Stand) return;
            _props.Model("Helmet", skull, Vector3.zero, 0f, 1f, false);
            _props.Model("Kilt", hips, Vector3.zero, 0f, 1f, false);
        }
    }
}
