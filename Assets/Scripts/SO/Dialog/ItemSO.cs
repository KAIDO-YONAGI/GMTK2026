using UnityEngine;

namespace SO.Dialog
{
    [CreateAssetMenu(fileName = "New Item",menuName = "GameLootSO/ItemSO")]//添加后使得SO在项目文件夹中可被创建
    public class ItemSO : ScriptableObject
    {
        public string itemName;
        [TextArea] public string itemDescription;//textarea增大文本框
        public Sprite icon;

        public bool isGold;
        public bool isEXP;

        public int stackableSize;

        [Header("属性")]
        public int currentHealth;
        public int maxHealth;
        public int speed;
        public int damage;
        [Header("临时物品")]
        public float duration; 
    }
}
