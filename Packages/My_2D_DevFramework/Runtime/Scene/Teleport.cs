using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 关卡内传送触发器：玩家进入二维触发区域后，通过 SceneChanger 的唯一入口切换完整场景组。
/// </summary>
public class SceneToggler : MonoBehaviour
{
    private const string PlayerTag = "Player";

    [Header("场景切换")]
    [Tooltip("切换完成后的玩家位置。零向量表示使用目标列表首个场景 SO 的初始位置。")]
    [SerializeField] private Vector3 newPosition;

    [Tooltip("按顺序叠加加载的完整目标场景组。不要把常驻场景放进此列表。")]
    [SerializeField] private List<GameSceneSO> sceneToLoad = new List<GameSceneSO>();

    [Tooltip("是否播放 SceneChanger 配置的淡入淡出过渡。")]
    [SerializeField] private bool isToFade = true;

    private void Awake()
    {
        Debug.Assert(sceneToLoad != null, nameof(sceneToLoad), this);
        for (int i = 0; i < sceneToLoad.Count; i++)
            Debug.Assert(sceneToLoad[i] != null, $"{nameof(sceneToLoad)}[{i}]", this);
    }

    private void OnTriggerEnter2D(Collider2D collider)
    {
        if (!collider.CompareTag(PlayerTag))
            return;

        SceneChanger.Instance.RequestSceneLoad(sceneToLoad, newPosition, isToFade);
    }
}
