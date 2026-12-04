using QuietGrove.Definitions;
using UnityEngine;

namespace QuietGrove.Presentation.Views
{
    /// <summary>
    /// SpringBone 한 줄의 참조. 줄의 뿌리 본에 붙인다.
    /// </summary>
    public class SpringBoneChainView : MonoBehaviour
    {
        // 뿌리부터 끝까지 순서대로 이어진 본. 마지막 본은 끝점으로만 쓰고 돌리지 않는다. 2개 이상이어야 한다
        public Transform[] bones = new Transform[0];
        // 이 줄이 흔들리는 방식
        public SpringBoneDefinition definition;
    }
}
