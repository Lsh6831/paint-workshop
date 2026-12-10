
using UnityEditor;
using UnityEngine;

namespace PaintWorkshop.EditorTools
{
    static class FieldPictures
    {
        // Original 8×8 motifs framed on a 12×14 canvas.
        static readonly (string file, string title, string palette, string[] motif)[] Designs =
        {
            ("06_Apple", "빨간 사과", "b#f8e3bf r#ed4c56 g#557846 L#ff9aa1",
                new[] { ".....g..", "...gg...", "..rrgr..", ".rrrrrr.", ".rLrrrr.", ".rrrrrr.", "..rrrr..", "...rr..." }),
            ("07_Hearth", "정원 오두막", "b#b9e1f4 r#df845f g#715345 L#ffe8a1",
                new[] { "...rr...", "..rrrr..", ".rrrrrr.", "rrrrrrrr", ".LLLLLL.", ".LgLLgL.", ".LLggLL.", ".LLggLL." }),
            ("08_Tree", "언덕 위 나무", "b#fff2cd r#51a56b g#815238 L#8ed591",
                new[] { "...LL...", "..LLrL..", ".LrrrrL.", ".rrrrrr.", "..rrrr..", "...gg...", "...gg...", ".gggggg." }),
            ("09_Fish", "산호 물고기", "b#80cedc r#f98a55 g#333652 L#ffd27a",
                new[] { "........", "...LL..r", "..rrrrrr", ".grLrrr.", "..rrrrrr", "...LL..r", "........", "..LL...." }),
            ("10_Heart", "딸기빛 하트", "b#f7dce6 r#e14d76 g#b32763 L#ff9eb9",
                new[] { "........", ".LL..rr.", "LLLrrrrr", "rrrrrrrr", ".rrrrrr.", "..rrrrg.", "...rg...", "....g..." }),
            ("11_Moon", "초승달", "b#433c73 r#ffe193 g#ffffff L#ffbd73",
                new[] { "..rr..g.", ".rr.....", "rr......", "rr.....g", "rr......", ".rr....r", "..rr..rr", "...rLLr." }),
            ("12_Umbrella", "빗속 우산", "b#b6c7ed r#8b62cf g#493757 L#cfadee",
                new[] { "...rr...", "..Lrrr..", ".LLrrrr.", "LLrrrrrr", "...g....", "...g....", "...g..g.", "...ggg.." }),
            ("13_Cup", "따뜻한 찻잔", "b#eddccc r#59a9a2 g#8c685c L#c4eae5",
                new[] { "..g..g..", "...g..g.", "........", ".LLLLL..", ".rrrrrr.", ".rrrr.r.", ".rrrrr..", "..rrr..." }),
            ("14_Boat", "종이 돛단배", "b#9addf2 r#f8f2da g#bf6657 L#4f9bd0",
                new[] { "...g....", "...gr...", "...grr..", "...grrr.", "...g....", "gggggggg", ".gggggg.", "LL....LL" }),
            ("15_Flower", "봄날의 꽃", "b#ecedca r#f58ab3 g#559162 L#f9c154",
                new[] { "..rr....", ".rrrrrr.", "..rLLrr.", ".rrLLr..", ".rrrr...", "...g.gg.", ".ggggg..", "...g...." }),
        };

        internal static PictureData[] Extend(PictureData[] originals, string folder)
        {
            var result = new PictureData[originals.Length + Designs.Length];
            originals.CopyTo(result, 0);
            for (int i = 0; i < Designs.Length; i++)
            {
                var design = Designs[i];
                string path = $"{folder}/{design.file}.asset";
                var picture = AssetDatabase.LoadAssetAtPath<PictureData>(path);
                if (!picture)
                {
                    picture = ScriptableObject.CreateInstance<PictureData>();
                    picture.title = design.title;
                    foreach (var entry in design.palette.Split(' '))
                    {
                        ColorUtility.TryParseHtmlString(entry.Substring(1), out var color);
                        picture.palette.Add(new PictureData.PaletteEntry { key = entry.Substring(0, 1), color = color });
                    }
                    picture.rows = new string[14];
                    for (int row = 0; row < picture.rows.Length; row++)
                        picture.rows[row] = row >= 3 && row < 11
                            ? "bb" + design.motif[row - 3].Replace('.', 'b') + "bb"
                            : new string('b', 12);
                    AssetDatabase.CreateAsset(picture, path);
                }
                result[originals.Length + i] = picture;
            }
            return result;
        }
    }
}
