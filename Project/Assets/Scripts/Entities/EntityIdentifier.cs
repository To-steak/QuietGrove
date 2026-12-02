namespace QuietGrove.Entities
{
    /// <summary>
    /// 엔티티를 가리키는 번호와 세대.
    /// </summary>
    public struct EntityIdentifier
    {
        // 엔티티 번호
        public int index;
        // 번호를 다시 쓸 때마다 1씩 오르는 세대
        public int generation;
    }
}
