using QuietGrove.Presentation.Views;
using UnityEditor;
using UnityEngine;

namespace QuietGrove.Editor
{
    /// <summary>
    /// 고른 ModelView의 Humanoid 본을 읽어, 몸통과 팔다리를 덮는 SpringBone 캡슐을 만들고 Spring Bone Colliders에 넣는다.
    /// 캡슐은 시작 본 아래의 자식 오브젝트이고, 로컬 Y축이 끝 본을 향한다. 굵기는 처음 값이라 사람이 다듬는다.
    /// 같은 이름의 오브젝트가 이미 있으면 다듬은 값을 지키려고 건드리지 않는다. 팔다리 캡슐이 대신하는 원래 몸 부위는 목록에서만 뺀다.
    /// 모두 Undo로 되돌릴 수 있고, 저장은 사람이 한다.
    /// </summary>
    public static class SpringBoneBodyColliderMenu
    {
        // 캡슐마다 시작 본과 끝 본. 같은 자리의 값끼리 캡슐 하나다
        private static readonly HumanBodyBones[] START_BONES =
        {
            HumanBodyBones.Hips,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm,
        };
        private static readonly HumanBodyBones[] END_BONES =
        {
            HumanBodyBones.Chest,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.RightFoot,
            HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftHand,
            HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand,
        };
        // 시작 본 쪽(-Y) 반지름과 끝 본 쪽(+Y) 반지름을 길이에 대한 비율로 적는다.
        // SD 유니티짱에서 다듬은 굵기(허벅지 0.06/0.05, 종아리와 팔 0.05/0.04)가 나오는 비율이다
        private static readonly float[] START_RADIUS_RATIOS = { 0.6f, 0.4f, 0.3f, 0.4f, 0.3f, 0.42f, 0.44f, 0.42f, 0.44f };
        private static readonly float[] END_RADIUS_RATIOS = { 0.6f, 0.33f, 0.24f, 0.33f, 0.24f, 0.34f, 0.35f, 0.34f, 0.35f };
        private const string MENU_PATH = "QuietGrove/SpringBone/Create Body Colliders";
        private const string NAME_PREFIX = "SpringBoneCollider_";
        private const string UNDO_NAME = "Create SpringBone Body Colliders";
        // 첫 칸은 몸통이고, 이 칸부터 팔다리다. 몸통 캡슐은 원래 몸 부위를 빼지 않는다
        private const int FIRST_LIMB_INDEX = 1;

        [MenuItem(MENU_PATH)]
        private static void CreateBodyColliders()
        {
            GameObject selected = Selection.activeGameObject;
            ModelView model = selected != null ? selected.GetComponentInParent<ModelView>() : null;
            if (model == null)
            {
                Debug.LogWarning("ModelView가 붙은 오브젝트를 골라야 SpringBone 몸 부위를 만들 수 있다");
                return;
            }

            Animator animator = model.animator != null ? model.animator : model.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman)
            {
                Debug.LogWarning("ModelView의 Animator가 없거나 Humanoid가 아니라 SpringBone 몸 부위를 만들지 않았다", model);
                return;
            }

            Undo.SetCurrentGroupName(UNDO_NAME);
            int undoGroup = Undo.GetCurrentGroup();
            Undo.RecordObject(model, UNDO_NAME);
            float scale = model.transform.lossyScale.x;
            int createdCount = 0;
            int removedCount = 0;
            for (int pairIndex = 0; pairIndex < START_BONES.Length; pairIndex++)
            {
                Transform startBone = animator.GetBoneTransform(START_BONES[pairIndex]);
                Transform endBone = GetEndBone(animator, END_BONES[pairIndex]);
                if (startBone == null || endBone == null)
                {
                    Debug.LogWarning($"아바타에 {START_BONES[pairIndex]} 또는 {END_BONES[pairIndex]} 본이 없어 그 캡슐을 건너뛴다", model);
                    continue;
                }

                string colliderName = NAME_PREFIX + START_BONES[pairIndex];
                Transform existing = startBone.Find(colliderName);
                SpringBoneColliderView collider = existing != null ? existing.GetComponent<SpringBoneColliderView>() : null;
                if (collider == null)
                {
                    collider = CreateCollider(colliderName, startBone, endBone, scale, START_RADIUS_RATIOS[pairIndex], END_RADIUS_RATIOS[pairIndex]);
                    createdCount++;
                }

                AddToModel(model, collider);
                if (pairIndex >= FIRST_LIMB_INDEX)
                {
                    removedCount += RemoveReplacedColliders(model, animator, startBone, collider);
                }
            }

            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            EditorUtility.SetDirty(model);
            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log($"SpringBone 몸 부위 캡슐 {createdCount}개를 만들고, 캡슐이 대신하는 몸 부위 {removedCount}개를 목록에서 뺐다. 굵기를 다듬고 저장한다", model);
        }

