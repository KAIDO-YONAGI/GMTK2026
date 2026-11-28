using UnityEngine;

namespace Managers
{
    /// <summary>
    /// 玩家随场景类型显隐：Menu 场景隐藏玩家根对象，Location 场景启用。
    /// 原由 SceneChanger 的对象开关列表承担，现改为订阅场景组加载完成事件，
    /// 框架不再持有玩家开关职责。
    /// </summary>
    public class PlayerScenePresence : MonoBehaviour
    {
        [Tooltip("需要随场景类型显隐的玩家根对象。")]
        [SerializeField] private GameObject playerRoot;

        [Tooltip("场景组加载完成事件。")]
        [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

        private void Awake()
        {
            Debug.Assert(playerRoot != null, nameof(playerRoot), this);
            Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
        }

        private void OnEnable()
        {
            sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;
        }

        private void OnDisable()
        {
            sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;
        }

        private void OnSceneLoaded(GameSceneSO scene)
        {
            // 整组场景加载失败时参数为 null，保持当前显隐状态。
            if (scene == null)
                return;

            playerRoot.SetActive(scene.sceneType != MyEnums.SceneType.Menu);
        }
    }
}
