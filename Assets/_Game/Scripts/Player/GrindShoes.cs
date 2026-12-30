using UnityEngine;

namespace ShiftJam
{
    // The heel and toe pads leave a recessed metal channel across each sole.
    // Draw only during a rail ride. No colliders, extra bones or save dependencies.
    internal sealed class GrindShoes
    {
        private Animator _body;
        private Transform _left, _right, _leftToe, _rightToe;
        private Mesh _box;

        public void Draw(Animator body, GrindSettings settings, float scale)
        {
            if (body == null || !body.isHuman || !body.isActiveAndEnabled ||
                settings.outsole == null || settings.grindPlate == null) return;
            if (_body != body)
            {
                _body = body;
                _left = body.GetBoneTransform(HumanBodyBones.LeftFoot);
                _right = body.GetBoneTransform(HumanBodyBones.RightFoot);
                _leftToe = body.GetBoneTransform(HumanBodyBones.LeftToes);
                _rightToe = body.GetBoneTransform(HumanBodyBones.RightToes);
            }
            if (_box == null) _box = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (_box == null) return;
            DrawSole(_left, _leftToe, settings, scale);
            DrawSole(_right, _rightToe, settings, scale);
        }

        private void DrawSole(Transform foot, Transform toe, GrindSettings settings, float scale)
        {
            if (foot == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(toe != null ? toe.position - foot.position : _body.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-8f) return;
            float length = settings.shoeLength, width = settings.shoeWidth;
            Vector3 centre = foot.position + (forward.normalized * (length * 0.2f) - Vector3.up * settings.ankleDrop) * scale;
            Matrix4x4 basis = Matrix4x4.TRS(centre, Quaternion.LookRotation(forward), Vector3.one * scale);
            Part(settings.grindPlate, 0f, 0f, width, 0.045f, length);
            Part(settings.outsole, -0.035f, -0.36f * length, width * 1.04f, 0.04f, length * 0.28f);
            Part(settings.outsole, -0.035f, 0.32f * length, width * 1.04f, 0.04f, length * 0.36f);

            void Part(Material material, float y, float z, float w, float h, float d)
            {
                var local = Matrix4x4.TRS(new Vector3(0f, y, z), Quaternion.identity, new Vector3(w, h, d));
                Graphics.DrawMesh(_box, basis * local, material, foot.gameObject.layer);
            }
        }
    }
}
