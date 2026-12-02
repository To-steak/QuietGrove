using System;

namespace QuietGrove.Entities
{
    /// <summary>
    /// 한 종류의 컴포넌트를 빈칸 없이 모은 배열. 엔티티 번호로 자리를 바로 찾는다.
    /// </summary>
    public class ComponentArray<T> : IReadOnlyComponentArray<T> where T : struct
    {
        // 지금 들어 있는 컴포넌트 개수
        public int count;
        // 각 자리의 컴포넌트를 가진 엔티티 번호. values와 자리가 같다
        public readonly int[] entities;
        // 컴포넌트 값
        public readonly T[] values;
        public int Count => count;
        private readonly int[] _arrayIndices;
        private const int MISSING = -1;

        /// <summary>
        /// 빈 배열을 만든다.
        /// </summary>
        /// <param name="capacity">엔티티 번호의 최대 개수</param>
        public ComponentArray(int capacity)
        {
            entities = new int[capacity];
            values = new T[capacity];
            _arrayIndices = new int[capacity];
            Array.Fill(_arrayIndices, MISSING);
        }

        /// <summary>
        /// 엔티티에 컴포넌트를 더한다.
        /// </summary>
        /// <param name="entity">엔티티 번호</param>
        /// <param name="value">더할 컴포넌트</param>
        public void Add(int entity, in T value)
        {
            if (_arrayIndices[entity] != MISSING)
            {
                throw new InvalidOperationException($"엔티티 {entity}에 {typeof(T).Name}이 이미 있다");
            }

            entities[count] = entity;
            values[count] = value;
            _arrayIndices[entity] = count;
            count++;
        }

        public int GetEntity(int arrayIndex)
        {
            return entities[arrayIndex];
        }

        public ref readonly T GetValue(int arrayIndex)
        {
            return ref values[arrayIndex];
        }

        public bool TryGetIndex(int entity, out int arrayIndex)
        {
            arrayIndex = _arrayIndices[entity];
            return arrayIndex != MISSING;
        }
    }
}
