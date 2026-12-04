using System.Collections.Generic;
using QuietGrove.Definitions;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using UnityEngine;

namespace QuietGrove.Presentation.ViewSystems
{
    /// <summary>
    /// 머리카락, 리본 같은 SpringBone이 몸을 따라 늦게 흔들리게 한다.
    /// 프레임 길이와 상관없이 같은 간격으로 계산하고, 간격 사이는 보간한다. 거리 값에는 모델의 크기를 곱한다.
    /// </summary>
    public static class SpringBoneViewSystem
    {
        // 한 번 계산하는 시간 간격 (초)
        private const float STEP_SECONDS = 1f / 60f;
        // 한 프레임에 계산하는 최대 횟수. 프레임이 크게 끊겨도 계산이 쌓이지 않는다
        private const int MAX_STEPS_PER_FRAME = 3;

        /// <summary>
        /// 흔들리는 본이 있는 모델의 본을 돌린다. 모델이 옮겨지고 애니메이션이 적용된 뒤에 불러야 한다.
        /// </summary>
        /// <param name="deltaTime">지난 프레임부터 흐른 시간 (초)</param>
        /// <param name="viewContext">화면 상태. 모델의 본을 돌리고, 모델마다 SpringBone 상태를 더하고 바꾼다</param>
        public static void Render(float deltaTime, ViewContext viewContext)
        {
            foreach (KeyValuePair<int, ModelView> pair in viewContext.models)
            {
                ModelView model = pair.Value;
                if (model.springBoneChains.Length == 0)
                {
                    continue;
                }

                if (!viewContext.springBones.TryGetValue(pair.Key, out SpringBoneViewContext springBone))
                {
                    springBone = CreateSpringBone(model);
                    viewContext.springBones.Add(pair.Key, springBone);
                }

                float scale = model.transform.lossyScale.x;
                ResetToRestPose(model.springBoneChains, springBone);
                springBone.remainingSeconds = Mathf.Min(springBone.remainingSeconds + deltaTime, STEP_SECONDS * MAX_STEPS_PER_FRAME);
                // 이 프레임이 시작할 때 이미 남아 있던 시간. 계산 횟수를 줄였으면 마지막 간격이 프레임 끝에 오도록 당겨 잡는다
                float frameStartSeconds = springBone.remainingSeconds - deltaTime;
                int stepIndex = 0;
                while (springBone.remainingSeconds >= STEP_SECONDS)
                {
                    stepIndex++;
                    // 간격이 프레임 안 어디쯤에서 끝나는지 (0 = 프레임 시작, 1 = 프레임 끝)
                    float frameProgress = Mathf.Clamp01((stepIndex * STEP_SECONDS - frameStartSeconds) / deltaTime);
                    Step(model.springBoneChains, scale, frameProgress, springBone);
                    springBone.remainingSeconds -= STEP_SECONDS;
                }

                ApplyRotations(model.springBoneChains, springBone.remainingSeconds / STEP_SECONDS, springBone);
                RememberFramePose(model.springBoneChains, springBone);
            }
        }

