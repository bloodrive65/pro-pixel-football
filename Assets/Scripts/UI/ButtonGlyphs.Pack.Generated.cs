// GENERATED FILE: controller button icons from "Free Pixel Gamepad Buttons" by EggBoyColor
// (https://eggboycolor.itch.io/free-pixel-gamepad-buttons), CC BY 4.0. Baked from pack.png by
// converting selected tiles to indexed rows. See docs/Game-Day.md for attribution.
using UnityEngine;

namespace ProPixelFootball
{
    public static partial class ButtonGlyphs
    {
        static readonly Color32[] PackPalette =
        {
            new Color32(64, 58, 69, 255),
            new Color32(157, 187, 243, 255),
            new Color32(36, 26, 49, 255),
            new Color32(211, 92, 91, 255),
            new Color32(217, 137, 197, 255),
            new Color32(94, 203, 192, 255),
            new Color32(186, 181, 191, 255),
            new Color32(102, 94, 111, 255),
            new Color32(255, 255, 255, 255),
            new Color32(109, 241, 142, 255),
            new Color32(242, 108, 135, 255),
            new Color32(96, 216, 255, 255),
            new Color32(240, 234, 111, 255),
        };

        const string PackChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        // device, action, rows (top first, '.' = transparent, letters index PackPalette)
        static readonly string[][] PackIcons =
        {
            new[] { "PlayStation", "Confirm", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".abaaaaaba.", "aaabaaabaaa", "aaaababaaaa", "aaaaabaaaaa", "aaaababaaaa", "aaabaaabaaa", "cabaaaaabac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "PlayStation", "Back", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aaadddaaa.", "aaadaaadaaa", "aadaaaaadaa", "aadaaaaadaa", "aadaaaaadaa", "aaadaaadaaa", "caaadddaaac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "PlayStation", "Action", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aeeeeeeea.", "aaeaaaaaeaa", "aaeaaaaaeaa", "aaeaaaaaeaa", "aaeaaaaaeaa", "aaeaaaaaeaa", "caeeeeeeeac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "PlayStation", "Action2", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aaaafaaaa.", "aaaafafaaaa", "aaaafafaaaa", "aaafaaafaaa", "aaafaaafaaa", "aafaaaaafaa", "cafffffffac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "PlayStation", "PagePrev", "............", "............", "............", "............", "aaaaaaaaaaaa", "aaaaaaaaaaaa", "aaagaaaagaaa", "aaagaaaggaaa", "aaagaaaagaaa", "aaagaaaagaaa", "aaagggaagaaa", "caaaaaaaaaac", ".caaaaaaaac.", "..cccccccc..", "............", "............" },
            new[] { "PlayStation", "PageNext", "............", "............", "............", "............", "aaaaaaaaaaaa", "aaaaaaaaaaaa", "aaaggaaagaaa", "aaagagaggaaa", "aaaggaaagaaa", "aaagagaagaaa", "aaagagaagaaa", "caaaaaaaaaac", ".caaaaaaaac.", "..cccccccc..", "............", "............" },
            new[] { "PlayStation", "Stick", ".............", "....aaaaa....", "..aahhhhhaa..", ".aahccccchaa.", ".ahcaaaaacha.", "ahcaagaaaacha", "ahaaagaaaaaha", "ahaaagaaaaaha", "ahaaagaaaaaha", "ahaaagggaaaha", "cahaaaaaaahac", ".aahaaaaahaa.", ".caahhhhhaac.", "..ccaaaaacc..", "....ccccc....", "............." },
            new[] { "PlayStation", "Move", "............", "............", "....aaaa....", "....aaaa....", "....aaaa....", "....caac....", "aaaa.cc.aaaa", "aaaaa..aaaaa", "aaaac..caaaa", "cccc.aa.cccc", "....aaaa....", "....aaaa....", "....aaaa....", "....cccc....", "............", "............" },
            new[] { "PlayStation", "Start", ".........................", "iii.iii.iii.i.iii.ii..iii", "ici.ici.cic.i.ici.ici.icc", "i.i.iii..i..i.i.i.i.i.iii", "i.i.icc..i..i.i.i.i.i.cci", "iii.i....i..i.iii.i.i.iii", "ccc.c....c..c.ccc.c.c.ccc", ".........................", "...........aa............", "..........aaaa...........", "..........aaaa...........", "..........aaaa...........", "..........aaaa...........", "..........aaaa...........", "..........caac...........", "...........cc............" },
            new[] { "Xbox", "Confirm", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aaaajaaaa.", "aaaajajaaaa", "aaaajajaaaa", "aaajaaajaaa", "aaajjjjjaaa", "aajaaaaajaa", "cajaaaaajac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Xbox", "Back", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aakkkkaaa.", "aaakaaakaaa", "aaakaaakaaa", "aaakkkkaaaa", "aaakaaakaaa", "aaakaaakaaa", "caakkkkaaac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Xbox", "Action", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aalaaalaa.", "aaalaaalaaa", "aaaalalaaaa", "aaaaalaaaaa", "aaaalalaaaa", "aaalaaalaaa", "caalaaalaac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Xbox", "Action2", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aamaaamaa.", "aaamaaamaaa", "aaaamamaaaa", "aaaaamaaaaa", "aaaaamaaaaa", "aaaaamaaaaa", "caaaamaaaac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Xbox", "PagePrev", "............", "............", "............", "............", "aaaaaaaaaaaa", "aaaaaaaaaaaa", "aaagaaaggaaa", "aaagaaagagaa", "aaagaaaggaaa", "aaagaaagagaa", "aaagggaggaaa", "caaaaaaaaaac", ".ccaaaaaaac.", "...ccccccc..", "............", "............" },
            new[] { "Xbox", "PageNext", "............", "............", "............", "............", "aaaaaaaaaaaa", "aaaaaaaaaaaa", "aagggaggaaaa", "aagagagagaaa", "aaggaaggaaaa", "aagagagagaaa", "aagagaggaaaa", "caaaaaaaaaac", ".caaaaaaacc.", "..ccccccc...", "............", "............" },
            new[] { "Xbox", "Stick", ".............", "....aaaaa....", "..aahhhhhaa..", ".aahccccchaa.", ".ahcaaaaacha.", "ahcgaaaaggcha", "ahagaaagaaaha", "ahagaaagggaha", "ahagaaaaagaha", "ahagggaggaaha", "cahaaaaaaahac", ".aahaaaaahaa.", ".caahhhhhaac.", "..ccaaaaacc..", "....ccccc....", "............." },
            new[] { "Xbox", "Start", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aaaaaaaaa.", "aaagggggaaa", "aaaaaaaaaaa", "aaagggggaaa", "aaaaaaaaaaa", "aaagggggaaa", "caaaaaaaaac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Xbox", "Move", "............", ".....aa.....", "....aaaa....", "....aaaa....", "....aaaa....", ".aaaaaaaaaa.", "aaaaaaaaaaaa", "aaaaaaaaaaaa", "caaaaaaaaaac", ".cccaaaaccc.", "....aaaa....", "....aaaa....", "....caac....", ".....cc.....", "............", "............" },
            new[] { "Switch", "Confirm", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aaggggaaa.", "aaagaaagaaa", "aaagaaagaaa", "aaaggggaaaa", "aaagaaagaaa", "aaagaaagaaa", "caaggggaaac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Switch", "Back", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aaaagaaaa.", "aaaagagaaaa", "aaaagagaaaa", "aaagaaagaaa", "aaagggggaaa", "aagaaaaagaa", "cagaaaaagac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Switch", "Action", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aagaaagaa.", "aaagaaagaaa", "aaaagagaaaa", "aaaaagaaaaa", "aaaaagaaaaa", "aaaaagaaaaa", "caaaagaaaac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Switch", "Action2", "...........", "...........", "...........", "...aaaaa...", ".aaaaaaaaa.", ".aagaaagaa.", "aaagaaagaaa", "aaaagagaaaa", "aaaaagaaaaa", "aaaagagaaaa", "aaagaaagaaa", "caagaaagaac", ".aaaaaaaaa.", ".ccaaaaacc.", "...ccccc...", "..........." },
            new[] { "Switch", "PagePrev", "............", "............", "............", "............", "aaaaaaaaaaaa", "aaaaaaaaaaaa", "aaaagaaaaaaa", "aaaagaaaaaaa", "aaaagaaaaaaa", "aaaagaaaaaaa", "aaaaggggaaaa", "caaaaaaaaaaa", ".caaaaaaaaac", "..ccccccccc.", "............", "............" },
            new[] { "Switch", "PageNext", "............", "............", "............", "............", "aaaaaaaaaaaa", "aaaaaaaaaaaa", "aaaagggaaaaa", "aaaagaagaaaa", "aaaagggaaaaa", "aaaagaagaaaa", "aaaagaagaaaa", "aaaaaaaaaaac", "caaaaaaaaac.", ".ccccccccc..", "............", "............" },
            new[] { "Switch", "Stick", ".............", "....aaaaa....", "..aahhhhhaa..", ".aahccccchaa.", ".ahcaaaaacha.", "ahcaagaaaacha", "ahaaagaaaaaha", "ahaaagaaaaaha", "ahaaagaaaaaha", "ahaaagggaaaha", "cahaaaaaaahac", ".aahaaaaahaa.", ".caahhhhhaac.", "..ccaaaaacc..", "....ccccc....", "............." },
            new[] { "Switch", "Start", ".........", ".........", ".........", "...aaa...", ".aaaaaaa.", ".aaagaaa.", "aaaagaaaa", "aagggggaa", "aaaagaaaa", "caaagaaac", ".aaaaaaa.", ".ccaaacc.", "...ccc...", ".........", ".........", "........." },
            new[] { "Switch", "Move", "...........", "...........", "....aaa....", "....aha....", "....aha....", "....aaa....", "aaaaaaaaaaa", "ahhaaaaahha", "aaaaaaaaaaa", "ccccaaacccc", "....aha....", "....aha....", "....aaa....", "....ccc....", "...........", "..........." },
        };
    }
}
