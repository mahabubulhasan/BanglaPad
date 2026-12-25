namespace BanglaPad.Core;

public static class PhoneticConverter
{
    private static readonly Dictionary<string, string> Mappings = new(StringComparer.Ordinal)
    {
        ["ao"] = "অ", ["A"] = "আ", ["I"] = "ই", ["II"] = "ঈ",
        ["U"] = "উ", ["UU"] = "ঊ", ["WR"] = "ঋ", ["E"] = "এ",
        ["Oi"] = "ঐ", ["OI"] = "ঐ", ["O"] = "ও", ["Ou"] = "ঔ", ["OU"] = "ঔ",
        ["k"] = "ক", ["kh"] = "খ", ["K"] = "খ", ["g"] = "গ", ["gh"] = "ঘ", ["G"] = "ঘ",
        ["Ng"] = "ঙ", ["c"] = "চ", ["ch"] = "ছ", ["C"] = "ছ", ["j"] = "জ",
        ["jh"] = "ঝ", ["J"] = "ঝ", ["NG"] = "ঞ", ["t"] = "ট", ["th"] = "ঠ",
        ["d"] = "ড", ["dh"] = "ঢ", ["R"] = "ড়", ["Rh"] = "ঢ়", ["N"] = "ণ", ["T"] = "ত", ["Th"] = "থ",
        ["D"] = "দ", ["Dh"] = "ধ", ["n"] = "ন", ["p"] = "প", ["ph"] = "ফ",
        ["f"] = "ফ", ["b"] = "ব", ["bh"] = "ভ", ["v"] = "ভ", ["m"] = "ম",
        ["z"] = "য", ["r"] = "র", ["l"] = "ল", ["sh"] = "শ", ["S"] = "ষ",
        ["s"] = "স", ["h"] = "হ", ["H"] = "হ", ["HH"] = "ঃ", ["ng"] = "ং",
        ["^"] = "ঁ", ["NN"] = "ঁ", ["tt"] = "ৎ", ["a"] = "া", ["e"] = "ে",
        ["o"] = "ো", ["i"] = "ি", ["ii"] = "ী", ["u"] = "ু", ["uu"] = "ূ",
        ["oi"] = "ৈ", ["ou"] = "ৌ", ["+"] = "্", ["w"] = "্", ["wr"] = "ৃ",
        ["$"] = "৳", ["gg"] = "জ্ঞ", ["x"] = "ক্স", ["++"] = "+",
        ["y"] = "য়", ["Y"] = "্য", ["W"] = "ৃ"
    };

    private static readonly Dictionary<string, string> WordExceptions = new(StringComparer.Ordinal)
    {
        ["bij+NGn"] = "বিজ্ঞান",
        ["rYab"] = "ব়্যাব"
    };

    public static bool IsPhoneticCharacter(char value) =>
        char.IsAsciiLetter(value) || value is '+' or '^' or '$';

    public static string Convert(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var result = new System.Text.StringBuilder(input.Length);
        for (var index = 0; index < input.Length;)
        {
            if (index == 0 || !IsPhoneticCharacter(input[index - 1]))
            {
                var matched = false;
                foreach (var (word, output) in WordExceptions)
                {
                    var end = index + word.Length;
                    if (end <= input.Length &&
                        input.AsSpan(index, word.Length).SequenceEqual(word.AsSpan()) &&
                        (end == input.Length || !IsPhoneticCharacter(input[end])))
                    {
                        result.Append(output);
                        index = end;
                        matched = true;
                        break;
                    }
                }
                if (matched)
                    continue;
            }

            if (index + 1 < input.Length && Mappings.TryGetValue(input.Substring(index, 2), out var pair))
            {
                result.Append(pair);
                index += 2;
            }
            else
            {
                var key = input[index].ToString();
                result.Append(Mappings.TryGetValue(key, out var value) ? value : key);
                index++;
            }
        }

        return result.ToString();
    }
}
