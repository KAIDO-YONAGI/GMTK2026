using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SceneLoadedEventSO", menuName = "Events/SceneLoadedEventSO", order = 1)]
/// <summary>
/// 场景组加载完成事件通道：参数是本次加载场景组的首个场景。
/// 面板复位、相机边界、玩家存在性等订阅方据此按场景类型处理各自状态，
/// 避免各处反查 SceneChanger。
/// </summary>
public class SceneLoadedEventSO : ScriptableObject
{
    public event Action<GameSceneSO> SceneLoadedEvent;

    public void RaiseSceneLoadedEvent(GameSceneSO currentScene)
    {
        SceneLoadedEvent?.Invoke(currentScene);
    }
}
