using QuietGrove.Presentation.Views;
using UnityEditor;
using UnityEngine;

namespace QuietGrove.Editor
{
    /// <summary>
    /// SpringBone이 부딪히는 몸 부위의 구나 캡슐을 하늘색 선으로 그린다. 크기에는 위쪽 ModelView의 크기를 곱한다.
    /// </summary>
    public static class SpringBoneColliderGizmo
    {
        private static readonly Color COLLIDER_COLOR = Color.cyan;
        private const GizmoType ALWAYS = GizmoType.Selected | GizmoType.NonSelected;

        [DrawGizmo(ALWAYS)]
        private static void DrawCollider(SpringBoneColliderView collider, GizmoType gizmoType)
        {
            ModelView model = collider.GetComponentInParent<ModelView>();
            float scale = model != null ? model.transform.lossyScale.x : 1f;
            Transform colliderTransform = collider.transform;
            Vector3 halfAxis = colliderTransform.up * (Mathf.Max(0f, collider.length) * 0.5f * scale);
            Vector3 start = colliderTransform.position - halfAxis;
            Vector3 end = colliderTransform.position + halfAxis;
            float startRadius = collider.radius * scale;
            float endRadius = (collider.endRadius > 0f ? collider.endRadius : collider.radius) * scale;

            Handles.color = COLLIDER_COLOR;
            DrawWireSphere(start, startRadius, colliderTransform);
            if (halfAxis.sqrMagnitude <= 0f)
            {
                return;
            }

            DrawWireSphere(end, endRadius, colliderTransform);
            DrawSideLine(start, end, startRadius, endRadius, colliderTransform.right);
            DrawSideLine(start, end, startRadius, endRadius, -colliderTransform.right);
            DrawSideLine(start, end, startRadius, endRadius, colliderTransform.forward);
            DrawSideLine(start, end, startRadius, endRadius, -colliderTransform.forward);
        }

        private static void DrawWireSphere(Vector3 center, float radius, Transform colliderTransform)
        {
            Handles.DrawWireDisc(center, colliderTransform.up, radius);
            Handles.DrawWireDisc(center, colliderTransform.right, radius);
            Handles.DrawWireDisc(center, colliderTransform.forward, radius);
        }

        // 두 끝 구의 옆면을 잇는 선. 굵기가 다르면 정확한 접선과 조금 다르지만 모양을 보기에는 충분하다
        private static void DrawSideLine(Vector3 start, Vector3 end, float startRadius, float endRadius, Vector3 side)
        {
            Handles.DrawLine(start + side * startRadius, end + side * endRadius);
        }
    }
}
