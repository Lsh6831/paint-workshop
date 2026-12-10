using System;
using UnityEngine;
using UnityEngine.UI;

namespace PaintWorkshop
{

    /// <summary>날아다니는 물방울 하나. 프리팹에서 그림·잔상을 고칠 수 있다.</summary>
    public class Drop : MonoBehaviour
    {
        public SpriteRenderer body;
        public TrailRenderer trail;
        [NonSerialized] public int tool;
        [NonSerialized] public Vector2 velocity;
        [NonSerialized] public int lastCell = -1;
        [NonSerialized] public float spin;
        [NonSerialized] public Drop split;
    }
}