        // 팔다리 캡슐이 대신하는 원래 몸 부위를 Spring Bone Colliders에서 빼고, 뺀 개수를 돌려준다. 오브젝트와 값은 남긴다.
        // 시작 본 자체에 붙은 것과, 시작 본의 바로 아래 자식 중 Humanoid 본이 아닌 것(Locator 등)에 붙은 것을 뺀다. 손처럼 다른 Humanoid 본에 붙은 것은 남긴다
        private static int RemoveReplacedColliders(ModelView model, Animator animator, Transform startBone, SpringBoneColliderView capsule)
        {
            SpringBoneColliderView[] colliders = model.springBoneColliders;
            int keptCount = 0;
            SpringBoneColliderView[] kept = new SpringBoneColliderView[colliders.Length];
            for (int colliderIndex = 0; colliderIndex < colliders.Length; colliderIndex++)
            {
                SpringBoneColliderView collider = colliders[colliderIndex];
                if (collider != null && collider != capsule && IsReplacedBy(collider.transform, startBone, animator))
                {
                    continue;
                }

                kept[keptCount] = collider;
                keptCount++;
            }

            if (keptCount == colliders.Length)
            {
                return 0;
            }

            System.Array.Resize(ref kept, keptCount);
            model.springBoneColliders = kept;
            return colliders.Length - keptCount;
        }

        private static bool IsReplacedBy(Transform colliderTransform, Transform startBone, Animator animator)
        {
            if (colliderTransform == startBone)
            {
                return true;
            }

            return colliderTransform.parent == startBone && !IsHumanBone(colliderTransform, animator);
        }

        private static bool IsHumanBone(Transform bone, Animator animator)
        {
            for (int boneIndex = 0; boneIndex < (int)HumanBodyBones.LastBone; boneIndex++)
            {
                if (animator.GetBoneTransform((HumanBodyBones)boneIndex) == bone)
                {
                    return true;
                }
            }

            return false;
        }

        // 가슴 본이 없는 아바타는 척추 본까지로 몸통을 덮는다
        private static Transform GetEndBone(Animator animator, HumanBodyBones endBone)
        {
            Transform bone = animator.GetBoneTransform(endBone);
            if (bone == null && endBone == HumanBodyBones.Chest)
            {
                bone = animator.GetBoneTransform(HumanBodyBones.Spine);
            }

            return bone;
        }

        private static SpringBoneColliderView CreateCollider(
            string colliderName,
            Transform startBone,
            Transform endBone,
            float scale,
            float startRadiusRatio,
            float endRadiusRatio)
        {
            GameObject colliderObject = new GameObject(colliderName);
            Undo.RegisterCreatedObjectUndo(colliderObject, UNDO_NAME);
            Transform colliderTransform = colliderObject.transform;
            colliderTransform.SetParent(startBone, false);
            Vector3 offset = endBone.position - startBone.position;
            colliderTransform.position = startBone.position + offset * 0.5f;
            colliderTransform.rotation = Quaternion.FromToRotation(Vector3.up, offset);
            SpringBoneColliderView collider = colliderObject.AddComponent<SpringBoneColliderView>();
            // 몸 부위의 값은 모델 크기 1 기준이라 모델 크기로 나눈다
            float length = scale > 0f ? offset.magnitude / scale : offset.magnitude;
            collider.length = length;
            collider.radius = length * startRadiusRatio;
            collider.endRadius = length * endRadiusRatio;
            return collider;
        }

        private static void AddToModel(ModelView model, SpringBoneColliderView collider)
        {
            SpringBoneColliderView[] colliders = model.springBoneColliders;
            for (int colliderIndex = 0; colliderIndex < colliders.Length; colliderIndex++)
            {
                if (colliders[colliderIndex] == collider)
                {
                    return;
                }
            }

            SpringBoneColliderView[] added = new SpringBoneColliderView[colliders.Length + 1];
            System.Array.Copy(colliders, added, colliders.Length);
            added[colliders.Length] = collider;
            model.springBoneColliders = added;
        }
    }
}
