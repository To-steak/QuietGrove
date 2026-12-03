using UnityEngine;
using UnityEngine.Audio;

namespace QuietGrove.Definitions
{
    /// <summary>
    /// 땅 한 종류의 발자국 소리.
    /// </summary>
    [CreateAssetMenu(fileName = "FootstepDefinition", menuName = "QuietGrove/Footstep Definition")]
    public class FootstepDefinition : ScriptableObject
    {
        // 이 소리를 내는, Terrain에 칠한 레이어. 기본 소리로만 쓰면 비워 둔다
        public TerrainLayer[] paintedLayers = new TerrainLayer[0];
        // 낼 소리. Audio Random Container를 넣으면 무작위로 고르기와 크기, 높낮이의 변화를 컨테이너가 정한다
        public AudioResource sound;
    }
}
