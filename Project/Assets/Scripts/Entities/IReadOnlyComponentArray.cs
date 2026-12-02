namespace QuietGrove.Entities
{
    /// <summary>
    /// 컴포넌트 배열을 읽기만 하는 통로.
    /// </summary>
    public interface IReadOnlyComponentArray<T> where T : struct
    {
        /// <summary>
        /// 컴포넌트 개수.
        /// </summary>
        int Count { get; }

        /// <summary>
        /// 배열의 한 자리가 어느 엔티티의 것인지 돌려준다.
        /// </summary>
        /// <param name="arrayIndex">배열에서의 자리</param>
        /// <returns>엔티티 번호</returns>
        int GetEntity(int arrayIndex);

        /// <summary>
        /// 컴포넌트를 읽기 전용으로 돌려준다.
        /// </summary>
        /// <param name="arrayIndex">배열에서의 자리</param>
        /// <returns>컴포넌트의 읽기 전용 참조</returns>
        ref readonly T GetValue(int arrayIndex);

        /// <summary>
        /// 엔티티의 컴포넌트가 있는 자리를 찾는다.
        /// </summary>
        /// <param name="entity">엔티티 번호</param>
        /// <param name="arrayIndex">배열에서의 자리. 없으면 -1</param>
        /// <returns>엔티티가 이 컴포넌트를 가졌으면 true</returns>
        bool TryGetIndex(int entity, out int arrayIndex);
    }
}
