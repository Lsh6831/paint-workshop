using System.Collections.Generic;
using UnityEngine;

namespace PaintWorkshop
{
    /// <summary>흑백으로 시작해 칠해 나가는 그림 한 장. 줄(rows)마다 팔레트 키 글자를 적는다.</summary>
    [CreateAssetMenu(menuName = "Paint Workshop/그림", fileName = "Picture")]
    public class PictureData : ScriptableObject
    {
        [System.Serializable]
        public struct PaletteEntry
        {
            public string key;
            public Color color;
        }

        public string title = "새 그림";
        public List<PaletteEntry> palette = new List<PaletteEntry>();
        [Tooltip("위에서 아래로 14줄, 줄마다 12글자. 글자는 팔레트 키입니다.")]
        public string[] rows = new string[0];

        public Color ColorAt(int col, int row)
        {
            if (row < 0 || row >= rows.Length || col < 0 || col >= rows[row].Length) return Color.magenta;
            char ch = rows[row][col];
            foreach (var p in palette)
                if (!string.IsNullOrEmpty(p.key) && p.key[0] == ch) return p.color;
            return Color.magenta;
        }
    }
}