        // 지금 자세에서 상태를 만든다. 쓸 수 없는 줄과 빈 몸 부위는 경고하고 뺀다
        private static SpringBoneViewContext CreateSpringBone(ModelView model)
        {
            int chainCount = model.springBoneChains.Length;
            SpringBoneViewContext springBone = new SpringBoneViewContext
            {
                currentPositions = new Vector3[chainCount][],
                previousPositions = new Vector3[chainCount][],
                restDirections = new Vector3[chainCount][],
                previousFrameRestDirections = new Vector3[chainCount][],
                previousFrameRootPositions = new Vector3[chainCount],
                restLengths = new float[chainCount][],
                restLocalRotations = new Quaternion[chainCount][],
                writtenLocalRotations = new Quaternion[chainCount][],
            };

            for (int chainIndex = 0; chainIndex < chainCount; chainIndex++)
            {
                SpringBoneChainView chain = model.springBoneChains[chainIndex];
                if (!IsUsable(chain, chainIndex, model))
                {
                    continue;
                }

                int boneCount = chain.bones.Length;
                springBone.currentPositions[chainIndex] = new Vector3[boneCount];
                springBone.previousPositions[chainIndex] = new Vector3[boneCount];
                springBone.restDirections[chainIndex] = new Vector3[boneCount];
                springBone.previousFrameRestDirections[chainIndex] = new Vector3[boneCount];
                springBone.previousFrameRootPositions[chainIndex] = chain.bones[0].position;
                springBone.restLengths[chainIndex] = new float[boneCount];
                springBone.restLocalRotations[chainIndex] = new Quaternion[boneCount];
                springBone.writtenLocalRotations[chainIndex] = new Quaternion[boneCount];
                for (int boneIndex = 0; boneIndex < boneCount; boneIndex++)
                {
                    Transform bone = chain.bones[boneIndex];
                    springBone.currentPositions[chainIndex][boneIndex] = bone.position;
                    springBone.previousPositions[chainIndex][boneIndex] = bone.position;
                    springBone.restLocalRotations[chainIndex][boneIndex] = bone.localRotation;
                    springBone.writtenLocalRotations[chainIndex][boneIndex] = bone.localRotation;
                    if (boneIndex > 0)
                    {
                        springBone.previousFrameRestDirections[chainIndex][boneIndex] = (bone.position - chain.bones[boneIndex - 1].position).normalized;
                    }
                }
            }

            int colliderCount = 0;
            for (int colliderIndex = 0; colliderIndex < model.springBoneColliders.Length; colliderIndex++)
            {
                if (model.springBoneColliders[colliderIndex] == null)
                {
                    Debug.LogWarning($"ModelView의 Spring Bone Colliders {colliderIndex}번 칸이 비어 있어 건너뛴다", model);
                }
                else
                {
                    colliderCount++;
                }
            }

            springBone.colliders = new SpringBoneColliderView[colliderCount];
            int usableIndex = 0;
            for (int colliderIndex = 0; colliderIndex < model.springBoneColliders.Length; colliderIndex++)
            {
                if (model.springBoneColliders[colliderIndex] != null)
                {
                    springBone.colliders[usableIndex] = model.springBoneColliders[colliderIndex];
                    usableIndex++;
                }
            }

            springBone.previousFrameColliderPositions = new Vector3[colliderCount];
            for (int colliderIndex = 0; colliderIndex < colliderCount; colliderIndex++)
            {
                springBone.previousFrameColliderPositions[colliderIndex] = springBone.colliders[colliderIndex].transform.position;
            }

            return springBone;
        }

        private static bool IsUsable(SpringBoneChainView chain, int chainIndex, ModelView model)
        {
            if (chain == null)
            {
                Debug.LogWarning($"ModelView의 Spring Bone Chains {chainIndex}번 칸이 비어 있어 건너뛴다", model);
                return false;
            }

            if (chain.definition == null)
            {
                Debug.LogWarning("SpringBoneChainView의 Definition이 비어 있어 이 줄은 흔들리지 않는다", chain);
                return false;
            }

            if (chain.bones.Length < 2)
            {
                Debug.LogWarning("SpringBoneChainView의 Bones가 2개보다 적어 이 줄은 흔들리지 않는다", chain);
                return false;
            }

            for (int boneIndex = 0; boneIndex < chain.bones.Length; boneIndex++)
            {
                if (chain.bones[boneIndex] == null)
                {
                    Debug.LogWarning($"SpringBoneChainView의 Bones {boneIndex}번 칸이 비어 있어 이 줄은 흔들리지 않는다", chain);
                    return false;
                }
            }

            return true;
        }

