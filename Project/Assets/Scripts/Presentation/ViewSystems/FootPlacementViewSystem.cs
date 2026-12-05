using System.Collections.Generic;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.Animation;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 발을 발아래 땅 높이에 맞춘다. 발아래 땅이 모델 발밑보다 높거나 낮은 만큼 그 발을 올리거나 내리고,
    /// 내려가는 발이 있으면 그만큼 몸을 낮춘다. 땅을 디딘 발은 발바닥을 땅의 기울기에 맞춘다.
    /// 바라보는 방향으로 가파른 경사에서는 앞뒤 발 간격(보폭)을 좁히고, 움직이는 동안 그만큼 애니메이션을 빠르게 재생한다.
    /// </summary>
    public static class FootPlacementViewSystem
    {
        private const int LEFT = 0;
        private const int RIGHT = 1;
        // 이보다 작은 길이는 0으로 본다 (m)
        private const float MINIMUM_LENGTH = 0.00001f;

        /// <summary>
        /// 설정이 있는 모델의 골반과 다리 본을 옮긴다. 모델이 옮겨지고 애니메이션이 적용된 뒤, SpringBone보다 먼저 불러야 한다.
        /// </summary>
        /// <param name="velocities">속도. 읽기만 한다. 움직이는 동안에만 좁힌 보폭만큼 애니메이션을 빠르게 재생한다</param>
        /// <param name="falls">떨어지는 상태. 읽기만 한다. 떨어지는 중이면 발을 맞추지 않는다</param>
        /// <param name="walkableGroundSettings">걸을 수 있는 땅 설정. 땅을 찾는 범위(턱 높이)와 최대 경사를 읽는다. 없는 엔티티는 발을 맞추지 않는다</param>
        /// <param name="terrainLayer">지형 레이어. 읽기만 한다</param>
        /// <param name="deltaTime">지난 프레임부터 흐른 시간 (초)</param>
        /// <param name="viewContext">화면 상태. 모델의 본을 옮기고 애니메이터의 재생 빠르기를 바꾸며, 모델마다 FootPlacement 상태를 더하고 바꾼다.
        /// 바꾼 재생 빠르기는 다음 프레임의 애니메이션부터 쓰인다</param>
        public static void Render(
            IReadOnlyComponentArray<VelocityComponent> velocities,
            IReadOnlyComponentArray<FallComponent> falls,
            IReadOnlyComponentArray<WalkableGroundSettingComponent> walkableGroundSettings,
            in TerrainLayerSingletonComponent terrainLayer,
            float deltaTime,
            ViewContext viewContext)
        {
            foreach (KeyValuePair<int, ModelView> pair in viewContext.models)
            {
                ModelView model = pair.Value;
                FootPlacementDefinition definition = model.footPlacementDefinition;
                if (definition == null || !walkableGroundSettings.TryGetIndex(pair.Key, out int walkableGroundIndex))
                {
                    continue;
                }

                if (!viewContext.footPlacements.TryGetValue(pair.Key, out FootPlacementViewContext footPlacement))
                {
                    footPlacement = CreateFootPlacement(model);
                    viewContext.footPlacements.Add(pair.Key, footPlacement);
                }

                if (footPlacement == null)
                {
                    continue;
                }

                ref readonly WalkableGroundSettingComponent walkableGround = ref walkableGroundSettings.GetValue(walkableGroundIndex);
                bool isFalling = falls.TryGetIndex(pair.Key, out int fallIndex) && falls.GetValue(fallIndex).speed != 0f;
                Vector3 modelPosition = model.transform.position;
                float scale = model.transform.lossyScale.x;
                float followRate = 1f - Mathf.Exp(-definition.followSpeed * deltaTime);

                Vector3 facing = Vector3.ProjectOnPlane(model.transform.forward, Vector3.up).normalized;
                RestoreAnimatedPose(footPlacement);
                float targetStrideScale = isFalling ? 1f : FindStrideScale(modelPosition, facing, definition, in walkableGround, in terrainLayer);
                footPlacement.strideScale = Mathf.Lerp(footPlacement.strideScale, targetStrideScale, followRate);
                bool isMoving = velocities.TryGetIndex(pair.Key, out int velocityIndex) && velocities.GetValue(velocityIndex).value != Vector3.zero;
                if (model.animator != null)
                {
                    model.animator.speed = isMoving && !isFalling ? 1f / Mathf.Max(footPlacement.strideScale, MINIMUM_LENGTH) : 1f;
                }

                // 몸을 낮추면 발도 따라 내려가므로, 애니메이션이 정한 발의 자세를 먼저 적어 둔다. 발의 위치는 좁힌 보폭으로 옮긴 위치다
                Vector3 hipsPosition = footPlacement.hips.position;
                Vector3 leftAnimatedPosition = ShortenStride(footPlacement.feet[LEFT].position, hipsPosition, facing, footPlacement.strideScale);
                Vector3 rightAnimatedPosition = ShortenStride(footPlacement.feet[RIGHT].position, hipsPosition, facing, footPlacement.strideScale);
                Quaternion leftAnimatedRotation = footPlacement.feet[LEFT].rotation;
                Quaternion rightAnimatedRotation = footPlacement.feet[RIGHT].rotation;
                Vector3 leftGroundNormal = FollowGround(
                    footPlacement, LEFT, leftAnimatedPosition, modelPosition, isFalling, followRate, in walkableGround, in terrainLayer);
                Vector3 rightGroundNormal = FollowGround(
                    footPlacement, RIGHT, rightAnimatedPosition, modelPosition, isFalling, followRate, in walkableGround, in terrainLayer);

                float hipsOffset = Mathf.Min(0f, Mathf.Min(footPlacement.footHeightOffsets[LEFT], footPlacement.footHeightOffsets[RIGHT]));
                footPlacement.hips.position += Vector3.up * hipsOffset;

                PlaceFoot(footPlacement, LEFT, leftAnimatedPosition, leftAnimatedRotation, leftGroundNormal, modelPosition, scale, definition, model.transform.forward);
                PlaceFoot(footPlacement, RIGHT, rightAnimatedPosition, rightAnimatedRotation, rightGroundNormal, modelPosition, scale, definition, model.transform.forward);
                RememberWrittenPose(footPlacement);
            }
        }

        // 모델 발밑 땅이 바라보는 방향으로 기운 정도에 맞는 보폭 비율을 돌려준다. 땅을 찾지 못하면 1이다
        private static float FindStrideScale(
            Vector3 modelPosition,
            Vector3 facing,
            FootPlacementDefinition definition,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            if (!Physics.Raycast(
                    modelPosition + Vector3.up * walkableGround.stepHeight,
                    Vector3.down,
                    out RaycastHit ground,
                    walkableGround.stepHeight * 2f,
                    terrainLayer.layers,
                    QueryTriggerInteraction.Ignore))
            {
                return 1f;
            }

            // 바라보는 방향으로 한 걸음 갈 때 오르거나 내리는 각도. 오르막과 내리막 모두 양수다
            float slopeDegrees = Mathf.Abs(Mathf.Atan2(-Vector3.Dot(ground.normal, facing), ground.normal.y) * Mathf.Rad2Deg);
            float shrink = Mathf.InverseLerp(definition.strideShrinkStartSlopeDegrees, definition.strideShrinkFullSlopeDegrees, slopeDegrees);
            return Mathf.Lerp(1f, definition.minimumStrideScale, shrink);
        }

        // 발의 위치를 골반에서 바라보는 방향으로 떨어진 거리만 보폭 비율만큼 당긴다. 좌우 거리와 높이는 그대로다
        private static Vector3 ShortenStride(Vector3 footPosition, Vector3 hipsPosition, Vector3 facing, float strideScale)
        {
            float forwardDistance = Vector3.Dot(footPosition - hipsPosition, facing);
            return footPosition - facing * (forwardDistance * (1f - strideScale));
        }

        // 애니메이터의 Humanoid 본에서 골반과 다리 본을 찾는다. 찾지 못하면 경고하고 null을 돌려준다
        private static FootPlacementViewContext CreateFootPlacement(ModelView model)
        {
            Animator animator = model.animator;
            if (animator == null || !animator.isHuman)
            {
                Debug.LogWarning("ModelView에 Foot Placement Definition이 있지만 애니메이터가 Humanoid가 아니라, 발을 땅에 맞추지 않는다", model);
                return null;
            }

            FootPlacementViewContext footPlacement = new FootPlacementViewContext
            {
                hips = animator.GetBoneTransform(HumanBodyBones.Hips),
                upperLegs = new[] { animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), animator.GetBoneTransform(HumanBodyBones.RightUpperLeg) },
                lowerLegs = new[] { animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg), animator.GetBoneTransform(HumanBodyBones.RightLowerLeg) },
                feet = new[] { animator.GetBoneTransform(HumanBodyBones.LeftFoot), animator.GetBoneTransform(HumanBodyBones.RightFoot) },
                footHeightOffsets = new float[2],
            };
            if (footPlacement.hips == null
                || footPlacement.upperLegs[LEFT] == null || footPlacement.upperLegs[RIGHT] == null
                || footPlacement.lowerLegs[LEFT] == null || footPlacement.lowerLegs[RIGHT] == null
                || footPlacement.feet[LEFT] == null || footPlacement.feet[RIGHT] == null)
            {
                Debug.LogWarning("애니메이터의 Humanoid 아바타에 골반이나 다리 본이 없어, 발을 땅에 맞추지 않는다", model);
                return null;
            }

            return footPlacement;
        }

        // 애니메이터가 이번 프레임에 쓰지 않아 지난 프레임에 맞춘 자세가 남은 본은 애니메이션 자세로 되돌리고, 새로 쓴 본은 그 자세를 적어 둔다
        private static void RestoreAnimatedPose(FootPlacementViewContext footPlacement)
        {
            Transform hips = footPlacement.hips;
            if (hips.localPosition.Equals(footPlacement.writtenHipsLocalPosition))
            {
                hips.localPosition = footPlacement.animatedHipsLocalPosition;
            }
            else
            {
                footPlacement.animatedHipsLocalPosition = hips.localPosition;
            }

            for (int legIndex = LEFT; legIndex <= RIGHT; legIndex++)
            {
                RestoreAnimatedLocalRotation(
                    footPlacement.upperLegs[legIndex], legIndex, footPlacement.writtenUpperLegLocalRotations, footPlacement.animatedUpperLegLocalRotations);
                RestoreAnimatedLocalRotation(
                    footPlacement.lowerLegs[legIndex], legIndex, footPlacement.writtenLowerLegLocalRotations, footPlacement.animatedLowerLegLocalRotations);
                RestoreAnimatedLocalRotation(
                    footPlacement.feet[legIndex], legIndex, footPlacement.writtenFootLocalRotations, footPlacement.animatedFootLocalRotations);
            }
        }

        private static void RestoreAnimatedLocalRotation(Transform bone, int legIndex, Quaternion[] writtenLocalRotations, Quaternion[] animatedLocalRotations)
        {
            if (bone.localRotation.Equals(writtenLocalRotations[legIndex]))
            {
                bone.localRotation = animatedLocalRotations[legIndex];
            }
            else
            {
                animatedLocalRotations[legIndex] = bone.localRotation;
            }
        }

        // 맞춘 뒤의 자세를 적어 두어, 다음 프레임에 애니메이터가 본을 새로 썼는지 알 수 있게 한다
        private static void RememberWrittenPose(FootPlacementViewContext footPlacement)
        {
            footPlacement.writtenHipsLocalPosition = footPlacement.hips.localPosition;
            for (int legIndex = LEFT; legIndex <= RIGHT; legIndex++)
            {
                footPlacement.writtenUpperLegLocalRotations[legIndex] = footPlacement.upperLegs[legIndex].localRotation;
                footPlacement.writtenLowerLegLocalRotations[legIndex] = footPlacement.lowerLegs[legIndex].localRotation;
                footPlacement.writtenFootLocalRotations[legIndex] = footPlacement.feet[legIndex].localRotation;
            }
        }

        // 발아래 땅을 찾아, 발을 옮긴 높이가 땅 높이 차이를 따라가게 한다. 찾은 땅의 법선을 돌려주고, 맞출 땅이 없으면 위쪽을 돌려준다
        private static Vector3 FollowGround(
            FootPlacementViewContext footPlacement,
            int legIndex,
            Vector3 animatedFootPosition,
            Vector3 modelPosition,
            bool isFalling,
            float followRate,
            in WalkableGroundSettingComponent walkableGround,
            in TerrainLayerSingletonComponent terrainLayer)
        {
            float targetOffset = 0f;
            Vector3 groundNormal = Vector3.up;
            // 들린 발도 같은 땅을 찾도록, 발목 높이가 아니라 모델 발밑 높이를 기준으로 찾는다
            Vector3 searchStart = new Vector3(animatedFootPosition.x, modelPosition.y + walkableGround.stepHeight, animatedFootPosition.z);
            if (!isFalling
                && Physics.Raycast(
                    searchStart,
                    Vector3.down,
                    out RaycastHit ground,
                    walkableGround.stepHeight * 2f,
                    terrainLayer.layers,
                    QueryTriggerInteraction.Ignore)
                && Vector3.Angle(ground.normal, Vector3.up) <= walkableGround.maximumSlopeDegrees)
            {
                targetOffset = ground.point.y - modelPosition.y;
                groundNormal = ground.normal;
            }

            footPlacement.footHeightOffsets[legIndex] = Mathf.Lerp(footPlacement.footHeightOffsets[legIndex], targetOffset, followRate);
            return groundNormal;
        }

        // 다리를 굽혀 발목을 애니메이션 위치에서 옮긴 높이만큼 위아래로 놓고, 땅을 디딘 만큼 발바닥을 땅의 기울기에 맞춘다
        private static void PlaceFoot(
            FootPlacementViewContext footPlacement,
            int legIndex,
            Vector3 animatedFootPosition,
            Quaternion animatedFootRotation,
            Vector3 groundNormal,
            Vector3 modelPosition,
            float scale,
            FootPlacementDefinition definition,
            Vector3 kneeForward)
        {
            Transform foot = footPlacement.feet[legIndex];
            LegBendUtility.Bend(
                footPlacement.upperLegs[legIndex],
                footPlacement.lowerLegs[legIndex],
                foot,
                animatedFootPosition + Vector3.up * footPlacement.footHeightOffsets[legIndex],
                kneeForward);

            float liftedHeight = animatedFootPosition.y - modelPosition.y - definition.groundedAnkleHeight * scale;
            float tiltWeight = 1f - Mathf.Clamp01(liftedHeight / Mathf.Max(definition.tiltReleaseHeight * scale, MINIMUM_LENGTH));
            Quaternion tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, groundNormal), tiltWeight);
            foot.rotation = tilt * animatedFootRotation;
        }
    }
}
