using QuietGrove.Definitions;
using UnityEngine;

namespace QuietGrove.Authoring
{
    /// <summary>
    /// 입력으로 움직이는 캐릭터가 시작할 위치와 방향. 이 오브젝트의 Transform을 쓴다.
    /// </summary>
    public class PlayerAuthoring : MonoBehaviour
    {
        // 캐릭터의 수치와 모델
        public PlayerDefinition definition;
    }
}
