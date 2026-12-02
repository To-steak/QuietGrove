using UnityEngine;

namespace QuietGrove.Core
{
    /// <summary>
    /// 앱을 켜서 끌 때까지 하나만 있다. Unity의 업데이트를 받아 지금 씬의 World를 부른다.
    /// </summary>
    public class App : MonoBehaviour
    {
        public static App Instance { get; private set; }
        private World _world;

        /// <summary>
        /// 지금 씬의 World를 등록한다.
        /// </summary>
        /// <param name="world">등록할 World</param>
        public void Register(World world)
        {
            if (_world != null)
            {
                Debug.LogError("World가 이미 등록되어 있다. 한 씬에는 World를 하나만 둔다", world);
                return;
            }

            _world = world;
        }

        /// <summary>
        /// World의 등록을 해제한다.
        /// </summary>
        /// <param name="world">해제할 World</param>
        public void Unregister(World world)
        {
            if (_world == world)
            {
                _world = null;
            }
        }

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void FixedUpdate()
        {
            if (_world != null)
            {
                _world.Tick();
            }
        }

        private void Update()
        {
            if (_world != null)
            {
                _world.ReadInput();
            }
        }

        private void LateUpdate()
        {
            if (_world != null)
            {
                _world.Render();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