        // 본을 쉬는 자세로 되돌리고, 그 자세에서 본 사이의 방향과 거리를 잰다.
        // 회전이 지난 프레임에 넣은 값과 다르면 애니메이션이 바꾼 것이라 그 회전을 쉬는 자세로 삼는다
        private static void ResetToRestPose(SpringBoneChainView[] chains, SpringBoneViewContext springBone)
        {
            for (int chainIndex = 0; chainIndex < chains.Length; chainIndex++)
            {
                if (springBone.currentPositions[chainIndex] == null)
                {
                    continue;
                }

                Transform[] bones = chains[chainIndex].bones;
                Quaternion[] restLocalRotations = springBone.restLocalRotations[chainIndex];
                Quaternion[] writtenLocalRotations = springBone.writtenLocalRotations[chainIndex];
                for (int boneIndex = 0; boneIndex < bones.Length - 1; boneIndex++)
                {
                    Quaternion localRotation = bones[boneIndex].localRotation;
                    if (!localRotation.Equals(writtenLocalRotations[boneIndex]))
                    {
                        restLocalRotations[boneIndex] = localRotation;
                    }

                    bones[boneIndex].localRotation = restLocalRotations[boneIndex];
                }

                Vector3[] restDirections = springBone.restDirections[chainIndex];
                float[] restLengths = springBone.restLengths[chainIndex];
                for (int boneIndex = 1; boneIndex < bones.Length; boneIndex++)
                {
                    Vector3 offset = bones[boneIndex].position - bones[boneIndex - 1].position;
                    float length = offset.magnitude;
                    restLengths[boneIndex] = length;
                    restDirections[boneIndex] = length > 0f ? offset / length : Vector3.zero;
                }
            }
        }

        // 본 끝을 한 간격만큼 움직인다. 쉬는 자세로 당기는 힘과 중력을 받고, 끌림으로 느려지며, 본 길이를 지키고 몸 부위 밖으로 밀려난다.
        // 뿌리, 쉬는 방향, 몸 부위는 지난 프레임과 이번 프레임 사이를 frameProgress로 보간한다. 한 프레임에 간격이 여럿이어도 뿌리가 간격마다 고르게 움직인다
        private static void Step(SpringBoneChainView[] chains, float scale, float frameProgress, SpringBoneViewContext springBone)
        {
            for (int chainIndex = 0; chainIndex < chains.Length; chainIndex++)
            {
                Vector3[] currentPositions = springBone.currentPositions[chainIndex];
                if (currentPositions == null)
                {
                    continue;
                }

                Vector3[] previousPositions = springBone.previousPositions[chainIndex];
                Vector3[] restDirections = springBone.restDirections[chainIndex];
                Vector3[] previousFrameRestDirections = springBone.previousFrameRestDirections[chainIndex];
                float[] restLengths = springBone.restLengths[chainIndex];
                SpringBoneChainView chain = chains[chainIndex];
                SpringBoneDefinition definition = chain.definition;
                float damping = Mathf.Max(0f, 1f - definition.drag * STEP_SECONDS);
                Vector3 gravity = Vector3.down * (definition.gravity * scale);
                float boneRadius = definition.radius * scale;

                previousPositions[0] = currentPositions[0];
                currentPositions[0] = Vector3.Lerp(springBone.previousFrameRootPositions[chainIndex], chain.bones[0].position, frameProgress);
                // 끌림은 뿌리를 따라가는 움직임을 빼고 몸에 대해 흔들리는 움직임만 깎는다. 세상 기준 움직임을 깎으면 달릴 때 끝이 뒤로 젖혀진다
                Vector3 rootMovement = currentPositions[0] - previousPositions[0];
                for (int boneIndex = 1; boneIndex < currentPositions.Length; boneIndex++)
                {
                    Vector3 anchor = currentPositions[boneIndex - 1];
                    float length = restLengths[boneIndex];
                    Vector3 restDirection = GetStepRestDirection(previousFrameRestDirections[boneIndex], restDirections[boneIndex], frameProgress);
                    Vector3 restPosition = anchor + restDirection * length;
                    Vector3 position = currentPositions[boneIndex];
                    // 되돌리는 힘은 이 본 끝과 같은 때(한 간격 전)의 앞 본 위치로 잰다. 지금 위치로 재면 움직이는 동안 한 간격만큼 앞서 간다
                    Vector3 previousRestPosition = previousPositions[boneIndex - 1] + restDirection * length;
                    Vector3 acceleration = (previousRestPosition - position) * definition.stiffness + gravity;
                    Vector3 movement = position - previousPositions[boneIndex];
                    Vector3 dampedMovement = rootMovement + (movement - rootMovement) * damping;
                    Vector3 next = position + dampedMovement + acceleration * (STEP_SECONDS * STEP_SECONDS);
                    next = KeepLength(anchor, next, restPosition, length);
                    next = PushOutOfColliders(anchor, next, restPosition, length, boneRadius, scale, frameProgress, springBone);
                    previousPositions[boneIndex] = position;
                    currentPositions[boneIndex] = next;
                }
            }
        }

