using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace BanglaPad;

internal sealed class GuideWindow : Window
{
    public GuideWindow()
    {
        Title = "Phonetic keyboard guide";
        Width = 680;
        Height = 720;
        MinWidth = 480;
        MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var content = new StackPanel { Margin = new Thickness(28), Spacing = 14 };
        content.Children.Add(new TextBlock
        {
            Text = "Phonetic keyboard guide",
            FontSize = 23,
            FontWeight = FontWeight.Bold
        });
        content.Children.Add(new TextBlock
        {
            Text = "Keys are case-sensitive. Type + to join characters, or ++ for a literal plus.",
            TextWrapping = TextWrapping.Wrap
        });

        AddSection(content, "Independent vowels",
            "ao → অ     A → আ     I → ই     II → ঈ     U → উ     UU → ঊ\n" +
            "WR → ঋ     E → এ     Oi / OI → ঐ     O → ও     Ou / OU → ঔ");
        AddSection(content, "Consonants",
            "k → ক     kh / K → খ     g → গ     gh / G → ঘ     Ng → ঙ\n" +
            "c → চ     ch / C → ছ     j → জ     jh / J → ঝ     NG → ঞ\n" +
            "t → ট     th → ঠ     d → ড     dh → ঢ     R → ড়     Rh → ঢ়     N → ণ\n" +
            "T → ত     Th → থ     D → দ     Dh → ধ     n → ন\n" +
            "p → প     ph / f → ফ     b → ব     bh / v → ভ     m → ম\n" +
            "z → য     y → য়     Y → ্য     r → র     l → ল\n" +
            "sh → শ     S → ষ     s → স     h / H → হ");
        AddSection(content, "Vowel signs and marks",
            "a → া     e → ে     o → ো     i → ি     ii → ী     u → ু     uu → ূ\n" +
            "oi → ৈ     ou → ৌ     wr / W → ৃ     + / w → ্\n" +
            "HH → ঃ     ng → ং     ^ / NN → ঁ     tt → ৎ     $ → ৳");
        AddSection(content, "Useful combinations",
            "k+S → ক্ষ     j+NG / gg → জ্ঞ     k+s / x → ক্স\n" +
            "bangla → বাংলা     Amar → আমার     kxbajar → কক্সবাজার\n" +
            "bij+NGn → বিজ্ঞান     rYab → ব়্যাব");
        content.Children.Add(new TextBlock
        {
            Text = "bij+NGn and rYab are special whole-word spellings.",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13
        });
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Content = content
        };
    }

    private static void AddSection(Panel content, string heading, string examples)
    {
        content.Children.Add(new TextBlock { Text = heading, FontWeight = FontWeight.SemiBold, FontSize = 16 });
        content.Children.Add(new TextBlock
        {
            Text = examples,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 15,
            LineHeight = 28,
            FontFamily = new FontFamily("avares://BanglaPad/Assets/Fonts#Noto Sans Bengali")
        });
    }
}
