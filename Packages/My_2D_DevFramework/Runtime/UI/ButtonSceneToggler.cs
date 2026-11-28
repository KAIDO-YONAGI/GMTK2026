using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 通用场景切换按钮：隐藏自身画布并经 SceneChanger 的唯一入口加载目标场景组。
/// 重试语义由 RetryButton 承担，两者不走同一分支。
/// </summary>
public class ButtonSceneToggler : MonoBehaviour
{
    [Tooltip("按顺序叠加加载的完整目标场景组。不要把常驻场景放进此列表。")]
    [SerializeField] private List<GameSceneSO> sceneToLoad = new List<GameSceneSO>();

    [Tooltip("按钮所在的画布组，点击后隐藏。")]
    [SerializeField] private CanvasGroup ButtonCanvas;

    [Tooltip("切换完成后的玩家位置。零向量表示使用目标场景组首个场景的初始位置。")]
    [SerializeField] private Vector3 newPosition;

    [Tooltip("是否播放 SceneChanger 配置的淡入淡出过渡。")]
    [SerializeField] private bool isToFade = true;

    private void Awake()
    {
        Debug.Assert(ButtonCanvas != null, nameof(ButtonCanvas), this);
        Debug.Assert(sceneToLoad != null, nameof(sceneToLoad), this);
        for (int i = 0; i < sceneToLoad.Count; i++)
            Debug.Assert(sceneToLoad[i] != null, $"{nameof(sceneToLoad)}[{i}]", this);
    }

    public void HandleSceneToggle()
    {
        ButtonCanvas.alpha = 0;
        ButtonCanvas.interactable = false;
        ButtonCanvas.blocksRaycasts = false;

        SceneChanger.Instance.RequestSceneLoad(sceneToLoad, newPosition, isToFade);
    }
}