        private static Vector3 GetStepRestDirection(Vector3 previousFrameDirection, Vector3 direction, float frameProgress)
        {
            Vector3 stepDirection = Vector3.Lerp(previousFrameDirection, direction, frameProgress);
            float length = stepDirection.magnitude;
            return length > 0f ? stepDirection / length : direction;
        }

        private static Vector3 KeepLength(Vector3 anchor, Vector3 position, Vector3 restPosition, float length)
        {
            Vector3 offset = position - anchor;
            float distance = offset.magnitude;
            if (distance <= 0f)
            {
                return restPosition;
            }

            return anchor + offset * (length / distance);
        }

        private static Vector3 PushOutOfColliders(
            Vector3 anchor,
            Vector3 position,
            Vector3 restPosition,
            float length,
            float boneRadius,
            float scale,
            float frameProgress,
            SpringBoneViewContext springBone)
        {
            SpringBoneColliderView[] colliders = springBone.colliders;
            for (int colliderIndex = 0; colliderIndex < colliders.Length; colliderIndex++)
            {
                Vector3 center = Vector3.Lerp(springBone.previousFrameColliderPositions[colliderIndex], colliders[colliderIndex].transform.position, frameProgress);
                float minimumDistance = colliders[colliderIndex].radius * scale + boneRadius;
                Vector3 offset = position - center;
                if (offset.sqrMagnitude >= minimumDistance * minimumDistance)
                {
                    continue;
                }

                float distance = offset.magnitude;
                Vector3 direction = distance > 0f ? offset / distance : Vector3.up;
                position = KeepLength(anchor, center + direction * minimumDistance, restPosition, length);
            }

            return position;
        }

        // 계산한 본 끝 위치를 간격 사이로 보간해, 뿌리부터 차례로 본이 그 위치를 향하게 돌린다.
        // 보간은 뿌리에서 본 자리로 해서, 뿌리가 움직이는 동안 한 간격 전의 세상 위치에 끌려 뒤처지지 않는다
        private static void ApplyRotations(SpringBoneChainView[] chains, float interpolation, SpringBoneViewContext springBone)
        {
            for (int chainIndex = 0; chainIndex < chains.Length; chainIndex++)
            {
                Vector3[] currentPositions = springBone.currentPositions[chainIndex];
                if (currentPositions == null)
                {
                    continue;
                }

                Vector3[] previousPositions = springBone.previousPositions[chainIndex];
                Quaternion[] writtenLocalRotations = springBone.writtenLocalRotations[chainIndex];
                Transform[] bones = chains[chainIndex].bones;
                Vector3 root = bones[0].position;
                for (int boneIndex = 0; boneIndex < bones.Length - 1; boneIndex++)
                {
                    Transform bone = bones[boneIndex];
                    Vector3 target = root + Vector3.Lerp(
                        previousPositions[boneIndex + 1] - previousPositions[0],
                        currentPositions[boneIndex + 1] - currentPositions[0],
                        interpolation);
                    Vector3 from = bones[boneIndex + 1].position - bone.position;
                    Vector3 to = target - bone.position;
                    bone.rotation = Quaternion.FromToRotation(from, to) * bone.rotation;
                    writtenLocalRotations[boneIndex] = bone.localRotation;
                }
            }
        }

        // 다음 프레임의 간격들이 보간할 수 있게, 이번 프레임의 뿌리, 쉬는 방향, 몸 부위 위치를 남긴다
        private static void RememberFramePose(SpringBoneChainView[] chains, SpringBoneViewContext springBone)
        {
            for (int chainIndex = 0; chainIndex < chains.Length; chainIndex++)
            {
                Vector3[] restDirections = springBone.restDirections[chainIndex];
                if (restDirections == null)
                {
                    continue;
                }

                springBone.previousFrameRootPositions[chainIndex] = chains[chainIndex].bones[0].position;
                System.Array.Copy(restDirections, springBone.previousFrameRestDirections[chainIndex], restDirections.Length);
            }

            for (int colliderIndex = 0; colliderIndex < springBone.colliders.Length; colliderIndex++)
            {
                springBone.previousFrameColliderPositions[colliderIndex] = springBone.colliders[colliderIndex].transform.position;
            }
        }
    }
}
