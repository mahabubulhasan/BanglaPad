using BanglaPad.Core;

var cases = new (string Input, string Expected)[]
{
    ("bangla", "বাংলা"), ("Amar", "আমার"), ("kxbajar", "কক্সবাজার"),
    ("kwrSk", "কৃষক"), ("ct+tg+ram", "চট্টগ্রাম"), ("HwrDy", "হৃদয়"),
    ("biggan", "বিজ্ঞান"), ("bij+NGn", "বিজ্ঞান"), ("IID", "ঈদ"),
    ("pD+ma", "পদ্মা"), ("gNg+ga", "গঙ্গা"), ("ca^D", "চাঁদ"),
    ("k", "ক"), ("kh", "খ"), ("R", "ড়"), ("Rh", "ঢ়"), ("++", "+"), ("+", "্"),
    ("y", "য়"), ("Y", "্য"), ("W", "ৃ"),
    ("mDhYaH+n", "মধ্যাহ্ন"), ("mWTYu", "মৃত্যু"), ("rYab", "ব়্যাব"),
    ("rYab bij+NGn", "ব়্যাব বিজ্ঞান"), ("arYab", "ার্যাব"),
    ("bij+NGna", "বিজ্ঞনা"), ("Oi", "ঐ"), ("OI", "ঐ"), ("HH", "ঃ")
};

var failures = 0;
foreach (var (input, expected) in cases)
{
    var actual = PhoneticConverter.Convert(input);
    if (actual != expected)
    {
        Console.Error.WriteLine($"{input}: expected {expected}, got {actual}");
        failures++;
    }
}

if (failures != 0)
    return 1;

Console.WriteLine($"{cases.Length} transliteration cases passed.");
return 0;
