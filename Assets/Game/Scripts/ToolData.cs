using UnityEngine;

namespace PaintWorkshop
{
    public enum ToolKind { Drop, Blot, Seeker, Pierce }

    /// <summary>물방울 한 종류(원작의 총알). 값은 인스펙터에서 바로 고칠 수 있다.</summary>
    [CreateAssetMenu(menuName = "Paint Workshop/물방울 도구", fileName = "Tool")]
    public class ToolData : ScriptableObject
    {
        public string displayName = "물방울";
        public string description = "튕기며 한 칸씩";
        public ToolKind kind = ToolKind.Drop;
        public double baseCost = 15;
        public double basePower = 1;
        [Tooltip("이 번호의 그림(0부터)에 도달하면 열림")]
        public int unlockPicture;
        public Color color = Color.white;
        public Sprite sprite;
        [Tooltip("날아갈 때 그림 크기(월드 단위)")]
        public float spriteSize = 0.75f;
    }
}
