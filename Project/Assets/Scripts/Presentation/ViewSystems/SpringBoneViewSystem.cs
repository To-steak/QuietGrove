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
                // 곡선과 중력 비율은 쉬는 자세로만 정해져 간격마다 같으므로, 이 프레임에 간격이 돌 때 한 번만 계산한다
                if (springBone.remainingSeconds >= STEP_SECONDS)
                {
                    CalculateBoneSettings(model.springBoneChains, scale, springBone);
                }

                int stepIndex = 0;
                while (springBone.remainingSeconds >= STEP_SECONDS)
                {
                    stepIndex++;
                    // 간격이 프레임 안 어디쯤에서 끝나는지 (0 = 프레임 시작, 1 = 프레임 끝)
                    float frameProgress = Mathf.Clamp01((stepIndex * STEP_SECONDS - frameStartSeconds) / deltaTime);
                    Vector3 stepModelPosition = Vector3.Lerp(springBone.previousFrameModelPosition, model.transform.position, frameProgress);
                    Vector3 modelMovement = stepModelPosition - springBone.stepModelPosition;
                    Step(model.springBoneChains, scale, frameProgress, modelMovement, springBone);
                    springBone.stepModelPosition = stepModelPosition;
                    springBone.previousStepModelMovement = modelMovement;
                    springBone.remainingSeconds -= STEP_SECONDS;
                }

                ApplyRotations(model.springBoneChains, springBone.remainingSeconds / STEP_SECONDS, springBone);
                RememberFramePose(model.springBoneChains, scale, springBone);
                springBone.previousFrameModelPosition = model.transform.position;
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
                restPoseLocalGravityDirections = new Vector3[chainCount],
                boneStiffnesses = new float[chainCount][],
                boneDampings = new float[chainCount][],
                boneRadii = new float[chainCount][],
                boneMaxSwingAngles = new float[chainCount][],
                boneInerts = new float[chainCount][],
                gravities = new Vector3[chainCount],
                restLengths = new float[chainCount][],
                restLocalRotations = new Quaternion[chainCount][],
                writtenLocalRotations = new Quaternion[chainCount][],
                previousFrameModelPosition = model.transform.position,
                stepModelPosition = model.transform.position,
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
                springBone.restPoseLocalGravityDirections[chainIndex] = chain.bones[0].InverseTransformDirection(Vector3.down);
                springBone.restLengths[chainIndex] = new float[boneCount];
                springBone.boneStiffnesses[chainIndex] = new float[boneCount];
                springBone.boneDampings[chainIndex] = new float[boneCount];
                springBone.boneRadii[chainIndex] = new float[boneCount];
                springBone.boneMaxSwingAngles[chainIndex] = new float[boneCount];
                springBone.boneInerts[chainIndex] = new float[boneCount];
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

            springBone.previousFrameColliderStartPositions = new Vector3[colliderCount];
            springBone.previousFrameColliderEndPositions = new Vector3[colliderCount];
            RememberColliderPositions(springBone, model.transform.lossyScale.x);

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
        // 쉬는 방향에서 최대 각도보다 벌어지면 그 각도로 돌려 놓는다. 몸 부위 밀어내기는 그 뒤라 각도 제한보다 우선한다.
        // 모델이 이 간격에 옮겨진 거리(modelMovement) 중 inert의 비율만큼은 본 끝을 그대로 함께 옮긴다.
        // 되돌리는 힘, 끌림, 반지름, 최대 각도, inert와 중력은 이 프레임에 CalculateBoneSettings가 구해 둔 값을 쓴다.
        // 뿌리, 쉬는 방향, 몸 부위는 지난 프레임과 이번 프레임 사이를 frameProgress로 보간한다. 한 프레임에 간격이 여럿이어도 뿌리가 간격마다 고르게 움직인다
        private static void Step(SpringBoneChainView[] chains, float scale, float frameProgress, Vector3 modelMovement, SpringBoneViewContext springBone)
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
                float[] boneStiffnesses = springBone.boneStiffnesses[chainIndex];
                float[] boneDampings = springBone.boneDampings[chainIndex];
                float[] boneRadii = springBone.boneRadii[chainIndex];
                float[] boneMaxSwingAngles = springBone.boneMaxSwingAngles[chainIndex];
                float[] boneInerts = springBone.boneInerts[chainIndex];
                Vector3 gravity = springBone.gravities[chainIndex];

                previousPositions[0] = currentPositions[0];
                currentPositions[0] = Vector3.Lerp(springBone.previousFrameRootPositions[chainIndex], chain.bones[0].position, frameProgress);
                // 끌림은 뿌리를 따라가는 움직임을 빼고 몸에 대해 흔들리는 움직임만 깎는다. 세상 기준 움직임을 깎으면 달릴 때 끝이 뒤로 젖혀진다
                Vector3 rootMovement = currentPositions[0] - previousPositions[0];
                for (int boneIndex = 1; boneIndex < currentPositions.Length; boneIndex++)
                {
                    Vector3 anchor = currentPositions[boneIndex - 1];
                    float length = restLengths[boneIndex];
                    float stiffness = boneStiffnesses[boneIndex];
                    float damping = boneDampings[boneIndex];
                    float boneRadius = boneRadii[boneIndex];
                    float maxSwingAngle = boneMaxSwingAngles[boneIndex];
                    float inert = boneInerts[boneIndex];
                    Vector3 restDirection = GetStepRestDirection(previousFrameRestDirections[boneIndex], restDirections[boneIndex], frameProgress);
                    Vector3 restPosition = anchor + restDirection * length;
                    Vector3 position = currentPositions[boneIndex];
                    // 되돌리는 힘은 이 본 끝과 같은 때(한 간격 전)의 앞 본 위치로 잰다. 지금 위치로 재면 움직이는 동안 한 간격만큼 앞서 간다
                    Vector3 previousRestPosition = previousPositions[boneIndex - 1] + restDirection * length;
                    Vector3 acceleration = (previousRestPosition - position) * stiffness + gravity;
                    // 모델이 옮겨진 만큼 inert의 비율로 함께 옮긴다. 지난 간격에 함께 옮긴 몫은 흔들림 속도에서 빼고, 끌림도 그 몫을 뺀 나머지에만 건다
                    Vector3 carried = modelMovement * inert;
                    Vector3 movement = position - previousPositions[boneIndex] - springBone.previousStepModelMovement * inert;
                    Vector3 followMovement = rootMovement - carried;
                    Vector3 dampedMovement = followMovement + (movement - followMovement) * damping;
                    Vector3 next = position + carried + dampedMovement + acceleration * (STEP_SECONDS * STEP_SECONDS);
                    next = LimitSwingAngle(anchor, next, restDirection, maxSwingAngle);
                    next = KeepLength(anchor, next, restPosition, length);
                    next = PushOutOfColliders(anchor, next, restPosition, length, boneRadius, scale, frameProgress, springBone);
                    previousPositions[boneIndex] = position;
                    currentPositions[boneIndex] = next;
                }
            }
        }

        // 본마다 ChainCurve를 곱한 수치와 줄마다 중력을 구해 둔다. 쉬는 자세로 되돌린 뒤에 불러야 한다.
        // 줄의 위치는 뿌리부터 그 본까지의 길이를 줄 전체 길이로 나눈 값이다 (0 = 뿌리, 1 = 끝)
        private static void CalculateBoneSettings(SpringBoneChainView[] chains, float scale, SpringBoneViewContext springBone)
        {
            for (int chainIndex = 0; chainIndex < chains.Length; chainIndex++)
            {
                float[] restLengths = springBone.restLengths[chainIndex];
                if (restLengths == null)
                {
                    continue;
                }

                SpringBoneChainView chain = chains[chainIndex];
                SpringBoneDefinition definition = chain.definition;
                springBone.gravities[chainIndex] = Vector3.down * (definition.gravity * scale * GetGravityRatio(chain, springBone.restPoseLocalGravityDirections[chainIndex]));
                float chainLength = GetChainLength(restLengths);
                float lengthFromRoot = 0f;
                for (int boneIndex = 1; boneIndex < restLengths.Length; boneIndex++)
                {
                    lengthFromRoot += restLengths[boneIndex];
                    float chainPosition = chainLength > 0f ? lengthFromRoot / chainLength : 0f;
                    springBone.boneStiffnesses[chainIndex][boneIndex] = definition.stiffness * definition.stiffnessChainCurve.Evaluate(chainPosition);
                    springBone.boneDampings[chainIndex][boneIndex] = Mathf.Max(0f, 1f - definition.drag * definition.dragChainCurve.Evaluate(chainPosition) * STEP_SECONDS);
                    springBone.boneRadii[chainIndex][boneIndex] = definition.radius * definition.radiusChainCurve.Evaluate(chainPosition) * scale;
                    springBone.boneMaxSwingAngles[chainIndex][boneIndex] = definition.maxSwingAngle * definition.maxSwingAngleChainCurve.Evaluate(chainPosition);
                    springBone.boneInerts[chainIndex][boneIndex] = definition.inert * definition.inertChainCurve.Evaluate(chainPosition);
                }
            }
        }

        // 중력이 걸리는 비율 (0~1). 쉬는 자세의 중력을 빼면, 처음 자세의 아래쪽을 지금 뿌리 본의 쉬는 자세로 돌려 실제 아래쪽과 겹치는 만큼 뺀다.
        // 곧게 서 있으면 0, 90° 기울거나 거꾸로 서면 1이다. 뿌리 본은 이때 쉬는 자세로 되돌려져 있다
        private static float GetGravityRatio(SpringBoneChainView chain, Vector3 restPoseLocalGravityDirection)
        {
            if (!chain.definition.isRestPoseGravityCanceled)
            {
                return 1f;
            }

            Vector3 restPoseGravityDirection = chain.bones[0].TransformDirection(restPoseLocalGravityDirection);
            return 1f - Mathf.Max(0f, Vector3.Dot(restPoseGravityDirection, Vector3.down));
        }

        // 쉬는 자세에서 뿌리부터 끝까지의 길이 (m). 첫 칸은 뿌리라 더하지 않는다
        private static float GetChainLength(float[] restLengths)
        {
            float chainLength = 0f;
            for (int boneIndex = 1; boneIndex < restLengths.Length; boneIndex++)
            {
                chainLength += restLengths[boneIndex];
            }

            return chainLength;
        }

        private static Vector3 GetStepRestDirection(Vector3 previousFrameDirection, Vector3 direction, float frameProgress)
        {
            Vector3 stepDirection = Vector3.Lerp(previousFrameDirection, direction, frameProgress);
            float length = stepDirection.magnitude;
            return length > 0f ? stepDirection / length : direction;
        }

        // 앞 본에서 본 끝으로 향하는 방향이 쉬는 방향과 maxSwingAngle(도)보다 크게 벌어지면, 그 각도까지 돌려 놓는다. 거리는 그대로 둔다
        private static Vector3 LimitSwingAngle(Vector3 anchor, Vector3 position, Vector3 restDirection, float maxSwingAngle)
        {
            if (maxSwingAngle >= 180f)
            {
                return position;
            }

            Vector3 offset = position - anchor;
            if (Vector3.Angle(restDirection, offset) <= maxSwingAngle)
            {
                return position;
            }

            float distance = offset.magnitude;
            Vector3 limitedDirection = Vector3.RotateTowards(restDirection, offset / distance, Mathf.Max(0f, maxSwingAngle) * Mathf.Deg2Rad, 0f);
            return anchor + limitedDirection * distance;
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
                SpringBoneColliderView collider = colliders[colliderIndex];
                GetColliderAxis(collider, scale, out Vector3 start, out Vector3 end);
                start = Vector3.Lerp(springBone.previousFrameColliderStartPositions[colliderIndex], start, frameProgress);
                end = Vector3.Lerp(springBone.previousFrameColliderEndPositions[colliderIndex], end, frameProgress);
                // 축에서 본 끝에 가장 가까운 점과 그 점의 축 위 위치 (0 = -Y 끝, 1 = +Y 끝)
                Vector3 axis = end - start;
                float axisLengthSquared = axis.sqrMagnitude;
                float axisProgress = axisLengthSquared > 0f ? Mathf.Clamp01(Vector3.Dot(position - start, axis) / axisLengthSquared) : 0f;
                Vector3 closest = start + axis * axisProgress;
                // 두 끝의 반지름이 다르면 축 위 위치로 섞는다. 정확한 원뿔 모양과는 굵기 차가 클수록 조금씩 다르다
                float endRadius = collider.endRadius > 0f ? collider.endRadius : collider.radius;
                float minimumDistance = Mathf.Lerp(collider.radius, endRadius, axisProgress) * scale + boneRadius;
                Vector3 offset = position - closest;
                if (offset.sqrMagnitude >= minimumDistance * minimumDistance)
                {
                    continue;
                }

                float distance = offset.magnitude;
                Vector3 direction = distance > 0f ? offset / distance : Vector3.up;
                position = KeepLength(anchor, closest + direction * minimumDistance, restPosition, length);
            }

            return position;
        }

        // 몸 부위 축의 두 끝 (월드, m). 중심에서 로컬 Y축으로 length의 절반씩 뻗는다. 구는 두 끝이 중심이다
        private static void GetColliderAxis(SpringBoneColliderView collider, float scale, out Vector3 start, out Vector3 end)
        {
            Transform colliderTransform = collider.transform;
            Vector3 halfAxis = colliderTransform.up * (Mathf.Max(0f, collider.length) * 0.5f * scale);
            start = colliderTransform.position - halfAxis;
            end = colliderTransform.position + halfAxis;
        }

        private static void RememberColliderPositions(SpringBoneViewContext springBone, float scale)
        {
            for (int colliderIndex = 0; colliderIndex < springBone.colliders.Length; colliderIndex++)
            {
                GetColliderAxis(
                    springBone.colliders[colliderIndex],
                    scale,
                    out springBone.previousFrameColliderStartPositions[colliderIndex],
                    out springBone.previousFrameColliderEndPositions[colliderIndex]);
            }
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
        private static void RememberFramePose(SpringBoneChainView[] chains, float scale, SpringBoneViewContext springBone)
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

            RememberColliderPositions(springBone, scale);
        }
    }
}
