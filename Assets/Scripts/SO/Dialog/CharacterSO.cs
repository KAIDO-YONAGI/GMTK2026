using UnityEngine;

//配置聊天框角色
namespace SO.Dialog
{
    [CreateAssetMenu(fileName = "CharacterSO", menuName = "Dialog/Character", order = 1)]
    public class CharacterSO : GuidSO
    {
        public string characterName;
        public Sprite characterPortrait;


    }
}
