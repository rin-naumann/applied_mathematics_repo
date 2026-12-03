using System.Collections.Generic;
using UnityEngine;

// Only job: copy a list of matrices and set the scale of anything outside the camera's view to zero.
public class ViewCuller
{
    private readonly List<Matrix4x4> scratch = new List<Matrix4x4>();
    private Camera cam;

    public int Visible { get; private set; }
    public int Total { get; private set; }

    public void BeginFrame()
    {
        cam = Camera.main;
        Visible = 0;
        Total = 0;
    }

    // Returns a reusable list, so draw it before calling Cull again.
    public List<Matrix4x4> Cull(List<Matrix4x4> source)
    {
        scratch.Clear();

        if (cam == null)
        {
            scratch.AddRange(source);
            return scratch;
        }

        Transform camTransform = cam.transform;
        Vector3 camPosition = camTransform.position;
        Vector3 forward = camTransform.forward;
        Vector3 right = camTransform.right;
        Vector3 up = camTransform.up;

        float tanY = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float tanX = tanY * cam.aspect;
        float padX = Mathf.Sqrt(1f + tanX * tanX);
        float padY = Mathf.Sqrt(1f + tanY * tanY);

        foreach (Matrix4x4 m in source)
        {
            Vector3 position = new Vector3(m.m03, m.m13, m.m23);
            float radius = m.lossyScale.magnitude * 0.5f;   // half the box's diagonal

            Vector3 offset = position - camPosition;
            float depth = Vector3.Dot(offset, forward);
            float sideways = Vector3.Dot(offset, right);
            float vertical = Vector3.Dot(offset, up);

            bool outside =
                depth + radius < cam.nearClipPlane ||
                depth - radius > cam.farClipPlane ||
                Mathf.Abs(sideways) > depth * tanX + radius * padX ||
                Mathf.Abs(vertical) > depth * tanY + radius * padY;

            Total++;
            if (outside)
            {
                scratch.Add(Matrix4x4.TRS(position, Quaternion.identity, Vector3.zero));   // scale = 0
            }
            else
            {
                scratch.Add(m);
                Visible++;
            }
        }
        return scratch;
    }
}